// Models/DocumentationResult.cs
using System;
using System.Collections.Generic;

namespace SolutionAnalyzer.Models;

public class DocumentationResult
{
    public string MethodFullName { get; set; }
    public string Purpose { get; set; }
    public Dictionary<string, string> ParameterDescriptions { get; set; }
    public string ReturnValueDescription { get; set; }
    public string ContextAndInteractions { get; set; }
    public DateTime GeneratedAt { get; set; }

    public MethodInfo MethodInfo { get; set; }
    public PropertyInformationInfo PropertyInfo { get; set; }

}

public class PropertyDocumentationResult
{
    public string PropertyFullName { get; set; }
    public string Purpose { get; set; }
    public string ContextAndInteractions { get; set; }
    public DateTime GeneratedAt { get; set; }

    public PropertyInformationInfo PropertyInfo { get; set; }

}