using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using SolutionAnalyzer.Models;
using SolutionAnalyzer.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection; // Required for MemberInfo
using System.Text;

namespace SolutionAnalyzer.LLM.Prompts
{
    public static class PromptLibrary
    {
        /// <summary>
        /// Generates concise, beginner-friendly documentation for a C# method,
        /// suitable for new developers and non-technical stakeholders.
        /// </summary>
        /// <param name="methodCode">The C# method source code.</param>
        /// <param name="context">Additional context (e.g., ClassName, Namespace).</param>
        /// <returns>A formatted string prompt.</returns>
        public static string GetDocumentationPrompt(string methodCode, object context)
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
        /// Summarizes text in plain language, focusing on the most important details.
        /// </summary>
        /// <param name="textToSummarize">A list of strings to summarize.</param>
        /// <param name="context">Additional context for summarization.</param>
        /// <returns>A formatted string prompt.</returns>
        public static string GetSummarizationPromptShort(List<string> textToSummarize, object context)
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
        /// connection, business rules, and algorithmic usage.
        /// </summary>
        /// <param name="textToSummarize">A list of strings to summarize.</param>
        /// <param name="context">Context containing projectName, className, propertyName.</param>
        /// <returns>A formatted string prompt.</returns>
        public static string GetSummarizationPrompt(List<string> textToSummarize, object context)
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
        /// Provides a concise summary for business stakeholders based on collected contexts,
        /// focusing on business/system rules and algorithmic usage of a symbol.
        /// </summary>
        /// <param name="collectedContextsToSummarize">List of collected contexts (symbol names and associated data).</param>
        /// <param name="context">General context (projectName, className, methodOrPropertyName).</param>
        /// <returns>A formatted string prompt.</returns>
        public static string GetSummarizationPrompt(List<(List<string> symbolNames, object context)> collectedContextsToSummarize, object context)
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
        /// Explains property usage from a developer's perspective, focusing on logic,
        /// transformations, and follow-up usage, while also identifying missing information.
        /// </summary>
        /// <param name="propertyName">The name of the property being analyzed.</param>
        /// <param name="codeSnippet">The code snippet where the property is used.</param>
        /// <returns>A formatted string prompt.</returns>
        public static string GetDeveloperPropertyUsagePrompt(string propertyName, object codeSnippet)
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
        /// Creates documentation for a C# method, integrating context from collected child
        /// method calls, suitable for new developers and non-technical stakeholders.
        /// </summary>
        /// <param name="sourceMethodContext">Context of the main method.</param>
        /// <param name="collectedMethodContextsToSummarize">List of contexts from called methods.</param>
        /// <returns>A formatted string prompt.</returns>
        public static string GetMethodSummarizationPrompt(object sourceMethodContext, List<(string sourceCode, object context)> collectedMethodContextsToSummarize)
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
        /// implementation, data flow, business impact, and a usage story.
        /// </summary>
        /// <param name="nodeToSummarize">The Node object representing the method to summarize.</param>
        /// <param name="summaryFromChildren">List of LLM-generated summaries from child methods.</param>
        /// <returns>A formatted string prompt.</returns>
        public static string GetSummarizationPrompt(Node nodeToSummarize, List<string> summaryFromChildren)
        {
            string[] propertiesToIgnore = { "_methodSymbol", "MethodSymbol", "Children", "Siblings", "Parent" };

            var settings = new JsonSerializerSettings
            {
                ContractResolver = new Utilities.IgnorePropertiesContractResolver(propertiesToIgnore), // Use the existing IgnorePropertiesContractResolver
                Formatting = Formatting.Indented
            };

            var serializedNode = JsonConvert.SerializeObject(nodeToSummarize, Formatting.Indented, settings);

            StringBuilder promptBuilder = new StringBuilder();

            promptBuilder.Append(@"
            You are a C# code analysis expert. Summarize the provided C# method within its call chain context.
            Analyze its source, parameters, return value, and child method summaries (if any).
            Synthesize into a concise, accurate explanation of functionality and system impact.

            **Analysis MUST be bottom-up (recursive)**:
            1. Leaf nodes (no children in context) are analyzed first.
            2. Parents are analyzed using child summaries.
            3. Continue to root node.
            4. For iterative calls, analyze each call within the loop.

            **Utilize `Level` (call depth, root=0) and `CalledOrder` (sequential order among siblings) for sequence understanding.**

            **Node Object Information:** (JSON format)
            * `Level`, `CalledOrder`, `LLMGeneratedSummary` (for current node), `IsSkipped`.
            * `MethodInfo`: `ClassName`, `MethodName`, `Namespace`, `SourceCode`, `Parameters` (with `Name`, `Type`, **`PassedArgument`**), `ReturnType`, `IsAbstract`, `IsVirtual`, `IsInterface`.

            ");

            if (summaryFromChildren != null && summaryFromChildren.Any())
            {
                promptBuilder.Append("**Summaries of Child Methods (Already Analyzed, for Context):**\n\n");
                for (int i = 0; i < summaryFromChildren.Count; i++)
                {
                    promptBuilder.Append($"Child {i + 1}: {summaryFromChildren[i]}\n\n");
                }
            }
            else
            {
                promptBuilder.Append("**This method has no child calls within the provided context.**\n\n");
            }

            promptBuilder.Append(@"
            **Analysis Tasks:**

            1.  **Contextual Understanding:**
                * Analyze `PassedArgument` values to understand parent's usage.
                * Review child summaries for post-execution context.
                * Note `CalledOrder` and `Level` for sequence.

            2.  **Source Code (`MethodInfo.SourceCode`) Analysis:**
                * **Precise Implementation:** Detail all conditional/loop/logical operations. Explain exact branching/looping. Describe data transformations/assignments (parameters, return value). Focus on non-obvious, decision-making usages.
                * **Algorithmic/Data Flow:** Step-by-step influence on algorithm. Trace data flow: `PassedArgument` origins, modifications, effects. Describe *how* data structures are interacted with (e.g., ""`userId` (passed as '{parameter.PassedArgument}') retrieves `User` from `userCache`; `User.Status` determines login success.""). Identify crucial calculations/comparisons. State if simple.

            3.  **Child Method Call Integration:**
                * For each child call (referencing provided summaries): Explain *how* current method uses child's return value. Relate child's summary to parent's logic. **Include child's `CalledOrder` and `Level` for sequence (e.g., ""At Level X, CalledOrder Y, [Child Method Name] does Z. Its result is then used..."")**

            4.  **Synthesize Summary (`LLMGeneratedSummary` for current Node):**
                * Combine all analysis points (code, parameters, return, children summaries, `CalledOrder`, `Level`).
                * Describe method's overall purpose in context of caller and siblings. Be concise and precise. Explain return value usage. **Crucially, include `CalledOrder` and `Level` in the summary to maintain call sequence.**

            5.  **Business/System Impact:** WHY this method is important. Consequences of failure. Value for non-technical stakeholders.

            6.  **Usage Story:** Provide a specific, actionable story about how this method is used. Describe the business process it supports (e.g., payment processing, user data retrieval). Highlight key business decisions influenced (e.g., enforcing rules, interacting with external systems). Give input/output examples. Explain contribution to user experience/business outcomes.

            **Context to Analyze:**

            ```json
            {serializedNode}
            ```");

            return promptBuilder.ToString();
        }
    }
}