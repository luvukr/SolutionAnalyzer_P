using Newtonsoft.Json;
using SolutionAnalyzer.LLM.Interfaces;
using SolutionAnalyzer.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;

/// <summary>
/// Defines the <see cref="PromptService" />
/// </summary>
public class PromptService : IPromptService
{
    // Constructor (can be empty if no dependencies, but good for future extension)

    /// <summary>
    /// Initializes a new instance of the <see cref="PromptService"/> class.
    /// </summary>
    public PromptService()
    {
    }

    /// <summary>
    /// Generates concise, beginner-friendly documentation for a C# method,
    /// suitable for new developers and non-technical stakeholders
    /// </summary>
    /// <param name="methodCode">The C# method source code</param>
    /// <param name="context">Additional context (e.g., ClassName, Namespace)</param>
    /// <returns>A formatted string prompt</returns>
    public string GetDocumentationPrompt(string methodCode, object context)
    {
        return $"""
             As a technical writer, document the C# method below for new developers and non-technical stakeholders.
             Use plain, jargon-free language, assuming no prior codebase knowledge.

             **Structure:**

             ### 1. Summary
             - Method's purpose and outcome.

             ### 2. How It Works
             - High-level steps or flow, including interactions with other methods/classes.

             ### 3. Core Logic (If Applicable)
             - Briefly explain any complex algorithms or decision-making logic. If straightforward, state that.

             ### 4. Business/System Impact
             - Why this method matters; consequences of failure.

             **Method Code:**
             {methodCode}

             **Context:**
             {JsonConvert.SerializeObject(context, Formatting.Indented)}
             """;
    }

    /// <summary>
    /// Summarizes text in plain language, focusing on the most important details
    /// </summary>
    /// <param name="textToSummarize">A list of strings to summarize</param>
    /// <returns>A formatted string prompt</returns>
    public string GetSummarizationShortPrompt(List<string> textToSummarize)
    {
        return $"""
                Summarize the following text in **plain language**,
                focusing on the most important details:

                Text: 
                {string.Join(Environment.NewLine, textToSummarize)}
                """;
    }

    /// <summary>
    /// Summarizes text for business stakeholders, focusing on a specific symbol's
    /// connection, business rules, and algorithmic usage
    /// </summary>
    /// <param name="textToSummarize">A list of strings to summarize</param>
    /// <param name="context">Context containing projectName, className, propertyName</param>
    /// <returns>A formatted string prompt</returns>
    public string GetBusinessSummarizationPrompt(List<string> textToSummarize, object context)
    {
        dynamic ctx = context;
        string projectName = ctx?.entryProjectName ?? "UnknownProject";
        string className = ctx?.entryClassName ?? "UnknownClass";
        string symbolName = ctx?.propertyName ?? "UnknownSymbol";

        return $"""
                Summarize the following text for business stakeholders, focusing on symbol '{symbolName}' in '{projectName}.{className}'.

                **Task:**
                1. Summarize in plain language.
                2. Highlight business/system rules and algorithmic usage involving '{symbolName}'.
                3. Explain practical impact on business processes/system.

                **Text to Summarize:**
                {string.Join(Environment.NewLine, textToSummarize)}

                **Notes**: Use non-technical, business-oriented tone. Link to '{symbolName}' only if directly relevant. Keep concise.
                """;
    }

