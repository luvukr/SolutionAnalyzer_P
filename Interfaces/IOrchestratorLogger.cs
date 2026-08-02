using SolutionAnalyzer.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Interfaces
{
    public interface IOrchestratorLogger
    {
        void LogReferenceStart(DetailedReferenceLocation reference);
        void LogReferenceEnd(DetailedReferenceLocation reference);
        void LogInfo(string message);
        void LogError(string message, Exception ex = null);
    }
}
