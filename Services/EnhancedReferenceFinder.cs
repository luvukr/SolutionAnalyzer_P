using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.FindSymbols;
using SolutionAnalyzer.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Services
{
    public class EnhancedReferenceFinder
    {
        public readonly Solution _solution;

        public EnhancedReferenceFinder(Solution solution)
        {
            _solution = solution;
        }

        public async Task<IEnumerable<DetailedReferenceLocation>> FindAllReferencesAsync(ISymbol symbol)
        {
            var references = new List<DetailedReferenceLocation>();

            // Find all references to the symbol across the solution
            var referencingLocations = await SymbolFinder.FindReferencesAsync(symbol, _solution);

            foreach (var referencedSymbol in referencingLocations)
            {
                foreach (var location in referencedSymbol.Locations)
                {
                    var sourceLocation = location.Location;
                    var lineSpan = sourceLocation.GetLineSpan();

                    // Get containing member (method, property, etc.)
                    var semanticModel = await location.Document.GetSemanticModelAsync();
                    var node = await sourceLocation.SourceTree.GetRootAsync();
                    var nodeAtLocation = node.FindNode(sourceLocation.SourceSpan);
                    var containingSymbol = semanticModel.GetEnclosingSymbol(nodeAtLocation.SpanStart);

                    var reference = new DetailedReferenceLocation
                    {
                        FilePath = sourceLocation.SourceTree?.FilePath,
                        LineNumber = lineSpan.StartLinePosition.Line + 1,
                        Column = lineSpan.StartLinePosition.Character + 1,
                        Text = await GetSourceTextAsync(sourceLocation),
                        Project = location.Document.Project.Name,
                        ContainingMember = containingSymbol,
                        ContainingType = containingSymbol?.ContainingType,
                        Kind = GetReferenceKind(nodeAtLocation, semanticModel),
                        AccessType = DetermineAccessType(nodeAtLocation, semanticModel)
                    };

                    references.Add(reference);
                }
            }

            return references;
        }

        /// <summary>
        /// Analyzes and determines the specific kind of reference for a given syntax node.
        /// </summary>
        /// <param name="node">The syntax node to analyze.</param>
        /// <param name="semanticModel">The semantic model providing additional analysis capabilities.</param>
        /// <returns>A detailed string describing the kind of reference.</returns>
        /// <exception cref="ArgumentNullException">Thrown when node or semanticModel is null.</exception>
        private string GetReferenceKind(SyntaxNode node, SemanticModel semanticModel)
        {
            if (node == null)
                throw new ArgumentNullException(nameof(node));
            if (semanticModel == null)
                throw new ArgumentNullException(nameof(semanticModel));

            // Get symbol information for more detailed analysis
            var symbol = semanticModel.GetSymbolInfo(node).Symbol;
            var typeInfo = semanticModel.GetTypeInfo(node);

            try
            {
                // Check parent node for context
                var parent = node.Parent;
                if (parent == null)
                    return "Standalone Reference";

                // Extension method specific check
                if (parent is InvocationExpressionSyntax invocation)
                {
                    var methodSymbol = semanticModel.GetSymbolInfo(invocation).Symbol as IMethodSymbol;
                    if (methodSymbol?.IsExtensionMethod == true)
                        return "Extension Method Call";
                    if (methodSymbol?.IsAsync == true)
                        return "Async Method Call";
                    return "Method Call";
                }

                // Member access with additional context
                if (parent is MemberAccessExpressionSyntax memberAccess)
                {
                    if (symbol is IPropertySymbol propertySymbol)
                    {
                        if (propertySymbol.IsIndexer)
                            return "Indexer Property Access";
                        if (propertySymbol.IsAbstract)
                            return "Abstract Property Access";
                        if (propertySymbol.IsVirtual)
                            return "Virtual Property Access";
                        return "Property Access";
                    }
                    if (symbol is IFieldSymbol fieldSymbol)
                    {
                        if (fieldSymbol.IsConst)
                            return "Constant Field Access";
                        if (fieldSymbol.IsReadOnly)
                            return "ReadOnly Field Access";
                        return "Field Access";
                    }
                }

                // Enhanced variable declaration analysis
                if (parent is VariableDeclaratorSyntax variableDeclarator)
                {
                    var variableSymbol = semanticModel.GetDeclaredSymbol(variableDeclarator);

                    if (parent.Parent?.Parent is ForStatementSyntax)
                        return "Loop Variable Declaration";
                    if (parent.Parent?.Parent is UsingStatementSyntax)
                        return "Resource Variable Declaration";
                    return "Variable Declaration";
                }

                // Type reference with additional context
                if (parent is TypeSyntax)
                {
                    if (typeInfo.Type?.TypeKind == TypeKind.Interface)
                        return "Interface Reference";
                    if (typeInfo.Type?.TypeKind == TypeKind.Enum)
                        return "Enum Reference";
                    //if (typeInfo.Type?.IsGenericType == true)
                    //    return "Generic Type Reference";
                    if (typeInfo.Type?.IsAnonymousType == true)
                        return "Anonymous Type Reference";
                    return "Type Reference";
                }

                // Enhanced constructor analysis
                if (parent is ObjectCreationExpressionSyntax objectCreation)
                {
                    var typeSymbol = semanticModel.GetTypeInfo(objectCreation).Type;
                    //if (typeSymbol?.IsGenericType == true)
                    //    return "Generic Constructor Call";
                    if (typeSymbol?.IsValueType == true)
                        return "Struct Constructor Call";
                    return "Class Constructor Call";
                }

                // Event handling
                if (parent is EventFieldDeclarationSyntax)
                {
                    if (symbol is IEventSymbol eventSymbol)
                    {
                        if (eventSymbol.IsWindowsRuntimeEvent)
                            return "WinRT Event Subscription";
                        if (eventSymbol.IsOverride)
                            return "Override Event Subscription";
                    }
                    return "Event Subscription";
                }

                // Additional specific checks
                if (parent is AttributeSyntax)
                    return "Attribute Usage";
                if (parent is NamespaceDeclarationSyntax)
                    return "Namespace Reference";
                if (parent is ParameterSyntax parameter)
                {
                    if (parameter.Parent is LambdaExpressionSyntax)
                        return "Lambda Parameter Reference";
                    if (parameter.Parent?.Parent is DelegateDeclarationSyntax)
                        return "Delegate Parameter Reference";
                    return "Method Parameter Reference";
                }
                if (parent is ElementAccessExpressionSyntax)
                    return "Collection Indexer Access";

                // Check for LINQ usage
                if (parent is QueryExpressionSyntax)
                    return "LINQ Query Reference";
                if (symbol?.ContainingNamespace?.Name == "System.Linq")
                    return "LINQ Method Reference";

                // Default fallback with symbol information
                if (symbol != null)
                    return $"{symbol.Kind} Reference";

                return "Unknown Reference";
            }
            catch (Exception ex)
            {
                // Log the exception if needed
                Debug.WriteLine($"Error analyzing reference kind: {ex.Message}");
                return "Reference Analysis Failed";
            }
        }

        private string DetermineAccessType(SyntaxNode node, SemanticModel semanticModel)
        {
            // Determine if it's a read or write operation
            if (node.Parent is AssignmentExpressionSyntax assignment && assignment.Left == node)
                return "Write";
            if (node.Parent is PrefixUnaryExpressionSyntax prefixUnary &&
                (prefixUnary.IsKind(SyntaxKind.PreIncrementExpression) || prefixUnary.IsKind(SyntaxKind.PreDecrementExpression)))
                return "Increment/Decrement";
            if (node.Parent is PostfixUnaryExpressionSyntax postfixUnary &&
                (postfixUnary.IsKind(SyntaxKind.PostIncrementExpression) || postfixUnary.IsKind(SyntaxKind.PostDecrementExpression)))
                return "Increment/Decrement";
            if (node.Parent is AssignmentExpressionSyntax compoundAssignment &&
                (compoundAssignment.IsKind(SyntaxKind.AddAssignmentExpression) ||
                compoundAssignment.IsKind(SyntaxKind.SubtractAssignmentExpression) ||
                compoundAssignment.IsKind(SyntaxKind.MultiplyAssignmentExpression) ||
                compoundAssignment.IsKind(SyntaxKind.DivideAssignmentExpression)))
                return "Compound Assignment";
            if (node.Parent is InvocationExpressionSyntax)
                return "Method Invocation";
            if (node.Parent is AssignmentExpressionSyntax eventAssignment &&
                (eventAssignment.IsKind(SyntaxKind.AddAssignmentExpression) || eventAssignment.IsKind(SyntaxKind.SubtractAssignmentExpression)))
                return "Event Subscription/Unsubscription";

            return "Read";
        }

        private async Task<string> GetSourceTextAsync(Location location)
        {
            if (location.SourceTree == null)
            {
                return string.Empty;
            }

            var sourceText = await location.SourceTree.GetTextAsync();
            if (sourceText == null) return string.Empty;

            var textSpan = location.SourceSpan;
            return sourceText.ToString(textSpan);
        }

    }
}