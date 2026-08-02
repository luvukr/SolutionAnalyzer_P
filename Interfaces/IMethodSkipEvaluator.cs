using Microsoft.CodeAnalysis;
using SolutionAnalyzer.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Interfaces
{
    // Separated skip evaluation logic
    public interface IMethodSkipEvaluator
    {
        bool ShouldSkip(IMethodSymbol method, SkipRules rules);
    }
}
