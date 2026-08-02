using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.FindSymbols;
using SolutionAnalyzer.Models;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Services
{
    public class ReferenceUtilities
    {

        public async Task PrintReferences(ISymbol fieldSymbol, Solution solution)
        {
            var references = await SymbolFinder.FindReferencesAsync(fieldSymbol, solution);

            // Print results
            foreach (var reference in references)
            {
                foreach (var location in reference.Locations)
                {
                    Console.WriteLine($"File: {location.Document.FilePath}");
                    Console.WriteLine($"Line: {location.Location.GetLineSpan().StartLinePosition.Line}");
                }
            }
        }


        public static async Task<(ISymbol symbol, IEnumerable<DetailedReferenceLocation> referenceLocations)> GetReferences(string projectName, string className, string memberName, EnhancedReferenceFinder finder)
        {
            var typeName = projectName + "." + className;
            //Compilation compilation = null;
            foreach (var projectId in finder._solution.ProjectIds)
            {
                var project = finder._solution.GetProject(projectId);
                if (project == null) continue;

                if (!projectName.StartsWith(project.Name)) continue;
                var compilation = await project.GetCompilationAsync();

                if (compilation == null) continue;

                var entryPoint = FindTypeInCompilation(compilation, typeName);
                if (entryPoint == null) continue;

                var classMembers = entryPoint.GetMembers();
                foreach (var classMember in classMembers)
                {
                    if (classMember.Name != memberName) continue;
                    var symbol = classMember as ISymbol;
                    //var symbol = FindTypeInCompilation(compilation, memberName);
                    return (symbol, await finder.FindAllReferencesAsync(symbol));
                }
                break;

            }

            (ISymbol symbol, IEnumerable<DetailedReferenceLocation> referenceLocations) value = (null, []);
            return value;
        }

        private static INamedTypeSymbol FindTypeInCompilation(Compilation compilation, string typeName)
        {
            INamedTypeSymbol type = compilation.GetTypeByMetadataName(typeName);
            if (type == null) return null;

            return type;
        }

        /// <summary>
        /// Returns all <see cref="INamespaceSymbol"/>s declared in the project’s code (excludes external references).
        /// </summary>
        private static IEnumerable<INamespaceSymbol> GetAllDeclaredNamespacesInProject(Compilation compilation)
        {
            // We'll do a DFS from GlobalNamespace, collecting child namespaces
            var visited = new HashSet<INamespaceSymbol>(SymbolEqualityComparer.Default);

            return GatherNamespaces(compilation.GlobalNamespace, visited)
                // Filter so we only return namespaces *declared in the source code* (not from external assemblies).
                .Where(ns => ns.Locations.Any(loc => loc.IsInSource));

            static IEnumerable<INamespaceSymbol> GatherNamespaces(INamespaceSymbol namespaceSymbol, HashSet<INamespaceSymbol> visited)
            {
                // Avoid reprocessing the same namespace symbol
                if (!visited.Add(namespaceSymbol))
                    yield break;

                yield return namespaceSymbol;  // Return this namespace symbol

                // Recursively gather child namespaces
                foreach (var child in namespaceSymbol.GetNamespaceMembers())
                {
                    foreach (var desc in GatherNamespaces(child, visited))
                    {
                        yield return desc;
                    }
                }
            }
        }
    }

}

