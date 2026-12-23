using System.IO;
using System.Text;
using System.Windows.Media;
using WpfApp1.Converters;
using WpfApp1.Helpers;
using WpfApp1.Models;
using WpfApp1.Services;
using WpfApp1.Views;

namespace WpfApp1.Tests;

public class AdvancedFeaturesTests : IDisposable
{
    private readonly string _tempDir;

    public AdvancedFeaturesTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"TaiwanEnvAdvTests_{Guid.NewGuid():N}");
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
    public void StatisticsService_OddAndEvenMedian_StdDev_P90_AndMissingRate()
    {
        var svc = new StatisticsService();

        var oddRow = svc.ComputeMetricRow("AQI", "指標", [10.0, 30.0, 20.0, null, 50.0, 40.0]);
        Assert.Equal(5, oddRow.ValidCount);
        Assert.Equal(6, oddRow.TotalCount);
        Assert.Equal("16.7%", oddRow.MissingRateText);
        Assert.Equal(10.0, oddRow.Min);
        Assert.Equal(50.0, oddRow.Max);
        Assert.Equal(30.0, oddRow.Mean);
        Assert.Equal(30.0, oddRow.Median);
        Assert.Equal(14.14, oddRow.StdDev);
        Assert.Equal(46.0, oddRow.P90);

        var evenRow = svc.ComputeMetricRow("PM2.5", "μg/m³", [10.0, 20.0, 30.0, 40.0]);
        Assert.Equal(25.0, evenRow.Median);
    }

    [Fact]
    public void StatisticsService_EmptyOrAllNull_ReturnsSafeZeros()
    {
        var svc = new StatisticsService();
        var empty = svc.ComputeMetricRow("AQI", "指標", []);
        Assert.Equal(0, empty.ValidCount);
        Assert.Equal("0.0%", empty.MissingRateText);
        Assert.Equal(0.0, empty.Mean);

        var allNull = svc.ComputeMetricRow("UVI", "指數", [null, null]);
        Assert.Equal(0, allNull.ValidCount);
        Assert.Equal("100.0%", allNull.MissingRateText);
        Assert.Equal(0.0, allNull.Max);
    }

    [Fact]
    public void StatisticsService_BuildLevelDistribution_GroupsOfficialLevelsInOrder()
    {
        var svc = new StatisticsService();
        var aqi = new List<AQIdata>
        {
            new() { aqi = "30" },
            new() { aqi = "45" },
            new() { aqi = "80" },
            new() { aqi = "120" }
        };

        var slices = svc.BuildLevelDistribution(DatasetType.AqiRealtime, aqi, [], [], []);
        Assert.Equal(3, slices.Count);
        Assert.Equal("良好", slices[0].Label);
        Assert.Equal(2, slices[0].Count);
        Assert.Equal("普通", slices[1].Label);
        Assert.Equal(1, slices[1].Count);
        Assert.Equal("對敏感族群不健康", slices[2].Label);
        Assert.Equal(1, slices[2].Count);
    }

    [Fact]
    public async Task AlertLogService_Deduplicates_Persists_Clears_AndExportsUtf8BomCsv()
    {
        string logPath = Path.Combine(_tempDir, "alert_log.json");
        var svc = new JsonAlertLogService(logPath);

        var e1 = new AlertLogEntry
        {
            RecordedAt = DateTime.Now,
            DataTimestamp = "2026/12/23 11:00:00",
            Dataset = "即時 AQI",
            County = "桃園市",
            SiteName = "大園",
            MetricSummary = "AQI 104 / PM2.5 32",
            Reason = "AQI 104 ≥ 100"
        };
        var duplicate = new AlertLogEntry
        {
            RecordedAt = DateTime.Now.AddMinutes(1),
            DataTimestamp = "2026/12/23 11:00:00",
            Dataset = "即時 AQI",
            County = "桃園市",
            SiteName = "大園",
            MetricSummary = "AQI 104 / PM2.5 32",
            Reason = "AQI 104 ≥ 100"
        };

        svc.RecordAlerts([e1]);
        var afterDup = svc.RecordAlerts([duplicate]);
        Assert.Single(afterDup);

        var reloaded = new JsonAlertLogService(logPath).LoadLogs();
        Assert.Single(reloaded);
        Assert.Equal("大園", reloaded[0].SiteName);

        string csvPath = Path.Combine(_tempDir, "alert_export.csv");
        await svc.ExportLogsToCsvAsync(csvPath, reloaded);
        byte[] bytes = await File.ReadAllBytesAsync(csvPath);
        Assert.Equal(0xEF, bytes[0]);
        Assert.Equal(0xBB, bytes[1]);
        Assert.Equal(0xBF, bytes[2]);
        string text = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        Assert.Contains("大園", text);
        Assert.Contains("AQI 104 ≥ 100", text);

        svc.ClearLogs();
        Assert.Empty(svc.LoadLogs());
    }

    [Fact]
    public void AlertLogService_CapsEntriesAtMax500()
    {
        string logPath = Path.Combine(_tempDir, "alert_cap.json");
        var svc = new JsonAlertLogService(logPath);

        var bulk = Enumerable.Range(1, 550)
            .Select(i => new AlertLogEntry
            {
                RecordedAt = DateTime.Now.AddSeconds(i),
                DataTimestamp = $"2026/12/23 11:{i % 60:00}:00",
                Dataset = "即時 AQI",
                County = "高雄市",
                SiteName = $"站{i}",
                Reason = $"測試 {i}"
            })
            .ToList();

        var saved = svc.RecordAlerts(bulk);
        Assert.Equal(JsonAlertLogService.MaxLogEntries, saved.Count);
        Assert.Equal("站550", saved[0].SiteName);
    }

    [Fact]
    public void HealthAdvisoryService_EvaluatesGoodAndHighRiskAndFavoriteAlert()
    {
        var svc = new HealthAdvisoryService();

        var goodAqi = new List<AQIdata> { new() { sitename = "基隆", county = "基隆市", aqi = "29", LinkedUvi = 2.0 } };
        var goodAdv = svc.Evaluate(goodAqi, [], 100, 8);
        Assert.Equal("良好", goodAdv.OverallLevel);
        Assert.Contains("低量級", goodAdv.UvProtectionAdvice);

        var badAqi = new List<AQIdata>
        {
            new() { sitename = "左營", county = "高雄市", aqi = "168", IsAlert = true, IsFavorite = true, LinkedUvi = 9.2 }
        };
        var badAdv = svc.Evaluate(badAqi, [], 100, 8);
        Assert.Equal("對所有族群不健康", badAdv.OverallLevel);
        Assert.Contains("過量級", badAdv.UvProtectionAdvice);
        Assert.Contains("關注測站中有 1 站超標", badAdv.FocusStationSummary);
    }

    [Fact]
    public void FavoriteSites_PersistAndDeepCloneProperly()
    {
        string path = Path.Combine(_tempDir, "fav_settings.json");
        var svc = new JsonSettingsService(path);
        var settings = new AppSettings { FavoriteSites = ["大園", "左營"] };
        var cloned = settings.Clone();
        cloned.FavoriteSites.Add("基隆");

        Assert.Equal(2, settings.FavoriteSites.Count);

        svc.Save(settings);
        var loaded = svc.Load();
        Assert.Equal(["大園", "左營"], loaded.FavoriteSites);
    }

    [Fact]
    public void TaiwanMapControl_ProjectToCanvas_PlacesNorthAboveSouthWithinBounds()
    {
        var taipei = TaiwanMapControl.ProjectToCanvas(121.5654, 25.0330, 800, 600);
        var kaohsiung = TaiwanMapControl.ProjectToCanvas(120.3014, 22.6273, 800, 600);
        var hualien = TaiwanMapControl.ProjectToCanvas(121.6015, 23.9872, 800, 600);

        Assert.True(double.IsFinite(taipei.X) && double.IsFinite(taipei.Y));
        Assert.InRange(taipei.X, 0, 800);
        Assert.InRange(taipei.Y, 0, 600);
        Assert.True(taipei.Y < kaohsiung.Y); // 北部 Y 應小於南部 Y
        Assert.True(hualien.X > kaohsiung.X); // 東部 X 應大於西部 X
    }

    [Fact]
    public void LiquidGlassSettings_RoundTripAndClampBounds()
    {
        string path = Path.Combine(_tempDir, "glass_settings.json");
        var svc = new JsonSettingsService(path);

        svc.Save(new AppSettings
        {
            EnableLiquidGlassEffects = false,
            GlassBlurRadius = 500,   // 超界應正規化為 120
            GlassOpacity = 0.15,     // 超界應正規化為 0.60
            GlowIntensity = 2.5      // 超界應正規化為 1.0
        });

        var loaded = svc.Load();
        Assert.False(loaded.EnableLiquidGlassEffects);
        Assert.Equal(120, loaded.GlassBlurRadius);
        Assert.Equal(0.60, loaded.GlassOpacity);
        Assert.Equal(1.0, loaded.GlowIntensity);
    }

    [Fact]
    public void DwmBackdropHelper_ComputeCardAlpha_EnforcesHighContrastFloor()
    {
        byte normalAlpha = DwmBackdropHelper.ComputeCardAlpha(0.65, highContrastZone: false);
        byte protectedAlpha = DwmBackdropHelper.ComputeCardAlpha(0.65, highContrastZone: true);

        Assert.InRange(normalAlpha, (byte)160, (byte)170);
        Assert.True(protectedAlpha >= 232); // >= 91% 不透明度保底
        Assert.False(DwmBackdropHelper.TryApplyBackdrop(IntPtr.Zero, true));
    }

    [Fact]
    public void LevelToGlassConverters_ReturnValidBrushesAndGlowColors()
    {
        var brushConv = new LevelToGlassBrushConverter();
        var glowConv = new LevelToGlowColorConverter();

        foreach (string level in new[] { "良好", "普通", "對敏感族群不健康", "對所有族群不健康", "非常不健康", "危害", "未知" })
        {
            var brush = Assert.IsType<LinearGradientBrush>(brushConv.Convert(level, typeof(Brush), null, System.Globalization.CultureInfo.InvariantCulture));
            Assert.True(brush.IsFrozen);
            var color = Assert.IsType<Color>(glowConv.Convert(level, typeof(Color), null, System.Globalization.CultureInfo.InvariantCulture));
            Assert.Equal(255, color.A);
        }
    }

    [Fact]
    public void UvData_And_DeduplicateLatestAqi_CleanSentinelAndDuplicates()
    {
        var uvSentinel = new UvData { sitename = "新竹", uvi = "-999" };
        var uvValid = new UvData { sitename = "玉山", uvi = "5.63" };
        Assert.Null(uvSentinel.UviValue);
        Assert.Equal("無資料", uvSentinel.UviLevel);
        Assert.Equal(5.63, uvValid.UviValue);

        var rawAqi = new List<AQIdata>
        {
            new() { sitename = "湖口", county = "新竹縣", aqi = "37", publishtime = "2026/12/23 13:00:00" },
            new() { sitename = "湖口", county = "新竹縣", aqi = "37", publishtime = "2026/12/23 13:00:00" },
            new() { sitename = "基隆", county = "基隆市", aqi = "31", publishtime = "2026/12/23 13:00:00" }
        };
        var dedup = MoenvOpenDataService.DeduplicateLatestAqi(rawAqi);
        Assert.Equal(2, dedup.Count);
    }
}
