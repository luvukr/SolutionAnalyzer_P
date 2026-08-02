// Extension methods for Roslyn types
// Helper for method signatures
using Microsoft.CodeAnalysis;
using System.Linq;

public static class MethodSignatureHelper
{
    public static string GetSignature(IMethodSymbol method)
    {
        var paramTypes = string.Join(",",
            method.Parameters.Select(p => p.Type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)));

        return $"{method.ContainingNamespace}.{method.ContainingType.Name}.{method.Name}({paramTypes})";
    }
}