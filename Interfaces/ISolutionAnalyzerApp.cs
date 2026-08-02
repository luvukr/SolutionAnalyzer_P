using Microsoft.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Interfaces
{
    public interface ISolutionAnalyzerApp
    {
        void SetServiceProvider(ServiceProvider serviceProvider);
        Task RunAsync(string[] rawArgs);
    }
}
