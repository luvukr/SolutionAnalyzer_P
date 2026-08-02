using SolutionAnalyzer.LLM;
using SolutionAnalyzer.Models;
using SolutionAnalyzer.Services;
using SolutionAnalyzer.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Interfaces
{
    public interface IDocumentationGenerator
    {
        Task<DocumentationResult> GenerateDocumentationAsync(MethodInfo methodInfo);

        Task<DocumentationResult> GenerateSymbolDocumentationAsync(MethodInfo methodInfo);

        Task<string> GenerateSummary(object context);
        Task<string> GenerateSummary(List<(List<string> symbolNames, object context)> collectedContexts, object context);

        Task<string> GenerateMethodSummary(List<(string sourceCode, object context)> collectedContexts, object context);
        DocumentationResult ParseLLMResponse(string llmResponse, MethodInfo methodInfo);
        DocumentationResult ParseLLMResponse(string llmResponse, MethodInfoLight methodInfo);


    }
}
