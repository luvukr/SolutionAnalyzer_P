using SolutionAnalyzer.Interfaces;
using SolutionAnalyzer.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Utilities
{
    public class ConsoleOrchestratorLogger : IOrchestratorLogger
    {
        public void LogReferenceStart(DetailedReferenceLocation reference)
        {
            Console.WriteLine($"--- Start-{reference.ContainingMember.Name}---{reference.LineNumber} ---");
        }

        public void LogReferenceEnd(DetailedReferenceLocation reference)
        {
            Console.WriteLine($"--- End-{reference.ContainingMember.Name}---{reference.LineNumber} ---");
        }

        public void LogInfo(string message) => Console.WriteLine(message);

        public void LogError(string message, Exception ex = null)
        {
            Console.WriteLine($"ERROR: {message}");
            if (ex != null)
                Console.WriteLine(ex);
        }
    }

}
