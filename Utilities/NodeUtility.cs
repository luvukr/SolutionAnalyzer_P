// SolutionAnalyzer-master - Copy/Utilities/NodeUtility.cs

namespace SolutionAnalyzer.Utilities
{
    using Newtonsoft.Json;
    using SolutionAnalyzer.Interfaces;
    using SolutionAnalyzer.LLM.Interfaces;
    using SolutionAnalyzer.Models;
    using SolutionAnalyzer.Utilities.CustomJsonSettings; // Added for MemberInfo
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using System.Xml.Linq;

    /// <summary>
    /// Defines the <see cref="NodeUtility" />
    /// </summary>
    public class NodeUtility
    {
        /// <summary>
        /// Defines the llmClient
        /// </summary>
        private ILLMClient llmClient;

        /// <summary>
        /// Defines the updateDocuemntationsParallely
        /// </summary>
        private bool updateDocuemntationsParallely = true;

        /// <summary>
        /// Defines the _cacheService
        /// </summary>
        private ICacheService _cacheService;

        /// <summary>
        /// Defines the _documentGenerator
        /// </summary>
        private IDocumentationGenerator _documentGenerator;

        /// <summary>
        /// Initializes a new instance of the <see cref="NodeUtility"/> class.
        /// </summary>
        /// <param name="_llmClient">The _llmClient<see cref="ILLMClient"/></param>
        /// <param name="cacheService">The cacheService<see cref="ICacheService"/></param>
        /// <param name="documentationGenerator">The documentationGenerator<see cref="IDocumentationGenerator"/></param>
        /// <param name="updateParallely">The updateParallely<see cref="bool"/></param>
        public NodeUtility(ILLMClient _llmClient, ICacheService cacheService, IDocumentationGenerator documentationGenerator, bool updateParallely = true)
        {
            llmClient = _llmClient;
            updateDocuemntationsParallely = updateParallely;
            _cacheService = cacheService;
            _documentGenerator = documentationGenerator;
        }

        /// <summary>
        /// The UpdateDocumentation
        /// </summary>
        /// <param name="node">The node<see cref="Node"/></param>
        /// <returns>The <see cref="Task"/></returns>
        public async Task UpdateDocumentation(Node node, bool isFunctional= false)
        {
            if (node.Children != null)
            {
                List<Task> tasks = new List<Task>();
                foreach (var child in node.Children)
                {
                    if (updateDocuemntationsParallely)
                        tasks.Add(UpdateDocumentation(child, isFunctional));
                    else
                    {
                        await UpdateDocumentation(child, isFunctional);
                    }
                }
                if (updateDocuemntationsParallely)
                    await Task.WhenAll(tasks);

            }
            if (node.IsSkipped)
            {
                //if (_cacheService.HasNodeSummary(MethodSignatureHelper.GetSignature(node.MethodSymbol)))
                //{
                //    node.SetSummary(_cacheService.GetNodeSummary("NU-" + MethodSignatureHelper.GetSignature(node.MethodSymbol)));
                //    return;
                //}
                // Skip processing for this node
            }
            //if (node.MethodInfo.IsVirtual || node.MethodInfo.IsInterface || node.MethodInfo.IsAbstract)
            //{
            //    var summaries ="It has multiple implementations......"+Environment.NewLine + string.Join("Implementation: "+Environment.NewLine, node.Children.Select(x => x.LLMGeneratedSummary));
            //    node.SetSummary(summaries);
            //    _cacheService.StoreNodeSummary("NU-" + MethodSignatureHelper.GetSignature(node.MethodSymbol), summaries);

            //    return; // Skip processing for this node
            //}
            await GenerateDocumentation(node, isFunctional);
        }



