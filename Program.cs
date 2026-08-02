namespace SolutionAnalyzer
{
    using Microsoft.CodeAnalysis;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Logging;
    using Newtonsoft.Json;
    using Serilog;
    using SolutionAnalyzer.DIContainer;
    using SolutionAnalyzer.Interfaces;
    using SolutionAnalyzer.LLM;
    using SolutionAnalyzer.LLM.ServiceCollectionExtension;
    using SolutionAnalyzer.Models;
    using SolutionAnalyzer.Services;
    using SolutionAnalyzer.Utilities;
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;

    /// <summary>
    /// Defines the <see cref="Program" />
    /// </summary>
    public class Program
    {
        /// <summary>
        /// Defines the _runListArgs
        /// </summary>
        private static List<string[]> _runListArgs = [];

        /// <summary>
        /// Gets the ServiceProvider
        /// </summary>
        public static ServiceProvider ServiceProvider { get; private set; }

        /// <summary>
        /// The Main
        /// </summary>
        /// <param name="rawArgs">The rawArgs<see cref="string[]"/></param>
        /// <returns>The <see cref="Task"/></returns>
        ///// 


        //public static void Main(string[] args)
        //{
        //    // --- Path to your JSON file ---
        //    string inputFilePath = @"./CrashDumps/Node_dump_AnalyzeMethodAsync.json";
        //    // --- Path for the output Markdown file ---
        //    string outputFilePath = @"./CrashDumps/Node_recreated_AnalyzeMethodAsync.md";

        //    if (!File.Exists(inputFilePath))
        //    {
        //        Console.WriteLine($"Error: Input file not found at '{inputFilePath}'");
        //        return;
        //    }

        //    try
        //    {
        //        // --- Step 1: Read the JSON content from the file with explicit encoding ---
        //        string jsonString = NodeFormatter.ReadJsonFile(inputFilePath);

        //        // --- Step 2: Build the node tree from the JSON string ---
        //        Node? rootCall = NodeFormatter.BuildNodeTree(jsonString);

        //        // --- Step 3: Write the formatted output to a file ---
        //        if (rootCall != null)
        //        {
        //            using (StreamWriter writer = new StreamWriter(outputFilePath))
        //            {
        //                writer.WriteLine("# Crash Dump Analysis");
        //                writer.WriteLine($"*Generated on: {DateTime.Now}*");
        //                writer.WriteLine();
        //                NodeFormatter.PrintHierarchy(rootCall, "", writer);
        //            }
        //            Console.WriteLine($"Successfully created analysis file at: {outputFilePath}");
        //        }
        //        else
        //        {
        //            Console.WriteLine("Failed to deserialize the JSON data.");
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        Console.WriteLine($"An error occurred while processing the file: {ex.Message}");
        //    }
        //}
        public static async Task Main(string[] rawArgs)
        {
            InitializeLogging();

            try
            {
                var config = LoadConfiguration();

                if (rawArgs != null && rawArgs.Length >= 7)
                {
                    // Command-line arguments provided directly
                }
                else if (!string.IsNullOrEmpty(config.inputExcelPath) && File.Exists(config.inputExcelPath))
                {
                    _runListArgs = ReadInput(config.inputExcelPath, config.inputSheetName, config.solutionPath, config.defaultLlmClient, config.apiKey);
                    rawArgs = [.. _runListArgs.SelectMany(x => x)];
                }
                else if (rawArgs == null || rawArgs.Length == 0)
                {
                    Log.Information("No CLI arguments or input Excel file found.");
                    Log.Information("Usage: SolutionAnalyzer <solution-path> <entry-project> <entry-class> <is-property> <entry-method-or-property> <llm-type> <api-key>");
                    Log.Information("Or configure appsettings.local.json with Analyzer:SolutionPath and Analyzer:InputExcelPath.");
                    return;
                }

                var _solutionPath = rawArgs[0];
                var _solutionLoader = new SolutionLoader();
                var _solution = await _solutionLoader.LoadSolutionAsync(_solutionPath);
                // setup DI
                var apiKey = rawArgs.Length > 6 ? rawArgs[6] : config.apiKey;
                var services = ConfigureServices(_solution, rawArgs[5], apiKey, shouldMakeCallToLLM: true);
                ServiceProvider = services.BuildServiceProvider();

                var app = ServiceProvider.GetRequiredService<ISolutionAnalyzerApp>();
                app.SetServiceProvider(ServiceProvider);
                await app.RunAsync(rawArgs);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "An unhandled exception occurred in SolutionAnalyzer.");
                throw;
            }
            finally
            {
                Log.CloseAndFlush();
            }
        }

        private static (string solutionPath, string inputExcelPath, string inputSheetName, string defaultLlmClient, string apiKey) LoadConfiguration()
        {
            string solutionPath = Environment.GetEnvironmentVariable("ANALYZER_SOLUTION_PATH") ?? "";
            string inputExcelPath = Environment.GetEnvironmentVariable("ANALYZER_EXCEL_PATH") ?? "";
            string inputSheetName = Environment.GetEnvironmentVariable("ANALYZER_SHEET_NAME") ?? "Sheet1";
            string defaultLlmClient = Environment.GetEnvironmentVariable("LLM_CLIENT") ?? "deepseek";
            string apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY") ?? Environment.GetEnvironmentVariable("LLM_API_KEY") ?? "";

            foreach (var configFile in new[] { "appsettings.local.json", "appsettings.json" })
            {
                if (File.Exists(configFile))
                {
                    try
                    {
                        var json = File.ReadAllText(configFile);
                        var doc = Newtonsoft.Json.Linq.JObject.Parse(json);

                        if (string.IsNullOrEmpty(solutionPath))
                            solutionPath = doc["Analyzer"]?["SolutionPath"]?.ToString() ?? "";
                        if (string.IsNullOrEmpty(inputExcelPath))
                            inputExcelPath = doc["Analyzer"]?["InputExcelPath"]?.ToString() ?? "";
                        if (inputSheetName == "Sheet1" && doc["Analyzer"]?["InputSheetName"] != null)
                            inputSheetName = doc["Analyzer"]["InputSheetName"].ToString();
                        if (defaultLlmClient == "deepseek" && doc["LLM"]?["DefaultClient"] != null)
                            defaultLlmClient = doc["LLM"]["DefaultClient"].ToString();
                        if (string.IsNullOrEmpty(apiKey) && doc["LLM"]?["ApiKey"] != null)
                            apiKey = doc["LLM"]["ApiKey"].ToString();
                    }
                    catch { }
                }
            }

            return (solutionPath, inputExcelPath, inputSheetName, defaultLlmClient, apiKey);
        }

        private static IServiceCollection ConfigureServices(Solution solution, string llmClient, string apikey, bool shouldMakeCallToLLM = false)
        {
            var services = new ServiceCollection()
                 .AddLogging(loggingBuilder =>
                 {
                     loggingBuilder.ClearProviders();
                     loggingBuilder.AddSerilog();
                 });

            services.AddLLMClient(llmClient, apikey, shouldMakeCallToLLM);
            services.InjectSolution(solution);

            services.AddSolutionAnalyzerServices();

            services.AddSingleton<ISolutionAnalyzerApp, SolutionAnalyzerApp>();

            return services;
        }

        private static List<string[]> ReadInput(string filePath, string sheetName, string targetSolutionPath, string llmClient, string apiKey)
        {
            List<string[]> input = [];
            List<ParsedData> parsedList = ExcelParser.ParseExcel(filePath, sheetName);

            foreach (var item in parsedList)
            {
                Console.WriteLine($"Namespace: {item.Namespace}, File: {item.File}, IsMethod: {item.IsMethod}, Property: {item.PropertyOrMethod}, Values: {item.Values}");
                input.Add([
                    targetSolutionPath,
                    item.Namespace,
                    item.File,
                    (!item.IsMethod).ToString(),
                    item.PropertyOrMethod,
                    llmClient,
                    apiKey,
                    item.Values
                ]);
            }
            return input;
        }
        private static void InitializeLogging()
        {
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
                .WriteTo.File("logs/solution-analyzer.log",
                    rollingInterval: RollingInterval.Day,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
                .CreateLogger();
        }
    }
}
