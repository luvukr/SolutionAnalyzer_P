using Microsoft.CodeAnalysis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Interfaces
{
    // Compilation provider interface
    public interface ICompilationProvider
    {
        Task<Dictionary<ProjectId, Compilation>> GetCompilations();
        Task<Compilation> GetCompilationAsync(ProjectId assembly, CancellationToken cancellationToken = default);
        Task<Compilation> GetCompilationAsync(string assemblyName, CancellationToken cancellationToken = default);

    }
}
