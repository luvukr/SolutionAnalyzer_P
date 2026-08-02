# SolutionAnalyzer

A .NET 8 console tool that uses **Roslyn** to statically walk the outgoing call chain of a chosen method (or the incoming references of a property/symbol) across an entire Visual Studio `.sln`, then uses an **LLM** (Claude / DeepSeek / Gemini / Azure OpenAI) to generate functional documentation, technical documentation, and a technical-issues report for every method node in that chain — bottom-up, so parent summaries are written with full knowledge of what their children do.

The output is a set of Markdown reports and raw JSON dumps describing the whole call graph, suitable for onboarding, impact analysis, or crash/behavior investigation.

> This README is written from a full static read-through of the source (Aug 2026). Section 10, **Known Limitations & Gotchas**, documents dead code, latent bugs, and behavior that differs from what the naming suggests — read it before relying on any specific feature.

---

## Table of Contents

1. [What It Does](#1-what-it-does)
2. [High-Level Architecture](#2-high-level-architecture)
3. [Project Structure](#3-project-structure)
4. [End-to-End Functional Flow](#4-end-to-end-functional-flow)
5. [Core Components Reference](#5-core-components-reference)
6. [Decision Matrices](#6-decision-matrices)
7. [Configuration & Precedence](#7-configuration--precedence)
8. [Running the Tool](#8-running-the-tool)
9. [Output Artifacts](#9-output-artifacts)
10. [Known Limitations & Gotchas](#10-known-limitations--gotchas)
11. [Extending the Tool](#11-extending-the-tool)
12. [Requirements](#12-requirements)

---

## 1. What It Does

Given a starting point — either **a method** or **a property/symbol** — inside a loaded solution, SolutionAnalyzer answers one of two questions:

| Mode | Question answered | Orchestrator entry point |
|---|---|---|
| **Method mode** | "If I call this method, what does it call, transitively, and what does each of those methods do (functionally and technically), and are there any technical issues in this chain?" | `Orchestrator.AnalyzeMethodAsync` |
| **Reference mode** | "Who calls/reads/writes this property or symbol anywhere in the solution, and for each of those call sites, what does *that* method's call chain look like?" | `Orchestrator.AnalyzeReferenceAsync` (delegates back into `AnalyzeMethodAsync` per call site) |

In both modes the result is an in-memory tree of `Node` objects (one per method in the chain), which is then annotated by an LLM (three separate passes: functional summary, technical summary, technical issues) and dumped to disk as Markdown + JSON.

---

## 2. High-Level Architecture

```mermaid
graph TB
    subgraph INPUT["Input Sources"]
        CLI["CLI args (7-8 positional)"]
        EXCEL["Excel sheet (batch targets)"]
        ENVCFG["Env vars / appsettings*.json"]
    end

    CLI --> PROGRAM
    EXCEL --> PROGRAM
    ENVCFG --> PROGRAM

    PROGRAM["Program.cs (Main)\nSerilog init, config resolution"] --> LOADER["SolutionLoader\n(MSBuildWorkspace.OpenSolutionAsync)"]
    LOADER --> DI["DI Composition Root\nServiceCollectionExtensions +\nLLMServiceCollectionExtension"]
    DI --> APP["SolutionAnalyzerApp"]

    APP --> ARGPROVIDER["ArgumentProvider\n(parse / validate CLI args)"]
    APP --> ORCH["Orchestrator"]

    subgraph ROSLYN["Roslyn Solution Layer"]
        SOLPROVIDER["SolutionProvider\nFindEntryMethodAsync"]
        COMPPROVIDER["CompilationProvider\n(compiles every project once, cached)"]
    end
    ORCH --> SOLPROVIDER
    ORCH --> COMPPROVIDER

    ORCH -- "is-property = false" --> CCA
    ORCH -- "is-property = true" --> REFFINDER["EnhancedReferenceFinder +\nReferenceUtilities\n(SymbolFinder.FindReferencesAsync)"]
    REFFINDER --> SKIPREF["DefaultReferenceSkipEvaluator\n(filters call sites)"]
    SKIPREF -- "for each surviving\ncontaining method" --> ORCH

    subgraph ENGINE["Call-Chain Analysis Engine"]
        CCA["CallChainAnalyzer"]
        MP["MethodProcessor\n(cache / skip-rule / depth gates)"]
        FACTORY["AnalysisStrategyFactory"]
        CONC["ConcreteMethodAnalysisStrategy\n(parses method body via Roslyn syntax)"]
        ABS["AbstractMethodAnalysisStrategy\n(SymbolFinder.FindImplementations/Overrides)"]
        CACHE["CacheService\n(IMemoryCache, cycle-breaking)"]
        SKIPMETHOD["MethodSkipEvaluator\n(namespace/method wildcard rules)"]
    end
    CCA --> MP
    MP --> CACHE
    MP --> SKIPMETHOD
    MP --> FACTORY
    FACTORY -- "abstract/virtual/interface" --> ABS
    FACTORY -- "concrete" --> CONC
    CONC -- "recurse per call" --> MP
    ABS -- "recurse per implementation" --> MP
    MP --> TREE["Node Tree\n(in-memory call graph)"]

    subgraph DOCS["LLM Documentation Layer"]
        NU["NodeUtility\n(bottom-up tree walk)"]
        DG["DocumentationGenerator"]
        PS["PromptService"]
        CGS["CallGraphSerializer\n(BFS, caps context at 10 nodes)"]
        ILLM["ILLMClient"]
        CLAUDE["ClaudeClient"]
        DEEPSEEK["DeepSeekClient (default)"]
        GEMINI["GeminiClient"]
        OPENAI["OpenAIClient (Azure)"]
    end
    TREE --> NU
    NU -- "technical + functional\n(parallel)" --> DG
    NU -- "technical issues" --> DG
    DG --> PS
    PS --> CGS
    CGS -- "child summaries as JSON context" --> PS
    DG --> ILLM
    ILLM --> CLAUDE
    ILLM --> DEEPSEEK
    ILLM --> GEMINI
    ILLM --> OPENAI
    ILLM --> CACHE

    subgraph OUTPUT["Output Layer"]
        FORMATTER["NodeFormatter.PrintHierarchy\n(Markdown)"]
        JSONDUMP["NodeUtility.DumpNodeToJson"]
    end
    NU --> FORMATTER
    NU --> JSONDUMP
    FORMATTER --> DUMPS["Dumps/CrashDumps&lt;timestamp&gt;_&lt;guid&gt;/*.md"]
    JSONDUMP --> DUMPS
```

---

## 3. Project Structure

| Folder | Contents |
|---|---|
| `/` (root) | `Program.cs` (entry point), `Orchestrator.cs` (top-level analysis coordinator), `SolutionAnalyzerApp.cs` (per-argument-set run loop), `ArgumentProvider.cs` (CLI/Excel arg parsing) |
| `DIContainer/` | `ServiceCollectionExtensions` — registers all non-LLM services |
| `LLM/` | `Clients/` (Claude, DeepSeek, Gemini, OpenAI), `Interfaces/`, `Prompts/` (`PromptService` — active; `PromptLibrary` — dead code), `LLMClientBase`, `LLMClientFactory` (dead code), `ServiceCollectionExtension/` (the DI wiring actually used) |
| `Services/` | `MethodProcessor`, `CallIChainAnalyzer` (`CallChainAnalyzer`), `AnalysisStrategyFactory`, `Strategies/` (Concrete/Abstract), `SolutionLoader`, `SolutionProvider`, `CompilationProvider`, `EnhancedReferenceFinder`, `ReferenceUtilities`, `MethodSkipEvaluator`, `CacheService`, `DocumentationGenerator`, `DocumentationService`, `PropertyReferenceAnalyzer`, `ProcessingContext` |
| `Models/` | POCOs: `Node`, `MethodInfo` (legacy/unused variant), `AnalysisConfiguration`, `SkipRules`, `AnalysisResult`, `AnalysisMetrics`, `AnalysisError`, `DocumentationResult`, `DetailedReferenceLocation`, `PropertyInformationInfo`, `AnalysisMethodContext`, `AnalysisPropertyContext` |
| `Interfaces/` | Contracts for every injectable service above |
| `Utilities/` | `NodeUtility` (the real LLM-driving tree walker), `NodeFormatter` (Markdown printer), `MethodSymbolExtension` (`MethodInfoLight` — the type actually used on `Node.MethodInfo`), `MethodExtensions` (`MethodSignatureHelper`), `RetryPolicy`, `TokenCounter`, `ExcelHelper`, `Logger`, `ConsoleOrchestratorLogger`, `DefaultReferenceSkipEvaluator`, `DocumentationFormatter`, `CustomJsonSettings/` (`CallGraphSerializer`, `IgnorePropertiesContractResolver`, `SerilogTextWriter`) |
| `Enums/` | `ErrorSeverity` (`Warning`/`Error`/`Critical`) |
| `appsettings.json` / `appsettings.local.json` | Default / local-override configuration (LLM provider, API key, solution path, Excel input path) |
| `Properties/launchSettings.json` | Debug-run CLI argument template |

Single-project solution — `SolutionAnalyzer.sln` contains only `SolutionAnalyzer.csproj` (no separate test project).

---

## 4. End-to-End Functional Flow

### 4.1 Startup & configuration resolution

`Program.Main` (`Program.cs:87`) always runs `InitializeLogging()` (Serilog → console + rolling daily file at `logs/solution-analyzer.log`) and `LoadConfiguration()` first. It then picks **one** of three input sources, in this priority order:

1. **Direct CLI args** — if 7 or more args were passed, they're used verbatim.
2. **Excel batch file** — if no/insufficient CLI args but `Analyzer:InputExcelPath` resolves to an existing file, rows are read via `ExcelParser.ParseExcel` and converted into CLI-style argument arrays.
3. **Neither** — usage message printed, program exits.

The resolved solution path is loaded once via `SolutionLoader.LoadSolutionAsync`, a single DI container is built (`ConfigureServices`), and `SolutionAnalyzerApp.RunAsync` is invoked with the (possibly Excel-derived) argument array.

### 4.2 Argument parsing & per-target loop

`SolutionAnalyzerApp.RunAsync` re-parses the raw args through `ArgumentProvider` into a list of `AnalyzerArguments` records (`SolutionPath, ProjectNameOrPropertyContainer, ClassName, IsProperty, MethodOrPropertyName, LlmType, ApiKey, HardcodedValues`), then `AnalyzeAsync` loops over each and branches on `IsProperty`:

- **`IsProperty == false`** → `Orchestrator.AnalyzeMethodAsync(namespace, class, method)`
- **`IsProperty == true`** → `Orchestrator.AnalyzeReferenceAsync(namespace, class, propertyName)`

> **Naming note:** despite the parameter name `entryProjectName` / arg label "entry-project", `SolutionProvider.FindEntryMethodAsync` builds the lookup key as `entryProjectName + "." + entryClassName` and resolves it via `Compilation.GetTypeByMetadataName`. This means the second CLI argument must be the class's **namespace**, not the literal `.csproj`/MSBuild project name.

### 4.3 Reference mode (`AnalyzeReferenceAsync`)

1. `EnhancedReferenceFinder` + `ReferenceUtilities.GetReferences` resolve the target symbol and run Roslyn's `SymbolFinder.FindReferencesAsync` solution-wide, classifying every hit into a `DetailedReferenceLocation` (file/line/column, containing member/type, reference `Kind`, `AccessType`).
2. Results are grouped by unique containing member and filtered through `IReferenceSkipEvaluator.ShouldSkip` (see [§6.5](#65-reference-skip-rules-referenceMode)).
3. For each surviving call site, `AnalyzeMethodAsync` is invoked with that call site's containing method — i.e., reference mode is really "find call sites, then run method mode on each one."

### 4.4 Method mode (`AnalyzeMethodAsync`) — the call-chain engine

1. `SolutionProvider.FindEntryMethodAsync` resolves the (namespace, class, method) triple to one or more `IMethodSymbol`s (all overloads with that name).
2. For each entry symbol, `CallChainAnalyzer.AnalyzeAsync` builds a root `Node(level=0)`, a shared `ProcessingContext` (configuration + all compiled `Compilation`s + shared `AnalysisMetrics`), and calls `MethodProcessor.ProcessAsync` on the root.
3. `MethodProcessor` runs each node through an ordered gate (cache → skip-rules → max-depth → method-info-extraction) before handing off to a **strategy** chosen by `AnalysisStrategyFactory` — see [§6.3](#63-strategy-selection).
4. The chosen strategy discovers outgoing calls and recursively invokes `MethodProcessor.ProcessAsync` on each, growing the tree (every discovered call becomes a **child** node — `Node.Siblings`/`AddSibling` exist on the model but are never used by this traversal).
5. Recursion is bounded only by: the cycle-breaking cache (a method already marked "processed" is skipped if reached again), the skip-rule set, and `MaxDepth` (which defaults to `int.MaxValue`, i.e. effectively unbounded unless explicitly configured).
6. Once the tree is fully built, `Orchestrator.AnalyzeMethodAsync` (`Orchestrator.cs:155`) does:
   - `NodeUtility.FillCalledOrder` — a post-order (children-first) pass that assigns each node a `CalledOrder` number.
   - **Three independent `DeepCopy()`s** of the tree — one each for technical docs, functional docs, and technical issues (so the three LLM passes never contend on the same `Node` objects).
   - `NodeUtility.UpdateDocumentation(copy, isFunctional:false)` and `UpdateDocumentation(copy, isFunctional:true)` **run concurrently** via `Task.WhenAll`; `NodeUtility.UpdateIssues(copy)` runs afterward.
   - Raw JSON dumps (`DumpNodeToJson`) and Markdown hierarchy dumps (`NodeFormatter.PrintHierarchy`) are written for each of the three copies to a timestamped `Dumps/CrashDumps<timestamp>_<guid>/` folder.

### 4.5 LLM documentation pass — bottom-up, per node

`NodeUtility.UpdateDocumentation`/`UpdateIssues` recurse into **children first**, then process the current node — so by the time a parent's prompt is built, every child already has its `LLMGeneratedSummary`/`TechnicalIssues` populated on the live tree. `PromptService` embeds this child context by calling `CallGraphSerializer.SerializeSubgraphForLLM(node)`, which BFS-walks the node's children (capped at 10 nodes) and serializes them (method name, summary, issues, called order) as JSON inside the prompt — this is how "parent understands what its children do" is actually achieved (not via the `summaryFromChildren` parameter on `ILLMClient.GenerateDocumentation`, which is always passed `null` and effectively unused).

Each LLM call flows through `DocumentationGenerator` → `PromptService` (builds the prompt text) → the DI-selected `ILLMClient` implementation → `LLMClientBase.ExecuteLlmRequestAsync`, which hashes the prompt, checks `ICacheService` for an identical prior call, logs token counts (`TokenCounter`), and — unless `shouldMakeCallToLLM` is false (dry-run mode) — invokes the provider-specific HTTP call (Claude/DeepSeek wrap this in `RetryPolicy`; Gemini/OpenAI do not).

### 4.6 Sequence diagram (method mode, full run)

```mermaid
sequenceDiagram
    actor User
    participant Program
    participant Loader as SolutionLoader
    participant App as SolutionAnalyzerApp
    participant Orch as Orchestrator
    participant SP as SolutionProvider
    participant CCA as CallChainAnalyzer
    participant MP as MethodProcessor
    participant Strat as Strategy (Concrete/Abstract)
    participant NU as NodeUtility
    participant DG as DocumentationGenerator
    participant LLM as ILLMClient

    User->>Program: run SolutionAnalyzer <7-8 args>
    Program->>Program: InitializeLogging + LoadConfiguration
    Program->>Loader: LoadSolutionAsync(solutionPath)
    Program->>Program: ConfigureServices (DI build)
    Program->>App: RunAsync(rawArgs)
    App->>App: ArgumentProvider.ParseArguments
    App->>Orch: AnalyzeMethodAsync(ns, class, method)
    Orch->>SP: FindEntryMethodAsync(ns, class, method)
    SP-->>Orch: List<IMethodSymbol>
    loop each entry symbol
        Orch->>CCA: AnalyzeAsync(entryMethod)
        CCA->>MP: ProcessAsync(rootNode, context)
        MP->>MP: cache / skip-rule / depth gates
        MP->>Strat: strategy.ProcessAsync(node, context)
        Strat->>MP: ProcessAsync(childNode, context)  (recursive, parallel by default)
        MP-->>CCA: tree fully built
        CCA-->>Orch: AnalysisResult(RootNode, Metrics)
        Orch->>NU: FillCalledOrder(root)
        Orch->>Orch: 3x DeepCopy (technical / functional / issues)
        par technical & functional
            Orch->>NU: UpdateDocumentation(copyTech, false)
            Orch->>NU: UpdateDocumentation(copyFunc, true)
        end
        NU->>NU: recurse into children first (bottom-up)
        NU->>DG: generate doc for node
        DG->>LLM: GenerateDocumentation(node, ...)
        LLM-->>DG: text
        DG-->>NU: DocumentationResult
        NU->>NU: node.SetSummary(...)
        Orch->>NU: UpdateIssues(copyIssues)
        NU->>LLM: GenerateTechnicalIssues(node)
        Orch->>Orch: DumpNodeToJson + PrintHierarchy -> Dumps/*
    end
    App-->>User: logs/*, Dumps/* written to disk
```

---

## 5. Core Components Reference

| Interface | Implementation | Responsibility |
|---|---|---|
| `ISolutionAnalyzerApp` | `SolutionAnalyzerApp` | Top-level run loop over parsed argument sets |
| `ISolutionProvider` | `SolutionProvider` | Holds the loaded `Solution`; resolves entry method symbols |
| `ICompilationProvider` | `CompilationProvider` | Compiles every project once (parallel), caches by `ProjectId`/assembly name |
| `ICallChainAnalyzer` | `CallChainAnalyzer` | Builds the root `Node` and kicks off `MethodProcessor` |
| `IMethodProcessor` | `MethodProcessor` | Per-node gate: cache → skip rules → depth → strategy dispatch |
| `IAnalysisStrategyFactory` | `AnalysisStrategyFactory` | Picks Concrete vs Abstract strategy per method symbol |
| `IAnalysisStrategy` | `ConcreteMethodAnalysisStrategy`, `AbstractMethodAnalysisStrategy` | Discover outgoing calls / implementations and recurse |
| `IMethodSkipEvaluator` | `MethodSkipEvaluator` | Namespace/method wildcard + third-party + test-assembly filtering (call-chain path) |
| `IReferenceSkipEvaluator` | `DefaultReferenceSkipEvaluator` | Filters reference/call-site results (reference-mode path) |
| `ICacheService` / `IAnalysisCache` | `CacheService` | `IMemoryCache`-backed: processed-signature marker, doc caches, raw LLM response cache |
| `IDocumentationGenerator` | `DocumentationGenerator` | Builds context from `MethodInfo`, applies hardcoded exclusions, calls the LLM, parses results |
| `IDocumentationService` | `DocumentationService` | File-writer only — dumps the completed doc cache to `FileWiseLogs_*` files; does not call the LLM |
| `IPromptService` | `PromptService` | Builds all prompt text templates (functional/technical/summary/issues) |
| `ILLMClient` | `ClaudeClient`, `DeepSeekClient`, `GeminiClient`, `OpenAIClient` | Provider-specific HTTP calls, wrapped by shared `LLMClientBase` plumbing |
| `IOrchestratorLogger` | `ConsoleOrchestratorLogger` | Console-only start/end/info/error logging for reference-mode traversal |
| n/a | `NodeUtility` | The actual bottom-up tree walker that drives LLM calls per node and dumps JSON |
| n/a | `NodeFormatter` | Renders a `Node` tree as nested Markdown |
| n/a | `CallGraphSerializer` | Trims/dedupes a subgraph (BFS, capped) into a small DTO for LLM prompt context |
| n/a | `ExcelParser` (`ExcelHelper.cs`) | Reads batch analysis targets from an `.xlsx` sheet (EPPlus) |

---

## 6. Decision Matrices

### 6.1 Analysis Mode Decision

| CLI arg #4 (`is-property`) | Method invoked | Meaning |
|---|---|---|
| `false` | `Orchestrator.AnalyzeMethodAsync` | Walk the *outgoing* call chain of a specific method |
| `true` | `Orchestrator.AnalyzeReferenceAsync` | Find *incoming* references to a property/symbol, then run method mode on each caller |

### 6.2 MethodProcessor Node Gate (checked in this exact order — first match wins)

| # | Condition | Outcome |
|---|---|---|
| 1 | `ICacheService.IsProcessed(signature)` | Skip immediately — this is the cycle-breaker for recursive chains (A→B→A) |
| 2 | `IMethodSkipEvaluator.ShouldSkip(method, SkipRules)` | Skip, mark processed, `MethodsSkipped++` |
| 3 | `node.Level >= AnalysisConfiguration.MaxDepth` | Skip, mark processed (default `MaxDepth = int.MaxValue`, i.e. effectively disabled) |
| 4 | `node.MethodInfo == null` (Roslyn syntax extraction failed — e.g. accessor/operator/local function unsupported by `MethodSymbolExtension`) | Skip, mark processed |
| 5 | none of the above | `AnalysisStrategyFactory` picks a strategy → mark processed → strategy runs → `MethodsProcessed++` |
| — | unhandled exception during strategy execution | Skip, `AnalysisError(Severity=Error)` recorded, marked processed anyway (no retry) |

### 6.3 Strategy Selection

| Condition on `IMethodSymbol` | Strategy | Behavior |
|---|---|---|
| `IsAbstract` OR `IsVirtual` OR `ContainingType.TypeKind == Interface` | `AbstractMethodAnalysisStrategy` | No syntax parsing — uses `SymbolFinder.FindImplementationsAsync` + `FindOverridesAsync` across the whole `Solution`; every concrete implementation/override becomes a child node |
| Everything else (concrete, non-virtual) | `ConcreteMethodAnalysisStrategy` | Parses the method's syntax tree; scans **all** descendant nodes for `InvocationExpressionSyntax`, `ObjectCreationExpressionSyntax`, `LocalFunctionStatementSyntax`; resolves each via the matching `Compilation`'s `SemanticModel`; filters out `System.*`/`Microsoft.*`; remaining calls become child nodes. Delegate/event invocations are *detected* but only logged as warnings — never turned into nodes. |

### 6.4 Method Skip Rules (call-chain path — `MethodSkipEvaluator` + `AnalysisConfiguration.SkipRules`)

| Rule | Default | Skips when |
|---|---|---|
| `NamespacePatterns` | `["System.*", "Microsoft.*"]` | Containing namespace matches any wildcard pattern |
| `MethodPatterns` | `["*save*", "*log*"]` | Method name (case-insensitive) contains "save" or "log" anywhere |
| Not-in-source check | always on | `method.Locations.All(loc => !loc.IsInSource)` — metadata-only (compiled dependency/framework) symbol |
| `SkipTestAssemblies` | `true` | Containing module name contains "test" |
| `SkipSystemTypes` | `true` (declared) | **Never read anywhere — dead flag, has no effect** |

### 6.5 Reference Skip Rules (reference mode)

| Rule | Actual runtime value | Skips when |
|---|---|---|
| `_skipNamespaces` ctor arg | Always `[]` (DI registers with an empty array) | Never fires |
| `_skipMethodPatterns` ctor arg | Always `[]` | Never fires |
| Hardcoded `"Save"` substring check | n/a | Containing-member key contains "Save" (case-insensitive) |
| Hardcoded `"test"` substring check | n/a | Containing-member key contains "test" (case-insensitive) |

In practice, only the two hardcoded substring checks ever filter anything — the constructor parameters that look configurable are always wired to empty arrays.

### 6.6 LLM Client Selection

| `llm-type` / `LLM:DefaultClient` | Class | Endpoint | Auth | Model | Timeout | Retry |
|---|---|---|---|---|---|---|
| `deepseek` **(default)** | `DeepSeekClient` | `api.deepseek.com/v1/chat/completions` | `Authorization: Bearer <key>` | `deepseek-chat` | 500s | Yes (`RetryPolicy`) |
| `claude` | `ClaudeClient` | `api.anthropic.com/v1/messages` | `x-api-key` + `anthropic-version` header | `claude-3-sonnet-20240229` (hardcoded) | 30s | Yes |
| `gemini` | `GeminiClient` | `generativelanguage.googleapis.com/.../gemini-2.0-flash:generateContent?key=...` | API key in query string | `gemini-2.0-flash` | none | No |
| `openai` | `OpenAIClient` | Azure OpenAI resource (hardcoded endpoint) | Azure OpenAI SDK key auth | `gpt-4o` | none | No |
| anything else | — | — | — | — | throws `ArgumentException` |

### 6.7 Caching

| Cache | Key | Expiration | Purpose |
|---|---|---|---|
| Processed-signature marker | method signature string | 150h sliding | Cycle-breaking gate in `MethodProcessor` |
| Documentation cache | `signature + "_IsFunctional:" + bool` | 150h sliding | Avoid re-calling the LLM for the same method+mode |
| Property documentation cache | property key | 150h sliding | Same, for property/reference documentation |
| Raw LLM response cache | SHA-256 hash of the full prompt | 24h sliding | Avoid re-calling the LLM for byte-identical prompts |

---

## 7. Configuration & Precedence

Configuration values are resolved in `Program.LoadConfiguration()` with this precedence (highest wins), independently per field:

**Environment variable → `appsettings.local.json` → `appsettings.json` → hardcoded default**

| Setting | Env var | JSON path | Hardcoded default |
|---|---|---|---|
| Solution path | `ANALYZER_SOLUTION_PATH` | `Analyzer:SolutionPath` | `""` |
| Excel input path | `ANALYZER_EXCEL_PATH` | `Analyzer:InputExcelPath` | `""` |
| Excel sheet name | `ANALYZER_SHEET_NAME` | `Analyzer:InputSheetName` | `"Sheet1"` |
| Default LLM client | `LLM_CLIENT` | `LLM:DefaultClient` | `"deepseek"` |
| API key | `OPENAI_API_KEY` then `LLM_API_KEY` | `LLM:ApiKey` | `""` |

Then, at the top level, **input-source precedence** in `Program.Main`:

1. If **7+ CLI args** are supplied → used directly, config values above are ignored for the run target (solution path still comes from `rawArgs[0]`, LLM client from `rawArgs[5]`, API key from `rawArgs[6]`).
2. Else if `Analyzer:InputExcelPath` resolves to an existing file → Excel batch mode (see [§10](#10-known-limitations--gotchas) for an important caveat about this mode).
3. Else if there are **no** CLI args at all → usage message printed, exit.
4. Else (1–6 CLI args, i.e. malformed) → falls through to solution loading anyway and will crash with an unhandled `IndexOutOfRangeException` rather than a friendly usage message (see [§10](#10-known-limitations--gotchas)).

---

## 8. Running the Tool

### 8.1 Direct CLI invocation

```
SolutionAnalyzer <solution-path> <entry-namespace> <entry-class> <is-property> <entry-method-or-property> <llm-type> <api-key> [hardcoded-values]
```

| # | Argument | Example | Notes |
|---|---|---|---|
| 1 | solution-path | `C:\Repos\MyApp\MyApp.sln` | Path to a `.sln` file |
| 2 | entry-namespace | `MyApp.Services` | **Namespace**, not MSBuild project name (see [§4.2](#42-argument-parsing--per-target-loop)) |
| 3 | entry-class | `OrderService` | Class containing the target member |
| 4 | is-property | `false` | `"true"` → reference mode, `"false"` → method mode |
| 5 | entry-method-or-property | `PlaceOrder` | Method or property name |
| 6 | llm-type | `deepseek` | `claude` \| `openai` \| `deepseek` \| `gemini` |
| 7 | api-key | `sk-...` | Falls back to `OPENAI_API_KEY` env var if blank |
| 8 (optional) | hardcoded-values | free text | Passed through as `HardcodedValues` context; only populated by Excel batch mode in practice |

### 8.2 Excel batch mode

Set `Analyzer:InputExcelPath` (and optionally `Analyzer:InputSheetName`) in `appsettings.local.json`, or the equivalent env vars, with no CLI args. The sheet needs columns (positional): **Namespace, File\* , Method, Property, Values** (row 1 = header, data from row 2). \*The "File" column is actually used as the **class name**, and empty Namespace/File cells inherit the previous row's value (merged-cell-style sheets supported). A populated "Method" cell means method mode; otherwise the "Property" cell is used and reference mode is triggered.

> ⚠️ As currently wired, only the **first row** of the sheet is actually analyzed per run — see [§10](#10-known-limitations--gotchas).

### 8.3 Debug/IDE profile

`Properties/launchSettings.json` defines a `SolutionAnalyzer` profile with a placeholder `commandLineArgs` template matching the 7-arg CLI form above — replace the placeholders before running from Visual Studio/`dotnet run`.

---

## 9. Output Artifacts

Every run creates `Dumps/CrashDumps<timestamp>_<guid>/` (relative to the executable's base directory) containing, per entry method found:

| File pattern | Format | Content |
|---|---|---|
| `Node_Technincaldump_<ts>_<method>.json` | JSON (Newtonsoft, indented, `MethodSymbol` excluded, reference loops ignored) | Raw serialized tree with technical `LLMGeneratedSummary` populated |
| `Node_Functionaldump_<ts>_<method>.json` | JSON | Same, with functional summaries populated |
| `Node_technicalAnalysis_<ts>_<method>.md` | Markdown | Human-readable nested hierarchy (`NodeFormatter.PrintHierarchy`) — level, fully-qualified name, called order, namespace/class/return type, flags (abstract/virtual/interface), parameters, LLM summary, source code block |
| `Node_functionalAnalysisFileName_<ts>_<method>.md` | Markdown | Same layout, functional-summary variant |
| `Node_TechnicalIssues_<ts>_<method>.md` | Markdown | Same layout, with per-node technical-issue write-ups instead of summaries |

Additionally, `logs/solution-analyzer.log` (Serilog, daily rolling) captures the full run's structured log output, and `FileWiseLogs_*` files (written by `DocumentationService`, if invoked) group cached documentation entries by class name.

> Note: `Orchestrator.AnalyzeMethodAsync`'s **return value** (`List<Node>`) contains the original, un-annotated root nodes — the LLM-generated summaries only exist on the three deep copies that get dumped to disk, not on what's returned to `SolutionAnalyzerApp`.

---

## 10. Known Limitations & Gotchas

These are real behaviors found during the code read-through — useful context before extending or debugging the tool.

- **Excel batch mode only processes the first row.** `Program.cs` flattens all Excel rows into a single `string[]` via `SelectMany`, then hands that whole flattened array to `SolutionAnalyzerApp.RunAsync`. `ArgumentProvider.BuildRunListArgs` (with no file path passed) wraps that entire flattened array as **one** row, and `ParseArguments` builds exactly one `AnalyzerArguments` from its first 8 elements — i.e., only the sheet's first data row is ever analyzed; the rest is silently dropped. `ArgumentProvider.ParseArguments` also calls `parsedArgs.Clear()` on every loop iteration, so even if this were fixed to pass multiple rows through, only the *last* row would survive.
- **Malformed CLI args crash rather than showing usage.** If 1–6 args are passed (not 0, not ≥7), none of `Program.Main`'s three input-source branches match, so execution falls through to `rawArgs[5]` (LLM client) which throws `IndexOutOfRangeException` instead of the intended "Usage: ..." message.
- **`CollectedContexts`/`CollectedMethodContexts` are always empty.** `SolutionAnalyzerApp`'s end-of-loop calls to `GenerateSummary`/`GenerateMethodSummary` are gated on these static lists having entries, but nothing in the codebase ever adds to them — these summary calls never fire today.
- **`Node.Siblings`/`AddSibling` are unused.** Every discovered call becomes a child; the sibling API on the `Node` model is dead for the current traversal strategies.
- **Parallel processing can double-process a method.** `MethodProcessor` marks a signature "processed" only once its own strategy begins running; with `ParallelProcessing = true` (the default), two different branches reaching the same method concurrently can both pass the cache check before either marks it.
- **Shared mutable state without locking.** `ProcessingContext.Metrics`/`Errors` are shared across the whole (parallel) recursive tree walk with no synchronization — counters can race under load.
- **`SkipSystemTypes` and `IncludeConstructors` are declared but never read** — changing them has no effect.
- **`PromptLibrary` and `LLMClientFactory` are dead code**, superseded by `PromptService` and `LLMServiceCollectionExtension` respectively; don't edit them expecting effect.
- **Hardcoded, project-specific rules exist in a few places** — e.g. `PropertyReferenceAnalyzer.ShouldSkipSymbol` and `DocumentationGenerator`'s exclusion list reference specific third-party namespaces from the tool's original client project; generalize these before reusing on an unrelated codebase.
- **`PropertyReferenceAnalyzer`'s non-abstract traversal path is commented out** — reference-mode analysis of concrete (non-virtual) symbols does not currently recurse further via this class (the active reference-mode path in `Orchestrator` uses `EnhancedReferenceFinder` instead, which is unaffected).
- **`CacheService.Clear()` disposes the underlying `IMemoryCache`** without recreating it — any cache access after a `Clear()` call throws `ObjectDisposedException`.
- **`RetryPolicy`'s final attempt doesn't actually retry-then-fall-through** — on the last of 3 attempts, an exception propagates immediately rather than via the trailing (dead) code path.
- **`TokenCounter` is logging-only** — token counts are recorded for observability but never enforce a prompt budget or trigger truncation; the only real prompt-size control is `CallGraphSerializer`'s 10-node cap on embedded child context.
- **`MSBuildLocator` registration is commented out** in `SolutionLoader` — the tool relies on ambient MSBuild resolution; a machine without a discoverable MSBuild/SDK will fail with an opaque error when opening the solution.
- **`Roslyn SyntaxNode.ToString()` drops leading trivia** — `MethodInfoLight.SourceCode` (what's shown in dumps and sent to the LLM) does not include `///` XML doc comments above the method.
- **Two similarly-named "MethodInfo" types exist** — `Models/MethodInfo.cs` (`MethodInfo`, containing non-serializable Roslyn types, appears unused by the live flow) vs `Utilities/MethodSymbolExtension.cs` (`MethodInfoLight`, the type actually held on `Node.MethodInfo`). Don't confuse them when reading the code.

---

## 11. Extending the Tool

- **Add a new LLM provider**: implement `ILLMClient` (or subclass `LLMClientBase`), add a `case` in `LLMServiceCollectionExtension.AddLLMClient`, and pass its name as `llm-type`.
- **Change skip behavior for the call-chain walk**: edit `Models/SkipRules.cs` defaults or construct a custom `AnalysisConfiguration` with a populated `SkipRules` (note: this configuration object isn't currently threaded from CLI args — you'd need to wire a new arg/config path into `Orchestrator`/`CallChainAnalyzer` to make it runtime-configurable).
- **Change skip behavior for reference mode**: `DefaultReferenceSkipEvaluator` is registered in `DIContainer/ServiceCollectionExtensions.cs` with two empty arrays — pass real namespace/method-pattern arrays there to make the "configurable" constructor parameters actually do something.
- **Bound recursion depth**: set `AnalysisConfiguration.MaxDepth` to a finite value (defaults to `int.MaxValue`).
- **Add a new prompt/analysis pass**: follow the `UpdateDocumentation`/`UpdateIssues` pattern in `NodeUtility` — bottom-up recursion, a `PromptService` template, a new `Node` field to store the result, and a new dump call in `Orchestrator.AnalyzeMethodAsync`.

---

## 12. Requirements

- .NET 8 SDK (`net8.0` target)
- A resolvable MSBuild installation (Visual Studio or `dotnet` SDK on the host) for `MSBuildWorkspace`
- An API key for whichever LLM provider is selected
- Key NuGet dependencies: `Microsoft.CodeAnalysis.CSharp.Workspaces` / `.MSBuild` (Roslyn), `Azure.AI.OpenAI`, `EPPlus` (Excel parsing — NonCommercial license context is hardcoded), `Newtonsoft.Json`, `Serilog` (+ Console/File sinks), `Tiktoken`, `Microsoft.Extensions.Caching.Memory`
