// Models/AnalysisContext.cs
using SolutionAnalyzer.LLM.Interfaces;
using System.Collections.Generic;

namespace SolutionAnalyzer.Models;

public class AnalysisMethodContext
{
    //public string SolutionPath { get; set; }
    public string EntryMethodName { get; set; }
    public HashSet<string> ProcessedMethods { get; set; }
    public Dictionary<string, DocumentationResult> DocumentationCache { get; set; }
    public ILLMClient LLMClient { get; set; }

    public AnalysisMethodContext( string entryMethodName)
    {
        //SolutionPath = solutionPath;
        EntryMethodName = entryMethodName;
        ProcessedMethods = new HashSet<string>();
        DocumentationCache = new Dictionary<string, DocumentationResult>();
    }
}
