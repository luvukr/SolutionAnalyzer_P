using Microsoft.CodeAnalysis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Interfaces
{
    /// <summary>
    /// Defines a provider for the Roslyn Solution object.
    /// This is required to perform solution-wide analysis, such as finding implementations.
    /// </summary>
    public interface ISolutionProvider
    {
        Solution GetSolution();

        List<IMethodSymbol> FindEntryMethodAsync(string entryProjectName, string entryClassNmae, string entryMethodName, Dictionary<ProjectId, Compilation> _compilations);
        
    }
}
