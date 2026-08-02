using Azure.AI.OpenAI;
using Azure.Identity;
using Newtonsoft.Json;
using OpenAI.Chat;
using SolutionAnalyzer.LLM.Interfaces;
using SolutionAnalyzer.Models;
using SolutionAnalyzer.Utilities;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SolutionAnalyzer.Interfaces;

namespace SolutionAnalyzer.LLM.Clients
{
    public class OpenAIClient : LlmClientBase, ILLMClient
    {
        public OpenAIClient(string apiKey, bool shouldMakeLLMCall = true, ILogger<OpenAIClient> logger = null, IPromptService promptService = null, ICacheService cacheService = null)
            : base(apiKey, shouldMakeLLMCall, logger, promptService, cacheService)
        {
        }

        protected override async Task<string> CallSpecificLlmApiAsync(string prompt, float temperature)
        {
            try
            {
                var azureClient = new AzureOpenAIClient(
                    new Uri("https://rail-open-ai-2.openai.azure.com"),
                    new System.ClientModel.ApiKeyCredential(_apiKey)
                );

                var chatClient = azureClient.GetChatClient("gpt-4o");
                var chatCompletionsOptions = new ChatCompletionOptions
                {
                    Temperature = temperature,
                };

                ChatCompletion completion = await chatClient.CompleteChatAsync(
                [
                    new UserChatMessage(prompt)
                ], chatCompletionsOptions);

                return completion.Content[0].Text ?? string.Empty;
            }
            catch (Exception e)
            {
                throw new Exception($"OpenAI API call failed: {e.Message}", e);
            }
        }

        public override async Task<string> GenerateDocumentation(string methodCode, object context)
        {
            var prompt = _promptService.GetDocumentationPrompt(methodCode, context);
            return await ExecuteLlmRequestAsync(prompt, "Documentation");
        }

        public override async Task<string> GenerateSymbolDocumentation(List<string> symbolNames, object context)
        {
            var prompt = _promptService.GetDeveloperPropertyUsagePrompt(string.Join(Environment.NewLine, symbolNames), context);
            return await ExecuteLlmRequestAsync(prompt, "SymbolDocumentation");
        }

        public override async Task<string> GenerateSummary(List<string> llmResponses, object context)
        {
            var prompt = _promptService.GetBusinessSummarizationPrompt(llmResponses, context); // Using GetBusinessSummarizationPrompt as discussed
            return await ExecuteLlmRequestAsync(prompt, "Summary");
        }

        public override async Task<string> GenerateSummary(List<(List<string> symbolNames, object context)> collectedContexts, object context)
        {
            var prompt = _promptService.GetDeveloperTechnicalPrompt(collectedContexts, context); // Using GetDeveloperTechnicalPrompt
            return await ExecuteLlmRequestAsync(prompt, "SummaryCollectedContexts", 0.3F);
        }

        public override async Task<string> GenerateMethodSummary(List<(string sourceCode, object context)> collectedMethodContexts, object sourceMethodContext)
        {
            var prompt = _promptService.GetMethodSummarizationPrompt(sourceMethodContext, collectedMethodContexts);
            return await ExecuteLlmRequestAsync(prompt, "MethodSummary", 0.3F);
        }

        public override async Task<string> GenerateDocumentation(Node node, List<string> summaryFromChildren, bool isFunctional = false)
        {
            var (_businessAnalysisPrompt, _technicalAnalysisPrompt) = _promptService.GetNodeAnalysisPrompt(node, summaryFromChildren);

            string result;
            if (isFunctional)
                result = await ExecuteLlmRequestAsync(_businessAnalysisPrompt, "NodeDocumentation", 0.7F);
            else
                result = await ExecuteLlmRequestAsync(_technicalAnalysisPrompt, "NodeDocumentation", 0.3F);
            string label = isFunctional ? "Functional" : "Technical";
            string finalSummary = $"{label} Analysis: " + Environment.NewLine + result;
            return finalSummary;
        }

        public override Task<string> GenerateFunctionalSummary(string fiePath)
        {
            throw new NotImplementedException();
        }
        public override async Task<string> GenerateTechnicalIssues(Node node)
        {
            var prompt = _promptService.GetTechnicalIssuesPrompt(node);

            var analysisResult = await ExecuteLlmRequestAsync(prompt, "NodeDocumentation", 0.3F);

            return analysisResult;
        }
    }
}