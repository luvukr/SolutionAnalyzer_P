using Microsoft.CodeAnalysis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Interfaces
{
    public interface IAnalysisStrategyFactory
    {
        IAnalysisStrategy CreateStrategy(IMethodSymbol method);
    }
}
