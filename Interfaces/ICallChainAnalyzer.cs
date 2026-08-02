using Microsoft.CodeAnalysis;
using SolutionAnalyzer.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Interfaces
{
    public interface ICallChainAnalyzer
    {
        Task<AnalysisResult> AnalyzeAsync(
            IMethodSymbol entryMethod,
            AnalysisConfiguration configuration = null,
            CancellationToken cancellationToken = default);
    }
}
