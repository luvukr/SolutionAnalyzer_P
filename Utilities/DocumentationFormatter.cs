
// Utilities/DocumentationFormatter.cs
using SolutionAnalyzer.Models;
using System.Linq;
using System.Text;

namespace SolutionAnalyzer.Utilities;

public class DocumentationFormatter
{
    public static string FormatAsMarkdown(DocumentationResult doc)
    {
        var sb = new StringBuilder();

        sb.AppendLine($"## {doc.MethodFullName}");
        sb.AppendLine();

        sb.AppendLine("### Purpose");
        sb.AppendLine(doc.Purpose);
        sb.AppendLine();

        if (doc.ParameterDescriptions.Any())
        {
            sb.AppendLine("### Parameters");
            foreach (var param in doc.ParameterDescriptions)
            {
                sb.AppendLine($"- `{param.Key}`: {param.Value}");
            }
            sb.AppendLine();
        }

        if (!string.IsNullOrEmpty(doc.ReturnValueDescription))
        {
            sb.AppendLine("### Return Value");
            sb.AppendLine(doc.ReturnValueDescription);
            sb.AppendLine();
        }

        if (!string.IsNullOrEmpty(doc.ContextAndInteractions))
        {
            sb.AppendLine("### Context & Interactions");
            sb.AppendLine(doc.ContextAndInteractions);
        }

        return sb.ToString();
    }

    public static string FormatAsHtml(DocumentationResult doc)
    {
        var markdown = FormatAsMarkdown(doc);
        // Convert markdown to HTML using your preferred markdown parser
        return markdown; // Placeholder - implement actual conversion
    }
}