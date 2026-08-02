namespace SolutionAnalyzer
{
    using Microsoft.CodeAnalysis;
    using Microsoft.Extensions.Logging;
    using SolutionAnalyzer.Interfaces;
    using SolutionAnalyzer.LLM.Interfaces;
    using SolutionAnalyzer.Models;
    using SolutionAnalyzer.Services;
    using SolutionAnalyzer.Utilities;
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;

    /// <summary>
    /// Defines the <see cref="Orchestrator" />
    /// </summary>
    public class Orchestrator
    {
        /// <summary>
        /// Defines the _solution
        /// </summary>
        private readonly Solution _solution;

        /// <summary>
        /// Defines the _solutionProvider
        /// </summary>
        private readonly ISolutionProvider _solutionProvider;

        /// <summary>
        /// Defines the _compilationProvider
        /// </summary>
        private readonly ICompilationProvider _compilationProvider;

        /// <summary>
        /// Defines the _skipEvaluator
        /// </summary>
        private readonly IReferenceSkipEvaluator _skipEvaluator;

        /// <summary>
        /// Defines the _logger
        /// </summary>
        private readonly IOrchestratorLogger _logger;

        /// <summary>
        /// Defines the _llmClient
        /// </summary>
        private ILLMClient _llmClient;

        /// <summary>
        /// Defines the _callChainAnalyzer
        /// </summary>
        private ICallChainAnalyzer _callChainAnalyzer;

        /// <summary>
        /// Defines the _callChainLogger
        /// </summary>
        private ILogger<CallChainAnalyzer> _callChainLogger;

        /// <summary>
        /// Defines the _nodeUtility
        /// </summary>
        private NodeUtility _nodeUtility;

        /// <summary>
        /// Initializes a new instance of the <see cref="Orchestrator"/> class.
        /// </summary>
        /// <param name="llmClient">The llmClient<see cref="ILLMClient"/></param>
        /// <param name="solutionProvider">The solutionProvider<see cref="ISolutionProvider"/></param>
        /// <param name="compilationProvider">The compilationProvider<see cref="ICompilationProvider"/></param>
        /// <param name="referenceSkipEvaluator">The referenceSkipEvaluator<see cref="IReferenceSkipEvaluator"/></param>
        /// <param name="orchestratorLogger">The orchestratorLogger<see cref="IOrchestratorLogger"/></param>
        /// <param name="callChainAnalyzer">The callChainAnalyzer<see cref="ICallChainAnalyzer"/></param>
        /// <param name="logger">The logger<see cref="ILogger{CallChainAnalyzer}"/></param>
        /// <param name="nodeUtility">The nodeUtility<see cref="NodeUtility"/></param>
        public Orchestrator(
            ILLMClient llmClient,
            ISolutionProvider solutionProvider,
            ICompilationProvider compilationProvider,
            IReferenceSkipEvaluator referenceSkipEvaluator,
            IOrchestratorLogger orchestratorLogger,
            ICallChainAnalyzer callChainAnalyzer,
            ILogger<CallChainAnalyzer> logger,
            NodeUtility nodeUtility
            )
        {
            _callChainAnalyzer = callChainAnalyzer;
            _callChainLogger = logger;
            _llmClient = llmClient;
            _solutionProvider = solutionProvider;
            _solution = _solutionProvider.GetSolution() ?? throw new ArgumentNullException(nameof(_solution));
            _compilationProvider = compilationProvider;
            _skipEvaluator = referenceSkipEvaluator;
            _logger = orchestratorLogger;
            _nodeUtility = nodeUtility;
        }

        /// <summary>
        /// The AnalyzeReferenceAsync
        /// </summary>
        /// <param name="entryProjectName">The entryProjectName<see cref="string"/></param>
        /// <param name="entryClassName">The entryClassName<see cref="string"/></param>
        /// <param name="propertyName">The propertyName<see cref="string"/></param>
        /// <returns>The <see cref="Task"/></returns>
        public async Task AnalyzeReferenceAsync(
            string entryProjectName,
            string entryClassName,
            string propertyName)
        {
            var referenceUtilities = new EnhancedReferenceFinder(_solution);
            var references = await ReferenceUtilities.GetReferences(entryProjectName, entryClassName, propertyName, referenceUtilities);

            var referencesToExplore = references.referenceLocations
                .Where(x => x.ContainingMember != null && !_skipEvaluator.ShouldSkip(x))
                .GroupBy(x => x.ContainingMember, SymbolEqualityComparer.Default)
                .Select(x => x.First());

            foreach (var reference in referencesToExplore)
            {
                _logger.LogReferenceStart(reference);

                try
                {
                    if (_skipEvaluator.ShouldSkip(reference))
                    {
                        _logger.LogInfo($"Skipping reference/third-party method: {reference.ContainingType.Name}.{reference.ContainingMember.Name}");
                    }
                    else
                    {
                        await AnalyzeMethodAsync(
                            reference.ContainingMember.ContainingNamespace.ToString(),
                            reference.ContainingMember.ContainingType.Name,
                            reference.ContainingMember.Name,
                            new List<ISymbol> { references.symbol });
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError($"Error analyzing reference: {reference.ContainingMember.Name}", ex);
                }

                _logger.LogReferenceEnd(reference);
            }
        }

        /// <summary>
        /// The AnalyzeMethodAsync
        /// </summary>
        /// <param name="entryProjectName">The entryProjectName<see cref="string"/></param>
        /// <param name="entryClassName">The entryClassName<see cref="string"/></param>
        /// <param name="entryMethod">The entryMethod<see cref="string"/></param>
        /// <param name="propertiesInFocus">The propertiesInFocus<see cref="List{ISymbol}"/></param>
        /// <returns>The <see cref="Task{List{Node}}"/></returns>
        public async Task<List<Node>> AnalyzeMethodAsync(
            string entryProjectName,
            string entryClassName,
            string entryMethod,
            List<ISymbol> propertiesInFocus = null)
        {
            _ = new AnalysisMethodContext(entryMethod);

            var _compilations = await _compilationProvider.GetCompilations();
            var entryPoints = _solutionProvider.FindEntryMethodAsync(entryProjectName, entryClassName, entryMethod, _compilations);

            _callChainLogger.LogInformation("Starting analysis...");
            var nodes = new List<Node>();
            string tmestamp = DateTime.Now.ToString("yyyyMMddHHmmssfff");
            string logDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Dumps");
            if (!Directory.Exists(logDirectory))
            {
                Directory.CreateDirectory(logDirectory);
            }
            string dumpDirectory = Path.Combine(logDirectory, "CrashDumps" + tmestamp + "_" + Guid.NewGuid().ToString("N"));
            if (!Directory.Exists(dumpDirectory))
            {
                Directory.CreateDirectory(dumpDirectory);
            }
            foreach (var item in entryPoints)
            {

                var analysisResult = await _callChainAnalyzer.AnalyzeAsync(item);
                int startOrder = 0;
                _nodeUtility.FillCalledOrder(analysisResult.RootNode, ref startOrder);
                try
                {
                    var copyForTechnicalAnalysis = analysisResult.RootNode.DeepCopy();
                    var copyForFunctionalAnalysis = analysisResult.RootNode.DeepCopy();
                    var copyForTechnicalIssuesAnalysis = analysisResult.RootNode.DeepCopy();

                    var technicalDocumentationTask = _nodeUtility.UpdateDocumentation(copyForTechnicalAnalysis, false);
                    var functionalDocumentationTask = _nodeUtility.UpdateDocumentation(copyForFunctionalAnalysis, true);

                    await Task.WhenAll(technicalDocumentationTask, functionalDocumentationTask);
                    var technicalIssuesAnalysisTask = _nodeUtility.UpdateIssues(copyForTechnicalIssuesAnalysis);
                    await technicalIssuesAnalysisTask;
                    nodes.Add(analysisResult.RootNode);

                    string rawTechnicalFileName = $"Node_Technincaldump_{tmestamp}_{item.Name}.json";
                    string rawFunctionalFileName = $"Node_Functionaldump_{tmestamp}_{item.Name}.json";

                    string functionalAnalysisFileName = $"Node_functionalAnalysisFileName_{tmestamp}_{item.Name}.md";
                    string technicalAnalysisFileName = $"Node_technicalAnalysis_{tmestamp}_{item.Name}.md";

                    string functionalSummaryFileName = $"Node_functionalSummary_{tmestamp}_{item.Name}.md";
                    string technicalIssuesFileName = $"Node_TechnicalIssues_{tmestamp}_{item.Name}.md";

                    string rawTechnicalDumpFilePath = Path.Combine(dumpDirectory, rawTechnicalFileName);
                    string rawFunctionalDumpFilePath = Path.Combine(dumpDirectory, rawFunctionalFileName);
                    string functionalAnalysisPath = Path.Combine(dumpDirectory, functionalAnalysisFileName);
                    string technicalAnalysisPath = Path.Combine(dumpDirectory, technicalAnalysisFileName);
                    string functionalSummaryPath = Path.Combine(dumpDirectory, functionalSummaryFileName);
                    string technicalIssuesPath = Path.Combine(dumpDirectory, technicalIssuesFileName);
                    try
                    {
                        // Dump the root node which contains current state and LLMGeneratedSummary (if any was set)
                        NodeUtility.DumpNodeToJson(copyForTechnicalAnalysis, rawTechnicalDumpFilePath);
                        NodeUtility.DumpNodeToJson(copyForFunctionalAnalysis, rawFunctionalDumpFilePath);
                    }
                    catch (Exception e1)
                    {
                        Console.WriteLine(e1);
                    }
                    try
                    {

                        using (StreamWriter writer = new(technicalAnalysisPath))
                        {
                            writer.WriteLine("# Crash Dump technical Analysis");
                            writer.WriteLine($"*Generated on: {DateTime.Now}*");
                            writer.WriteLine();
                            NodeFormatter.PrintHierarchy(copyForTechnicalAnalysis, "", writer);
                        }
                    }
                    catch (Exception e1)
                    {
                        Console.WriteLine(e1);
                    }
                    try
                    {

                        using (StreamWriter writer = new(functionalAnalysisPath))
                        {
                            writer.WriteLine("# Crash Dump functional Analysis");
                            writer.WriteLine($"*Generated on: {DateTime.Now}*");
                            writer.WriteLine();
                            NodeFormatter.PrintHierarchy(copyForFunctionalAnalysis, "", writer);
                        }
                        Console.WriteLine($"Successfully created analysis file at: {functionalAnalysisPath}");
                    }
                    catch (Exception e1)
                    {
                        Console.WriteLine(e1);
                    }

                    try
                    {
                        using (StreamWriter writer = new(technicalIssuesPath))
                        {
                            writer.WriteLine("# Crash Dump technical Issues");
                            writer.WriteLine($"*Generated on: {DateTime.Now}*");
                            writer.WriteLine();
                            NodeFormatter.PrintHierarchy(copyForTechnicalIssuesAnalysis, "", writer);
                        }
                        Console.WriteLine($"Successfully created technical issues file at: {technicalIssuesPath}");
                    }
                    catch (Exception e1)
                    {
                        Console.WriteLine(e1);
                    }
                    //try
                    //{

                    //    var functionalSummary = await _nodeUtility.GenerateFunctionalSummary(functionalAnalysisPath);
                    //    using (StreamWriter writer = new(functionalSummaryPath))
                    //    {
                    //        writer.WriteLine(functionalSummary);
                    //    }
                    //    Console.WriteLine($"Successfully created summary file at: {functionalSummaryPath}");
                    //}
                    //catch (Exception e1)
                    //{
                    //    Console.WriteLine(e1);
                    //}
                }
                catch (Exception dumpEx)
                {
                    _logger.LogError("Failed to dump node data to JSON after analysis crash.", dumpEx);
                }

            }
            return nodes;
        }
    }
}
