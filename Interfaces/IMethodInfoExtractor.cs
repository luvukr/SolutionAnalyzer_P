using Microsoft.CodeAnalysis;
using SolutionAnalyzer.Models;
using SolutionAnalyzer.Services;
using SolutionAnalyzer.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Interfaces
{
    // Method info extractor interface
    public interface IMethodInfoExtractor
    {
        MethodInfoLight Extract(IMethodSymbol methodSymbol);
    }
}
