using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis; // Assuming IMethodSymbol is from here

using Newtonsoft.Json;
using SolutionAnalyzer.Models;
using SolutionAnalyzer.Utilities; // Explicitly use Newtonsoft.Json

// Ensure MethodInfoLight and ParameterInfoLight are defined as per your actual implementation
// (These were previously defined conceptually, ensure they match your project)

public class LLMNodeDto
{
    public int Level { get; set; }
    public string MethodName { get; set; }
    public List<LLMNodeDto> Children { get; set; } = new List<LLMNodeDto>();
    public bool IsCurrentNode { get; set; }
    public string LLMGeneratedSummary { get; set; }
    public string TechnicalIssues { get; set; }

    public int CalledOrder { get; set; }
    public MethodInfoLight MethodInfo { get; set; } // Populated only for IsCurrentNode
}

public class CallGraphSerializer
{
    /// <summary>
    /// Serializes a subgraph of the call graph starting from the current node for LLM consumption.
    /// It performs a breadth-first traversal, limits the number of nodes or processes complete levels,
    /// maintains tree structure, and crucially, **excludes duplicate methods based on their IMethodSymbol**
    /// to avoid redundant information in the serialized output.
    /// </summary>
    /// <param name="currentNode">The starting node for the subgraph traversal.</param>
    /// <param name="maxNodes">The maximum number of nodes to include in the subgraph,
    /// respecting the rule to include all nodes at the final level reached.</param>
    /// <returns>A JSON string representing the trimmed and structured call graph subgraph.</returns>
    public string SerializeSubgraphForLLM(Node currentNode, int maxNodes = 10)
    {
        if (currentNode == null)
        {
            return string.Empty;
        }

        var queue = new Queue<Node>();
        var visitedNodeInstances = new HashSet<Node>(); // Tracks Node INSTANCES to prevent traversal cycles
        var selectedNodesForTraversal = new List<Node>(); // Collects Node instances reached by BFS for DTO conversion

        queue.Enqueue(currentNode);
        visitedNodeInstances.Add(currentNode);
        selectedNodesForTraversal.Add(currentNode); // The current node is always the first to be selected

        while (queue.Any())
        {
            int currentLevelNodeCount = queue.Count;
            bool stopAfterCurrentLevel = false;

            // Determine if processing the *next* level would exceed maxNodes.
            // If so, we'll process the current level fully but not queue children for the *next* level.
            if (selectedNodesForTraversal.Count > 0 && selectedNodesForTraversal.Count + currentLevelNodeCount > maxNodes)
            {
                stopAfterCurrentLevel = true;
            }

            for (int i = 0; i < currentLevelNodeCount; i++)
            {
                var node = queue.Dequeue();

                // If we've decided to stop after this level, don't enqueue any children.
                if (stopAfterCurrentLevel) continue;

                foreach (var child in node.Children)
                {
                    if (!visitedNodeInstances.Contains(child))
                    {
                        queue.Enqueue(child);
                        visitedNodeInstances.Add(child);
                        selectedNodesForTraversal.Add(child);
                    }
                }
            }

            // After processing a full level, if we've reached the maxNodes limit and there are more levels in queue, break.
            // This prevents starting a new level if it would immediately push us over the limit (unless it's the current level being processed).
            // The 'stopAfterCurrentLevel' flag effectively handles this by preventing new nodes from being enqueued.
            if (selectedNodesForTraversal.Count >= maxNodes && queue.Any())
            {
                break;
            }
        }

        // The selectedNodesForTraversal contains all Node instances selected by the BFS traversal.
        // ConvertNodesToSerializableFormat will now ensure that only unique IMethodSymbols
        // result in unique DTOs in the final JSON structure.
        return ConvertNodesToSerializableFormat(selectedNodesForTraversal, currentNode);
    }

