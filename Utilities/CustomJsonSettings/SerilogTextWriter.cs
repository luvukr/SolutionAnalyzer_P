using Serilog;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Utilities.CustomJsonSettings
{
    // Custom TextWriter to redirect Console.WriteLine to Serilog
    public class SerilogTextWriter : TextWriter
    {
        private readonly TextWriter _originalConsoleOut;

        private readonly ILogger _logger;

        public SerilogTextWriter(ILogger logger, TextWriter originalConsoleOut)
        {
            _logger = logger;
            _originalConsoleOut = originalConsoleOut;

        }

        public override void WriteLine(string value)
        {
            // Log to Serilog without causing recursion
            _logger.Information(value);
            _originalConsoleOut.WriteLine(value);  // Preserve original console behavior

            //// Write to the original console output
            ////Console.SetOut(new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true });
            //Console.WriteLine(value);
        }

        public override Encoding Encoding => Encoding.UTF8;
    }
}
