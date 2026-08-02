// Services/DocumentationGenerator.cs
using Newtonsoft.Json;
using SolutionAnalyzer.Interfaces;
using SolutionAnalyzer.LLM.Interfaces;
using SolutionAnalyzer.Models;
using SolutionAnalyzer.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Services;

public class DocumentationGenerator: IDocumentationGenerator
{
    private readonly CacheService _cacheService;
    private readonly ILLMClient _llmClient;
    private List<string> exclusions;

    public DocumentationGenerator(ICacheService cacheService, ILLMClient llmClient)
    {
        _cacheService = (CacheService)cacheService;
        _llmClient = llmClient;
        Exclusions =
        [
            "Optym.RMX.Engine.DataContext",
            "ISDN.RST.Engine.EngineStatistics",
            "ISDN.RST.Application.Common",
            "ISDN.RST.Common.Utilities",
            "ISDN.RST.Engine.Utilities",
            "ISDN.RST.Engine.CLR.Functions.TrainAttribute",
            "ISDN.RST.Engine.RoutingEngine.MeetAndPassModule.NetoLite",
            "ISDN.RST.Engine.Managers.WritingEngineManager.Save",
            "log",
            "test"
        ];
    }

    private List<string> Exclusions { get => exclusions; set => exclusions = value; }

    public async Task<DocumentationResult> GenerateDocumentationAsync(MethodInfo methodInfo)
    {
        var methodKey = methodInfo.FullyQualifiedName;

        if (_cacheService.HasDocumentation(methodKey))
        {
            return _cacheService.GetDocumentation(methodKey);
        }

        if (Exclusions.Any(x => methodInfo.FullyQualifiedName.StartsWith(x)))
        {
            var excludedDoc = new DocumentationResult
            {
                MethodFullName = methodInfo.FullyQualifiedName,
                Purpose = "Excluded from documentation generation",
                ParameterDescriptions = new Dictionary<string, string>(),
                ReturnValueDescription = "Excluded from documentation generation",
                ContextAndInteractions = "",
                GeneratedAt = DateTime.UtcNow,
                MethodInfo = methodInfo
            };
            _cacheService.StoreExclusionDocumentation(methodKey, excludedDoc);

            return excludedDoc;
        }
        else
        {
            var context = new
            {
                methodInfo.ClassName,
                methodInfo.Namespace,
                Parameters = methodInfo.Parameters.Select(p => new { p.Name, p.Type }),
                methodInfo.ReturnType,
                methodInfo.FullyQualifiedName
            };
            var llmResponse = await _llmClient.GenerateDocumentation(methodInfo.SourceCode, context);
            var documentation = ParseLLMResponse(llmResponse, methodInfo);
            documentation.MethodInfo = methodInfo;
            _cacheService.StoreDocumentation(methodKey, documentation);
            return documentation;
        }
    }

    public async Task<DocumentationResult> GenerateSymbolDocumentationAsync(MethodInfo methodInfo)
    {
        var methodKey = methodInfo.FullyQualifiedName;

        if (_cacheService.HasDocumentation(methodKey))
        {
            return _cacheService.GetDocumentation(methodKey);
        }

        if (Exclusions.Any(x => methodInfo.FullyQualifiedName.StartsWith(x)))
        {
            var excludedDoc = new DocumentationResult
            {
                MethodFullName = methodInfo.FullyQualifiedName,
                Purpose = "Excluded from documentation generation",
                ParameterDescriptions = new Dictionary<string, string>(),
                ReturnValueDescription = "Excluded from documentation generation",
                ContextAndInteractions = "",
                GeneratedAt = DateTime.UtcNow,
                MethodInfo = methodInfo
            };
            _cacheService.StoreExclusionDocumentation(methodKey, excludedDoc);

            return excludedDoc;
        }
        else
        {
            var context = new
            {
                methodInfo.ClassName,
                methodInfo.Namespace,
                Parameters = methodInfo.Parameters.Select(p => new { p.Name, p.Type }),
                methodInfo.ReturnType,
                methodInfo.FullyQualifiedName,
                SourcerCode = methodInfo.SourceCode
            };
            var llmResponse = await _llmClient.GenerateSymbolDocumentation(methodInfo.PropertiesInFocus.Select(x => x.Name).ToList(), context);
            var documentation = ParseLLMResponse(llmResponse, methodInfo);
            documentation.MethodInfo = methodInfo;
            _cacheService.StoreDocumentation(methodKey, documentation);
            return documentation;
        }
    }
    public async Task<string> GenerateSummary(object context)
    {

        var cacheData = GetCacheData();
        var llmResponse = await _llmClient.GenerateSummary(cacheData, context);
        return llmResponse;
    }
    public async Task<string> GenerateSummary(List<(List<string> symbolNames, object context)> collectedContexts, object context)
    {

        var llmResponse = await _llmClient.GenerateSummary(collectedContexts, context);
        return llmResponse;
    }

    public async Task<string> GenerateMethodSummary(List<(string sourceCode, object context)> collectedContexts, object context)
    {

        var llmResponse = await _llmClient.GenerateMethodSummary(collectedContexts, context);
        return llmResponse;
    }

