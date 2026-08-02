using Microsoft.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using SolutionAnalyzer.Interfaces;
using SolutionAnalyzer.Services;
using SolutionAnalyzer.Services.Strategies;
using SolutionAnalyzer.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.DIContainer
{
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Adds all necessary services to the service collection.
        /// </summary>
        public static IServiceCollection AddSolutionAnalyzerServices(this IServiceCollection services)
        {
            services.AddLogging();

            // Register the strategies
            services.AddTransient<ConcreteMethodAnalysisStrategy>();
            services.AddTransient<AbstractMethodAnalysisStrategy>();
            services.AddSingleton<SolutionLoader>();
            // Register the existing refactored services
            services.AddSingleton<IAnalysisStrategyFactory, AnalysisStrategyFactory>();
            services.AddSingleton<ICallChainAnalyzer, CallChainAnalyzer>();
            //services.AddSingleton<IMethodProcessor, MethodProcessor>();
            // Add all required services here
            services.AddSingleton<ICacheService, CacheService>();
            services.AddSingleton<IDocumentationGenerator, DocumentationGenerator>();
            services.AddSingleton<IOrchestratorLogger, ConsoleOrchestratorLogger>();
            services.AddSingleton<IDocumentationService, DocumentationService>();
            services.AddSingleton<ICompilationProvider,CompilationProvider>();
            services.AddScoped<IAnalysisStrategyFactory, AnalysisStrategyFactory>();
            services.AddSingleton<IMethodSkipEvaluator, MethodSkipEvaluator>();
            services.AddSingleton<IMethodProcessor, MethodProcessor>();
            services.AddTransient<NodeUtility>();
            services.AddTransient<Orchestrator>();
            services.AddSingleton<IReferenceSkipEvaluator, DefaultReferenceSkipEvaluator>(provider =>
                new DefaultReferenceSkipEvaluator(
                    [],
                    []
                ));
            // Add any other necessary services
            return services;
        }

        public static IServiceCollection InjectSolution(this IServiceCollection services, Solution solution)
        {
            return services.AddSingleton<ISolutionProvider>(new SolutionProvider(solution));

        }
    }
}
