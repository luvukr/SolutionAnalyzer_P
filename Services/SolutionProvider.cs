using Microsoft.CodeAnalysis;
using SolutionAnalyzer.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Services
{
    /// <summary>
    /// A basic implementation of ISolutionProvider.
    /// This should be registered in your dependency injection container with a singleton or scoped lifetime,
    /// holding the solution object for the analysis session.
    /// </summary>
    public class SolutionProvider : ISolutionProvider
    {
        private readonly Solution _solution;

        public SolutionProvider(Solution solution)
        {
            // The Solution object would be injected from your application's startup logic
            // where you initially load the solution to be analyzed.
            _solution = solution;
        }

        public Solution GetSolution() => _solution;


        public List<IMethodSymbol> FindEntryMethodAsync( string entryProjectName, string entryClassNmae, string entryMethodName, Dictionary<ProjectId, Compilation> _compilations)
        {
            var methodName = entryMethodName;
            var typeName = entryProjectName + "." + entryClassNmae;

            foreach (var projectId in _solution.ProjectIds)
            {

                var entryPoint = FindMethodInCompilation(_compilations[projectId], typeName, methodName);
                if (entryPoint != null && entryPoint.Any())
                    return entryPoint;
            }

            throw new Exception($"Entry method '{entryProjectName}.{entryClassNmae}.{entryMethodName}' not found in solution");
        }

        private static List<IMethodSymbol> FindMethodInCompilation(Compilation compilation, string typeName, string methodName)
        {
            var type = compilation.GetTypeByMetadataName(typeName);
            if (type == null) return null;

            return type.GetMembers(methodName)
                .OfType<IMethodSymbol>().ToList();
        }
    }
}
