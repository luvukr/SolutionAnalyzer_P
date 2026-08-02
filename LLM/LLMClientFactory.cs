// LLM/LLMClientFactory.cs
using SolutionAnalyzer.LLM.Clients;
using SolutionAnalyzer.LLM.Interfaces;
using System;

namespace SolutionAnalyzer.LLM;

public class LLMClientFactory:ILLMClientFactory
{
    public  ILLMClient CreateClient(string clientType, string apiKey)
    {
        return clientType.ToLower() switch
        {
            "claude" => new ClaudeClient(apiKey),
            "openai" => new OpenAIClient(apiKey),
            "deepseek" => new DeepSeekClient(apiKey),
            "gemini" => new GeminiClient(apiKey),

            _ => throw new ArgumentException($"Unsupported LLM client type: {clientType}")
        };
    }
}