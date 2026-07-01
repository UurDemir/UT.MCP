using System.ComponentModel;
using System.Text;
using System.Text.RegularExpressions;
using ModelContextProtocol.Server;

namespace LogAnalysisServer.Tools;

[McpServerToolType]
public static class LogReaderTools
{
    private static readonly string LogDirectory = Path.Combine(
        AppContext.BaseDirectory, "..", "..", "..", "SampleLogs");

    [McpServerTool, Description(
        "Reads the last N lines from the log file. " +
        "Can optionally be filtered by log level: INFO, WARN, ERROR, or DEBUG.")]
    public static string GetRecentLogs(
        [Description("Number of lines to return (default 50)")] int lines = 50,
        [Description("Log level filter: INFO, WARN, ERROR, DEBUG (returns all levels if omitted)")] string? level = null)
    {
        var logFile = FindLatestLogFile();
        if (logFile is null)
            return "Log file not found. Check the SampleLogs directory.";

        var allLines = File.ReadAllLines(logFile);

        IEnumerable<string> filtered = allLines;
        if (!string.IsNullOrWhiteSpace(level))
            filtered = allLines.Where(l => l.Contains($"[{level.ToUpperInvariant()}]"));

        var result = filtered.TakeLast(lines).ToList();

        var sb = new StringBuilder();
        sb.AppendLine($"Log File     : {Path.GetFileName(logFile)}");
        sb.AppendLine($"Total Lines  : {allLines.Length}");
        sb.AppendLine($"Showing      : {result.Count}");
        if (!string.IsNullOrWhiteSpace(level))
            sb.AppendLine($"Filter       : [{level.ToUpperInvariant()}]");
        sb.AppendLine(new string('-', 80));
        foreach (var line in result)
            sb.AppendLine(line);

        return sb.ToString();
    }

    [McpServerTool, Description(
        "Searches the log file using plain text or a regex pattern. " +
        "An optional date range can be applied as an additional filter.")]
    public static string SearchLogs(
        [Description("Text or regex pattern to search for (e.g. 'Database connection', 'PaymentService', 'UserId=1042')")] string pattern,
        [Description("Start date in YYYY-MM-DD format (optional)")] string? dateFrom = null,
        [Description("End date in YYYY-MM-DD format (optional)")] string? dateTo = null)
    {
        var logFile = FindLatestLogFile();
        if (logFile is null)
            return "Log file not found.";

        var allLines = File.ReadAllLines(logFile);
        var regex = new Regex(pattern, RegexOptions.IgnoreCase);

        var results = allLines
            .Where(line =>
            {
                if (!regex.IsMatch(line)) return false;
                if (dateFrom is not null || dateTo is not null)
                {
                    var dateStr = line.Length >= 10 ? line[..10] : null;
                    if (dateStr is not null && DateTime.TryParse(dateStr, out var lineDate))
                    {
                        if (dateFrom is not null && DateTime.TryParse(dateFrom, out var from) && lineDate < from) return false;
                        if (dateTo is not null && DateTime.TryParse(dateTo, out var to) && lineDate > to) return false;
                    }
                }
                return true;
            })
            .ToList();

        if (results.Count == 0)
            return $"No log lines matched the pattern '{pattern}'.";

        var sb = new StringBuilder();
        sb.AppendLine($"Found {results.Count} match(es) for '{pattern}':\n");
        foreach (var line in results)
            sb.AppendLine(line);

        return sb.ToString();
    }

    private static string? FindLatestLogFile()
    {
        if (!Directory.Exists(LogDirectory)) return null;
        return Directory.GetFiles(LogDirectory, "*.log")
            .OrderByDescending(f => f)
            .FirstOrDefault();
    }
}
