using Microsoft.CodeAnalysis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Models
{
    public class PropertyInformationInfo
    {
    
        public string ClassName { get; set; }
        public string PropertyName { get; set; }
        public string Namespace { get; set; }
        public string SourceCode { get; set; }
        public string FilePath { get; set; }
        public string ReturnType { get; set; }
        public bool IsAbstract { get; set; }
        public bool IsVirtual { get; set; }
        public bool IsOverride { get; set; }
        public bool IsInterface { get; set; }

        public IList<ISymbol> PotentialImplementations { get; set; }
        public ProjectId ProjectId { get; set; }
        public ISymbol OriginalDefinition { get; set; }




        public string FullyQualifiedName => $"{Namespace}.{ClassName}.{PropertyName}";
    }

}
