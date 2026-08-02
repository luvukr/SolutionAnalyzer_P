using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.FindSymbols; // Ensure this is present
using Microsoft.Extensions.Logging;
using SolutionAnalyzer.Enums;
using SolutionAnalyzer.Interfaces;
using SolutionAnalyzer.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Services.Strategies
{
    public class AbstractMethodAnalysisStrategy : IAnalysisStrategy
    {
        private readonly ISolutionProvider _solutionProvider;
        private readonly IMethodProcessor _methodProcessor;
        private readonly ILogger<AbstractMethodAnalysisStrategy> _logger;

        public AbstractMethodAnalysisStrategy(
            ISolutionProvider solutionProvider,
            IMethodProcessor methodProcessor,
            ILogger<AbstractMethodAnalysisStrategy> logger)
        {
            _solutionProvider = solutionProvider;
            _methodProcessor = methodProcessor;
            _logger = logger;
        }

        public async Task ProcessAsync(Node node, ProcessingContext context, CancellationToken cancellationToken)
        {
            var methodSymbol = node.MethodSymbol;
            var solution = _solutionProvider.GetSolution();

            if (solution == null)
            {
                _logger.LogError("ISolutionProvider did not provide a Solution. Cannot find implementations for {Method}.", methodSymbol.Name);
                context.AddError(new AnalysisError
                {
                    Message = "Solution object was not available to find implementations.",
                    MethodSignature = MethodSignatureHelper.GetSignature(methodSymbol),
                    Severity = ErrorSeverity.Critical
                });
                return;
            }

            _logger.LogInformation("Starting to find implementations and overrides for: {MethodSignature}", MethodSignatureHelper.GetSignature(methodSymbol));

            // Find all implementations and overrides for the method across the solution.
            var implementationsTask = SymbolFinder.FindImplementationsAsync(methodSymbol, solution, cancellationToken: cancellationToken);
            var overridesTask = SymbolFinder.FindOverridesAsync(methodSymbol, solution, cancellationToken: cancellationToken);

            // Await both tasks concurrently if possible, then combine
            await Task.WhenAll(implementationsTask, overridesTask);

            var implementations = await implementationsTask;
            var overrides = await overridesTask;

            var allConcreteImplementations = implementations.Union(overrides, SymbolEqualityComparer.Default)
                                                            .OfType<IMethodSymbol>()
                                                            .ToList(); // ToList() here to materialize for logging count

            _logger.LogInformation("Found {Count} concrete implementations/overrides for: {MethodSignature}", allConcreteImplementations.Count, MethodSignatureHelper.GetSignature(methodSymbol));


            var processingTasks = new List<Task>();

            foreach (var implSymbol in allConcreteImplementations)
            {
                var childNode = new Node(node.Level + 1, node, implSymbol);
                node.Children.Add(childNode); // Add implementation as a child in the call tree.

                var task = _methodProcessor.ProcessAsync(childNode, context, cancellationToken);

                if (context.Configuration.ParallelProcessing)
                {
                    processingTasks.Add(task);
                }
                else
                {
                    await task; // Process sequentially if parallelism is disabled.
                }
            }

            if (context.Configuration.ParallelProcessing && processingTasks.Count != 0)
            {
                await Task.WhenAll(processingTasks);
            }
        }
    }
}