using System.ComponentModel;
using System.Globalization;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;
using ModelContextProtocol.Server;

namespace ExternalApiServer.Tools;

[McpServerToolType]
public static class CsvReportTools
{
    private static readonly string DataDirectory = Path.Combine(
        AppContext.BaseDirectory, "..", "..", "..", "SampleData");

    [McpServerTool, Description(
        "Reads a CSV file and displays a summary of its contents. " +
        "Defaults to employees.csv when no file name is provided. " +
        "Shows row/column counts, column names and the first 10 rows.")]
    public static string ReadCsvReport(
        [Description("CSV file name (e.g. employees.csv). Defaults to employees.csv if omitted.")] string? fileName = null)
    {
        var path = ResolvePath(fileName ?? "employees.csv");
        if (path is null) return $"File '{fileName}' not found. Check the SampleData directory.";

        try
        {
            var config = new CsvConfiguration(CultureInfo.InvariantCulture) { HasHeaderRecord = true };
            using var reader = new StreamReader(path);
            using var csv = new CsvReader(reader, config);

            var records = csv.GetRecords<dynamic>().ToList();
            if (records.Count == 0) return "The CSV file is empty.";

            var headers = ((IDictionary<string, object>)records[0]).Keys.ToList();
            var previewRows = records.Take(10).ToList();

            var sb = new StringBuilder();
            sb.AppendLine($"=== CSV FILE: {Path.GetFileName(path)} ===");
            sb.AppendLine($"Total Rows : {records.Count}");
            sb.AppendLine($"Columns    : {string.Join(", ", headers)}\n");
            sb.AppendLine($"--- FIRST {previewRows.Count} ROWS ---");

            sb.Append(string.Join(" | ", headers.Select(h => h.PadRight(Math.Min(h.Length + 2, 18)))));
            sb.AppendLine();
            sb.AppendLine(new string('-', headers.Count * 20));

            foreach (var row in previewRows)
            {
                var dict = (IDictionary<string, object>)row;
                sb.Append(string.Join(" | ", headers.Select(h => (dict[h]?.ToString() ?? "").PadRight(Math.Min(h.Length + 2, 18)))));
                sb.AppendLine();
            }

            return sb.ToString();
        }
        catch (Exception ex)
        {
            return $"CSV read error: {ex.Message}";
        }
    }

    [McpServerTool, Description(
        "Filters a CSV file by a specific column value. " +
        "Example: get all employees whose Department is 'Engineering'.")]
    public static string FilterCsv(
        [Description("CSV file name (defaults to employees.csv if omitted)")] string? fileName,
        [Description("Column name to filter on (e.g. Department, City, IsActive)")] string column,
        [Description("Value to match (e.g. Engineering, New York, true)")] string value)
    {
        var path = ResolvePath(fileName ?? "employees.csv");
        if (path is null) return "File not found.";

        try
        {
            var config = new CsvConfiguration(CultureInfo.InvariantCulture) { HasHeaderRecord = true };
            using var reader = new StreamReader(path);
            using var csv = new CsvReader(reader, config);

            var records = csv.GetRecords<dynamic>().ToList();
            if (records.Count == 0) return "The CSV file is empty.";

            var headers = ((IDictionary<string, object>)records[0]).Keys.ToList();
            if (!headers.Contains(column, StringComparer.OrdinalIgnoreCase))
                return $"Column '{column}' not found. Available columns: {string.Join(", ", headers)}";

            var actualColumn = headers.First(h => h.Equals(column, StringComparison.OrdinalIgnoreCase));
            var filtered = records
                .Where(r => ((IDictionary<string, object>)r)[actualColumn]?.ToString()
                    ?.Contains(value, StringComparison.OrdinalIgnoreCase) == true)
                .ToList();

            if (filtered.Count == 0)
                return $"No rows found where '{column}' contains '{value}'.";

            var sb = new StringBuilder();
            sb.AppendLine($"Filter: '{column}' contains '{value}' — {filtered.Count} result(s):\n");
            sb.Append(string.Join(" | ", headers.Select(h => h.PadRight(18))));
            sb.AppendLine();
            sb.AppendLine(new string('-', headers.Count * 20));

            foreach (var row in filtered)
            {
                var dict = (IDictionary<string, object>)row;
                sb.Append(string.Join(" | ", headers.Select(h => (dict[h]?.ToString() ?? "").PadRight(18))));
                sb.AppendLine();
            }
            return sb.ToString();
        }
        catch (Exception ex)
        {
            return $"Filter error: {ex.Message}";
        }
    }

