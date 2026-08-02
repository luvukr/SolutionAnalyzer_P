using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Models
{
    public class SkipRules
    {
        public List<string> NamespacePatterns { get; init; } = new()
        {
            "System.*",
            "Microsoft.*"
        };
        public List<string> MethodPatterns { get; init; } = new()
        {
            "*save*",
            "*log*"
        };
        public bool SkipSystemTypes { get; init; } = true;
        public bool SkipTestAssemblies { get; init; } = true;
    }
}
