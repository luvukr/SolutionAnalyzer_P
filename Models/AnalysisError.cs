using SolutionAnalyzer.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Models
{
    public class AnalysisError
    {
        public string Message { get; init; }
        public Exception Exception { get; init; }
        public string MethodSignature { get; init; }
        public ErrorSeverity Severity { get; init; }
    }
}
