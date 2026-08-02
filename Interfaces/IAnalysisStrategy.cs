using SolutionAnalyzer.Models;
using SolutionAnalyzer.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Interfaces
{
    // Strategy pattern for different method types
    public interface IAnalysisStrategy
    {
        Task ProcessAsync(Node node, ProcessingContext context, CancellationToken cancellationToken);
    }
}
