using System.IO;
using WpfApp1.Models;
using WpfApp1.Services;

namespace WpfApp1.Tests;

public class SettingsAndCacheTests : IDisposable
{
    private readonly string _tempDir;

    public SettingsAndCacheTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"TaiwanEnvCfgTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    [Fact]
    public void JsonSettingsService_RoundTripAndNormalizeValues()
    {
        string path = Path.Combine(_tempDir, "settings.json");
        var svc = new JsonSettingsService(path);

        svc.Save(new AppSettings
        {
            AqiAlertThreshold = 85,
            Pm25AlertThreshold = 25,
            UviAlertThreshold = 7,
            AutoRefreshEnabled = true,
            AutoRefreshIntervalMinutes = 999, // 超過上限應被正規化為 120
            DefaultExportFormat = ExportFormat.Excel
        });

        var loaded = svc.Load();
        Assert.Equal(85, loaded.AqiAlertThreshold);
        Assert.Equal(25, loaded.Pm25AlertThreshold);
        Assert.Equal(7, loaded.UviAlertThreshold);
        Assert.True(loaded.AutoRefreshEnabled);
        Assert.Equal(120, loaded.AutoRefreshIntervalMinutes);
        Assert.Equal(ExportFormat.Excel, loaded.DefaultExportFormat);

        var reset = svc.ResetToDefault();
        Assert.Equal(100, reset.AqiAlertThreshold);
    }

    [Fact]
    public async Task LocalCacheService_SaveLoadStatsAndClear()
    {
        string cacheDir = Path.Combine(_tempDir, "cache");
        var cache = new LocalCacheService(cacheDir);

        await cache.SaveCacheAsync("uv_realtime", """[{"sitename":"宜蘭","uvi":"2.8"}]""", 1, "https://test");
        var entry = await cache.TryLoadCacheAsync("uv_realtime");

        Assert.NotNull(entry);
        Assert.Equal(1, entry!.RecordCount);
        Assert.Contains("宜蘭", entry.RawJson);

        var stats = cache.GetCacheStats();
        Assert.Equal(2, stats.FileCount); // data + meta
        Assert.True(stats.TotalBytes > 0);

        cache.ClearAllCache();
        Assert.Equal(0, cache.GetCacheStats().FileCount);
    }

    [Fact]
    public async Task LocalCacheService_AppendAndDeduplicateHistorySnapshots()
    {
        string cacheDir = Path.Combine(_tempDir, "cache_hist");
        var cache = new LocalCacheService(cacheDir);

        var items = new List<AQIdata>
        {
            new() { sitename = "板橋", county = "新北市", aqi = "45", pm25 = "10", publishtime = DateTime.Now.ToString("yyyy/MM/dd HH:00:00") }
        };

        await cache.AppendHistorySnapshotAsync(items);
        await cache.AppendHistorySnapshotAsync(items); // 重複寫入不應增加筆數

        var loaded = await cache.LoadLocalHistorySnapshotsAsync();
        Assert.Single(loaded);
        Assert.Equal("板橋", loaded[0].sitename);
    }
}
