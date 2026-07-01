using System.ComponentModel;
using System.Text;
using System.Text.RegularExpressions;
using ModelContextProtocol.Server;

namespace LogAnalysisServer.Tools;

[McpServerToolType]
public static class LogStatsTools
{
    private static readonly string LogDirectory = Path.Combine(
        AppContext.BaseDirectory, "..", "..", "..", "SampleLogs");

    [McpServerTool, Description(
        "Shows a statistical breakdown of log levels (INFO/WARN/ERROR/DEBUG) for the last X hours. " +
        "Also produces an hourly error/warning distribution chart.")]
    public static string GetLogStatistics(
        [Description("How many hours back to analyse (default 24)")] int hours = 24)
    {
        var logFile = FindLatestLogFile();
        if (logFile is null) return "Log file not found.";

        var allLines = File.ReadAllLines(logFile);
        var since = GetLastTimestamp(allLines)?.AddHours(-hours) ?? DateTime.Now.AddHours(-hours);

        var tsPattern = new Regex(@"^(\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2})");
        var levelPattern = new Regex(@"\[(INFO |WARN |ERROR|DEBUG)\]");

        var entries = allLines
            .Select(line =>
            {
                var tsMatch = tsPattern.Match(line);
                var lvMatch = levelPattern.Match(line);
                if (!tsMatch.Success || !lvMatch.Success) return null;
                if (!DateTime.TryParse(tsMatch.Groups[1].Value, out var ts)) return null;
                return new { Timestamp = ts, Level = lvMatch.Groups[1].Value.Trim() };
            })
            .Where(e => e is not null && e.Timestamp >= since)
            .ToList();

        var levelCounts = entries
            .GroupBy(e => e!.Level)
            .ToDictionary(g => g.Key, g => g.Count());

        var total = entries.Count;

        var sb = new StringBuilder();
        sb.AppendLine($"=== LOG STATISTICS — LAST {hours} HOURS ===");
        sb.AppendLine($"Period  : {since:yyyy-MM-dd HH:mm} — {(GetLastTimestamp(allLines) ?? DateTime.Now):yyyy-MM-dd HH:mm}");
        sb.AppendLine($"Total   : {total} entries\n");

        foreach (var level in new[] { "INFO", "WARN", "ERROR", "DEBUG" })
        {
            var count = levelCounts.GetValueOrDefault(level, 0);
            var pct = total > 0 ? (double)count / total * 100 : 0;
            var bar = new string('█', (int)(pct / 2));
            sb.AppendLine($"  {level,-6}: {count,4} ({pct,5:F1}%)  {bar}");
        }

        sb.AppendLine();
        sb.AppendLine("--- HOURLY ERROR / WARNING DISTRIBUTION ---");

        var hourlyErrors = entries
            .Where(e => e!.Level is "ERROR" or "WARN")
            .GroupBy(e => e!.Timestamp.Hour)
            .ToDictionary(g => g.Key, g => new
            {
                Error = g.Count(x => x!.Level == "ERROR"),
                Warn = g.Count(x => x!.Level == "WARN")
            });

        for (int h = 0; h < 24; h++)
        {
            if (hourlyErrors.TryGetValue(h, out var counts))
            {
                sb.AppendLine($"  {h:D2}:00  ERROR:{counts.Error,3}  WARN:{counts.Warn,3}");
            }
        }

        return sb.ToString();
    }

    [McpServerTool, Description(
        "Returns an HTTP endpoint performance summary — average response times and error rates.")]
    public static string GetHttpPerformanceSummary()
    {
        var logFile = FindLatestLogFile();
        if (logFile is null) return "Log file not found.";

        var allLines = File.ReadAllLines(logFile);

        // Matches lines like: GET /api/products 200 OK 45ms
        var httpPattern = new Regex(
            @"\[INFO \] (GET|POST|PUT|DELETE|PATCH) (/\S+) (\d{3}) \S+ (\d+)ms",
            RegexOptions.IgnoreCase);

        var requests = allLines
            .Select(l => httpPattern.Match(l))
            .Where(m => m.Success)
            .Select(m => new
            {
                Method = m.Groups[1].Value,
                Path = NormalizePath(m.Groups[2].Value),
                StatusCode = int.Parse(m.Groups[3].Value),
                DurationMs = int.Parse(m.Groups[4].Value)
            })
            .ToList();

        if (requests.Count == 0)
            return "No HTTP request entries found in the log.";

        var grouped = requests
            .GroupBy(r => $"{r.Method} {r.Path}")
            .Select(g => new
            {
                Endpoint = g.Key,
                Count = g.Count(),
                AvgMs = (int)g.Average(x => x.DurationMs),
                MaxMs = g.Max(x => x.DurationMs),
                ErrorRate = g.Count(x => x.StatusCode >= 400) * 100.0 / g.Count()
            })
            .OrderByDescending(x => x.Count)
            .ToList();

        var sb = new StringBuilder();
        sb.AppendLine($"=== HTTP PERFORMANCE SUMMARY ({requests.Count} requests) ===\n");
        sb.AppendLine($"  {"Endpoint",-40} {"Reqs",6} {"Avg ms",7} {"Max ms",7} {"Err%",6}");
        sb.AppendLine(new string('-', 72));
        foreach (var ep in grouped)
        {
            sb.AppendLine($"  {ep.Endpoint,-40} {ep.Count,6} {ep.AvgMs,7} {ep.MaxMs,7} {ep.ErrorRate,5:F0}%");
        }
        return sb.ToString();
    }

    private static string NormalizePath(string path)
    {
        // Replace numeric segments: /api/products/1234 → /api/products/:id
        return Regex.Replace(path, @"/\d+", "/:id");
    }

    private static DateTime? GetLastTimestamp(string[] lines)
    {
        var pattern = new Regex(@"^(\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2})");
        for (int i = lines.Length - 1; i >= 0; i--)
        {
            var m = pattern.Match(lines[i]);
            if (m.Success && DateTime.TryParse(m.Groups[1].Value, out var ts))
                return ts;
        }
        return null;
    }

    private static string? FindLatestLogFile()
    {
        if (!Directory.Exists(LogDirectory)) return null;
        return Directory.GetFiles(LogDirectory, "*.log")
            .OrderByDescending(f => f)
            .FirstOrDefault();
    }
}
