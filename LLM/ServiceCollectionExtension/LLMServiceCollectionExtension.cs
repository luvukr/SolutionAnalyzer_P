using Microsoft.Extensions.DependencyInjection;
using SolutionAnalyzer.LLM.Clients;
using SolutionAnalyzer.LLM.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SolutionAnalyzer.Interfaces; 

namespace SolutionAnalyzer.LLM.ServiceCollectionExtension
{
    public static class LLMServiceCollectionExtension
    {
        public static IServiceCollection AddLLMClient(
        this IServiceCollection services,
        string clientType,
        string apiKey,
        bool shouldMakeCallToLLM = true)
        {
            // Register PromptService as a singleton
            services.AddSingleton<IPromptService, PromptService>();

            // Register the correct ILLMClient implementation based on clientType
            services.AddSingleton<ILLMClient>(provider =>
            {
                var loggerFactory = provider.GetRequiredService<ILoggerFactory>();
                var promptService = provider.GetRequiredService<IPromptService>(); // Resolve PromptService
                var cacheService = provider.GetRequiredService<ICacheService>(); // Resolve ICacheService

                switch (clientType.ToLower())
                {
                    case "claude":
                        return new ClaudeClient(apiKey, shouldMakeCallToLLM, loggerFactory.CreateLogger<ClaudeClient>(), promptService, cacheService);
                    case "openai":
                        return new OpenAIClient(apiKey, shouldMakeCallToLLM, loggerFactory.CreateLogger<OpenAIClient>(), promptService, cacheService);
                    case "deepseek":
                        return new DeepSeekClient(apiKey, shouldMakeCallToLLM, loggerFactory.CreateLogger<DeepSeekClient>(), promptService, cacheService);
                    case "gemini":
                        return new GeminiClient(apiKey, shouldMakeCallToLLM, loggerFactory.CreateLogger<GeminiClient>(), promptService, cacheService);
                    default:
                        throw new ArgumentException($"Unsupported LLM client type: {clientType}");
                }
            });

            return services;
        }
    }
}