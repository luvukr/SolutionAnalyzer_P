using Microsoft.CodeAnalysis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Models
{
    public class DetailedReferenceLocation
    {
        public string FilePath { get; set; }
        public int LineNumber { get; set; }
        public int Column { get; set; }
        public string Text { get; set; }
        public string Project { get; set; }
        public ISymbol ContainingMember { get; set; }
        public INamedTypeSymbol ContainingType { get; set; }
        public string Kind { get; set; }
        public string AccessType { get; set; }
    }
}
