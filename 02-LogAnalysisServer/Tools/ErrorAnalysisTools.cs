using System.ComponentModel;
using System.Text;
using System.Text.RegularExpressions;
using ModelContextProtocol.Server;

namespace LogAnalysisServer.Tools;

[McpServerToolType]
public static class ErrorAnalysisTools
{
    private static readonly string LogDirectory = Path.Combine(
        AppContext.BaseDirectory, "..", "..", "..", "SampleLogs");

    [McpServerTool, Description(
        "Summarises all error groups (ERROR level). " +
        "Lists each distinct error type with the number of occurrences.")]
    public static string GetErrorSummary()
    {
        var logFile = FindLatestLogFile();
        if (logFile is null) return "Log file not found.";

        var allLines = File.ReadAllLines(logFile);
        var errorLines = allLines.Where(l => l.Contains("[ERROR]")).ToList();

        if (errorLines.Count == 0)
            return "No error entries found in the log file.";

        // Extract error message from the first line (text after [ERROR])
        var errorPattern = new Regex(@"\[ERROR\] (.+)$");
        var groups = errorLines
            .Select(l => errorPattern.Match(l))
            .Where(m => m.Success)
            .GroupBy(m => NormalizeErrorMessage(m.Groups[1].Value))
            .Select(g => new { Message = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToList();

        var sb = new StringBuilder();
        sb.AppendLine($"=== ERROR SUMMARY — {errorLines.Count} total error entries ===\n");
        foreach (var g in groups)
        {
            sb.AppendLine($"[{g.Count,3}x] {g.Message}");
        }
        return sb.ToString();
    }

    [McpServerTool, Description(
        "Returns error blocks that contain a stack trace. " +
        "Can be filtered by a specific error type.")]
    public static string GetStackTraces(
        [Description("Error type filter (e.g. 'NullReferenceException', 'PaymentService', 'Database'). Leave empty for all.")] string? errorType = null)
    {
        var logFile = FindLatestLogFile();
        if (logFile is null) return "Log file not found.";

        var allLines = File.ReadAllLines(logFile);
        var blocks = ExtractErrorBlocks(allLines);

        if (!string.IsNullOrWhiteSpace(errorType))
            blocks = blocks
                .Where(b => b.Any(l => l.Contains(errorType, StringComparison.OrdinalIgnoreCase)))
                .ToList();

        if (blocks.Count == 0)
            return $"No stack traces found related to '{errorType}'.";

        var sb = new StringBuilder();
        sb.AppendLine($"Found {blocks.Count} stack trace block(s):\n");
        for (int i = 0; i < blocks.Count; i++)
        {
            sb.AppendLine($"--- Block #{i + 1} ---");
            foreach (var line in blocks[i])
                sb.AppendLine(line);
            sb.AppendLine();
        }
        return sb.ToString();
    }

    private static List<List<string>> ExtractErrorBlocks(string[] lines)
    {
        var blocks = new List<List<string>>();
        List<string>? current = null;

        foreach (var line in lines)
        {
            if (line.Contains("[ERROR]") && (line.Contains("Exception") || line.Contains("Error")))
            {
                current = [line];
                blocks.Add(current);
            }
            else if (current is not null && (line.StartsWith("  ") || line.StartsWith("\t")))
            {
                current.Add(line);
            }
            else
            {
                current = null;
            }
        }
        return blocks;
    }

    private static string NormalizeErrorMessage(string message)
    {
        // Abstract dynamic parts such as order/user IDs for consistent grouping
        message = Regex.Replace(message, @"UserId=\d+", "UserId=X");
        message = Regex.Replace(message, @"OrderId=\d+", "OrderId=X");
        message = Regex.Replace(message, @"CustomerId=\d+", "CustomerId=X");
        message = Regex.Replace(message, @"IP=[\d\.]+", "IP=X.X.X.X");
        message = Regex.Replace(message, @"Attempt=\d+/\d+", "Attempt=N/M");
        return message.Trim();
    }

    private static string? FindLatestLogFile()
    {
        if (!Directory.Exists(LogDirectory)) return null;
        return Directory.GetFiles(LogDirectory, "*.log")
            .OrderByDescending(f => f)
            .FirstOrDefault();
    }
}