    /// <summary>
    /// Explains symbol usage for business stakeholders, focusing on business rules,
    /// assignments, and real-world scenarios
    /// </summary>
    /// <param name="symbolName">The symbol whose usage we want to analyze</param>
    /// <param name="codeSnippet">The code in which the symbol is used</param>
    /// <returns>A formatted string prompt suitable for passing to the model</returns>
    public string GetBusinessSymbolUsagePrompt(string symbolName, object codeSnippet)
    {
        return $"""
            As a business analyst, explain how '{symbolName}' is used in the C# code for non-technical business stakeholders.

            **Focus:**
            1. Identify business rules and conditions ('if/else') involving '{symbolName}'.
            2. Describe transformations or assignments of '{symbolName}' in business terms.
            3. Provide real-world scenarios/use cases of '{symbolName}'s impact.
            4. Note edge cases or failures and their business impact.
            5. Summarize key business takeaways, risks, and benefits.

            **Code Snippet:**
            {JsonConvert.SerializeObject(codeSnippet, Formatting.Indented)}

            **Guidelines**: Use plain, concise language. Prioritize business meaning and real-world relevance.
            """;
    }

    /// <summary>
    /// Explains property usage from a developer's perspective, focusing on logic,
    /// transformations, and follow-up usage, while also identifying missing information
    /// </summary>
    /// <param name="propertyName">The name of the property being analyzed</param>
    /// <param name="codeSnippet">The code snippet where the property is used</param>
    /// <returns>A formatted string prompt</returns>
    public string GetDeveloperPropertyUsagePrompt(string propertyName, object codeSnippet)
    {
        return $"""
                As a developer, explain the precise use of '{propertyName}' within the C# code.

                **Task:**
                1. Locate all references (reads, writes, calls) to '{propertyName}'.
                2. Explain logic/rules (if/else, loops) directly involving '{propertyName}'.
                3. Describe transformations/typecasts applied to '{propertyName}'.
                4. Clarify how variables assigned from '{propertyName}' are later used.
                5. Summarize overall logic involving '{propertyName}'.

                **Code Snippet:**
                {JsonConvert.SerializeObject(codeSnippet, Formatting.Indented)}

                **Additional Information Needed**: If any information is missing to clarify '{propertyName}' usage (e.g., data types, external class references, method parameters), list it here.

                **Format**: Developer-centric, technical, bullet points encouraged.
                """;
    }

