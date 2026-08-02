// Services/SolutionLoader.cs
//using Microsoft.Build.Locator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.MSBuild;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Services;

public class SolutionLoader
{
    private readonly MSBuildWorkspace _workspace;

    public SolutionLoader()
    {
        //string path = "";
        //foreach (var instance in MSBuildLocator.QueryVisualStudioInstances())
        //{
        //    path= instance.MSBuildPath;
        //    Console.WriteLine($"MSBuild at: {instance.MSBuildPath}, Version: {instance.Version}");
        //}

        //if (!MSBuildLocator.IsRegistered)
        //{
        //    if(string.IsNullOrEmpty(path))
        //    {
        //        MSBuildLocator.RegisterDefaults();
        //    }
        //    else
        //        MSBuildLocator.RegisterMSBuildPath(path);
        //}
        _workspace = MSBuildWorkspace.Create();
    }

    public async Task<Solution> LoadSolutionAsync(string solutionPath)
    {
        try
        {
            return await _workspace.OpenSolutionAsync(solutionPath);
        }
        catch (Exception ex)
        {
            throw new Exception($"Failed to load solution: {ex.Message}", ex);
        }
    }

   
}