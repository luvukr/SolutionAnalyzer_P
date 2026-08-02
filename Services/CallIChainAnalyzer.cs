// File: SolutionAnalyzer-master - Copy/Services/CallIChainAnalyzer.cs
using Microsoft.CodeAnalysis;
using Microsoft.Extensions.Logging;
using SolutionAnalyzer.Enums;
using SolutionAnalyzer.Interfaces;
using SolutionAnalyzer.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.IO; // Added for Path.Combine
using SolutionAnalyzer.Utilities; // Added for NodeUtility

namespace SolutionAnalyzer.Services
{
    public class CallChainAnalyzer : ICallChainAnalyzer
    {
        private readonly IMethodProcessor _methodProcessor;
        private readonly ICompilationProvider _compilationProvider; // Keep this
        private readonly ILogger<CallChainAnalyzer> _logger;

        public CallChainAnalyzer(
            IMethodProcessor methodProcessor,
            ICompilationProvider compilationProvider,
            ILogger<CallChainAnalyzer> logger)
        {
            _methodProcessor = methodProcessor;
            _compilationProvider = compilationProvider;
            _logger = logger;
        }

        public async Task<AnalysisResult> AnalyzeAsync(
            IMethodSymbol entryMethod,
            AnalysisConfiguration configuration = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(entryMethod);
            configuration ??= AnalysisConfiguration.Default;

            var startTime = DateTime.UtcNow;
            var metrics = new AnalysisMetrics();

            // Root node creation, available throughout try block
            var rootNode = new Node(0, null, entryMethod);

            try
            {
                _logger.LogInformation("Starting analysis for method: {Method}",
                    entryMethod.ToDisplayString());

                // --- START OF FIX: Get ALL compilations and pass to context ---
                // This is the key change to support cross-project analysis.
                var allCompilations = await _compilationProvider.GetCompilations();
                // --- END OF FIX ---

                // Pass allCompilations or the ICompilationProvider itself to the context.
                // If ProcessingContext stores all compilations:
                var context = new ProcessingContext(configuration, allCompilations, metrics); // Modify ProcessingContext constructor
                // If ProcessingContext stores the provider:
                // var context = new ProcessingContext(configuration, _compilationProvider, metrics); // Modify ProcessingContext constructor

                await _methodProcessor.ProcessAsync(rootNode, context, cancellationToken);

                metrics.ProcessingTime = DateTime.UtcNow - startTime;

                _logger.LogInformation("Analysis completed. Processed: {Processed}, Skipped: {Skipped}",
                    metrics.MethodsProcessed, metrics.MethodsSkipped);

                return AnalysisResult.Success(rootNode, metrics);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Analysis failed for method: {Method}",
                    entryMethod.ToDisplayString());

                // --- START OF NEW FIX: Dump node data on crash ---
               
                // --- END OF NEW FIX ---

                // --- START OF FIX: More informative error message ---
                return AnalysisResult.Failure(new AnalysisError
                {
                    Message = $"Analysis failed for method '{entryMethod.ToDisplayString()}': {ex.Message}", // More specific message
                    Exception = ex,
                    MethodSignature = entryMethod.ToDisplayString(),
                    Severity = ErrorSeverity.Critical
                });
                // --- END OF FIX ---
            }
            
        }
    }
}