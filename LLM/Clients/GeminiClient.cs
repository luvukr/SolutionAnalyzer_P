using Microsoft.Extensions.Logging;
using SolutionAnalyzer.Interfaces;
using SolutionAnalyzer.LLM.Interfaces;
using SolutionAnalyzer.Models;
using SolutionAnalyzer.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace SolutionAnalyzer.LLM.Clients
{
    internal class GeminiClient : LlmClientBase, ILLMClient
    {
        public GeminiClient(string apiKey, bool shouldMakeCallToLLM = true, ILogger<GeminiClient> logger = null, IPromptService promptService = null, ICacheService cacheService = null)
            : base(apiKey, shouldMakeCallToLLM, logger, promptService, cacheService)
        {
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        }

        protected override async Task<string> CallSpecificLlmApiAsync(string prompt, float temperature)
        {
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.0-flash:generateContent?key={_apiKey}";

            using var client = new HttpClient();

            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new { text = prompt }
                        }
                    }
                },
                generationConfig = new
                {
                    temperature = temperature
                }
            };

            var jsonContent = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(url, content);
            var responseString = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException($"Gemini API call failed with status code {response.StatusCode}: {responseString}");
            }

            using var jsonDoc = JsonDocument.Parse(responseString);
            var candidates = jsonDoc.RootElement.GetProperty("candidates");
            if (candidates.ValueKind == JsonValueKind.Array && candidates.GetArrayLength() > 0)
            {
                var firstCandidate = candidates[0];
                if (firstCandidate.TryGetProperty("content", out System.Text.Json.JsonElement contentElement))
                {
                    if (contentElement.TryGetProperty("parts", out System.Text.Json.JsonElement parts) && parts.ValueKind == System.Text.Json.JsonValueKind.Array && parts.GetArrayLength() > 0)
                    {
                        var firstPart = parts[0];
                        if (firstPart.TryGetProperty("text", out System.Text.Json.JsonElement textElement))
                        {
                            return textElement.GetString() ?? "No text was generated.";
                        }
                    }
                }
            }
            return "Gemini API response did not contain expected text content.";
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
            var prompt = _promptService.GetBusinessSummarizationPrompt(llmResponses, context);
            return await ExecuteLlmRequestAsync(prompt, "Summary");
        }

        public override async Task<string> GenerateSummary(List<(List<string> symbolNames, object context)> collectedContexts, object context)
        {
            var prompt = _promptService.GetDeveloperTechnicalPrompt(collectedContexts, context);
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