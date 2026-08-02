using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using SolutionAnalyzer.Interfaces;
using SolutionAnalyzer.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Utilities
{
    public static class MethodSymbolExtension
    {
        public static MethodInfoLight GetMethodInfo(this IMethodSymbol methodSymbol)
        {
            return MethodInfoLight.ExtractMethodInfoLight(methodSymbol);
        }
    }

    public class MethodInfoLight 
    {
        public string ClassName { get; set; }
        public string MethodName { get; set; }
        public string Namespace { get; set; }
        public string SourceCode { get; set; }
        public List<ParameterInfo> Parameters { get; set; }
        public string ReturnType { get; set; }
        public bool IsAbstract { get; set; }
        public bool IsVirtual { get; set; }
        public bool IsInterface { get; set; }



        public string FullyQualifiedName => $"{Namespace}.{ClassName}.{MethodName}";


        public static MethodInfoLight ExtractMethodInfoLight(
        IMethodSymbol methodSymbol)
        {
            var method = methodSymbol;

            if (method.DeclaringSyntaxReferences.Length == 0)
            {
                Logger.Log($"No syntax reference found for method {method.Name}", LogLevel.Warning);
                return null;
            }

            var syntaxReference = method.DeclaringSyntaxReferences.First();
            var syntax = syntaxReference.GetSyntax();

            MethodDeclarationSyntax methodSyntax = syntax as MethodDeclarationSyntax;
            ConstructorDeclarationSyntax ctorSyntax = syntax as ConstructorDeclarationSyntax;

            if (methodSyntax == null && ctorSyntax == null)
            {
                // Could be an accessor or some other syntax
                Logger.Log($"Invalid syntax type for method {method.Name}", LogLevel.Warning);
                return null;
            }

            var mi = new MethodInfoLight
            {
                ClassName = method.ContainingType.Name,
                MethodName = method.Name,
                Namespace = method.ContainingNamespace.ToDisplayString(),
                SourceCode = methodSyntax?.ToString() ?? ctorSyntax?.ToString(),
                Parameters = method.Parameters.Select(p => new ParameterInfo
                {
                    Name = p.Name,
                    Type = p.Type.ToDisplayString()
                }).ToList(),
                ReturnType = method.ReturnType.ToDisplayString(),
                IsAbstract = method.IsAbstract,
                IsVirtual = method.IsVirtual,
                IsInterface = (method.ContainingType.TypeKind == TypeKind.Interface),
            };
            return mi;
        }

    }
}