    [McpServerTool, Description(
        "Calculates statistics for a numeric column in a CSV file. " +
        "Example: calculate salary statistics (min, max, average, total).")]
    public static string GetCsvColumnStats(
        [Description("CSV file name (defaults to employees.csv if omitted)")] string? fileName,
        [Description("Numeric column name to analyse (e.g. Salary)")] string column,
        [Description("Optional grouping column (e.g. Department, City)")] string? groupBy = null)
    {
        var path = ResolvePath(fileName ?? "employees.csv");
        if (path is null) return "File not found.";

        try
        {
            var config = new CsvConfiguration(CultureInfo.InvariantCulture) { HasHeaderRecord = true };
            using var reader = new StreamReader(path);
            using var csv = new CsvReader(reader, config);

            var records = csv.GetRecords<dynamic>().ToList();
            var headers = ((IDictionary<string, object>)records[0]).Keys.ToList();

            var actualCol = headers.FirstOrDefault(h => h.Equals(column, StringComparison.OrdinalIgnoreCase));
            if (actualCol is null)
                return $"Column '{column}' not found. Available columns: {string.Join(", ", headers)}";

            var values = records
                .Select(r => ((IDictionary<string, object>)r)[actualCol]?.ToString())
                .Where(v => double.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out _))
                .Select(v => double.Parse(v!, CultureInfo.InvariantCulture))
                .ToList();

            if (values.Count == 0)
                return $"No numeric data found in column '{column}'.";

            var sb = new StringBuilder();

            if (string.IsNullOrWhiteSpace(groupBy))
            {
                sb.AppendLine($"=== {column.ToUpperInvariant()} STATISTICS ===");
                sb.AppendLine($"Count   : {values.Count}");
                sb.AppendLine($"Min     : {values.Min():N2}");
                sb.AppendLine($"Max     : {values.Max():N2}");
                sb.AppendLine($"Average : {values.Average():N2}");
                sb.AppendLine($"Median  : {Median(values):N2}");
                sb.AppendLine($"Total   : {values.Sum():N2}");
            }
            else
            {
                var actualGroup = headers.FirstOrDefault(h => h.Equals(groupBy, StringComparison.OrdinalIgnoreCase));
                if (actualGroup is null)
                    return $"Grouping column '{groupBy}' not found.";

                sb.AppendLine($"=== {column.ToUpperInvariant()} STATISTICS GROUPED BY {groupBy.ToUpperInvariant()} ===\n");
                sb.AppendLine($"  {"Group",-25} {"Count",5} {"Min",10} {"Max",10} {"Average",12}");
                sb.AppendLine(new string('-', 65));

                var grouped = records
                    .GroupBy(r => ((IDictionary<string, object>)r)[actualGroup]?.ToString() ?? "(empty)")
                    .Select(g =>
                    {
                        var nums = g
                            .Select(r => ((IDictionary<string, object>)r)[actualCol]?.ToString())
                            .Where(v => double.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out _))
                            .Select(v => double.Parse(v!, CultureInfo.InvariantCulture))
                            .ToList();
                        return (Group: g.Key, Nums: nums);
                    })
                    .OrderBy(x => x.Group);

                foreach (var (group, nums) in grouped)
                {
                    if (nums.Count == 0) continue;
                    sb.AppendLine($"  {group,-25} {nums.Count,5} {nums.Min(),10:N0} {nums.Max(),10:N0} {nums.Average(),12:N0}");
                }
            }
            return sb.ToString();
        }
        catch (Exception ex)
        {
            return $"Statistics error: {ex.Message}";
        }
    }

    [McpServerTool, Description(
        "Writes a JSON data array to a CSV file (export). " +
        "Use this to persist data generated or filtered by the AI.")]
    public static string ExportToCsv(
        [Description("JSON array to write as CSV (e.g. [{\"Name\":\"Alice\",\"Salary\":85000},{...}])")] string jsonData,
        [Description("Output file name (e.g. filtered_engineers.csv)")] string outputFileName)
    {
        try
        {
            var outputPath = Path.Combine(DataDirectory, outputFileName);
            var records = System.Text.Json.JsonSerializer.Deserialize<List<Dictionary<string, object>>>(jsonData);
            if (records is null || records.Count == 0)
                return "No data to write.";

            var config = new CsvConfiguration(CultureInfo.InvariantCulture);
            using var writer = new StreamWriter(outputPath);
            using var csv = new CsvWriter(writer, config);

            var headers = records[0].Keys.ToList();
            foreach (var h in headers)
            {
                csv.WriteField(h);
            }
            csv.NextRecord();

            foreach (var row in records)
            {
                foreach (var h in headers)
                {
                    csv.WriteField(row.TryGetValue(h, out var val) ? val?.ToString() : "");
                }
                csv.NextRecord();
            }

            return $"Successfully written: {outputPath}\nTotal: {records.Count} rows, {headers.Count} columns.";
        }
        catch (Exception ex)
        {
            return $"CSV write error: {ex.Message}";
        }
    }

    private static string? ResolvePath(string fileName)
    {
        var path = Path.Combine(DataDirectory, fileName);
        return File.Exists(path) ? path : null;
    }

    private static double Median(List<double> values)
    {
        var sorted = values.Order().ToList();
        int mid = sorted.Count / 2;
        return sorted.Count % 2 == 0 ? (sorted[mid - 1] + sorted[mid]) / 2.0 : sorted[mid];
    }
}
