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
    // Separated method processing logic
    public interface IMethodProcessor
    {
        Task ProcessAsync(Node node, ProcessingContext context, CancellationToken cancellationToken);
    }
}