        /// <summary>
        /// The UpdateDocumentation
        /// </summary>
        /// <param name="node">The node<see cref="Node"/></param>
        /// <returns>The <see cref="Task"/></returns>
        public async Task UpdateIssues(Node node)
        {
            if (node.Children != null)
            {
                List<Task> tasks = [];
                foreach (var child in node.Children)
                {
                    if (updateDocuemntationsParallely)
                        tasks.Add(UpdateIssues(child));
                    else
                    {
                        await UpdateIssues(child);
                    }
                }
                if (updateDocuemntationsParallely)
                    await Task.WhenAll(tasks);

            }
            if (node.IsSkipped)
            {
                //if (_cacheService.HasNodeSummary(MethodSignatureHelper.GetSignature(node.MethodSymbol)))
                //{
                //    node.SetSummary(_cacheService.GetNodeSummary("NU-" + MethodSignatureHelper.GetSignature(node.MethodSymbol)));
                //    return;
                //}
                // Skip processing for this node
            }
            //if (node.MethodInfo.IsVirtual || node.MethodInfo.IsInterface || node.MethodInfo.IsAbstract)
            //{
            //    var summaries ="It has multiple implementations......"+Environment.NewLine + string.Join("Implementation: "+Environment.NewLine, node.Children.Select(x => x.LLMGeneratedSummary));
            //    node.SetSummary(summaries);
            //    _cacheService.StoreNodeSummary("NU-" + MethodSignatureHelper.GetSignature(node.MethodSymbol), summaries);

            //    return; // Skip processing for this node
            //}
            await GenerateIssue(node);
        }

        /// <summary>
        /// The FillCalledOrder
        /// </summary>
        /// <param name="node">The node<see cref="Node"/></param>
        /// <param name="currentOrder">The currentOrder<see cref="int"/></param>
        public void FillCalledOrder(Node node, ref int currentOrder)
        {
            if (node.Children != null)
            {
                foreach (var child in node.Children)
                {
                    FillCalledOrder(child, ref currentOrder);
                }
            }
            node.SetCalledOrder(currentOrder); // Assign current counter
            currentOrder++; // Increment for next node
            if (node.Siblings != null && node.Siblings.Any())
            {
                FillSiblingsCalledOrder(node);
            }
        }

        /// <summary>
        /// The FillSiblingsCalledOrder
        /// </summary>
        /// <param name="node">The node<see cref="Node"/></param>
        public void FillSiblingsCalledOrder(Node node)
        {
            if (node.Siblings != null)
            {
                foreach (var child in node.Siblings)
                {
                    int s_Order = 0;

                    FillCalledOrder(child, ref s_Order);
                }
            }
        }

        /// <summary>
        /// The GenerateDocumentation
        /// </summary>
        /// <param name="node">The node<see cref="Node"/></param>
        /// <returns>The <see cref="Task"/></returns>
        private async Task GenerateDocumentation(Node node,bool isFunctional=false)
        {
            var _cacheKey= MethodSignatureHelper.GetSignature(node.MethodSymbol)+"_IsFunctional:"+isFunctional;
            if (_cacheService.HasLlmResponseForMethod(_cacheKey))
            {
                node.SetSummary(_cacheService.GetLlmResponseForMethod(_cacheKey));
                return;
            }
            var value = await llmClient.GenerateDocumentation(node, null,isFunctional);
            node.SetSummary(value);

            _cacheService.StoreLlmResponseForMethod(_cacheKey, value);
        }

        /// <summary>
        /// The GenerateDocumentation
        /// </summary>
        /// <param name="node">The node<see cref="Node"/></param>
        /// <returns>The <see cref="Task"/></returns>
        private async Task GenerateIssue(Node node)
        {
            if (_cacheService.HasLlmResponseForMethod(MethodSignatureHelper.GetSignature(node.MethodSymbol)))
            {
                node.SetTechnicalIssues(_cacheService.GetLlmResponseForMethod(MethodSignatureHelper.GetSignature(node.MethodSymbol)));
                return;
            }
            var value = await llmClient.GenerateTechnicalIssues(node);
            node.SetTechnicalIssues(value);

            _cacheService.StoreLlmResponseForMethod(MethodSignatureHelper.GetSignature(node.MethodSymbol), value);
        }

        /// <summary>
        /// Recursively traverses the node tree and formats the SourceCode for readability
        /// </summary>
        /// <param name="node">The starting node</param>
        private static void FormatSourceCodeInTree(Node node)
        {
            if (node == null) return;

            // Format the source code of the current node
            if (node.MethodInfo != null && !string.IsNullOrWhiteSpace(node.MethodInfo.SourceCode))
            {
                node.MethodInfo.SourceCode = Formatlines(node.MethodInfo.SourceCode);
            }

            // Recurse for all children
            if (node.Children != null)
            {
                foreach (var child in node.Children)
                {
                    FormatSourceCodeInTree(child);
                }
            }

            // Recurse for all siblings
            if (node.Siblings != null)
            {
                foreach (var sibling in node.Siblings)
                {
                    FormatSourceCodeInTree(sibling);
                }
            }
        }

