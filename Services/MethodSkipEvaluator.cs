using Microsoft.CodeAnalysis;
using SolutionAnalyzer.Interfaces;
using SolutionAnalyzer.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Services
{

    public class MethodSkipEvaluator : IMethodSkipEvaluator
    {
        public bool ShouldSkip(IMethodSymbol method, SkipRules rules)
        {
            var ns = method.ContainingNamespace.ToDisplayString();
            var moduleName = method.ContainingModule.Name ?? "";
            var methodNameLower = method.Name.ToLowerInvariant();

            // Check namespace patterns
            if (rules.NamespacePatterns.Any(pattern => MatchesPattern(ns, pattern)))
                return true;

            // Check method patterns
            if (rules.MethodPatterns.Any(pattern => MatchesPattern(methodNameLower, pattern)))
                return true;

            // Check if not in source (third-party)
            if (method.Locations.All(loc => !loc.IsInSource))
                return true;

            // Check test assemblies
            if (rules.SkipTestAssemblies &&
                moduleName.Contains("test", StringComparison.OrdinalIgnoreCase))
                return true;

            return false;
        }

        private static bool MatchesPattern(string text, string pattern)
        {
            // Simple wildcard matching - could be enhanced with regex
            if (pattern.StartsWith("*") && pattern.EndsWith("*"))
            {
                var middle = pattern[1..^1];
                return text.Contains(middle, StringComparison.OrdinalIgnoreCase);
            }

            if (pattern.StartsWith("*"))
            {
                var suffix = pattern[1..];
                return text.EndsWith(suffix, StringComparison.OrdinalIgnoreCase);
            }

            if (pattern.EndsWith("*"))
            {
                var prefix = pattern[..^1];
                return text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
            }

            return text.Equals(pattern, StringComparison.OrdinalIgnoreCase);
        }
    }
}
