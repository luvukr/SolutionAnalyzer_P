// Services/ICacheService.cs
using Microsoft.Extensions.Caching.Memory;
using SolutionAnalyzer.Models;
using System;

namespace SolutionAnalyzer.Interfaces;

public interface ICacheService : IAnalysisCache
{
    DocumentationResult GetDocumentation(string methodKey);
    PropertyDocumentationResult GetPropertyDocumentation(string propertyKey);
    string GetLlmResponse(string promptHash); // Added for LLM response caching

    void StoreDocumentation(string methodKey, DocumentationResult documentation);
    void StoreExclusionDocumentation(string methodKey, DocumentationResult documentation);
    void StorePropertyDocumentation(string propertyKey, PropertyDocumentationResult documentation);
    void StoreExclusionPropertyDocumentation(string propertyKey, PropertyDocumentationResult documentation);
    void StoreLlmResponse(string promptHash, string response); // Added for LLM response caching

    bool HasDocumentation(string methodKey);
    bool HasPropertyDocumentation(string propertyKey);
    bool HasLlmResponse(string promptHash); // Added for LLM response caching


    string GetLlmResponseForMethod(string methodSignature);

    void StoreLlmResponseForMethod(string methodSignature, string response);

    bool HasLlmResponseForMethod(string methodSignature);

}