using Serilog;
using SolutionAnalyzer.Interfaces;
using SolutionAnalyzer.Models;
using SolutionAnalyzer.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace SolutionAnalyzer
{
    /// <summary>
    /// Handles the organization and writing of documentation logs
    /// after analysis is complete.
    /// </summary>
    public class DocumentationService(ICacheService cacheService) : IDocumentationService
    {
        private readonly CacheService _cacheService = (CacheService)cacheService;
        private readonly string _baseDirectory = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "FileWiseLogs_" + DateTime.Now.ToString("yyyyMMdd_HHmmss")
            );

        /// <summary>
        /// Saves documentation logs by grouping them based on ClassName.
        /// </summary>
        public void SaveDocumentationByClassName()
        {
            var docsGroupedByClass = _cacheService.DocumentationCache.Values
                .GroupBy(doc => doc.MethodInfo.ClassName);

            foreach (var classGroup in docsGroupedByClass)
            {
                var className = classGroup.Key;
                var documentationLines = BuildDocumentationLines(classGroup);

                try
                {
                    var filePath = GetDocumentationFilePath(className);
                    WriteTextToFile(filePath, documentationLines);
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Error writing documentation for class {ClassName}", className);
                }
            }
        }

        /// <summary>
        /// Builds a list of formatted lines from the method-level documentation items.
        /// </summary>
        private List<string> BuildDocumentationLines(IEnumerable<DocumentationResult> docsForClass)
        {
            var lines = new List<string>();

            // Add a header for the class
            lines.Add($"This is a log file for class: {docsForClass.First().MethodInfo.ClassName}.");

            foreach (var doc in docsForClass)
            {
                lines.Add("----------------------------------------------");
                lines.Add($"Method: {doc.MethodInfo.MethodName}");
                lines.Add($"Purpose: {doc.Purpose}");
                lines.Add($"GeneratedAt: {doc.GeneratedAt}");
                lines.Add($"MethodInfo: {doc.MethodInfo}");
                lines.Add("----------------------------------------------");
            }

            return lines;
        }

        /// <summary>
        /// Generates a valid file path for the documentation output.
        /// </summary>
        private string GetDocumentationFilePath(string className)
        {
            if (!Directory.Exists(_baseDirectory))
            {
                Directory.CreateDirectory(_baseDirectory);
            }

            var fileName = $"{className}_log.txt";
            return Path.Combine(_baseDirectory, fileName);
        }

        /// <summary>
        /// Writes a list of strings to a text file.
        /// </summary>
        private void WriteTextToFile(string filePath, IEnumerable<string> lines)
        {
            File.WriteAllLines(filePath, lines);
            Log.Information("Documentation written successfully to {FilePath}", filePath);
        }
    }
}
