using Microsoft.CodeAnalysis;
using Serilog;
using SolutionAnalyzer.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Services
{
    public class CompilationProvider: ICompilationProvider
    {
        private Dictionary<ProjectId, Compilation> _compilations;
        private readonly Dictionary<string, Compilation> _compilationWithAssemblyName;

        private bool _isInitialized;
        private ISolutionProvider _solutionProvider;
        public CompilationProvider(ISolutionProvider solutionProvider)
        {
            _compilations= [];
            _compilationWithAssemblyName= [];
            _solutionProvider =solutionProvider;
        }


        private async Task InitializeCompilationsAsync()
        {
            var _solution = _solutionProvider.GetSolution();
            var tasks = _solution.ProjectIds.Select(async projectId =>
            {
                var project = _solution.GetProject(projectId);
                var compilation = await project.GetCompilationAsync();
                return (projectId, compilation);
            });

            var results = await Task.WhenAll(tasks);

            foreach (var (projectId, compilation) in results)
            {
                if (compilation != null)
                {
                    _compilations[projectId] = compilation;
                    _compilationWithAssemblyName[compilation.AssemblyName] = compilation;
                }
                else
                {
                    Log.Warning("Compilation was null for project ID {ProjectId}", projectId);
                }
            }
            _isInitialized = true;
        }
        // This class is a placeholder for the actual implementation of ICompilationProvider.
        // It should provide methods to retrieve compilations based on assembly names.
        public async Task<Microsoft.CodeAnalysis.Compilation> GetCompilationAsync(ProjectId assembly, System.Threading.CancellationToken cancellationToken = default)
        {
            if(!_isInitialized)
                await InitializeCompilationsAsync();
            _compilations.TryGetValue(assembly, out var compilation);
            return compilation;
        }
        public async Task<Microsoft.CodeAnalysis.Compilation> GetCompilationAsync(string assemblyName, System.Threading.CancellationToken cancellationToken = default)
        {
            if (!_isInitialized)
                await InitializeCompilationsAsync();
            _compilationWithAssemblyName.TryGetValue(assemblyName, out var compilation);
            return compilation;
        }

        public async Task<Dictionary<ProjectId, Compilation>> GetCompilations()
        {
            if (!_isInitialized)
                await InitializeCompilationsAsync();
            return _compilations;
        }
    }
}