        /// <summary>
        /// The FormatLLMResponseInTree
        /// </summary>
        /// <param name="node">The node<see cref="Node"/></param>
        private static void FormatLLMResponseInTree(Node node)
        {
            if (node == null) return;

            // Format the source code of the current node
            if (node.LLMGeneratedSummary != null && !string.IsNullOrWhiteSpace(node.LLMGeneratedSummary))
            {
                node.SetSummary(Formatlines(node.LLMGeneratedSummary));
            }
            if (node.TechnicalIssues != null && !string.IsNullOrWhiteSpace(node.TechnicalIssues))
            {
                node.SetTechnicalIssues(Formatlines(node.TechnicalIssues));
            }
            // Recurse for all children
            if (node.Children != null)
            {
                foreach (var child in node.Children)
                {
                    FormatSourceCodeInTree(child);
                }
            }

            // Recurse for all siblings
            if (node.Siblings != null)
            {
                foreach (var sibling in node.Siblings)
                {
                    FormatSourceCodeInTree(sibling);
                }
            }
        }

        /// <summary>
        /// Cleans a raw source code string by normalizing line endings
        /// and preserving relative indentation
        /// </summary>
        /// <param name="rawSourceCode">The raw source code string with \r\n and whitespace</param>
        /// <returns>A clean, readable code string</returns>
        private static string Formatlines(string rawSourceCode)
        {
            // Return immediately if the input is null, empty, or just whitespace.
            if (string.IsNullOrWhiteSpace(rawSourceCode))
            {
                return string.Empty;
            }

            // First, sanitize by replacing non-breaking spaces (U+00A0) with regular spaces,
            // then standardize line endings to \n for consistent splitting.
            string standardizedCode = rawSourceCode.Replace('\u00A0', ' ').Replace("\r\n", "\n");

            // Split the code into individual lines.
            var lines = standardizedCode.Split('\n');

            // Determine the minimum common indentation from all non-empty lines.
            int minIndent = lines
                .Where(line => !string.IsNullOrWhiteSpace(line))
                .Select(line => line.TakeWhile(char.IsWhiteSpace).Count())
                .DefaultIfEmpty(0)
                .Min();

            // If there are no non-empty lines, return an empty string.
            if (minIndent == int.MaxValue)
            {
                return string.Empty;
            }

            // Build the formatted code string.
            // For each line, remove the common leading whitespace.
            var formattedLines = lines.Select(line =>
                line.Length > minIndent ? line.Substring(minIndent) : line
            );

            // Join the lines back together with a standard newline and trim any leading/trailing whitespace from the whole block.
            return string.Join(Environment.NewLine, formattedLines).Trim();
        }

        // Static method for dumping node to JSON on crash, reusing the existing IgnorePropertiesContractResolver

        /// <summary>
        /// The DumpNodeToJson
        /// </summary>
        /// <param name="node">The node<see cref="Node"/></param>
        /// <param name="filePath">The filePath<see cref="string"/></param>
        public static void DumpNodeToJson(Node node, string filePath)
        {
            try
            {
                FormatSourceCodeInTree(node);
                FormatLLMResponseInTree(node);
                var propertiesToIgnore = new HashSet<string>
                {
                    "_methodSymbol", "MethodSymbol"
                };

                var settings = new JsonSerializerSettings
                {
                    // Using the existing IgnorePropertiesContractResolver from SolutionAnalyzer.Utilities
                    ContractResolver = new IgnorePropertiesContractResolver(propertiesToIgnore),
                    Formatting = Formatting.Indented, // For readability
                    ReferenceLoopHandling = ReferenceLoopHandling.Ignore // Prevent circular references from causing issues
                };

                var json = JsonConvert.SerializeObject(node, settings);
                File.WriteAllText(filePath, json);
                Logger.Log($"Node data dumped to: {filePath}", LogLevel.Info);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error dumping node to JSON: {ex.Message}", LogLevel.Error);
            }
        }


        public async Task<string> GenerateFunctionalSummary(string filePath)
        {
            var value = await llmClient.GenerateFunctionalSummary(filePath);
            return value;

        }

    }
}
