using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using SolutionAnalyzer.Interfaces;
using SolutionAnalyzer.LLM.Interfaces;
using SolutionAnalyzer.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace SolutionAnalyzer.LLM.Clients;

public class DeepSeekClient : LlmClientBase, ILLMClient
{
    public DeepSeekClient(string apiKey, bool shouldMakeLLMCall = true, ILogger<DeepSeekClient> logger = null, IPromptService promptService = null, ICacheService cacheService = null)
        : base(apiKey, shouldMakeLLMCall, logger, promptService, cacheService)
    {
        _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_apiKey}");
    }

    protected override async Task<string> CallSpecificLlmApiAsync(string prompt, float temperature)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(500));
        var requestBody = new
        {
            model = "deepseek-chat",
            messages = new[]
            {
                new { role = "user", content = prompt }
            },
            //max_tokens = 1000,
            temperature = temperature
        };

        string rawResponseContent = null;
        try
        {
        rawResponseContent = await RetryPolicy.ExecuteWithRetryAsync(async () =>
        {
            var response = await _httpClient.PostAsync(
                "https://api.deepseek.com/v1/chat/completions",
                new StringContent(JsonConvert.SerializeObject(requestBody), Encoding.UTF8, "application/json"),
                cts.Token
            );

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException($"DeepSeek API request failed: {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
            }

            var content = await response.Content.ReadAsStringAsync();
            ValidateApiResponse(content);
            return content;
        });


        }
        catch (Exception e)
        {

            Console.WriteLine(e); 
        }
        return ParseResponse(rawResponseContent);
    }

    private void ValidateApiResponse(string response)
    {
        if (string.IsNullOrEmpty(response))
            throw new InvalidOperationException("Empty API response from DeepSeek.");

        try
        {
            JsonConvert.DeserializeObject<dynamic>(response);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"Invalid JSON response from DeepSeek API: {ex.Message}", ex);
        }
    }

    private string ParseResponse(string response)
    {
        var responseObj = JsonConvert.DeserializeObject<dynamic>(response);
        return responseObj?.choices[0]?.message?.content?.ToString() ?? "No text was generated.";
    }

    public override async Task<string> GenerateDocumentation(string methodCode, object context)
    {
        // The CreatePrompt method was private in the original DeepSeekClient.
        // If its content is generic, it should be moved to PromptLibrary.
        // Assuming GetDocumentationPrompt from PromptService is now used for this.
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
        return await ExecuteLlmRequestAsync(prompt, "SummaryCollectedContexts");
    }

    public override async Task<string> GenerateMethodSummary(List<(string sourceCode, object context)> collectedMethodContexts, object sourceMethodContext)
    {
        var prompt = _promptService.GetMethodSummarizationPrompt(sourceMethodContext, collectedMethodContexts);
        return await ExecuteLlmRequestAsync(prompt, "MethodSummary");
    }

    //public override async Task<string> GenerateDocumentation(Node node, List<string> summaryFromChildren)
    //{
    //    var prompt = _promptService.GetNodeAnalysisPrompt(node, summaryFromChildren);
    //    var functionalTask = ExecuteLlmRequestAsync(prompt._businessAnalysisPrompt, "NodeDocumentation", 0.3F);
    //    var technicalTask = ExecuteLlmRequestAsync(prompt._technicalAnalysisPrompt, "NodeDocumentation", 0.3F);

    //    await Task.WhenAll(functionalTask, technicalTask);
    //    var finalSummary = "Functional Analysis: " + Environment.NewLine + functionalTask.Result + Environment.NewLine + "Technical Analysis: " + Environment.NewLine + technicalTask.Result;
    //    return finalSummary;
    //}


    public override async Task<string> GenerateDocumentation(Node node, List<string> summaryFromChildren, bool isFunctional=false)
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
        var prompt =  _promptService.GetTechnicalIssuesPrompt(node);

        var analysisResult = await ExecuteLlmRequestAsync(prompt, "NodeDocumentation", 0.3F);

        return analysisResult;
    }
}