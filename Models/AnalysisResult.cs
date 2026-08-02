using Microsoft.CodeAnalysis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Models
{
    public class AnalysisResult
    {
        public bool IsSuccess { get; init; }
        public Node RootNode { get; init; }
        public List<AnalysisError> Errors { get; init; } = new();
        public AnalysisMetrics Metrics { get; init; }

        public static AnalysisResult Success(Node rootNode, AnalysisMetrics metrics = null) =>
            new() { IsSuccess = true, RootNode = rootNode, Metrics = metrics ?? new() };

        public static AnalysisResult Failure(params AnalysisError[] errors) =>
            new() { IsSuccess = false, Errors = errors.ToList() };

        public static AnalysisResult Skipped(IMethodSymbol method) =>
            new()
            {
                IsSuccess = true,
                RootNode = new Node(0, null, method)
            };
    }

}
