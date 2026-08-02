using SolutionAnalyzer.Interfaces;
using SolutionAnalyzer.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Utilities
{
    public class DefaultReferenceSkipEvaluator : IReferenceSkipEvaluator
    {
        private readonly string[] _skipNamespaces;
        private readonly string[] _skipMethodPatterns;

        public DefaultReferenceSkipEvaluator()
        {
            
        }
        public DefaultReferenceSkipEvaluator(string[] skipNamespaces, string[] skipMethodPatterns)
        {
            _skipNamespaces = skipNamespaces;
            _skipMethodPatterns = skipMethodPatterns;
        }

        public bool ShouldSkip(DetailedReferenceLocation reference)
        {
            var methodKey = $"{reference.ContainingMember.ContainingNamespace}.{reference.ContainingMember.ContainingType.Name}.{reference.ContainingMember.Name}";
            var ns = reference.ContainingType.ContainingNamespace.ToDisplayString();

            return _skipNamespaces.Any(ns.StartsWith) ||
                   _skipMethodPatterns.Any(methodKey.StartsWith) ||
                   methodKey.Contains("Save", StringComparison.InvariantCultureIgnoreCase) ||
                   methodKey.Contains("test", StringComparison.InvariantCultureIgnoreCase);
        }
    }

}