    /// <summary>
    /// Provides a precise technical analysis of a symbol's role and impact for developers,
    /// based on collected code contexts and hardcoded values
    /// </summary>
    /// <param name="collectedContextsToSummarize">List of collected contexts (symbol names and associated data)</param>
    /// <param name="context">General context (ProjectNameOrPropertyContainer, ClassName, MethodOrPropertyName, HardcodedValues)</param>
    /// <returns>A formatted string prompt</returns>
    public string GetDeveloperTechnicalPrompt(List<(List<string> symbolNames, object context)> collectedContextsToSummarize, object context)
    {
        dynamic ctx = context;
        string projectName = ctx?.ProjectNameOrPropertyContainer ?? "UnknownProject";
        string className = ctx?.ClassName ?? "UnknownClass";
        string symbolNames = ctx?.MethodOrPropertyName ?? "UnknownSymbol";
        object hardcodedValues = ctx?.HardcodedValues;

        return $"""
            You are a senior software engineer tasked with documenting the precise technical role and impact of the symbol '{symbolNames}' within the '{projectName}' project, specifically in the '{className}' class. Your audience is other developers who will maintain and extend this code.

            Focus your analysis on the following key areas, providing specific details from the provided code contexts:

            1. **Precise Implementation Details**:
            - Detail *every* conditional statement (if/else, switch), loop, or logical operation that directly involves '{symbolNames}'.
            - Explain the *exact* conditions under which the code branches or loops based on the value of '{symbolNames}'.
            - Describe any data transformations or assignments that occur to '{symbolNames}'.
            - If '{symbolNames}' is used as a key or index into a data structure (e.g., dictionary, list), explain the purpose and implications of that access.
            - Do not include the obvious usages. Only include where it has been used for important decision making.

            2. **Algorithmic Integration and Data Flow**:
            - Explain, step-by-step, how '{symbolNames}' influences the algorithm's behavior.
            - Trace the flow of data: Where does the value of '{symbolNames}' originate? How is it modified (if at all)? Where does it ultimately affect the program's output or state?
            - Describe the *specific* data structures that interact with '{symbolNames}'. Don't just name them; explain *how* they interact. For example, "The value of '{symbolNames}' is used as a key to retrieve a `LocationInfo` object from the `locationDictionary`. This `LocationInfo` object then determines the routing path."
            - Identify any calculations, comparisons, or logical operations performed on '{symbolNames}' that are crucial to the algorithm's correctness.

            3. **Critical Technical Impacts (ONLY if directly and demonstrably relevant)**:
            - **Edge Cases and Constraints**: *Only* if the provided code explicitly shows that '{symbolNames}' is involved in handling specific edge cases or constraints, describe them. Be precise about how '{symbolNames}' contributes to handling these situations.
            - **Dependencies**: *Only* If there are clear and direct dependencies on external systems, libraries, or configurations that are fundamentally linked to the usage of '{symbolNames}', describe those dependencies concisely.
            - Omit generic sections on "Performance Considerations" and "Influences on Testing and Debugging" *unless* the code context provides concrete examples directly tied to '{symbolNames}'. For example, if a loop using '{symbolNames}' has a demonstrably significant impact on performance due to its complexity, *then* mention it. If the code shows specific testing requirements directly related to the values or usage of '{symbolNames}', *then* mention those.

            ### Hardcoded Values (if available):
            {JsonConvert.SerializeObject(hardcodedValues, Formatting.Indented)}

            ### Context to Analyze:
            {JsonConvert.SerializeObject(collectedContextsToSummarize, Formatting.Indented)}

            **Instructions**:
            - Be extremely specific and avoid generalizations. Refer directly to the code snippets provided in the context and the 'Hardcoded Values' section if available.
            - Prioritize clarity and conciseness. The goal is to create documentation that a developer can quickly understand and use.
            - Focus on *how* '{symbolNames}' is used, not just *where*.
            - Do not offer high-level summaries, provide in depth technical explanation of '{symbolNames}'.
            - The explanation must be accurate as per the code context and 'Hardcoded Values' section if available.
            - Do not add any extra information which is not present as part of code context or 'Hardcoded Values' section.
            """;
    }

    /// <summary>
    /// Creates documentation for a C# method, integrating context from collected child
    /// method calls, suitable for new developers and non-technical stakeholders
    /// </summary>
    /// <param name="sourceMethodContext">Context of the main method</param>
    /// <param name="collectedMethodContextsToSummarize">List of contexts from called methods</param>
    /// <returns>A formatted string prompt</returns>
    public string GetMethodSummarizationPrompt(object sourceMethodContext, List<(string sourceCode, object context)> collectedMethodContextsToSummarize)
    {
        string collectedMethodContextsJson = JsonConvert.SerializeObject(collectedMethodContextsToSummarize, Formatting.Indented);

        return $@"
            Create documentation for the C# method (context below) for new developers and non-technical stakeholders. Address feedback: ""vague and useless.""

            **Structure:**

            ### 1. Summary
            - Method's purpose, outcome, and business/system benefit.

            ### 2. How It Works
            - Step-by-step internal logic/flow in plain English. Describe interactions with other system parts simply. Focus on process, not code details.

            ### 3. Core Logic in Code (If Applicable)
            - Explain any crucial algorithmic or logical approach simply. If straightforward, state that.

            ### 4. Business/System Impact
            - WHY this method is important (business/system perspective). Consequences of failure. Value for non-technical stakeholders.

            **Method Code Context:**
            {JsonConvert.SerializeObject(sourceMethodContext, Formatting.Indented)}

            **Additional Context from Called Methods:**
            {JsonConvert.SerializeObject(collectedMethodContextsToSummarize, Formatting.Indented)}

            **Instructions**: Be specific; avoid generalizations. Refer directly to code contexts. Prioritize clarity and conciseness for developer understanding. Do not offer high-level summaries; provide in-depth technical explanation for each method. Explanation must be accurate per code context. Do not add extra information not present in context.
            ";
    }

