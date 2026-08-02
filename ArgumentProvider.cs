using Serilog;
using SolutionAnalyzer.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer
{

    public class ArgumentProvider
    {
        public List<string[]> BuildRunListArgs(string[] rawArgs, string filePath = "", string sheetName = "Test", string targetSolutionPath = "")
        {
            var runListArgs = new List<string[]>();
            if (string.IsNullOrEmpty(filePath) || !System.IO.File.Exists(filePath))
            {
                if (rawArgs != null && rawArgs.Length > 0)
                {
                    runListArgs.Add(rawArgs);
                }
                return runListArgs;
            }

            List<ParsedData> parsedList = ExcelParser.ParseExcel(filePath, sheetName);

            foreach (var item in parsedList)
            {
                Console.WriteLine($"Namespace: {item.Namespace}, File: {item.File}, IsMethod: {item.IsMethod}, Property: {item.PropertyOrMethod}, Values: {item.Values}");
                runListArgs.Add([
                    targetSolutionPath,
                    item.Namespace,
                    item.File,
                    (!item.IsMethod).ToString(),
                    item.PropertyOrMethod,
                    "",
                    "",
                    item.Values
                ]);
            }

            return runListArgs;
        }

        public bool ValidateArguments(string[] args)
        {
            return args.Length >= 7;
        }

        public void ShowUsage()
        {
            Log.Information("Usage:");
            Log.Information("  SolutionAnalyzer <solution-path> <entry-project> <entry-class> <is-property> <entry-method-or-property> <llm-type> <api-key>");
        }

        public List<AnalyzerArguments> ParseArguments(List<string[]> args)
        {
            var parsedArgs = new List<AnalyzerArguments>();
            foreach (var arg in args)
            {
                var apiKey = arg[6];
                if (string.IsNullOrWhiteSpace(apiKey))
                {
                    apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
                    if (string.IsNullOrWhiteSpace(apiKey))
                    {
                        throw new ArgumentException("No valid API Key provided in arguments or environment variables.");
                    }
                }
                parsedArgs.Clear();
                parsedArgs.Add(new AnalyzerArguments(
                    arg[0],
                    arg[1],
                    arg[2],
                    bool.Parse(arg[3]),
                    arg[4],
                    arg[5],
                    apiKey,
                    arg.Length > 7 ? arg[7] : string.Empty
                ));
            }
            return parsedArgs;
        }
    }

}
