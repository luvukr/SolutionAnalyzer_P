

namespace SolutionAnalyzer.Utilities
{
    using Newtonsoft.Json;
    using SolutionAnalyzer.Models;
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;

    public class NodeFormatter
    {

        /// <summary>
        /// Reads the entire content of a file, specifying UTF-8 encoding to handle potential BOM issues.
        /// </summary>
        /// <param name="filePath">The path to the file.</param>
        /// <returns>The content of the file as a string.</returns>
        public static string ReadJsonFile(string filePath)
        {
            return File.ReadAllText(filePath);
        }

        /// <summary>
        /// Deserializes a JSON string into a Node object tree.
        /// </summary>
        /// <param name="jsonString">The JSON content.</param>
        /// <returns>The root Node node.</returns>
        public static Node? BuildNodeTree(string jsonString)
        {

            return JsonConvert.DeserializeObject<Node>(jsonString);
        }


        /// <summary>
        /// Recursively writes the method call hierarchy to a Markdown file using nested blockquotes for hierarchy.
        /// </summary>
        /// <param name="node">The current node in the crash dump tree.</param>
        /// <param name="indent">The Markdown blockquote string for indentation.</param>
        /// <param name="writer">The StreamWriter to write the output to.</param>
        public static void PrintHierarchy(Node node, string indent, StreamWriter writer)
        {
            if (node.MethodInfo != null)
            {
                try
                {

                
                //    if (!(node.MethodInfo.IsVirtual || node.MethodInfo.IsInterface || node.MethodInfo.IsAbstract))
                //    {

                // --- Write current node information ---
                writer.WriteLine($"{indent}### Level {node.Level}: `{node.MethodInfo.MethodName}`");
                    writer.WriteLine(indent);
                    writer.WriteLine($"{indent}- **Fully Qualified Name**: `{node.MethodInfo.FullyQualifiedName}`");
                    writer.WriteLine($"{indent}- **Called Order**: {node.CalledOrder}");
                    writer.WriteLine($"{indent}- **Namespace**: `{node.MethodInfo.Namespace}`");
                    writer.WriteLine($"{indent}- **Class**: `{node.MethodInfo.ClassName}`");
                    writer.WriteLine($"{indent}- **Return Type**: `{node.MethodInfo.ReturnType}`");
                    writer.WriteLine($"{indent}- **Is Skipped**: {node.IsSkipped}");
                    writer.WriteLine($"{indent}- **Flags**: Abstract: `{node.MethodInfo.IsAbstract}`, Virtual: `{node.MethodInfo.IsVirtual}`, Interface: `{node.MethodInfo.IsInterface}`");
                    writer.WriteLine(indent);

                    // --- Parameters ---
                    writer.WriteLine($"{indent}#### Parameters");
                    if (node.MethodInfo.Parameters != null && node.MethodInfo.Parameters.Any())
                    {
                        foreach (var param in node.MethodInfo.Parameters)
                        {
                            writer.WriteLine($"{indent}- `{param.Type} {param.Name}`");
                        }
                    }
                    else
                    {
                        writer.WriteLine($"{indent}- None");
                    }
                    writer.WriteLine(indent);

                    // --- Write LLM Summary ---
                    if (!string.IsNullOrWhiteSpace(node.LLMGeneratedSummary))
                    {
                        writer.WriteLine($"{indent}#### LLM generated summary");
                        string summary = node.LLMGeneratedSummary.Replace("\\r\\n", "\n" + indent + "> ").Replace("---", "");
                        writer.WriteLine($"{indent}> {summary}");
                        writer.WriteLine(indent);
                    }
                    // --- Write LLM Summary ---
                    if (!string.IsNullOrWhiteSpace(node.TechnicalIssues))
                    {
                        writer.WriteLine($"{indent}#### LLM generated issues");
                        string summary = node.TechnicalIssues.Replace("\\r\\n", "\n" + indent + "> ").Replace("---", "");
                        writer.WriteLine($"{indent}> {summary}");
                        writer.WriteLine(indent);
                    }
                    // --- Write Source Code Snippet ---
                    if (!string.IsNullOrWhiteSpace(node.MethodInfo.SourceCode))
                    {
                        writer.WriteLine($"{indent}#### Source Code");
                        writer.WriteLine($"{indent}```csharp");
                        string source = node.MethodInfo.SourceCode.Replace("\\r\\n", "\n").Replace("\\t", "    ");
                        writer.WriteLine($"{indent}{source}"); // Indent the source code itself
                        writer.WriteLine($"{indent}```");
                        writer.WriteLine(indent);
                    }

                    writer.WriteLine($"{indent}---");
                    writer.WriteLine(indent);
                    writer.WriteLine($"-------------------------------------------------------------------------------------------------------------------");
                }
                catch (Exception e)
                {

                    Console.WriteLine(e); ;
                }
                //    }

            }


            // --- Recurse for children, increasing the blockquote level ---
            if (node.Children != null)
            {
                foreach (var child in node.Children)
                {
                    PrintHierarchy(child, indent + "> ", writer);
                }
            }
        }
    }
}
