// Services/CacheService.cs
using Microsoft.Extensions.Caching.Memory;
using SolutionAnalyzer.Interfaces;
using SolutionAnalyzer.Models;
using System;
using System.Collections.Generic;
using System.Reflection.Metadata;

namespace SolutionAnalyzer.Services;

public class CacheService : ICacheService
{
    private readonly IMemoryCache _cache;
    private readonly MemoryCacheEntryOptions _cacheOptions;

    public IDictionary<string, DocumentationResult> DocumentationCache { get; set; } = new Dictionary<string, DocumentationResult>();
    public IDictionary<string, DocumentationResult> ExclusionDocumentationCache { get; set; } = new Dictionary<string, DocumentationResult>();

    public IDictionary<string, PropertyDocumentationResult> PropertyDocumentationCache { get; set; } = new Dictionary<string, PropertyDocumentationResult>();
    public IDictionary<string, PropertyDocumentationResult> ExclusionPropertyDocumentationCache { get; set; } = new Dictionary<string, PropertyDocumentationResult>();

    public CacheService()
    {
        _cache = new MemoryCache(new MemoryCacheOptions());
        _cacheOptions = new MemoryCacheEntryOptions()
            .SetSlidingExpiration(TimeSpan.FromHours(150));
    }

    public DocumentationResult GetDocumentation(string methodKey)
    {
        return _cache.Get<DocumentationResult>(methodKey);
    }

    public void StoreDocumentation(string methodKey, DocumentationResult documentation)
    {
        _cache.Set(methodKey, documentation, _cacheOptions);
        DocumentationCache.TryAdd(methodKey, documentation);
    }

    public bool HasDocumentation(string methodKey)
    {
        return _cache.TryGetValue(methodKey, out _);
    }

    public void StoreExclusionDocumentation(string methodKey, DocumentationResult documentation)
    {
        _cache.Set(methodKey, documentation, _cacheOptions);
        ExclusionDocumentationCache.TryAdd(methodKey, documentation);
    }

    PropertyDocumentationResult ICacheService.GetPropertyDocumentation(string propertyKey)
    {
        return _cache.Get<PropertyDocumentationResult>(propertyKey);
    }

    void ICacheService.StorePropertyDocumentation(string propertyKey, PropertyDocumentationResult documentation)
    {
        _cache.Set(propertyKey, documentation, _cacheOptions);
        PropertyDocumentationCache.TryAdd(propertyKey, documentation);
    }

    void ICacheService.StoreExclusionPropertyDocumentation(string propertyKey, PropertyDocumentationResult documentation)
    {
        _cache.Set(propertyKey, documentation, _cacheOptions);
        ExclusionPropertyDocumentationCache.TryAdd(propertyKey, documentation);
    }

    bool ICacheService.HasPropertyDocumentation(string propertyKey)
    {
        return _cache.TryGetValue(propertyKey, out _);
    }

    public bool IsProcessed(string signature)
    {
        return _cache.TryGetValue(signature, out _);
    }
    public void MarkAsProcessed(string signature)
    {
        _cache.Set(signature, true, _cacheOptions);
    }
    public void Clear()
    {
        _cache.Dispose();
        DocumentationCache.Clear();
        ExclusionDocumentationCache.Clear();
        PropertyDocumentationCache.Clear();
        ExclusionPropertyDocumentationCache.Clear();
    }

    // --- New Methods for LLM Response Caching ---
    public string GetLlmResponse(string promptHash)
    {
        return _cache.Get<string>(promptHash);
    }

    public void StoreLlmResponse(string promptHash, string response)
    {
        // Use a shorter sliding expiration for LLM responses if they might become stale faster
        // or consume too much memory if not actively used.
        var llmCacheOptions = new MemoryCacheEntryOptions()
            .SetSlidingExpiration(TimeSpan.FromHours(24)); // Example: Cache for 24 hours

        _cache.Set(promptHash, response, llmCacheOptions);
    }

    public bool HasLlmResponse(string promptHash)
    {
        return _cache.TryGetValue(promptHash, out _);
    }

    public string GetLlmResponseForMethod(string methodSignature)
    {
        return _cache.Get<string>("ms:"+methodSignature);
    }

    public void StoreLlmResponseForMethod(string methodSignature, string response)
    {
        // Use a shorter sliding expiration for LLM responses if they might become stale faster
        // or consume too much memory if not actively used.
        var llmCacheOptions = new MemoryCacheEntryOptions()
            .SetSlidingExpiration(TimeSpan.FromHours(24)); // Example: Cache for 24 hours

        _cache.Set("ms:" + methodSignature, response, llmCacheOptions);
    }

    public bool HasLlmResponseForMethod(string methodSignature)
    {
        return _cache.TryGetValue("ms:" + methodSignature, out _);
    }

}