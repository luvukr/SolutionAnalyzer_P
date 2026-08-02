using Microsoft.CodeAnalysis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Models
{
    public class AnalysisConfiguration
    {
        public static readonly AnalysisConfiguration Default = new();

        public List<ISymbol> PropertiesInFocus { get; init; } = new();
        public int MaxDepth { get; init; } = int.MaxValue;
        public SkipRules SkipRules { get; init; } = new();
        public bool IncludeConstructors { get; init; } = true;
        public bool ParallelProcessing { get; init; } = true;
    }
}