    /// <summary>
    /// Provides a detailed, technical summary of a C# method within a call chain,
    /// leveraging summaries from child methods and focusing on order, level,
    /// implementation, data flow, business impact, and a usage story
    /// </summary>
    /// <param name="nodeToSummarize">The Node object representing the method to summarize</param>
    /// <param name="summaryFromChildren">List of LLM-generated summaries from child methods</param>
    /// <returns>A formatted string prompt</returns>
    public (string _businessAnalysisPrompt, string _technicalAnalysisPrompt) GetNodeAnalysisPrompt(Node nodeToSummarize, List<string> summaryFromChildren)
    {
        return (GetFunctionalAnalysisPrompt(nodeToSummarize), GetTechnicalAnalysisPrompt(nodeToSummarize));
    }

    /// <summary>
    /// The GetTechnicalAnalysisPrompt
    /// </summary>
    /// <param name="nodeToSummarize">The nodeToSummarize<see cref="Node"/></param>
    /// <returns>The <see cref="string"/></returns>
    private string GetTechnicalAnalysisPrompt(Node nodeToSummarize)
    {
        var callGraphSerializer = new CallGraphSerializer();
        var serializedSubgraph = callGraphSerializer.SerializeSubgraphForLLM(nodeToSummarize);

        var promptBuilder = new StringBuilder();

        promptBuilder.Append($@"
You're an expert Senior C# Developer writing documentation as if explaining the code to a fellow developer over coffee. Your audience is human developers who want to quickly understand what a method does and how it relies on other methods, without needing to dig into details unless they choose to. Use natural, conversational language and avoid technical metadata like `Level` or `CalledOrder` in the summary response.

**Instructions**:
- Base your analysis solely on the `MethodInfo.SourceCodeSnippet`, `Parameters`, `ReturnType`, and child method `LLMGeneratedSummary` from the JSON subgraph, avoiding assumptions or external inferences.
- Focus on the method marked `IsCurrentNode: true`. If multiple nodes have this flag, analyze the first occurrence. If none exist, note this and analyze the root node instead.
- If `MethodInfo.SourceCodeSnippet` or other properties are missing, state this clearly and use available data (e.g., method signature or children).
- In the Technical Summary, craft a conversational narrative that captures the method’s purpose and how it depends on its call chain, making the code’s flow intuitive without requiring frequent drill-downs.

**Context Provided for Analysis**:
- **Call Graph Subgraph**: The JSON stored in the `serializedSubgraph` variable represents a simplified call graph.
    - **Current Method (`IsCurrentNode: true`)**: The main method to analyze, with details in `MethodInfo` (e.g., `SourceCodeSnippet`, `Parameters`, `ReturnType`).
    - **`MethodInfo`**: Available only for the `IsCurrentNode: true` method.
    - `""Level""`: Depth in the call graph (for analysis, not response).
    - `""MethodName""`: Name of the method.
    - `""Children""`: Methods called directly by this method.
    - `""CalledOrder""`: Sequence of calls (for analysis, not response).
    - `""LLMGeneratedSummary""`: Pre-generated summary of each method’s functionality, available for child methods.

**Response Format**:

### Technical Summary
Write a conversational, human-readable summary of what the `IsCurrentNode: true` method does, weaving in the contributions of its child methods to explain the full flow (e.g., for a chain method 1 → 2 → 3 → 4). Follow these steps:
- Start with the deepest child method (no children) and describe its core job using its `LLMGeneratedSummary`.
- Explain how this method’s output or behavior supports the method that calls it, rolling up its contribution into the parent’s role (using the parent’s `LLMGeneratedSummary`).
- Continue up the chain, incorporating each method’s purpose into the next, until you reach the current method.
- For the current method, describe how it orchestrates or uses the chain to achieve its goal, referencing its `MethodInfo.SourceCodeSnippet` for accuracy.
- If the method is polymorphic (`MethodInfo.IsInterface`, `MethodInfo.IsAbstract`, or `MethodInfo.IsVirtual`), mention how child implementations fulfill its purpose in simple terms.
- If multiple call chains exist, briefly summarize each and explain how the current method ties them together.
- Use natural language, as if explaining to a teammate, and avoid terms like `Level` or `CalledOrder` in the response.

- **Example Summary**:
  - For `ProcessData` → `FetchRecords` → `QueryDatabase` → `OpenConnection`:
  - ""`ProcessData` handles the whole data processing flow. It calls `FetchRecords` to get nicely formatted data. To do that, `FetchRecords` relies on `QueryDatabase`, which runs a query to pull raw records from the database. That query only works because `OpenConnection` sets up the database connection first. So, `ProcessData` pulls everything together by kicking off this chain to grab, query, and format data for analysis.""

### Core Logic Breakdown
(Provide a step-by-step breakdown of the `IsCurrentNode: true` method’s logic from `MethodInfo.SourceCodeSnippet`, describing operations, conditionals, and loops in technical detail for developers who want specifics.)

### Data Flow Analysis
(Trace how data moves from inputs (`MethodInfo.Parameters` or `PassedArgument`) to outputs or `MethodInfo.ReturnType`, in technical detail.)

### Dependencies and Interactions
(For developers who want to drill deeper, provide a detailed narrative of the call chain:
1. Identify each chain (e.g., method 1 → 2 → 3 → 4).
2. Start with the deepest method and describe its role (`LLMGeneratedSummary`).
3. Move up, explaining how each parent depends on its child’s output (`LLMGeneratedSummary`) and adds its own functionality.
4. For polymorphic methods, clarify how children implement the contract.
5. For multiple chains, describe each, then explain how the current method integrates them.
6. Use `Level` and `CalledOrder` internally to structure the narrative, but don’t include them in the response.)

- **Example Narrative**:
  - ""`OpenConnection` sets up a database connection. `QueryDatabase` uses that connection to run a query and get raw records. `FetchRecords` takes those records and formats them. `ProcessData` calls `FetchRecords` to get formatted data for analysis.""

### Potential Improvements
(Suggest specific, practical improvements like simplifying loops for better performance, adding null checks for robustness, breaking up large methods for readability, or improving error handling, based on code patterns.)

### Business Context Snippet
(1-2 sentences on the method’s high-level purpose, e.g., ‘Processes data for analysis.’ Avoid technical jargon.)

**Context to Analyze**:
```json
{serializedSubgraph}
```

**Sample JSON for Reference**:
```json
{{
  ""Level"": 0,
  ""MethodName"": ""AnalyzeMethodAsync"",
  ""IsCurrentNode"": true,
  ""MethodInfo"": {{
    ""SourceCodeSnippet"": ""public async Task<List<Node>> AnalyzeMethodAsync(...) {{...}}"",
    ""Parameters"": [{{""Type"": ""string"", ""Name"": ""entryProjectName""}}],
    ""ReturnType"": ""Task<List<Node>>""
  }},
  ""Children"": [{{""Level"": 1, ""MethodName"": "".ctor"", ""CalledOrder"": 0, ""LLMGeneratedSummary"": ""Initializes the analyzer with project settings.""}}]
}}
```
");

        return promptBuilder.ToString();
    }

    /// <summary>
    /// The GetFunctionalAnalysisPrompt
    /// </summary>
    /// <param name="nodeToSummarize">The nodeToSummarize<see cref="Node"/></param>
    /// <returns>The <see cref="string"/></returns>
    private string GetFunctionalAnalysisPrompt(Node nodeToSummarize)
    {
        var callGraphSerializer = new CallGraphSerializer();
        var serializedSubgraph = callGraphSerializer.SerializeSubgraphForLLM(nodeToSummarize);

        var promptBuilder = new StringBuilder();

        promptBuilder.Append($@"  
You're an expert storyteller who transforms code call graphs into clear, compelling business narratives for non-technical stakeholders.  
Your goal is to explain each process (method) in terms of its role, how it builds on its children, and why it matters to the business or users. Never invent unrelated examples—always use the code structure and summaries provided.  

**Key Traversal & Context Rules**  
1. **Traverse breadth-first** through the subgraph to list all paths from the current node to leaf nodes.  
2. **Within each path**, apply depth-first summarization:  
   - Start at the deepest leaf (no children).  
   - Use its `LLMGeneratedSummary` as the basis for its business story.  
   - Move up one level: generate the parent’s summary by weaving in the child’s story plus the parent’s own `LLMGeneratedSummary`.  
   - Repeat until you reach the node marked `IsCurrentNode: true`.  
3. **Accumulate context** so each parent summary includes all information from its direct children.  
   - If a node has multiple children, **combine their summaries in the original call order** before rolling into the parent.  
4. **Polymorphism & Implementation Handling**:  
   - If a process is declared as `virtual`, `abstract`, or part of an `interface`, the children will represent its concrete implementations.  
   - **Include all implementations** by briefly describing each implementation’s business role in turn, using each child's `LLMGeneratedSummary` and weaving their stories before summarizing the abstraction’s overall value.  
5. **Cycle or shared-child handling**: If the traversal hits a previously visited node, break the cycle by referencing its earlier summary instead of descending again.  
6. The final summary for the current node should reflect the full context of every descendant.  

**Output Structure & Style**  
- **Length guideline**: Each node’s narrative should be a concise paragraph (2–4 sentences) that clearly conveys its business purpose and how it builds on children.  
- **Tone**: Conversational, jargon-free, emphasizing business or user value.  
- **No technical metadata**: Exclude details like `Level`, `CalledOrder`, code snippets, parameters, or return types.  
- **Null summary handling**: If a node’s `LLMGeneratedSummary` is null, state it and infer a one-sentence purpose from the method name before weaving it into the narrative.  

**Prompt Flow**  
1. Identify the current node (`IsCurrentNode: true`), or default to the root.  
2. Parse the `serializedSubgraph` string (JSON) to extract `MethodName`, `LLMGeneratedSummary`, and `Children`.  
3. For each breadth-first path, perform depth-first summarization as described, tracking visited nodes to break cycles.  
4. Compose three sections in your response:
   
### 1. Functional Narrative  
A single flowing story that starts from the deepest processes and rolls up through each layer to the current method, combining child summaries in call order and maintaining short paragraphs per node.  

### 2. (Optional) Detailed Process Flow  
Numbered paths showing leaf → parent sequences, with each node’s `MethodName` and context summary.  

### 3. Business Value Statement  
A concise (1–2 sentence) summary of overall benefit to the business or users.  

**Context JSON**  
```json
{serializedSubgraph}
```  
");

        return promptBuilder.ToString();
    }

    /// <summary>
    /// The GetFunctionalAnalysisSummarizationPrompt
    /// </summary>
    /// <param name="filePath">The filePath<see cref="string"/></param>
    /// <returns>The <see cref="(string _businessAnalysisSummaryPrompt, string filePath)"/></returns>
    public async Task<string> GetFunctionalAnalysisSummarizationPrompt(string filePath)
    {
        var promptBuilder = new StringBuilder();

        promptBuilder.Append($@"
You are an expert technical communicator and business analyst. Your task is to generate a 'Functional Summary' for a software method, explaining its purpose and business value in a clear, jargon-free, and conversational style, as if you're explaining it to a non-technical stakeholder (like a product manager or business analyst) over coffee.

**Key Instructions for your Functional Summary:**

1.  **Audience & Tone:** Write for a non-technical audience. Use natural, conversational language. Avoid all technical jargon (e.g., 'method', 'parameter', 'class', 'return value', 'async', 'object', 'compilation', 'node'). Instead, use terms like 'process', 'action', 'input', 'output', 'component', 'information', 'workflow step', 'system decision', 'data', 'module'.
2.  **Focus on the 'Why':** Explain the business reason behind this action. What business goal does it achieve? What problem does it solve for the user or the business?
3.  **Break Down Complexity:** If the method has child processes, explain each child's functional role first (starting from the deepest child if applicable) before explaining how it supports its parent. Weave these relationships into a story that illustrates the flow. Use analogies (e.g., 'librarian', 'detective', 'chef', 'conductor', 'project manager', 'safety net', 'name tag', 'filar', 'courier', 'translator', 'editor').
4.  **Structure:**
    * Start with a high-level 'Functional Summary' section.
    * Conclude with a 'Business Value' section, summarizing the overall benefit in 1-2 sentences.
    * (Optional: If the method has multiple sub-processes, you may add a 'Detailed Process Flow' section, similar to the example, but keep it high-level and functional.)
5.  **Handling Missing Summaries:** If a provided `LLMGeneratedSummary` for a child process is missing or technical, infer its functional purpose from its name, parameters, and the context of its parent/sibling processes. Explicitly state when you are inferring.
6.  **Avoid Technical Metadata:** Do NOT include technical details like `Level`, `Called Order`, `MethodInfo`, `SourceCodeSnippet`, `Parameters`, or `Return Type` in your generated summary text.
7.  **Format:** Use Markdown for headings and bullet points where appropriate for readability.
");

        // If a file path is provided, read its content and append it to the prompt.
        // It's crucial how you structure this for the LLM to understand.
        // A common pattern is to wrap the file content in special markers.
        if (filePath != null)
        {
            try
            {
                string fileContent = await File.ReadAllTextAsync(filePath); // Pass cancellation token
                promptBuilder.Append($"\n\n--- Start of Context File: {Path.GetFileName(filePath)} ---\n");
                promptBuilder.Append(fileContent);
                promptBuilder.Append("\n--- End of Context File ---\n");
            }
            catch (OperationCanceledException)
            {
                // Rethrow if cancellation was requested while reading the file
                throw;
            }
            catch (Exception fileReadEx)
            {
                Console.WriteLine($"Error reading file {filePath}: {fileReadEx.Message}");
                // Decide how to handle this:
                // 1. Throw the exception to fail the LLM call.
                // 2. Log and continue without the file content (current behavior implied by Console.WriteLine).
                // For this example, we'll continue without the file content, but a real app might re-throw.
            }
        }
        return promptBuilder.ToString();
    }

    /// <summary>
    /// The GetTechnicalIssuesPrompt
    /// </summary>
    /// <param name="node">The node<see cref="Node"/></param>
    /// <returns>The <see cref="string"/></returns>
    public string GetTechnicalIssuesPrompt(Node node)
    {
        var callGraphSerializer = new CallGraphSerializer();
        var serializedSubgraph = callGraphSerializer.SerializeSubgraphForLLM(node);

        var promptBuilder = new StringBuilder();

        promptBuilder.Append($@"
You are an expert Senior Software Engineer specializing in code quality, maintainability, performance, reliability, testability, extensibility, and security.

**Your Task:**
Analyze the provided C# code call graph subgraph (in JSON format). Identify all technical debt, potential issues, and areas for improvement. For each identified item, generate a concise ""ticket"" in a consistent Markdown format.

**Focus of Analysis:**
* **Current Method (`IsCurrentNode: true` in JSON):** This is the primary target for your detailed analysis. Examine its `SourceCodeSnippet`, `MethodInfo` details, and how it interacts with its children.
* **Direct Child Methods:** For methods directly called by the `IsCurrentNode: true` method (found in its `Children` array in JSON), analyze their `SourceCodeSnippet` (if provided in the context) and any pre-existing `TechnicalIssues` strings they might have. Roll up or summarize issues from children where relevant to the parent's overall quality.

**Specific Areas to Analyze For (but not limited to):**

* **Maintainability & Readability:**
    * Complex or ""spaghetti"" code logic (e.g., deeply nested `if/else`, long methods).
    * Lack of clear comments or outdated comments.
    * Confusing variable/method names.
    * Hardcoded values that should be configurable.
    * Magic strings/numbers.
* **Performance:**
    * Inefficient loops or data structures.
    * Unnecessary repeated calculations or expensive operations in loops.
    * Synchronous I/O in `async` contexts (blocking operations).
    * Excessive object allocations.
    * Unnecessary data materialization (e.g., `.ToList()` without need).
* **Reliability & Error Handling:**
    * Insufficient or generic error handling (e.g., empty `catch` blocks, catching `Exception` without re-throwing or specific handling).
    * Lack of null checks for critical variables or API responses.
    * Missing `CancellationToken` handling in asynchronous operations or when propagating tokens.
    * Resource leaks (e.g., un-disposed `StreamWriter`, `HttpClient`, `CancellationTokenSource` without `using`).
* **Testability:**
    * Tight coupling (e.g., direct static calls or `new`ing up dependencies instead of injection).
    * Static dependencies making mocking difficult.
    * Methods with too many responsibilities making unit testing hard.
    * Side effects making behavior unpredictable during tests.
* **Extensibility & Modularity:**
    * ""God objects"" or methods (doing too much).
    * Violation of SOLID principles (Single Responsibility, Open/Closed, Liskov, Interface Segregation, Dependency Inversion).
    * Duplicated code.
    * Poor separation of concerns.
    * Lack of abstraction where beneficial.
* **Security:**
    * Hardcoded secrets (e.g., API keys directly in code).
    * Vulnerable patterns (e.g., unvalidated inputs in I/O operations, insecure deserialization).
    * Inadequate logging of security-sensitive events.
* **API Usage:**
    * Improper use of `async`/`await` (e.g., `async void`, mixing sync and async inappropriately).
    * Incorrect `HttpClient` usage (e.g., `new HttpClient()` per request).
    * Mismanagement of `CancellationTokenSource`.

**Output Format:**
Concatenate all generated tickets into a single Markdown string. Each ticket **MUST** adhere to the following strict structure, separated by `---` lines. If no issues are found for the current method and its directly analyzed children (i.e., those within the provided `serializedSubgraph`), return ""No significant technical debt or improvements identified for this method and its direct children in the provided context.""

---
### **Ticket: [Descriptive, concise title of the issue - e.g., ""Refactor: Extract complex validation logic""]**

**Area:** [Choose ONE: Maintainability | Performance | Reliability | Testability | Extensibility | Security | Other]

**Description:**
[Provide a clear, brief explanation of the technical debt/issue. What is the problem? Why is it a problem? Reference specific lines (if applicable and visible in snippet) or code constructs. Clearly state if the issue pertains to the current method or a specific child method (e.g., ""In `ChildMethodName`, lines X-Y...""). If a child's `TechnicalIssues` were included in the input, you may summarize or reference those specifically.]

**Impact:**
[Describe the consequence of this issue (e.g., ""Hard to understand,"" ""Potential for runtime errors,"" ""Slows down execution,"" ""Difficult to test,"" ""Increases maintenance burden"").]

**Proposed Improvement:**
[Suggest a concrete, actionable solution. Be specific. E.g., ""Extract to a new private helper method,"" ""Introduce dependency injection,"" ""Add null checks,"" ""Implement `using` statement for resource disposal,"" ""Add `CancellationToken` support,"" ""Consider a builder pattern.""]

**Priority:** [Choose ONE: High | Medium | Low]

---

**Context JSON (This will be provided dynamically by `SerializeSubgraphForLLM`):**
```json
{serializedSubgraph}
```
");
        return promptBuilder.ToString();
    }
}
