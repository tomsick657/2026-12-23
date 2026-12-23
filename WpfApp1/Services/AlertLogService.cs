using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using WpfApp1.Models;

namespace WpfApp1.Services;

public interface IAlertLogService
{
    string LogFilePath { get; }
    List<AlertLogEntry> LoadLogs();
    List<AlertLogEntry> RecordAlerts(IEnumerable<AlertLogEntry> newEntries);
    void ClearLogs();
    Task ExportLogsToCsvAsync(string filePath, IReadOnlyList<AlertLogEntry> entries);
}

/// <summary>
/// 超標警示事件日誌持久化服務（自動去重、上限保留 500 筆、支援 UTF-8 BOM CSV 匯出）
/// </summary>
public class JsonAlertLogService : IAlertLogService
{
    public const int MaxLogEntries = 500;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public string LogFilePath { get; }

    public JsonAlertLogService(string? customFilePath = null)
    {
        LogFilePath = customFilePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TaiwanEnvMonitor",
            "alert_log.json");
    }

    public List<AlertLogEntry> LoadLogs()
    {
        try
        {
            if (File.Exists(LogFilePath))
            {
                string json = File.ReadAllText(LogFilePath, Encoding.UTF8);
                return JsonSerializer.Deserialize<List<AlertLogEntry>>(json, JsonOptions) ?? [];
            }
        }
        catch
        {
            // 若日誌檔損毀則回傳空清單以免阻斷啟動
        }

        return [];
    }

    public List<AlertLogEntry> RecordAlerts(IEnumerable<AlertLogEntry> newEntries)
    {
        var existing = LoadLogs();
        var existingKeys = new HashSet<string>(
            existing.Select(e => e.DedupKey),
            StringComparer.OrdinalIgnoreCase);

        var added = new List<AlertLogEntry>();
        foreach (var entry in newEntries)
        {
            string key = string.IsNullOrWhiteSpace(entry.DedupKey)
                ? $"{entry.Dataset}|{entry.SiteName}|{entry.DataTimestamp}|{entry.Reason}"
                : entry.DedupKey;

            if (existingKeys.Add(key))
            {
                entry.DedupKey = key;
                added.Add(entry);
            }
        }

        if (added.Count == 0)
        {
            return existing;
        }

        var merged = added
            .OrderByDescending(e => e.RecordedAt)
            .Concat(existing)
            .Take(MaxLogEntries)
            .ToList();

        SaveLogs(merged);
        return merged;
    }

    public void ClearLogs()
    {
        SaveLogs([]);
    }

    public async Task ExportLogsToCsvAsync(string filePath, IReadOnlyList<AlertLogEntry> entries)
    {
        string? dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var sb = new StringBuilder();
        sb.AppendLine("紀錄時間,資料時間,資料集,縣市,測站,數值摘要,超標原因");
        foreach (var e in entries)
        {
            sb.AppendLine(string.Join(",",
            [
                DataExportService.EscapeCsvCell(e.RecordedAt.ToString("yyyy-MM-dd HH:mm:ss")),
                DataExportService.EscapeCsvCell(e.DataTimestamp),
                DataExportService.EscapeCsvCell(e.Dataset),
                DataExportService.EscapeCsvCell(e.County),
                DataExportService.EscapeCsvCell(e.SiteName),
                DataExportService.EscapeCsvCell(e.MetricSummary),
                DataExportService.EscapeCsvCell(e.Reason)
            ]));
        }

        // UTF-8 BOM 確保 Microsoft Excel 開啟中文不亂碼
        var utf8Bom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
        await File.WriteAllTextAsync(filePath, sb.ToString(), utf8Bom);
    }

    private void SaveLogs(List<AlertLogEntry> entries)
    {
        string? dir = Path.GetDirectoryName(LogFilePath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        string json = JsonSerializer.Serialize(entries, JsonOptions);
        File.WriteAllText(LogFilePath, json, new UTF8Encoding(false));
    }
}
