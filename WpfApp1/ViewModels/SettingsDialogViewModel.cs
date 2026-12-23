using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WpfApp1.Models;
using WpfApp1.Services;

namespace WpfApp1.ViewModels;

/// <summary>
/// 系統設定與閾值管理對話框 ViewModel
/// </summary>
public partial class SettingsDialogViewModel : ObservableObject
{
    private readonly ISettingsService _settingsService;
    private readonly ICacheService _cacheService;

    [ObservableProperty] private string _apiKey = string.Empty;
    [ObservableProperty] private string _aqiApiUrlTemplate = string.Empty;
    [ObservableProperty] private string _uvApiUrlTemplate = string.Empty;
    [ObservableProperty] private string _historyApiUrlTemplate = string.Empty;
    [ObservableProperty] private bool _autoRefreshEnabled;
    [ObservableProperty] private int _autoRefreshIntervalMinutes = 10;
    [ObservableProperty] private double _aqiAlertThreshold = 100;
    [ObservableProperty] private double _pm25AlertThreshold = 35;
    [ObservableProperty] private double _uviAlertThreshold = 8;
    [ObservableProperty] private int _httpTimeoutSeconds = 10;
    [ObservableProperty] private int _maxRetryCount = 3;
    [ObservableProperty] private string _defaultExportDirectory = string.Empty;
    [ObservableProperty] private ExportFormat _defaultExportFormat = ExportFormat.Csv;
    [ObservableProperty] private bool _simulateOfflineMode;
    [ObservableProperty] private bool _enableLiquidGlassEffects = true;
    [ObservableProperty] private double _glassBlurRadius = 70;
    [ObservableProperty] private double _glassOpacity = 0.84;
    [ObservableProperty] private double _glowIntensity = 0.75;
    [ObservableProperty] private string _glassBlurLabel = "70 px";
    [ObservableProperty] private string _glassOpacityLabel = "84%";
    [ObservableProperty] private string _glowIntensityLabel = "75%";

    partial void OnGlassBlurRadiusChanged(double value) => GlassBlurLabel = $"{value:0} px";
    partial void OnGlassOpacityChanged(double value) => GlassOpacityLabel = $"{value * 100:0}%";
    partial void OnGlowIntensityChanged(double value) => GlowIntensityLabel = $"{value * 100:0}%";

    [ObservableProperty] private string _cacheStatsText = string.Empty;
    [ObservableProperty] private string _statusMessage = string.Empty;

    public string SettingsFilePath => _settingsService.SettingsFilePath;
    public string CacheDirectory => _cacheService.CacheDirectory;

    public AppSettings? SavedSettings { get; private set; }
    public event Action<bool>? RequestClose;
    public Func<string, string?>? BrowseFolderCallback { get; set; }

    public SettingsDialogViewModel(
        ISettingsService settingsService,
        ICacheService cacheService,
        AppSettings currentSettings)
    {
        _settingsService = settingsService;
        _cacheService = cacheService;
        LoadFrom(currentSettings);
        RefreshCacheStats();
    }

    private void LoadFrom(AppSettings s)
    {
        ApiKey = s.ApiKey;
        AqiApiUrlTemplate = s.AqiApiUrlTemplate;
        UvApiUrlTemplate = s.UvApiUrlTemplate;
        HistoryApiUrlTemplate = s.HistoryApiUrlTemplate;
        AutoRefreshEnabled = s.AutoRefreshEnabled;
        AutoRefreshIntervalMinutes = s.AutoRefreshIntervalMinutes;
        AqiAlertThreshold = s.AqiAlertThreshold;
        Pm25AlertThreshold = s.Pm25AlertThreshold;
        UviAlertThreshold = s.UviAlertThreshold;
        HttpTimeoutSeconds = s.HttpTimeoutSeconds;
        MaxRetryCount = s.MaxRetryCount;
        DefaultExportDirectory = s.DefaultExportDirectory;
        DefaultExportFormat = s.DefaultExportFormat;
        SimulateOfflineMode = s.SimulateOfflineMode;
        EnableLiquidGlassEffects = s.EnableLiquidGlassEffects;
        GlassBlurRadius = s.GlassBlurRadius;
        GlassOpacity = s.GlassOpacity;
        GlowIntensity = s.GlowIntensity;
    }

    private AppSettings BuildSettings() => new()
    {
        ApiKey = ApiKey.Trim(),
        AqiApiUrlTemplate = AqiApiUrlTemplate.Trim(),
        UvApiUrlTemplate = UvApiUrlTemplate.Trim(),
        HistoryApiUrlTemplate = HistoryApiUrlTemplate.Trim(),
        AutoRefreshEnabled = AutoRefreshEnabled,
        AutoRefreshIntervalMinutes = Math.Clamp(AutoRefreshIntervalMinutes, 1, 120),
        AqiAlertThreshold = Math.Clamp(AqiAlertThreshold, 10, 500),
        Pm25AlertThreshold = Math.Clamp(Pm25AlertThreshold, 5, 300),
        UviAlertThreshold = Math.Clamp(UviAlertThreshold, 1, 15),
        HttpTimeoutSeconds = Math.Clamp(HttpTimeoutSeconds, 2, 60),
        MaxRetryCount = Math.Clamp(MaxRetryCount, 0, 5),
        DefaultExportDirectory = DefaultExportDirectory.Trim(),
        DefaultExportFormat = DefaultExportFormat,
        SimulateOfflineMode = SimulateOfflineMode,
        EnableLiquidGlassEffects = EnableLiquidGlassEffects,
        GlassBlurRadius = Math.Clamp(GlassBlurRadius, 20, 120),
        GlassOpacity = Math.Clamp(GlassOpacity, 0.60, 0.96),
        GlowIntensity = Math.Clamp(GlowIntensity, 0.0, 1.0)
    };

    private void RefreshCacheStats()
    {
        var stats = _cacheService.GetCacheStats();
        double kb = stats.TotalBytes / 1024.0;
        string latest = stats.LatestCachedAt?.ToString("yyyy/MM/dd HH:mm:ss") ?? "無快取紀錄";
        CacheStatsText = $"快取檔案：{stats.FileCount} 個 | 占用空間：{kb:0.0} KB | 最新快取：{latest}";
    }

    [RelayCommand]
    private void ClearCache()
    {
        _cacheService.ClearAllCache();
        RefreshCacheStats();
        StatusMessage = "已清除所有本機快取檔案與歷史快照。";
    }

    [RelayCommand]
    private void ResetDefaults()
    {
        LoadFrom(new AppSettings());
        StatusMessage = "已還原為系統預設值（請按「儲存設定」套用）。";
    }

    [RelayCommand]
    private void BrowseExportFolder()
    {
        if (BrowseFolderCallback is null) return;
        string? folder = BrowseFolderCallback(DefaultExportDirectory);
        if (!string.IsNullOrWhiteSpace(folder))
        {
            DefaultExportDirectory = folder;
        }
    }

    [RelayCommand]
    private void Save()
    {
        if (string.IsNullOrWhiteSpace(AqiApiUrlTemplate))
        {
            StatusMessage = "AQI API 端點範本不可為空白。";
            return;
        }

        var settings = BuildSettings();
        _settingsService.Save(settings);
        SavedSettings = settings;
        RequestClose?.Invoke(true);
    }

    [RelayCommand]
    private void Cancel()
    {
        RequestClose?.Invoke(false);
    }
}
