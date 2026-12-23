using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using WpfApp1.Models;

namespace WpfApp1.Services;

public interface ICacheService
{
    string CacheDirectory { get; }
    Task SaveCacheAsync(string key, string rawJson, int recordCount, string sourceUrl);
    Task<CacheEntry?> TryLoadCacheAsync(string key);
    void ClearAllCache();
    CacheStats GetCacheStats();
    Task AppendHistorySnapshotAsync(IEnumerable<AQIdata> items);
    Task<List<AqiHistoryPoint>> LoadLocalHistorySnapshotsAsync();
}

/// <summary>
/// 管理本機 JSON 快取與 72 小時歷史快照記錄
/// </summary>
public class LocalCacheService : ICacheService
{
    private const string HistorySnapshotFileName = "history_snapshots.json";
    private const int MaxHistoryRecords = 3000;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private sealed class CacheMetadata
    {
        public DateTime CachedAt { get; set; }
        public int RecordCount { get; set; }
        public string SourceUrl { get; set; } = string.Empty;
    }

    public string CacheDirectory { get; }

    public LocalCacheService(string? customDirectory = null)
    {
        CacheDirectory = customDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TaiwanEnvMonitor",
            "cache");
    }

    public async Task SaveCacheAsync(string key, string rawJson, int recordCount, string sourceUrl)
    {
        Directory.CreateDirectory(CacheDirectory);
        string dataPath = Path.Combine(CacheDirectory, $"{key}.json");
        string metaPath = Path.Combine(CacheDirectory, $"{key}.meta.json");

        await File.WriteAllTextAsync(dataPath, rawJson, new UTF8Encoding(false));
        var meta = new CacheMetadata
        {
            CachedAt = DateTime.Now,
            RecordCount = recordCount,
            SourceUrl = sourceUrl
        };
        string metaJson = JsonSerializer.Serialize(meta, JsonOptions);
        await File.WriteAllTextAsync(metaPath, metaJson, new UTF8Encoding(false));
    }

    public async Task<CacheEntry?> TryLoadCacheAsync(string key)
    {
        try
        {
            string dataPath = Path.Combine(CacheDirectory, $"{key}.json");
            string metaPath = Path.Combine(CacheDirectory, $"{key}.meta.json");
            if (!File.Exists(dataPath))
            {
                return null;
            }

            string rawJson = await File.ReadAllTextAsync(dataPath, Encoding.UTF8);
            if (File.Exists(metaPath))
            {
                string metaJson = await File.ReadAllTextAsync(metaPath, Encoding.UTF8);
                var meta = JsonSerializer.Deserialize<CacheMetadata>(metaJson, JsonOptions);
                if (meta is not null)
                {
                    return new CacheEntry(rawJson, meta.CachedAt, meta.RecordCount, meta.SourceUrl);
                }
            }

            return new CacheEntry(rawJson, File.GetLastWriteTime(dataPath), 0, "local-cache");
        }
        catch
        {
            return null;
        }
    }

    public void ClearAllCache()
    {
        if (!Directory.Exists(CacheDirectory))
        {
            return;
        }

        foreach (string file in Directory.GetFiles(CacheDirectory))
        {
            try
            {
                File.Delete(file);
            }
            catch
            {
                // 忽略個別鎖定檔案
            }
        }
    }

    public CacheStats GetCacheStats()
    {
        if (!Directory.Exists(CacheDirectory))
        {
            return new CacheStats(0, 0, null);
        }

        var files = new DirectoryInfo(CacheDirectory).GetFiles();
        long totalBytes = files.Sum(f => f.Length);
        DateTime? latest = files.Length > 0 ? files.Max(f => f.LastWriteTime) : null;
        return new CacheStats(files.Length, totalBytes, latest);
    }

    public async Task AppendHistorySnapshotAsync(IEnumerable<AQIdata> items)
    {
        try
        {
            Directory.CreateDirectory(CacheDirectory);
            string path = Path.Combine(CacheDirectory, HistorySnapshotFileName);
            List<AqiHistoryPoint> existing = await LoadLocalHistorySnapshotsAsync();

            var newKeys = new HashSet<string>(
                existing.Select(p => $"{p.sitename}|{p.datacreationdate}"),
                StringComparer.OrdinalIgnoreCase);

            foreach (var item in items)
            {
                string ts = string.IsNullOrWhiteSpace(item.publishtime)
                    ? DateTime.Now.ToString("yyyy-MM-dd HH:mm")
                    : item.publishtime.Replace("/", "-");

                string dedupKey = $"{item.sitename}|{ts}";
                if (newKeys.Add(dedupKey))
                {
                    existing.Add(new AqiHistoryPoint
                    {
                        sitename = item.sitename,
                        county = item.county,
                        aqi = item.aqi,
                        pollutant = item.pollutant,
                        status = item.status,
                        pm25 = item.pm25,
                        pm25_avg = item.pm25_avg,
                        pm10 = item.pm10,
                        pm10_avg = item.pm10_avg,
                        o3 = item.o3,
                        o3_8hr = item.o3_8hr,
                        so2 = item.so2,
                        so2_avg = item.so2_avg,
                        co = item.co,
                        co_8hr = item.co_8hr,
                        no2 = item.no2,
                        nox = item.nox,
                        no = item.no,
                        windspeed = item.wind_speed,
                        winddirec = item.wind_direc,
                        datacreationdate = ts,
                        longitude = item.longitude,
                        latitude = item.latitude,
                        siteid = item.siteid
                    });
                }
            }

            var cutoff = DateTime.Now.AddHours(-72);
            var trimmed = existing
                .Where(p => p.Timestamp is null || p.Timestamp >= cutoff)
                .OrderByDescending(p => p.Timestamp ?? DateTime.MinValue)
                .Take(MaxHistoryRecords)
                .ToList();

            string json = JsonSerializer.Serialize(trimmed, JsonOptions);
            await File.WriteAllTextAsync(path, json, new UTF8Encoding(false));
        }
        catch
        {
            // 歷史快照為輔助功能，不阻斷主流程
        }
    }

    public async Task<List<AqiHistoryPoint>> LoadLocalHistorySnapshotsAsync()
    {
        try
        {
            string path = Path.Combine(CacheDirectory, HistorySnapshotFileName);
            if (!File.Exists(path))
            {
                return [];
            }

            string json = await File.ReadAllTextAsync(path, Encoding.UTF8);
            return JsonSerializer.Deserialize<List<AqiHistoryPoint>>(json, JsonOptions) ?? [];
        }
        catch
        {
            return [];
        }
    }
}
