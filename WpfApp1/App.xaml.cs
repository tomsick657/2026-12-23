using System.Net.Http;
using System.Windows;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using SkiaSharp;
using WpfApp1.Helpers;
using WpfApp1.Services;
using WpfApp1.ViewModels;

namespace WpfApp1;

/// <summary>
/// 應用程式進入點與輕量 Composition Root（DI 組裝）
/// </summary>
public partial class App : Application
{
    private static readonly HttpClient SharedHttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(60)
    };

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // 關鍵防雷：設定 LiveCharts2 SkiaSharp 全域中文字型，避免圖表中文顯示為方塊
        LiveCharts.Configure(config =>
        {
            var cjkTypeface = SKFontManager.Default.MatchCharacter('漢')
                              ?? SKTypeface.FromFamilyName("Microsoft JhengHei");
            if (cjkTypeface is not null)
            {
                config.HasTextSettings(new() { DefaultTypeface = cjkTypeface });
            }
            config.AddSkiaSharp();
            config.AddDefaultMappers();
            config.AddLightTheme();
        });

        ISettingsService settingsService = new JsonSettingsService();
        var initialSettings = settingsService.Load();
        LiquidThemeManager.ApplyToApplication(initialSettings);

        ICacheService cacheService = new LocalCacheService();
        IOpenDataService openDataService = new MoenvOpenDataService(SharedHttpClient, cacheService);
        DatasetJoinService joinService = new();
        IDataExportService exportService = new DataExportService();
        IAlertLogService alertLogService = new JsonAlertLogService();
        StatisticsService statisticsService = new();
        HealthAdvisoryService healthAdvisoryService = new();

        var mainVm = new MainViewModel(
            openDataService,
            settingsService,
            cacheService,
            joinService,
            exportService,
            alertLogService,
            statisticsService,
            healthAdvisoryService);

        var mainWindow = new MainWindow(mainVm);
        mainWindow.Show();
    }
}
