// LLM/ILLMClient.cs
using SolutionAnalyzer.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SolutionAnalyzer.LLM.Interfaces;

public interface ILLMClient
{
    Task<string> GenerateDocumentation(string methodCode, object context);
    Task<string> GenerateSymbolDocumentation(List<string> symbolNames, object context);
    Task<string> GenerateSummary(List<string> llmResponses, object context);

    Task<string> GenerateSummary(List<(List<string> symbolNames, object context)> collectedContexts, object context);
    Task<string> GenerateMethodSummary(List<(string sourceCode, object context)> collectedMethodContexts, object sourceMethodContext);
    Task<string> GenerateDocumentation(Node node, List<string> summaryFromChildren,bool isFunctional=false); 
    Task<string> GenerateTechnicalIssues(Node node);

    Task<string> GenerateFunctionalSummary(string filePath);

}