using Microsoft.Extensions.Logging;
using SolutionAnalyzer.Enums;
using SolutionAnalyzer.Interfaces;
using SolutionAnalyzer.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Services
{
    public class MethodProcessor : IMethodProcessor
    {
        private readonly IAnalysisStrategyFactory _strategyFactory;
        private readonly IMethodSkipEvaluator _skipEvaluator;
        private readonly IMethodInfoExtractor _methodInfoExtractor;
        private readonly ICacheService _cache;
        private readonly ILogger<MethodProcessor> _logger;

        public MethodProcessor(
            IAnalysisStrategyFactory strategyFactory,
            IMethodSkipEvaluator skipEvaluator,
            ICacheService cache,
            ILogger<MethodProcessor> logger)
        {
            _strategyFactory = strategyFactory;
            _skipEvaluator = skipEvaluator;
            _cache = cache;
            _logger = logger;
        }
        public async Task ProcessAsync(Node node, ProcessingContext context, CancellationToken cancellationToken)
        {
            var method = node.MethodSymbol;
            var signature = MethodSignatureHelper.GetSignature(method);

            // --- Existing cache check ---
            if (_cache.IsProcessed(signature))
            {
                node.SkipAnalysis(true);
                _logger.LogDebug("Method already processed: {Method}", signature);
                return;
            }

            // --- Existing skip evaluator check ---
            if (_skipEvaluator.ShouldSkip(method, context.Configuration.SkipRules))
            {
                node.SkipAnalysis(true);
                context.Metrics.MethodsSkipped++;
                _cache.MarkAsProcessed(signature); // Mark as processed to avoid re-evaluating skipped methods
                _logger.LogDebug("Skipping method (by rules): {Method}", signature);
                return;
            }

            // --- START OF FIX: Enable and improve MaxDepth check ---
            if (node.Level >= context.Configuration.MaxDepth)
            {
                node.SkipAnalysis(true);
                context.Metrics.MethodsSkipped++; // Increment general skipped count
                                                  // Optional: Add a specific metric for depth-skipped methods if desired in AnalysisMetrics
                                                  // context.Metrics.MethodsSkippedByDepth++;
                _cache.MarkAsProcessed(signature); // Mark as processed to prevent re-evaluation
                _logger.LogWarning("Max depth ({MaxDepth}) reached for method: {Method}", context.Configuration.MaxDepth, signature);
                return;
            }
            // --- END OF FIX ---

            try
            {
                _logger.LogDebug("Processing method: {Method}", signature);

                // Extract method info
                // Note: node.MethodInfo is populated in the Node constructor via MethodSymbol setter.
                // If Node constructor is changed to pass MethodInfoLight directly, this part needs adjustment.
                var methodInfo = node.MethodInfo; // This assumes MethodInfo is populated by Node's constructor

                if (methodInfo == null)
                {
                    node.SkipAnalysis(true); // Mark as skipped
                    context.Metrics.MethodsSkipped++; // Increment skipped count
                    _cache.MarkAsProcessed(signature); // Mark as processed even if info extraction failed
                    _logger.LogWarning("Could not extract method info for: {Method}. Skipping analysis.", signature);
                    return;
                }

                // Get appropriate strategy and process
                var strategy = _strategyFactory.CreateStrategy(method);
                _cache.MarkAsProcessed(signature); // Mark as processed after successful analysis

                await strategy.ProcessAsync(node, context, cancellationToken);

                context.Metrics.MethodsProcessed++;
                context.Metrics.MaxDepthReached = Math.Max(context.Metrics.MaxDepthReached, node.Level); // Update max depth reached
            }
            catch (Exception ex)
            {
                node.SkipAnalysis(true);
                _logger.LogError(ex, "Error processing method: {Method}", signature);
                context.AddError(new AnalysisError
                {
                    Message = $"Error processing method: {ex.Message}",
                    Exception = ex,
                    MethodSignature = signature,
                    Severity = ErrorSeverity.Error
                });
                // --- START OF FIX: Ensure processed even on error ---
                _cache.MarkAsProcessed(signature); // Mark as processed to prevent repeated errors
                                                   // --- END OF FIX ---
            }
        }
    }
}
