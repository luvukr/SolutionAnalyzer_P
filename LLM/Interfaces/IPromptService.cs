using SolutionAnalyzer.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.LLM.Interfaces
{
    public interface IPromptService
    {
        string GetDocumentationPrompt(string methodCode, object context);
        string GetSummarizationShortPrompt(List<string> textToSummarize);
        string GetBusinessSummarizationPrompt(List<string> textToSummarize, object context);
        string GetBusinessSymbolUsagePrompt(string symbolName, object codeSnippet);
        string GetDeveloperPropertyUsagePrompt(string propertyName, object codeSnippet);
        string GetDeveloperTechnicalPrompt(List<(List<string> symbolNames, object context)> collectedContextsToSummarize, object context);
        (string _businessAnalysisPrompt, string _technicalAnalysisPrompt) GetNodeAnalysisPrompt(Node nodeToSummarize, List<string> summaryFromChildren);
        string GetMethodSummarizationPrompt(object sourceMethodContext, List<(string sourceCode, object context)> collectedMethodContextsToSummarize);

        Task<string> GetFunctionalAnalysisSummarizationPrompt(string filePath);
        string GetTechnicalIssuesPrompt(Node node);

    }
}
