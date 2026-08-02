// LLM/Clients/ClaudeClient.cs
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using SolutionAnalyzer.Interfaces;
using SolutionAnalyzer.LLM.Interfaces;
using SolutionAnalyzer.Models;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace SolutionAnalyzer.LLM.Clients;

public class ClaudeClient : LlmClientBase, ILLMClient
{
    public ClaudeClient(string apiKey, bool shouldMakeLLMCall = true, ILogger<ClaudeClient> logger = null, IPromptService promptService = null, ICacheService cacheService = null)
        : base(apiKey, shouldMakeLLMCall, logger, promptService,cacheService)
    {
        _httpClient.DefaultRequestHeaders.Add("x-api-key", _apiKey);
        _httpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
    }

    protected override async Task<string> CallSpecificLlmApiAsync(string prompt, float temperature)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var requestBody = new
        {
            model = "claude-3-sonnet-20240229",
            messages = new[]
           {
                new { role = "user", content = prompt }
            },
            max_tokens = 1000,
            temperature = temperature
        };

        return await RetryPolicy.ExecuteWithRetryAsync(operation: async () =>
        {
            var response = await _httpClient.PostAsync(
                "https://api.anthropic.com/v1/messages",
                new StringContent(JsonConvert.SerializeObject(requestBody), Encoding.UTF8, "application/json"),
                cts.Token
            );

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException($"Claude API request failed: {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
            }

            var content = await response.Content.ReadAsStringAsync();
            ValidateApiResponse(content);
            return content;
        });
    }

    private void ValidateApiResponse(string response)
    {
        if (string.IsNullOrEmpty(response))
            throw new InvalidOperationException("Empty API response from Claude");

        try
        {
            var responseObj = JsonConvert.DeserializeObject<dynamic>(response);
            if (responseObj == null || responseObj.content == null || responseObj.content.Count == 0 || responseObj.content[0].text == null)
            {
                throw new InvalidOperationException("Invalid or incomplete JSON response from Claude API: Missing content or text.");
            }
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"Invalid JSON response from Claude API: {ex.Message}", ex);
        }
    }

    private string ParseResponse(string response)
    {
        var responseObj = JsonConvert.DeserializeObject<dynamic>(response);
        return responseObj.content[0].text.ToString() ?? "No text was generated.";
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

    public override async Task<string> GenerateFunctionalSummary(string fiePath)
    {

        var prompt = await _promptService.GetFunctionalAnalysisSummarizationPrompt(fiePath);

        var analysisResult = await ExecuteLlmRequestAsync(prompt, "NodeDocumentation", 0.7F);

        return analysisResult;
    }

    public override async Task<string> GenerateTechnicalIssues(Node node)
    {
        var prompt = _promptService.GetTechnicalIssuesPrompt(node);

        var analysisResult = await ExecuteLlmRequestAsync(prompt, "NodeDocumentation", 0.3F);

        return analysisResult;
    }
}