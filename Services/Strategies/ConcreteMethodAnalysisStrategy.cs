// File: SolutionAnalyzer-master - Copy/Services/Strategies/ConcreteMethodAnalysisStrategy.cs
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.Logging;
using SolutionAnalyzer.Interfaces;
using SolutionAnalyzer.Models;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace SolutionAnalyzer.Services.Strategies
{
    /// <summary>
    /// Analyzes the body of a concrete (non-abstract, non-virtual) method to find outgoing calls,
    /// including standard method/constructor calls, local function invocations,
    /// and basic delegate/event invocations.
    /// </summary>
    public class ConcreteMethodAnalysisStrategy : IAnalysisStrategy
    {
        private readonly IMethodProcessor _methodProcessor;
        private readonly ILogger<ConcreteMethodAnalysisStrategy> _logger;

        public ConcreteMethodAnalysisStrategy(IMethodProcessor methodProcessor, ILogger<ConcreteMethodAnalysisStrategy> logger)
        {
            _methodProcessor = methodProcessor;
            _logger = logger;
        }

        public async Task ProcessAsync(Node node, ProcessingContext context, CancellationToken cancellationToken)
        {
            var methodSymbol = node.MethodSymbol;

            if (!methodSymbol.DeclaringSyntaxReferences.Any())
            {
                return;
            }

            var syntaxReference = methodSymbol.DeclaringSyntaxReferences.First();
            var syntaxNode = await syntaxReference.GetSyntaxAsync(cancellationToken);
            var methodSyntaxTree = syntaxNode.SyntaxTree; // Get the SyntaxTree of the method declaration

            // --- START OF CORRECTED FIX: Get SemanticModel from the correct compilation ---
            Compilation compilationForNode = null;

            // Iterate through all compilations to find the one that contains this method's SyntaxTree
            foreach (var compEntry in context.AllCompilations)
            {
                if (compEntry.Value.SyntaxTrees.Contains(methodSyntaxTree))
                {
                    compilationForNode = compEntry.Value;
                    break; // Found the correct compilation
                }
            }

            if (compilationForNode == null)
            {
                _logger.LogError("Could not find a compilation for syntax tree of method {MethodSignature}. This indicates an inconsistency in solution loading or project structure. Skipping analysis for this method.", MethodSignatureHelper.GetSignature(methodSymbol));
                node.SkipAnalysis(true); // Mark as skipped since we can't perform semantic analysis
                // Consider adding an error to context.Errors here if not already handled upstream by MethodProcessor
                return;
            }

            var semanticModel = compilationForNode.GetSemanticModel(methodSyntaxTree);
            // --- END OF CORRECTED FIX ---

            var processingTasks = new List<Task>();

            // Iterate over all descendant nodes to find various types of invocations
            foreach (var descendantSyntax in syntaxNode.DescendantNodes())
            {
                cancellationToken.ThrowIfCancellationRequested();

                IMethodSymbol calledMethodSymbol = null;

                // 1. Handle standard method invocations (e.g., service.DoWork())
                if (descendantSyntax is InvocationExpressionSyntax invocation)
                {
                    var symbolInfo = semanticModel.GetSymbolInfo(invocation.Expression, cancellationToken);
                    calledMethodSymbol = symbolInfo.Symbol as IMethodSymbol;

                    // Additionally, handle direct delegate/event invocations (e.g., 'myDelegate()' or 'MyEvent?.Invoke()')
                    // This often appears as an IdentifierNameSyntax or MemberAccessExpressionSyntax
                    // For instance, if 'invocation.Expression' is just an 'IdentifierNameSyntax' (like 'myAction')
                    // then its symbol might be a LocalSymbol or FieldSymbol of a delegate type.
                    if (calledMethodSymbol == null && invocation.Expression is IdentifierNameSyntax identifierName)
                    {
                        var identifierSymbol = semanticModel.GetSymbolInfo(identifierName, cancellationToken).Symbol;
                        if (identifierSymbol is ILocalSymbol local && local.Type?.TypeKind == TypeKind.Delegate)
                        {
                            _logger.LogWarning($"Potential unhandled delegate invocation: {identifierName.Identifier.Text} (via local variable '{local.Name}') at {identifierName.GetLocation().GetLineSpan().StartLinePosition}");
                        }
                        else if (identifierSymbol is IFieldSymbol field && field.Type?.TypeKind == TypeKind.Delegate)
                        {
                            _logger.LogWarning($"Potential unhandled delegate invocation via field: {field.Name} at {identifierName.GetLocation().GetLineSpan().StartLinePosition}");
                        }
                    }
                    if (calledMethodSymbol == null && invocation.Expression is MemberAccessExpressionSyntax memberAccess)
                    {
                        var memberSymbol = semanticModel.GetSymbolInfo(memberAccess, cancellationToken).Symbol;
                        if (memberSymbol is IMethodSymbol methodFromMemberAccess)
                        {
                            // This might cover scenarios like `someObject.SomeDelegateProperty.Invoke()`
                            calledMethodSymbol = methodFromMemberAccess;
                        }
                        else if (memberSymbol is IPropertySymbol property && property.Type?.TypeKind == TypeKind.Delegate)
                        {
                            _logger.LogWarning($"Potential unhandled delegate invocation via property: {property.Name} at {memberAccess.GetLocation().GetLineSpan().StartLinePosition}");
                        }
                    }
                }
                // 2. Handle constructor calls (e.g., new SomeClass())
                else if (descendantSyntax is ObjectCreationExpressionSyntax objectCreation)
                {
                    calledMethodSymbol = semanticModel.GetSymbolInfo(objectCreation, cancellationToken).Symbol as IMethodSymbol;
                }
                // 3. Handle local function declarations. These are methods within methods.
                else if (descendantSyntax is LocalFunctionStatementSyntax localFunction)
                {
                    calledMethodSymbol = semanticModel.GetDeclaredSymbol(localFunction, cancellationToken) as IMethodSymbol;
                }
                // 4. Handle lambda expression (often used in LINQ or event handlers).
                //    This part is more about analyzing the *body* of the lambda, rather than the lambda itself being "called"
                //    in the same sense as a direct method call. Calls *within* the lambda body
                //    will be picked up by the InvocationExpressionSyntax/ObjectCreationExpressionSyntax logic.
                else if (descendantSyntax is LambdaExpressionSyntax lambda)
                {
                    // No direct IMethodSymbol to trace for the lambda itself as a 'call'.
                    // Calls *within* the lambda body will be picked up by other checks.
                }

                // If a valid method symbol was identified, process it.
                if (calledMethodSymbol != null)
                {
                    // Optional: Basic filter for common system/Microsoft calls.
                    // The main MethodProcessor.ShouldSkip provides more comprehensive filtering.
                    if (calledMethodSymbol.ContainingNamespace != null &&
                        (calledMethodSymbol.ContainingNamespace.ToDisplayString().StartsWith("System") ||
                         calledMethodSymbol.ContainingNamespace.ToDisplayString().StartsWith("Microsoft")))
                    {
                        _logger.LogWarning("Method info for {MethodSignature} is null. Skipping analysis for this call.", MethodSignatureHelper.GetSignature(calledMethodSymbol));

                        continue; // Skip creating a node and processing for common system calls here.
                    }

                    var childNode = new Node(node.Level + 1, node, calledMethodSymbol);
                    if(childNode.MethodInfo == null)
                    {
                        _logger.LogWarning("Method info for {MethodSignature} is null. Skipping analysis for this call.", MethodSignatureHelper.GetSignature(calledMethodSymbol));
                        childNode.SkipAnalysis(true); // Mark as skipped
                        continue; // Skip processing if method info is not available
                    }
                    node.Children.Add(childNode);

                    var task = _methodProcessor.ProcessAsync(childNode, context, cancellationToken);

                    if (context.Configuration.ParallelProcessing)
                    {
                        processingTasks.Add(task);
                    }
                    else
                    {
                        await task; // Otherwise, process sequentially
                    }
                }
            }

            // Wait for all parallel tasks to complete before this method finishes
            if (context.Configuration.ParallelProcessing && processingTasks.Count > 0)
            {
                await Task.WhenAll(processingTasks);
            }
        }
    }
}