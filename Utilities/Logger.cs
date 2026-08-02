using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Utilities
{
   // Logging Implementation

// Utilities/Logger.cs
public static class Logger
    {
        private static readonly object _lock = new();
        private static readonly string _ts =  DateTime.Now.ToString("yyyyMMddHHmmss");

        public static void Log(string message, LogLevel level = LogLevel.Info)
        {
            //var logMessage = $"[{timestamp}] [{level}] {message}";
            var logMessage = level == LogLevel.Error ? $"[{level}] {message}" : message;

            lock (_lock)
            {
                Console.WriteLine(logMessage);
                File.AppendAllText($"analysis_{_ts}.log", logMessage + Environment.NewLine);
            }
        }
    }

    public enum LogLevel
    {
        Info,
        Warning,
        Error
    }

}
