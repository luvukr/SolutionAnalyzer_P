using SolutionAnalyzer.LLM.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Models
{
    public class AnalysisPropertyContext(string solutionPath, string projectName, string className, string memberName, List<DetailedReferenceLocation> references)
    {
        public string SolutionPath { get; set; } = solutionPath;
        public string ProjectName { get; set; } = projectName;
        public string ClassName { get; set; } = className;
        public string MemberName { get; set; } = memberName;
        public List<DetailedReferenceLocation> References { get; set; } = references ?? [];

        public HashSet<string> ProcessedSymbols { get; set; } = [];
        public Dictionary<string, DocumentationResult> DocumentationCache { get; set; } = [];
        public ILLMClient LLMClient { get; set; }
    }
}