    /// <summary>
    /// Converts a list of selected Node objects into a JSON-serializable DTO format.
    /// This method ensures that for each unique IMethodSymbol, only one LLMNodeDto instance is created,
    /// preventing duplicate method definitions in the serialized output while correctly wiring up parent-child references.
    /// </summary>
    /// <param name="nodesToProcess">The list of Node instances selected by the traversal.</param>
    /// <param name="centralNode">The original starting node, which should have its full MethodInfo included.</param>
    /// <returns>A JSON string representing the DTO hierarchy.</returns>
    private string ConvertNodesToSerializableFormat(List<Node> nodesToProcess, Node centralNode)
    {
        // This dictionary ensures that only ONE LLMNodeDto is created for each unique IMethodSymbol.
        // This is crucial for preventing serialization of duplicate method definitions.
        var symbolToDtoMap = new Dictionary<IMethodSymbol, LLMNodeDto>(SymbolEqualityComparer.Default);

        // This dictionary maps each Node *instance* (from the original graph) to its corresponding LLMNodeDto instance.
        // This is necessary because the 'Children' property in Node holds Node instances, not just MethodSymbols.
        var nodeInstanceToDtoMap = new Dictionary<Node, LLMNodeDto>();

        foreach (var node in nodesToProcess)
        {
            if (node.MethodSymbol == null) continue;

            LLMNodeDto dto;
            if (symbolToDtoMap.TryGetValue(node.MethodSymbol, out dto))
            {
                // This IMethodSymbol has already had a DTO created. Reuse it.
                // The 'IsCurrentNode' flag is only true for the true centralNode.
                // Other properties like Level/CalledOrder for this DTO will reflect the *first* Node
                // instance processed for this symbol in nodesToProcess.
                nodeInstanceToDtoMap[node] = dto; // Map *this specific Node instance* to the existing DTO.
            }
            else
            {
                // First time encountering this IMethodSymbol, create a new DTO for it.
                dto = new LLMNodeDto
                {
                    Level = node.Level,
                    MethodName = node.MethodSymbol.Name ?? "UnknownMethod",
                    IsCurrentNode = node == centralNode, // Only true for the very first node
                    LLMGeneratedSummary = node.LLMGeneratedSummary,
                    TechnicalIssues=node.TechnicalIssues,
                    CalledOrder = node.CalledOrder
                };

                // Populate MethodInfo ONLY for the central/current node
                if (node == centralNode)
                {
                    dto.MethodInfo = node.MethodInfo;
                }

                symbolToDtoMap[node.MethodSymbol] = dto; // Store the unique DTO by its method symbol
                nodeInstanceToDtoMap[node] = dto; // Map this Node instance to the new DTO
            }
        }

        // Now, establish parent-child relationships using the created DTOs.
        foreach (var node in nodesToProcess)
        {
            if (node.MethodSymbol == null || !nodeInstanceToDtoMap.ContainsKey(node)) continue;

            LLMNodeDto parentDto = nodeInstanceToDtoMap[node];

            foreach (var childNode in node.Children)
            {
                if (childNode.MethodSymbol == null) continue;

                // Ensure the child's method symbol was actually included in our selected subgraph
                // and a DTO exists for it. This handles cases where a child might be outside maxNodes limit
                // or if its symbol was already processed and mapped.
                if (symbolToDtoMap.TryGetValue(childNode.MethodSymbol, out var childDto))
                {
                    // Add the child DTO to the parent's children list.
                    // This automatically handles cases where multiple parents refer to the same child method,
                    // as they will all point to the *same unique childDto instance*.
                    // Prevents accidental duplicate addition to a single parent's Children list if traversal finds same child twice
                    if (!parentDto.Children.Contains(childDto))
                    {
                        parentDto.Children.Add(childDto);
                    }
                }
            }
        }

        var rootDto = nodeInstanceToDtoMap.GetValueOrDefault(centralNode);
        if (rootDto == null)
        {
            // This should ideally not happen if currentNode is guaranteed to be in nodesToProcess
            return "Error: Current node not found in subgraph for serialization.";
        }

        // *** Use Newtonsoft.Json with appropriate settings ***
        var settings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented, // For readability
            ReferenceLoopHandling = ReferenceLoopHandling.Ignore, // Ignore circular references (as originally intended)
            MaxDepth = 256 // Significantly increase the maximum depth to accommodate deep call stacks
                           // The default is often 64, which was causing your error for deep paths.
        };

        return JsonConvert.SerializeObject(rootDto, settings);
    }
}