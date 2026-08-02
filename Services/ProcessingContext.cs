// File: SolutionAnalyzer-master - Copy/Services/ProcessingContext.cs
using Microsoft.CodeAnalysis;
using SolutionAnalyzer.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SolutionAnalyzer.Interfaces; // Add this if you decide to pass ICompilationProvider

namespace SolutionAnalyzer.Services
{
    // Processing context to pass around shared state
    public class ProcessingContext
    {
        public AnalysisConfiguration Configuration { get; }
        // --- START OF FIX: Change how Compilation is stored ---
        public Dictionary<ProjectId, Compilation> AllCompilations { get; } // Store all compilations
        // Or: public ICompilationProvider CompilationProvider { get; } // Store the provider if needed
        // --- END OF FIX ---
        public AnalysisMetrics Metrics { get; }
        public List<AnalysisError> Errors { get; } = new();

        // --- START OF FIX: Update constructor signature ---
        public ProcessingContext(AnalysisConfiguration configuration, Dictionary<ProjectId, Compilation> allCompilations, AnalysisMetrics metrics)
        {
            Configuration = configuration;
            AllCompilations = allCompilations; // Assign all compilations
            Metrics = metrics;
        }
        // Or: public ProcessingContext(AnalysisConfiguration configuration, ICompilationProvider compilationProvider, AnalysisMetrics metrics)
        // { Configuration = configuration; CompilationProvider = compilationProvider; Metrics = metrics; }
        // --- END OF FIX ---

        public void AddError(AnalysisError error) => Errors.Add(error);
    }
}