    //public async Task<PropertyDocumentationResult> GenerateDocumentationAsync(PropertyInformationInfo symbolInfo)
    //{
    //    var symbolKey = symbolInfo.FullyQualifiedName;

    //    if (_cacheService.HasDocumentation(symbolKey))
    //    {
    //        return _cacheService.GetPropertyDocumentation(symbolKey);
    //    }

    //    if (Exclusions.Any(x => symbolInfo.FullyQualifiedName.StartsWith(x)))
    //    {
    //        return new PropertyDocumentationResult
    //        {
    //            PropertyFullName = symbolInfo.FullyQualifiedName,
    //            Purpose = "Excluded from documentation generation",
    //            ContextAndInteractions = "",
    //            GeneratedAt = DateTime.UtcNow,
    //            PropertyInfo = symbolInfo
    //        };
    //    }
    //    else
    //    {
    //        var context = new
    //        {
    //            symbolInfo.ClassName,
    //            symbolInfo.Namespace,
    //            symbolInfo.ReturnType,
    //            symbolInfo.FullyQualifiedName
    //        };
    //        var llmResponse = await _llmClient.GenerateDocumentation(symbolInfo.SourceCode, context);
    //        var documentation = ParseLLMResponse(llmResponse, symbolInfo);
    //        documentation.PropertyInfo = symbolInfo;
    //        _cacheService.StoreDocumentation(symbolKey, documentation);
    //        return documentation;
    //    }
    //}

    private List<string> GetCacheData()
    {
        var lines = new List<string>();
        _cacheService.DocumentationCache.Values.ToList().ForEach(x =>
       {
           lines.Add("------------*******************-----------------");
           lines.Add(x.MethodFullName);
           lines.Add(x.Purpose);
           lines.Add(x.ContextAndInteractions);

       });
        return lines;
    }


    // Services/DocumentationGenerator.cs - Update ParseLLMResponse method
    public DocumentationResult ParseLLMResponse(string llmResponse, MethodInfo methodInfo)
    {
        try
        {
            var structuredResponse = new DocumentationResult
            {
                MethodFullName = methodInfo.FullyQualifiedName,
                Purpose = llmResponse,
                ParameterDescriptions = methodInfo.Parameters.ToDictionary(p => p.Name, p => p.Type),
                ReturnValueDescription = methodInfo.ReturnType,
                GeneratedAt = DateTime.UtcNow

            };

            structuredResponse.GeneratedAt = DateTime.UtcNow;
            structuredResponse.MethodFullName = methodInfo.FullyQualifiedName;
            return structuredResponse;
        }
        catch (JsonException)
        {
            return new DocumentationResult
            {
                MethodFullName = methodInfo.FullyQualifiedName,
                Purpose = llmResponse,
                ParameterDescriptions = new Dictionary<string, string>(),
                ReturnValueDescription = "Failed to parse structured response",
                ContextAndInteractions = "",
                GeneratedAt = DateTime.UtcNow
            };
        }
    }
    public DocumentationResult ParseLLMResponse(string llmResponse, MethodInfoLight methodInfo)
    {
        try
        {if(methodInfo == null)
            {
                return null;
            }
            var structuredResponse = new DocumentationResult
            {
                MethodFullName = methodInfo.FullyQualifiedName,
                Purpose = llmResponse,
                ParameterDescriptions = methodInfo.Parameters.ToDictionary(p => p.Name, p => p.Type),
                ReturnValueDescription = methodInfo.ReturnType,
                GeneratedAt = DateTime.UtcNow

            };

            structuredResponse.GeneratedAt = DateTime.UtcNow;
            structuredResponse.MethodFullName = methodInfo.FullyQualifiedName;
            return structuredResponse;
        }
        catch (JsonException)
        {
            return new DocumentationResult
            {
                MethodFullName = methodInfo.FullyQualifiedName,
                Purpose = llmResponse,
                ParameterDescriptions = new Dictionary<string, string>(),
                ReturnValueDescription = "Failed to parse structured response",
                ContextAndInteractions = "",
                GeneratedAt = DateTime.UtcNow
            };
        }
    }
    private PropertyDocumentationResult ParseLLMResponse(string llmResponse, PropertyInformationInfo symbolInfo)
    {
        try
        {
            var structuredResponse = new PropertyDocumentationResult
            {
                PropertyFullName = symbolInfo.FullyQualifiedName,
                Purpose = llmResponse,
                GeneratedAt = DateTime.UtcNow

            };

            structuredResponse.GeneratedAt = DateTime.UtcNow;
            structuredResponse.PropertyFullName = symbolInfo.FullyQualifiedName;
            return structuredResponse;
        }
        catch (JsonException)
        {
            return new PropertyDocumentationResult
            {
                PropertyFullName = symbolInfo.FullyQualifiedName,
                Purpose = llmResponse,
                ContextAndInteractions = "",
                GeneratedAt = DateTime.UtcNow
            };
        }
    }

}
