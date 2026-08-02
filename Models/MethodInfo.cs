using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Generic;

namespace SolutionAnalyzer.Models;

public class MethodInfo
{
    public string ClassName { get; set; }
    public string MethodName { get; set; }
    public string Namespace { get; set; }
    public string SourceCode { get; set; }
    public string FilePath { get; set; }
    public List<ParameterInfo> Parameters { get; set; }
    public string ReturnType { get; set; }
    public bool IsAbstract { get; set; }
    public bool IsVirtual { get; set; }
    public bool IsInterface { get; set; }
    public IList<ISymbol> PotentialImplementations { get; set; }
    public ProjectId ProjectId { get; set; }

    public ArgumentListSyntax PassedArguments { get; set; }

    public MethodInfo PreviousMethodInfo { get; set; }
    public List<ISymbol> PropertiesInFocus  { get; set; }


    public string FullyQualifiedName => $"{Namespace}.{ClassName}.{MethodName}";
}

public class ParameterInfo
{
    public string Name { get; set; }
    public string Type { get; set; }

    public string PassedArgument { get; set; }
}