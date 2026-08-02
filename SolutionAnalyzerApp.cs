using Microsoft.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using SolutionAnalyzer.Interfaces;
using SolutionAnalyzer.LLM;
using SolutionAnalyzer.Services;
using SolutionAnalyzer.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer
{
    public record AnalyzerArguments(
        string SolutionPath,
        string ProjectNameOrPropertyContainer,
        string ClassName,
        bool IsProperty,
        string MethodOrPropertyName,
        string LlmType,
        string ApiKey,
        string HardcodedValues
    );
    public class SolutionAnalyzerApp(Orchestrator orchestrator, IDocumentationGenerator documentationGenerator) : ISolutionAnalyzerApp
    {
        public (bool _isServiceProviderSet,ServiceProvider _serviceProvider) ServiceContiner { get; private set; }
        private List<AnalyzerArguments> _args;
        private Orchestrator _orchestrator = orchestrator;
        private IDocumentationGenerator _documentationGenerator = documentationGenerator;
        public static List<(List<string> symbolNames, object context)> CollectedContexts { get; } = [];
        public static List<(string sourceCode, object context)> CollectedMethodContexts { get; } = [];
        
        public void SetServiceProvider(ServiceProvider serviceProvider)
        {
            ArgumentNullException.ThrowIfNull(serviceProvider);

            ServiceContiner = (true, serviceProvider);
        }
        public async Task RunAsync(string[] rawArgs)
        {
            try
            {
                if (!ServiceContiner._isServiceProviderSet)
                {
                    throw new InvalidOperationException("Set service provider first.");
                }
                var argumentProvider = new ArgumentProvider();
                var runListArgs = argumentProvider.BuildRunListArgs(rawArgs);

                if (!argumentProvider.ValidateArguments(rawArgs))
                {
                    argumentProvider.ShowUsage();
                    return;
                }

                _args = argumentProvider.ParseArguments(runListArgs);
                await AnalyzeAsync();
            }
            catch (Exception ex)
            {
                Log.Error(ex, "An error occurred during analysis.");
            }
            finally
            {
                Log.CloseAndFlush();
            }
        }


        private async Task AnalyzeAsync()
        {
            foreach (var _arg in _args)
            {
                try
                {
                    if (_arg.IsProperty)
                    {
                        await _orchestrator.AnalyzeReferenceAsync(
                            _arg.ProjectNameOrPropertyContainer,
                            _arg.ClassName,
                            _arg.MethodOrPropertyName
                        );
                    }
                    else
                    {
                        var nodes = await _orchestrator.AnalyzeMethodAsync(
                            _arg.ProjectNameOrPropertyContainer,
                            _arg.ClassName,
                            _arg.MethodOrPropertyName
                        );

                        foreach (var node in nodes)
                        {
                            await node.TraverseAsync(n => Console.WriteLine($"Visiting Node:{n.MethodInfo?.FullyQualifiedName}--{n.Level}"));
                        }
                    }
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Error during method or property analysis");
                }
                finally
                {
                    if (_arg.IsProperty)
                    {
                        if (CollectedContexts.Count > 0)
                            await _documentationGenerator.GenerateSummary(CollectedContexts, new { _arg.ProjectNameOrPropertyContainer, _arg.ClassName, _arg.MethodOrPropertyName, _arg.HardcodedValues });
                        CollectedContexts.Clear();
                    }
                    else
                    {
                        if (CollectedMethodContexts.Count > 0)
                            await _documentationGenerator.GenerateMethodSummary(CollectedMethodContexts, new { _arg.ProjectNameOrPropertyContainer, _arg.ClassName, _arg.MethodOrPropertyName, _arg.HardcodedValues });
                        CollectedMethodContexts.Clear();
                    }
                }
            }
        }
    }
}
