using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.Painting.Effects;
using SkiaSharp;
using WpfApp1.Helpers;
using WpfApp1.Models;
using WpfApp1.Services;

namespace WpfApp1.ViewModels;

/// <summary>
/// 主視窗 ViewModel：整合多資料集切換、跨表關聯、多條件篩選排序、勾選管理、LiveCharts2 圖表、警示閾值與快取降級
/// </summary>
public partial class MainViewModel : ObservableObject
{
    private readonly IOpenDataService _openDataService;
    private readonly ISettingsService _settingsService;
    private readonly ICacheService _cacheService;
    private readonly DatasetJoinService _joinService;
    private readonly IDataExportService _exportService;
    private readonly IAlertLogService _alertLogService;
    private readonly StatisticsService _statisticsService;
    private readonly HealthAdvisoryService _healthAdvisoryService;
    private readonly DispatcherTimer _autoRefreshTimer;
    private CancellationTokenSource? _loadCts;
    private bool _suppressFilterRefresh;
    private bool _suppressChartRefresh;

    // 原始資料集合
    private List<AQIdata> _allAqi = [];
    private List<UvData> _allUv = [];
    private List<AqiHistoryPoint> _allHistory = [];
    private List<CountySummaryItem> _allCountySummaries = [];

    private string _rawAqiJson = string.Empty;
    private string _rawUvJson = string.Empty;
    private string _rawHistoryJson = string.Empty;

    private FetchResult<AQIdata>? _lastAqiResult;
    private FetchResult<UvData>? _lastUvResult;
    private FetchResult<AqiHistoryPoint>? _lastHistoryResult;

    // 供對話框與剪貼簿互動的 UI 委派（維持 ViewModel 可測試與解耦）
    public Action<ExportDialogViewModel>? ShowExportDialogAction { get; set; }
    public Action<SettingsDialogViewModel>? ShowSettingsDialogAction { get; set; }
    public Func<string?>? PickManualJsonFileFunc { get; set; }
    public Action<ExportSummary>? OnExportCompletedAction { get; set; }
    public Action<string>? CopyTextToClipboardAction { get; set; }
    public Func<string, string?>? PickAlertLogExportPathFunc { get; set; }
    public event Action<AppSettings>? VisualSettingsChanged;

    public bool IsLiquidGlassEnabled => Settings.EnableLiquidGlassEffects;
    public string VisualModeButtonText => IsLiquidGlassEnabled ? "✨ 液態玻璃" : "⚡ 省電模式";

    public AppSettings Settings { get; private set; }

    // -----------------------------------------------------------------
    // 狀態與設定屬性
    // -----------------------------------------------------------------
    [ObservableProperty] private DatasetType _selectedDataset = DatasetType.AqiRealtime;
    [ObservableProperty] private ChartTypeOption _selectedChartType = ChartTypeOption.Column;
    [ObservableProperty] private string _customUrl = string.Empty;
    [ObservableProperty] private bool _showThresholdLine = true;
    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private string _loadingMessage = "資料讀取中...";

    // 篩選與排序
    [ObservableProperty] private string _searchKeyword = string.Empty;
    [ObservableProperty] private string _selectedCounty = "全部縣市";
    [ObservableProperty] private string _selectedLevel = "全部等級";
    [ObservableProperty] private string _minValueText = string.Empty;
    [ObservableProperty] private string _maxValueText = string.Empty;
    [ObservableProperty] private bool _onlyAlerts;
    [ObservableProperty] private bool _onlyFavorites;
    [ObservableProperty] private int _favoriteCount;
    [ObservableProperty] private string _selectedSortBy = "預設順序";
    [ObservableProperty] private bool _sortDescending = true;
    [ObservableProperty] private string _selectedHistorySite = "全部測站";

    // KPI 卡片
    [ObservableProperty] private string _kpiCountText = "0 / 0";
    [ObservableProperty] private string _kpiAvgAqiText = "—";
    [ObservableProperty] private string _kpiMaxAqiText = "—";
    [ObservableProperty] private string _kpiMaxAqiSiteText = "尚無資料";
    [ObservableProperty] private string _kpiAlertCountText = "0";
    [ObservableProperty] private string _kpiAvgUviText = "—";
    [ObservableProperty] private int _checkedCount;

    // 橫幅與 StatusBar
    [ObservableProperty] private bool _isFallbackBannerVisible;
    [ObservableProperty] private string _fallbackBannerText = string.Empty;
    [ObservableProperty] private string _dataSourceBadgeText = "尚未載入";
    [ObservableProperty] private string _dataSourceBadgeColor = "#607D8B";
    [ObservableProperty] private string _lastUpdatedText = "—";
    [ObservableProperty] private string _elapsedMsText = "—";
    [ObservableProperty] private string _cleanedQualityText = "清洗空值：0";
    [ObservableProperty] private string _autoRefreshStatusText = "自動更新：關閉";
    [ObservableProperty] private string _statusBarMessage = "準備就緒，請點擊「立即更新」載入政府開放資料。";
    [ObservableProperty] private string _rawJsonDisplay = string.Empty;
    [ObservableProperty] private string _thresholdSummaryText = string.Empty;

    private int _countdownSeconds;

    // UI 可見性輔助屬性
    public bool IsAqiView => SelectedDataset == DatasetType.AqiRealtime;
    public bool IsUvView => SelectedDataset == DatasetType.UvRealtime;
    public bool IsHistoryView => SelectedDataset == DatasetType.AqiHistory;
    public bool IsCountyView => SelectedDataset == DatasetType.CountySummary;
    public bool CanUseHistorySiteFilter => SelectedDataset == DatasetType.AqiHistory;
    public bool CanUseLevelFilter => SelectedDataset != DatasetType.CountySummary;
    public bool CanUseValueRangeFilter => true;
    public string ValueRangeLabel => SelectedDataset switch
    {
        DatasetType.UvRealtime => "UVI 區間：",
        _ => "AQI 區間："
    };
    public string CheckedBadgeText => CheckedCount > 0 ? $"匯出 ({CheckedCount})" : "匯出存檔";

    // 集合（綁定至 DataGrid / ComboBox / Chart）
    public ObservableCollection<AQIdata> FilteredAqiItems { get; } = [];
    public ObservableCollection<UvData> FilteredUvItems { get; } = [];
    public ObservableCollection<AqiHistoryPoint> FilteredHistoryItems { get; } = [];
    public ObservableCollection<CountySummaryItem> FilteredCountyItems { get; } = [];

    public ObservableCollection<string> CountyOptions { get; } = ["全部縣市"];
    public ObservableCollection<string> LevelOptions { get; } = ["全部等級"];
    public ObservableCollection<string> SortOptions { get; } = [];
    public ObservableCollection<string> HistorySiteOptions { get; } = ["全部測站"];
    public ObservableCollection<ChartFieldOption> ChartFieldOptions { get; } = [];

    // LiveCharts2 綁定屬性
    [ObservableProperty] private ISeries[] _chartSeries = [];
    [ObservableProperty] private Axis[] _xAxes = [];
    [ObservableProperty] private Axis[] _yAxes = [];
    [ObservableProperty] private RectangularSection[] _chartSections = [];

    // v2.1 新增：地理分佈圖、警示日誌、圓餅圖、描述性統計與健康防護建議
    public ObservableCollection<GeoMapPoint> MapPoints { get; } = [];
    [ObservableProperty] private string _selectedMapStationSummary = "點擊地圖上任一測站氣泡以檢視詳細資訊與快速篩選。";
    public ObservableCollection<AlertLogEntry> AlertLogs { get; } = [];
    public string AlertLogTabHeader => $"警示日誌 ({AlertLogs.Count})";
    [ObservableProperty] private ISeries[] _pieSeries = [];
    public ObservableCollection<MetricStatisticsRow> StatisticsRows { get; } = [];
    [ObservableProperty] private HealthAdvisory _currentAdvisory = new();

    public MainViewModel(
        IOpenDataService openDataService,
        ISettingsService settingsService,
        ICacheService cacheService,
        DatasetJoinService joinService,
        IDataExportService exportService,
        IAlertLogService? alertLogService = null,
        StatisticsService? statisticsService = null,
        HealthAdvisoryService? healthAdvisoryService = null)
    {
        _openDataService = openDataService;
        _settingsService = settingsService;
        _cacheService = cacheService;
        _joinService = joinService;
        _exportService = exportService;
        _alertLogService = alertLogService ?? new JsonAlertLogService();
        _statisticsService = statisticsService ?? new StatisticsService();
        _healthAdvisoryService = healthAdvisoryService ?? new HealthAdvisoryService();

        Settings = _settingsService.Load();
        CustomUrl = Settings.ResolveUrl(Settings.AqiApiUrlTemplate);
        UpdateThresholdSummary();
        LoadAlertLogsToUi(_alertLogService.LoadLogs());

        _autoRefreshTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _autoRefreshTimer.Tick += AutoRefreshTimer_Tick;
        ConfigureAutoRefreshTimer();

        InitializeAxes();
        RebuildDatasetMetadataAndOptions();
    }

    // -----------------------------------------------------------------
    // 屬性變更連動
    // -----------------------------------------------------------------
    partial void OnSelectedDatasetChanged(DatasetType value)
    {
        OnPropertyChanged(nameof(IsAqiView));
        OnPropertyChanged(nameof(IsUvView));
        OnPropertyChanged(nameof(IsHistoryView));
        OnPropertyChanged(nameof(IsCountyView));
        OnPropertyChanged(nameof(CanUseHistorySiteFilter));
        OnPropertyChanged(nameof(CanUseLevelFilter));
        OnPropertyChanged(nameof(ValueRangeLabel));

        _suppressFilterRefresh = true;
        SelectedCounty = "全部縣市";
        SelectedLevel = "全部等級";
        MinValueText = string.Empty;
        MaxValueText = string.Empty;
        OnlyAlerts = false;
        RebuildDatasetMetadataAndOptions();
        _suppressFilterRefresh = false;

        ApplyFiltersAndRefresh();
        UpdateActiveSourceStatus();
    }

    partial void OnSelectedChartTypeChanged(ChartTypeOption value)
    {
        UpdateChart();
        StatusBarMessage = $"已切換圖表類型：{GetChartTypeName(value)}";
    }

    partial void OnShowThresholdLineChanged(bool value) => UpdateChartSections();
    partial void OnSearchKeywordChanged(string value) { if (!_suppressFilterRefresh) ApplyFiltersAndRefresh(); }
    partial void OnSelectedCountyChanged(string value) { if (!_suppressFilterRefresh) ApplyFiltersAndRefresh(); }
    partial void OnSelectedLevelChanged(string value) { if (!_suppressFilterRefresh) ApplyFiltersAndRefresh(); }
    partial void OnMinValueTextChanged(string value) { if (!_suppressFilterRefresh) ApplyFiltersAndRefresh(); }
    partial void OnMaxValueTextChanged(string value) { if (!_suppressFilterRefresh) ApplyFiltersAndRefresh(); }
    partial void OnOnlyAlertsChanged(bool value) { if (!_suppressFilterRefresh) ApplyFiltersAndRefresh(); }
    partial void OnOnlyFavoritesChanged(bool value) { if (!_suppressFilterRefresh) ApplyFiltersAndRefresh(); }
    partial void OnSelectedSortByChanged(string value) { if (!_suppressFilterRefresh) ApplyFiltersAndRefresh(); }
    partial void OnSortDescendingChanged(bool value) { if (!_suppressFilterRefresh) ApplyFiltersAndRefresh(); }
    partial void OnSelectedHistorySiteChanged(string value) { if (!_suppressFilterRefresh) ApplyFiltersAndRefresh(); }

    partial void OnCheckedCountChanged(int value)
    {
        OnPropertyChanged(nameof(CheckedBadgeText));
    }

    // -----------------------------------------------------------------
    // 初始化與動態選項
    // -----------------------------------------------------------------
    private void InitializeAxes()
    {
        XAxes =
        [
            new Axis
            {
                Name = "測站",
                LabelsRotation = -45,
                TextSize = 11,
                NameTextSize = 12,
                MinStep = 1
            }
        ];

        YAxes =
        [
            new Axis
            {
                Name = "數值",
                MinLimit = 0,
                TextSize = 11,
                NameTextSize = 12
            }
        ];
    }

    private void RebuildDatasetMetadataAndOptions()
    {
        // 等級篩選選項
        LevelOptions.Clear();
        LevelOptions.Add("全部等級");
        if (SelectedDataset == DatasetType.UvRealtime)
        {
            foreach (var lv in new[] { "低量級", "中量級", "高量級", "過量級", "危險級" })
                LevelOptions.Add(lv);
        }
        else if (SelectedDataset != DatasetType.CountySummary)
        {
            foreach (var lv in new[] { "良好", "普通", "對敏感族群不健康", "對所有族群不健康", "非常不健康", "危害" })
                LevelOptions.Add(lv);
        }

        // 排序選項
        SortOptions.Clear();
        switch (SelectedDataset)
        {
            case DatasetType.AqiRealtime:
                foreach (var s in new[] { "預設順序", "AQI", "PM2.5", "PM10", "O3", "關聯 UVI", "測站名稱", "縣市" })
                    SortOptions.Add(s);
                break;
            case DatasetType.UvRealtime:
                foreach (var s in new[] { "預設順序", "UVI", "測站名稱", "縣市", "發布時間" })
                    SortOptions.Add(s);
                break;
            case DatasetType.AqiHistory:
                foreach (var s in new[] { "預設順序", "觀測時間", "AQI", "PM2.5", "測站名稱" })
                    SortOptions.Add(s);
                break;
            case DatasetType.CountySummary:
                foreach (var s in new[] { "預設順序", "平均 AQI", "最高 AQI", "平均 PM2.5", "平均 UVI", "超標站數", "縣市" })
                    SortOptions.Add(s);
                break;
        }
        SelectedSortBy = SortOptions.FirstOrDefault() ?? "預設順序";

        // 動態圖表欄位 CheckBox
        _suppressChartRefresh = true;
        ChartFieldOptions.Clear();
        var fields = SelectedDataset switch
        {
            DatasetType.AqiRealtime => new (string Key, string Label, string Unit, bool Checked)[]
            {
                ("aqi", "AQI", "", true),
                ("pm25", "PM2.5", "μg/m³", true),
                ("pm10", "PM10", "μg/m³", false),
                ("o3", "O3", "ppb", false),
                ("o3_8hr", "O3 (8hr)", "ppb", false),
                ("co", "CO", "ppm", false),
                ("co_8hr", "CO (8hr)", "ppm", false),
                ("so2", "SO2", "ppb", false),
                ("no2", "NO2", "ppb", false),
                ("nox", "NOx", "ppb", false),
                ("no", "NO", "ppb", false),
                ("pm25_avg", "PM2.5 平均", "μg/m³", false),
                ("pm10_avg", "PM10 平均", "μg/m³", false),
                ("wind_speed", "風速", "m/s", false),
                ("linked_uvi", "關聯 UVI", "", false)
            },
            DatasetType.UvRealtime =>
            [
                ("uvi", "紫外線指數 (UVI)", "", true)
            ],
            DatasetType.AqiHistory =>
            [
                ("aqi", "AQI", "", true),
                ("pm25", "PM2.5", "μg/m³", true),
                ("pm10", "PM10", "μg/m³", false),
                ("o3", "O3", "ppb", false),
                ("so2", "SO2", "ppb", false),
                ("no2", "NO2", "ppb", false),
                ("windspeed", "風速", "m/s", false)
            ],
            DatasetType.CountySummary =>
            [
                ("avg_aqi", "平均 AQI", "", true),
                ("max_aqi", "最高 AQI", "", true),
                ("avg_pm25", "平均 PM2.5", "μg/m³", false),
                ("avg_uvi", "平均 UVI", "", false),
                ("alert_count", "超標站數", "站", false)
            ],
            _ => []
        };

        foreach (var f in fields)
        {
            var opt = new ChartFieldOption(f.Key, f.Label, f.Unit, f.Checked);
            opt.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(ChartFieldOption.IsChecked) && !_suppressChartRefresh)
                {
                    UpdateChart();
                    StatusBarMessage = $"已更新圖表欄位：{GetSelectedChartFieldText()}";
                }
            };
            ChartFieldOptions.Add(opt);
        }
        _suppressChartRefresh = false;

        RebuildCountyAndSiteOptions();
    }

    private void RebuildCountyAndSiteOptions()
    {
        IEnumerable<string> counties = SelectedDataset switch
        {
            DatasetType.AqiRealtime => _allAqi.Select(x => x.county),
            DatasetType.UvRealtime => _allUv.Select(x => x.county),
            DatasetType.AqiHistory => _allHistory.Select(x => x.county),
            DatasetType.CountySummary => _allCountySummaries.Select(x => x.County),
            _ => []
        };

        string prevCounty = SelectedCounty;
        CountyOptions.Clear();
        CountyOptions.Add("全部縣市");
        foreach (var c in counties.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().OrderBy(x => x))
        {
            CountyOptions.Add(c);
        }
        SelectedCounty = CountyOptions.Contains(prevCounty) ? prevCounty : "全部縣市";

        string prevSite = SelectedHistorySite;
        HistorySiteOptions.Clear();
        HistorySiteOptions.Add("全部測站");
        foreach (var s in _allHistory.Select(x => x.sitename).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().OrderBy(x => x))
        {
            HistorySiteOptions.Add(s);
        }
        SelectedHistorySite = HistorySiteOptions.Contains(prevSite) ? prevSite : "全部測站";
    }

    // -----------------------------------------------------------------
    // 非同步載入與跨表關聯
    // -----------------------------------------------------------------
    [RelayCommand]
    public async Task RefreshAllAsync()
    {
        _loadCts?.Cancel();
        _loadCts = new CancellationTokenSource();
        var ct = _loadCts.Token;

        IsLoading = true;
        LoadingMessage = "正在同步環境部開放資料（AQI / 紫外線 / 歷史趨勢）...";
        StatusBarMessage = "正在連線讀取政府開放資料...";

        try
        {
            string? overrideUrl = string.IsNullOrWhiteSpace(CustomUrl) ? null : CustomUrl.Trim();
            string resolvedDefault = Settings.ResolveUrl(Settings.AqiApiUrlTemplate);
            // 若使用者未改動網址則交給服務解析模板
            if (string.Equals(overrideUrl, resolvedDefault, StringComparison.OrdinalIgnoreCase))
            {
                overrideUrl = null;
            }

            var aqiTask = _openDataService.FetchAqiAsync(Settings, overrideUrl, ct);
            var uvTask = _openDataService.FetchUvAsync(Settings, ct);
            var histTask = _openDataService.FetchHistoryAsync(Settings, ct);

            await Task.WhenAll(aqiTask, uvTask, histTask);

            _lastAqiResult = await aqiTask;
            _lastUvResult = await uvTask;
            _lastHistoryResult = await histTask;

            DetachItemHandlers();

            _allAqi = _lastAqiResult.Data;
            _allUv = _lastUvResult.Data;
            _allHistory = _lastHistoryResult.Data;

            _rawAqiJson = _lastAqiResult.RawJson;
            _rawUvJson = _lastUvResult.RawJson;
            _rawHistoryJson = _lastHistoryResult.RawJson;

            // 若 API 歷史筆數過少，補充本機歷史快照
            if (_allAqi.Count > 0 && _lastAqiResult.SourceKind == DataSourceKind.LiveApi)
            {
                _ = _cacheService.AppendHistorySnapshotAsync(_allAqi);
            }

            // 執行跨表關聯（AQI × UVI）、套用關注測站、評估超標與記錄警示日誌
            _joinService.EnrichAqiWithUv(_allAqi, _allUv);
            ApplyFavoritesFromSettings();
            EvaluateAllAlerts();
            RecordCurrentAlertsToLog();
            _allCountySummaries = _joinService.BuildCountySummaries(
                _allAqi, _allUv, Settings.AqiAlertThreshold, Settings.Pm25AlertThreshold);

            AttachItemHandlers();
            RebuildCountyAndSiteOptions();

            _suppressFilterRefresh = true;
            _suppressFilterRefresh = false;

            ApplyFiltersAndRefresh();
            UpdateActiveSourceStatus();
            ResetCountdown();

            StatusBarMessage = $"同步完成：AQI {_allAqi.Count} 站、UVI {_allUv.Count} 站、歷史 {_allHistory.Count} 筆 | 總耗時 {_lastAqiResult.ElapsedMs} ms";
        }
        catch (OperationCanceledException)
        {
            StatusBarMessage = "已取消資料更新。";
        }
        catch (Exception ex)
        {
            IsFallbackBannerVisible = true;
            FallbackBannerText = $"資料更新失敗：{ex.Message}。您可以重試連線或點擊「手動載入 JSON」選取本機檔案。";
            StatusBarMessage = $"讀取失敗：{ex.Message}";
            RawJsonDisplay = $"讀取發生未預期錯誤：\n{ex}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task LoadManualJsonAsync()
    {
        if (PickManualJsonFileFunc is null) return;
        string? path = PickManualJsonFileFunc();
        if (string.IsNullOrWhiteSpace(path)) return;

        IsLoading = true;
        LoadingMessage = $"正在載入 {Path.GetFileName(path)}...";
        try
        {
            if (SelectedDataset == DatasetType.UvRealtime)
            {
                var res = await _openDataService.LoadFromManualFileAsync<UvData>(path);
                _lastUvResult = res;
                _allUv = MoenvOpenDataService.DeduplicateLatestUv(res.Data);
                _rawUvJson = res.RawJson;
            }
            else if (SelectedDataset == DatasetType.AqiHistory)
            {
                var res = await _openDataService.LoadFromManualFileAsync<AqiHistoryPoint>(path);
                _lastHistoryResult = res;
                _allHistory = res.Data;
                _rawHistoryJson = res.RawJson;
            }
            else
            {
                var res = await _openDataService.LoadFromManualFileAsync<AQIdata>(path);
                _lastAqiResult = res;
                _allAqi = res.Data;
                _rawAqiJson = res.RawJson;
            }

            _joinService.EnrichAqiWithUv(_allAqi, _allUv);
            EvaluateAllAlerts();
            _allCountySummaries = _joinService.BuildCountySummaries(
                _allAqi, _allUv, Settings.AqiAlertThreshold, Settings.Pm25AlertThreshold);

            AttachItemHandlers();
            RebuildCountyAndSiteOptions();
            ApplyFiltersAndRefresh();
            UpdateActiveSourceStatus();
            StatusBarMessage = $"已手動載入：{Path.GetFileName(path)}";
        }
        catch (Exception ex)
        {
            StatusBarMessage = $"手動載入失敗：{ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void AttachItemHandlers()
    {
        foreach (var item in _allAqi) item.PropertyChanged += Item_SelectionChanged;
        foreach (var item in _allUv) item.PropertyChanged += Item_SelectionChanged;
        foreach (var item in _allHistory) item.PropertyChanged += Item_SelectionChanged;
        foreach (var item in _allCountySummaries) item.PropertyChanged += Item_SelectionChanged;
    }

    private void DetachItemHandlers()
    {
        foreach (var item in _allAqi) item.PropertyChanged -= Item_SelectionChanged;
        foreach (var item in _allUv) item.PropertyChanged -= Item_SelectionChanged;
        foreach (var item in _allHistory) item.PropertyChanged -= Item_SelectionChanged;
        foreach (var item in _allCountySummaries) item.PropertyChanged -= Item_SelectionChanged;
    }

    private void Item_SelectionChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == "IsSelected")
        {
            RecalculateCheckedCount();
        }
    }

    private void EvaluateAllAlerts()
    {
        foreach (var a in _allAqi)
            a.EvaluateAlert(Settings.AqiAlertThreshold, Settings.Pm25AlertThreshold);
        foreach (var u in _allUv)
            u.EvaluateAlert(Settings.UviAlertThreshold);
        foreach (var h in _allHistory)
            h.EvaluateAlert(Settings.AqiAlertThreshold, Settings.Pm25AlertThreshold);
    }

    private void UpdateActiveSourceStatus()
    {
        var (kind, desc, fetchedAt, elapsed, retry, warning, cleaned, rawJson) = SelectedDataset switch
        {
            DatasetType.UvRealtime when _lastUvResult is not null =>
                (_lastUvResult.SourceKind, _lastUvResult.SourceDescription, _lastUvResult.FetchedAt, _lastUvResult.ElapsedMs, _lastUvResult.RetryAttempts, _lastUvResult.WarningMessage, 0, _rawUvJson),
            DatasetType.AqiHistory when _lastHistoryResult is not null =>
                (_lastHistoryResult.SourceKind, _lastHistoryResult.SourceDescription, _lastHistoryResult.FetchedAt, _lastHistoryResult.ElapsedMs, _lastHistoryResult.RetryAttempts, _lastHistoryResult.WarningMessage, 0, _rawHistoryJson),
            _ when _lastAqiResult is not null =>
                (_lastAqiResult.SourceKind, _lastAqiResult.SourceDescription, _lastAqiResult.FetchedAt, _lastAqiResult.ElapsedMs, _lastAqiResult.RetryAttempts, _lastAqiResult.WarningMessage, _lastAqiResult.CleanedNullFieldCount, _rawAqiJson),
            _ => (DataSourceKind.LiveApi, "尚未載入", DateTime.MinValue, 0L, 0, (string?)null, 0, string.Empty)
        };

        DataSourceBadgeText = retry > 0 ? $"{desc} (重試 {retry} 次)" : desc;
        DataSourceBadgeColor = kind switch
        {
            DataSourceKind.LiveApi => "#2E7D32",
            DataSourceKind.LocalCache => "#EF6C00",
            DataSourceKind.BundledFallback => "#C62828",
            DataSourceKind.ManualFile => "#1565C0",
            _ => "#607D8B"
        };

        LastUpdatedText = fetchedAt == DateTime.MinValue ? "—" : fetchedAt.ToString("yyyy/MM/dd HH:mm:ss");
        ElapsedMsText = $"{elapsed} ms";
        CleanedQualityText = $"清洗空值：{cleaned}";
        RawJsonDisplay = rawJson;

        if (!string.IsNullOrWhiteSpace(warning))
        {
            IsFallbackBannerVisible = true;
            FallbackBannerText = warning;
        }
        else
        {
            IsFallbackBannerVisible = false;
            FallbackBannerText = string.Empty;
        }
    }

    // -----------------------------------------------------------------
    // 多條件篩選、排序與 KPI 更新
    // -----------------------------------------------------------------
    public void ApplyFiltersAndRefresh()
    {
        double? minVal = DataValueParser.ParseNullableDouble(MinValueText);
        double? maxVal = DataValueParser.ParseNullableDouble(MaxValueText);
        string kw = SearchKeyword.Trim();

        switch (SelectedDataset)
        {
            case DatasetType.AqiRealtime:
            {
                IEnumerable<AQIdata> query = _allAqi;
                if (!string.IsNullOrEmpty(kw))
                    query = query.Where(x =>
                        x.sitename.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        x.county.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        x.pollutant.Contains(kw, StringComparison.OrdinalIgnoreCase));
                if (SelectedCounty != "全部縣市")
                    query = query.Where(x => x.county == SelectedCounty);
                if (SelectedLevel != "全部等級")
                    query = query.Where(x => x.AqiLevelCategory == SelectedLevel || x.status == SelectedLevel);
                if (minVal.HasValue)
                    query = query.Where(x => x.AqiValue.HasValue && x.AqiValue.Value >= minVal.Value);
                if (maxVal.HasValue)
                    query = query.Where(x => x.AqiValue.HasValue && x.AqiValue.Value <= maxVal.Value);
                if (OnlyAlerts)
                    query = query.Where(x => x.IsAlert);
                if (OnlyFavorites)
                    query = query.Where(x => x.IsFavorite);

                query = SortAqi(query);
                ReplaceCollection(FilteredAqiItems, query);
                UpdateKpisForAqi(FilteredAqiItems, _allAqi.Count);
                break;
            }
            case DatasetType.UvRealtime:
            {
                IEnumerable<UvData> query = _allUv;
                if (!string.IsNullOrEmpty(kw))
                    query = query.Where(x =>
                        x.sitename.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        x.county.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        x.unit.Contains(kw, StringComparison.OrdinalIgnoreCase));
                if (SelectedCounty != "全部縣市")
                    query = query.Where(x => x.county == SelectedCounty);
                if (SelectedLevel != "全部等級")
                    query = query.Where(x => x.UviLevel == SelectedLevel);
                if (minVal.HasValue)
                    query = query.Where(x => x.UviValue.HasValue && x.UviValue.Value >= minVal.Value);
                if (maxVal.HasValue)
                    query = query.Where(x => x.UviValue.HasValue && x.UviValue.Value <= maxVal.Value);
                if (OnlyAlerts)
                    query = query.Where(x => x.IsAlert);
                if (OnlyFavorites)
                    query = query.Where(x => x.IsFavorite);

                query = SortUv(query);
                ReplaceCollection(FilteredUvItems, query);
                UpdateKpisForUv(FilteredUvItems, _allUv.Count);
                break;
            }
            case DatasetType.AqiHistory:
            {
                IEnumerable<AqiHistoryPoint> query = _allHistory;
                if (!string.IsNullOrEmpty(kw))
                    query = query.Where(x =>
                        x.sitename.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        x.county.Contains(kw, StringComparison.OrdinalIgnoreCase));
                if (SelectedCounty != "全部縣市")
                    query = query.Where(x => x.county == SelectedCounty);
                if (SelectedHistorySite != "全部測站")
                    query = query.Where(x => x.sitename == SelectedHistorySite);
                if (SelectedLevel != "全部等級")
                    query = query.Where(x => x.AqiLevelCategory == SelectedLevel || x.status == SelectedLevel);
                if (minVal.HasValue)
                    query = query.Where(x => x.AqiValue.HasValue && x.AqiValue.Value >= minVal.Value);
                if (maxVal.HasValue)
                    query = query.Where(x => x.AqiValue.HasValue && x.AqiValue.Value <= maxVal.Value);
                if (OnlyAlerts)
                    query = query.Where(x => x.IsAlert);

                query = SortHistory(query);
                ReplaceCollection(FilteredHistoryItems, query);
                UpdateKpisForHistory(FilteredHistoryItems, _allHistory.Count);
                break;
            }
            case DatasetType.CountySummary:
            {
                IEnumerable<CountySummaryItem> query = _allCountySummaries;
                if (!string.IsNullOrEmpty(kw))
                    query = query.Where(x =>
                        x.County.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        x.MaxAqiSiteName.Contains(kw, StringComparison.OrdinalIgnoreCase));
                if (SelectedCounty != "全部縣市")
                    query = query.Where(x => x.County == DatasetJoinService.NormalizeCountyName(SelectedCounty));
                if (minVal.HasValue)
                    query = query.Where(x => x.AverageAqi >= minVal.Value);
                if (maxVal.HasValue)
                    query = query.Where(x => x.AverageAqi <= maxVal.Value);
                if (OnlyAlerts)
                    query = query.Where(x => x.IsAlert);

                query = SortCounty(query);
                ReplaceCollection(FilteredCountyItems, query);
                UpdateKpisForCounty(FilteredCountyItems, _allCountySummaries.Count);
                break;
            }
        }

        RecalculateCheckedCount();
        UpdateChart();
        UpdateMapPoints();
        UpdateAnalyticsAndPieChart();
        UpdateHealthAdvisory();
    }

    private IEnumerable<AQIdata> SortAqi(IEnumerable<AQIdata> q) => SelectedSortBy switch
    {
        "AQI" => SortDescending ? q.OrderByDescending(x => x.AqiValue ?? -1) : q.OrderBy(x => x.AqiValue ?? double.MaxValue),
        "PM2.5" => SortDescending ? q.OrderByDescending(x => x.Pm25Value ?? -1) : q.OrderBy(x => x.Pm25Value ?? double.MaxValue),
        "PM10" => SortDescending ? q.OrderByDescending(x => x.Pm10Value ?? -1) : q.OrderBy(x => x.Pm10Value ?? double.MaxValue),
        "O3" => SortDescending ? q.OrderByDescending(x => x.O3Value ?? -1) : q.OrderBy(x => x.O3Value ?? double.MaxValue),
        "關聯 UVI" => SortDescending ? q.OrderByDescending(x => x.LinkedUvi ?? -1) : q.OrderBy(x => x.LinkedUvi ?? double.MaxValue),
        "測站名稱" => SortDescending ? q.OrderByDescending(x => x.sitename) : q.OrderBy(x => x.sitename),
        "縣市" => SortDescending ? q.OrderByDescending(x => x.county).ThenBy(x => x.sitename) : q.OrderBy(x => x.county).ThenBy(x => x.sitename),
        _ => q
    };

    private IEnumerable<UvData> SortUv(IEnumerable<UvData> q) => SelectedSortBy switch
    {
        "UVI" => SortDescending ? q.OrderByDescending(x => x.UviValue ?? -1) : q.OrderBy(x => x.UviValue ?? double.MaxValue),
        "測站名稱" => SortDescending ? q.OrderByDescending(x => x.sitename) : q.OrderBy(x => x.sitename),
        "縣市" => SortDescending ? q.OrderByDescending(x => x.county).ThenBy(x => x.sitename) : q.OrderBy(x => x.county).ThenBy(x => x.sitename),
        "發布時間" => SortDescending ? q.OrderByDescending(x => x.CreatedAt ?? DateTime.MinValue) : q.OrderBy(x => x.CreatedAt ?? DateTime.MaxValue),
        _ => q
    };

    private IEnumerable<AqiHistoryPoint> SortHistory(IEnumerable<AqiHistoryPoint> q) => SelectedSortBy switch
    {
        "觀測時間" => SortDescending ? q.OrderByDescending(x => x.Timestamp ?? DateTime.MinValue) : q.OrderBy(x => x.Timestamp ?? DateTime.MaxValue),
        "AQI" => SortDescending ? q.OrderByDescending(x => x.AqiValue ?? -1) : q.OrderBy(x => x.AqiValue ?? double.MaxValue),
        "PM2.5" => SortDescending ? q.OrderByDescending(x => x.Pm25Value ?? -1) : q.OrderBy(x => x.Pm25Value ?? double.MaxValue),
        "測站名稱" => SortDescending ? q.OrderByDescending(x => x.sitename) : q.OrderBy(x => x.sitename),
        _ => q
    };

    private IEnumerable<CountySummaryItem> SortCounty(IEnumerable<CountySummaryItem> q) => SelectedSortBy switch
    {
        "平均 AQI" => SortDescending ? q.OrderByDescending(x => x.AverageAqi) : q.OrderBy(x => x.AverageAqi),
        "最高 AQI" => SortDescending ? q.OrderByDescending(x => x.MaxAqi) : q.OrderBy(x => x.MaxAqi),
        "平均 PM2.5" => SortDescending ? q.OrderByDescending(x => x.AveragePm25) : q.OrderBy(x => x.AveragePm25),
        "平均 UVI" => SortDescending ? q.OrderByDescending(x => x.AverageUvi ?? -1) : q.OrderBy(x => x.AverageUvi ?? double.MaxValue),
        "超標站數" => SortDescending ? q.OrderByDescending(x => x.AlertStationCount) : q.OrderBy(x => x.AlertStationCount),
        "縣市" => SortDescending ? q.OrderByDescending(x => x.County) : q.OrderBy(x => x.County),
        _ => q
    };

    private static void ReplaceCollection<T>(ObservableCollection<T> target, IEnumerable<T> items)
    {
        target.Clear();
        foreach (var item in items)
        {
            target.Add(item);
        }
    }

    private void UpdateKpisForAqi(IReadOnlyCollection<AQIdata> items, int total)
    {
        KpiCountText = $"{items.Count} / {total}";
        var validAqi = items.Where(x => x.AqiValue.HasValue).ToList();
        KpiAvgAqiText = validAqi.Count > 0 ? $"{validAqi.Average(x => x.AqiValue!.Value):0.0}" : "—";
        var max = validAqi.OrderByDescending(x => x.AqiValue!.Value).FirstOrDefault();
        KpiMaxAqiText = max?.AqiValue?.ToString("0") ?? "—";
        KpiMaxAqiSiteText = max is not null ? $"{max.county} {max.sitename}" : "尚無資料";
        KpiAlertCountText = items.Count(x => x.IsAlert).ToString();
        var validUvi = items.Where(x => x.LinkedUvi.HasValue).ToList();
        KpiAvgUviText = validUvi.Count > 0 ? $"{validUvi.Average(x => x.LinkedUvi!.Value):0.00}" : "—";
    }

    private void UpdateKpisForUv(IReadOnlyCollection<UvData> items, int total)
    {
        KpiCountText = $"{items.Count} / {total}";
        var validUvi = items.Where(x => x.UviValue.HasValue).ToList();
        KpiAvgUviText = validUvi.Count > 0 ? $"{validUvi.Average(x => x.UviValue!.Value):0.00}" : "—";
        var max = validUvi.OrderByDescending(x => x.UviValue!.Value).FirstOrDefault();
        KpiAvgAqiText = "—";
        KpiMaxAqiText = max?.UviValue?.ToString("0.00") ?? "—";
        KpiMaxAqiSiteText = max is not null ? $"{max.county} {max.sitename} (最高 UVI)" : "尚無資料";
        KpiAlertCountText = items.Count(x => x.IsAlert).ToString();
    }

    private void UpdateKpisForHistory(IReadOnlyCollection<AqiHistoryPoint> items, int total)
    {
        KpiCountText = $"{items.Count} / {total}";
        var validAqi = items.Where(x => x.AqiValue.HasValue).ToList();
        KpiAvgAqiText = validAqi.Count > 0 ? $"{validAqi.Average(x => x.AqiValue!.Value):0.0}" : "—";
        var max = validAqi.OrderByDescending(x => x.AqiValue!.Value).FirstOrDefault();
        KpiMaxAqiText = max?.AqiValue?.ToString("0") ?? "—";
        KpiMaxAqiSiteText = max is not null ? $"{max.sitename} ({max.DisplayTime})" : "尚無資料";
        KpiAlertCountText = items.Count(x => x.IsAlert).ToString();
        KpiAvgUviText = "—";
    }

    private void UpdateKpisForCounty(IReadOnlyCollection<CountySummaryItem> items, int total)
    {
        KpiCountText = $"{items.Count} / {total}";
        KpiAvgAqiText = items.Count > 0 ? $"{items.Average(x => x.AverageAqi):0.0}" : "—";
        var max = items.OrderByDescending(x => x.MaxAqi).FirstOrDefault();
        KpiMaxAqiText = max is not null ? $"{max.MaxAqi:0}" : "—";
        KpiMaxAqiSiteText = max is not null ? $"{max.County} {max.MaxAqiSiteName}" : "尚無資料";
        KpiAlertCountText = items.Sum(x => x.AlertStationCount).ToString();
        var validUvi = items.Where(x => x.AverageUvi.HasValue).ToList();
        KpiAvgUviText = validUvi.Count > 0 ? $"{validUvi.Average(x => x.AverageUvi!.Value):0.00}" : "—";
    }

    // -----------------------------------------------------------------
    // LiveCharts2 圖表更新
    // -----------------------------------------------------------------
    private static readonly string[] SeriesPalette =
    [
        "#1976D2", "#00897B", "#F57C00", "#7B1FA2", "#D32F2F",
        "#0288D1", "#5D4037", "#455A64", "#C2185B", "#388E3C"
    ];

    public void UpdateChart()
    {
        var activeFields = ChartFieldOptions.Where(f => f.IsChecked).ToList();
        var (labels, valueLookup, count) = ExtractChartData();

        if (count == 0 || activeFields.Count == 0)
        {
            ChartSeries = [];
            UpdateChartSections();
            return;
        }

        // 若歷史模式未指定單一測站且筆數過多，取最新前 60 筆維持圖表清晰與流暢
        bool truncated = false;
        const int maxChartPoints = 85;
        if (labels.Count > maxChartPoints)
        {
            labels = labels.Take(maxChartPoints).ToList();
            truncated = true;
        }
        int takeCount = labels.Count;

        // 依資料集與圖表型態建立 X 軸
        string xTitle = SelectedDataset switch
        {
            DatasetType.CountySummary => "縣市",
            DatasetType.AqiHistory when SelectedHistorySite != "全部測站" => $"{SelectedHistorySite} 觀測時間",
            DatasetType.AqiHistory => truncated ? "測站與時間（顯示前 85 筆）" : "測站與時間",
            _ => truncated ? "測站（顯示前 85 筆）" : "測站"
        };

        XAxes =
        [
            new Axis
            {
                Name = xTitle,
                Labels = labels,
                LabelsRotation = takeCount > 20 ? -50 : -20,
                TextSize = takeCount > 45 ? 9.5 : 11,
                NameTextSize = 12,
                MinStep = 1
            }
        ];

        var newSeries = new List<ISeries>();

        // 單選 AQI 且為直條圖時，依據環保署標準 6 級分色顯示（使用分層 StackedColumn 以確保圖例與色彩 100% 精準）
        if (SelectedDataset == DatasetType.AqiRealtime &&
            SelectedChartType == ChartTypeOption.Column &&
            activeFields.Count == 1 &&
            activeFields[0].Key == "aqi")
        {
            var rawValues = valueLookup("aqi").Take(takeCount).ToList();
            var levelDefs = new (string Name, string Hex, Func<double, bool> Predicate)[]
            {
                ("良好 (0-50)", "#2E7D32", v => v <= 50),
                ("普通 (51-100)", "#F9A825", v => v > 50 && v <= 100),
                ("對敏感族群不健康 (101-150)", "#EF6C00", v => v > 100 && v <= 150),
                ("對所有族群不健康 (151-200)", "#C62828", v => v > 150 && v <= 200),
                ("非常不健康 (201-300)", "#6A1B9A", v => v > 200 && v <= 300),
                ("危害 (301+)", "#4E0D14", v => v > 300)
            };

            foreach (var def in levelDefs)
            {
                var bucket = rawValues.Select(v => def.Predicate(v) && v > 0 ? (double?)v : null).ToArray();
                if (bucket.Any(x => x.HasValue))
                {
                    var color = SKColor.Parse(def.Hex);
                    newSeries.Add(new StackedColumnSeries<double?>
                    {
                        Name = def.Name,
                        Values = bucket,
                        Fill = new SolidColorPaint(color),
                        Stroke = null,
                        MaxBarWidth = 26,
                        YToolTipLabelFormatter = point =>
                            point.Model.HasValue ? $"{def.Name}: {point.Model.Value:0.#}" : string.Empty
                    });
                }
            }
        }
        else if (SelectedDataset == DatasetType.UvRealtime &&
                 SelectedChartType == ChartTypeOption.Column &&
                 activeFields.Count == 1 &&
                 activeFields[0].Key == "uvi")
        {
            var rawValues = valueLookup("uvi").Take(takeCount).ToList();
            var uvLevels = new (string Name, string Hex, Func<double, bool> Predicate)[]
            {
                ("低量級 (0-2)", "#2E7D32", v => v < 3),
                ("中量級 (3-5)", "#F9A825", v => v >= 3 && v < 6),
                ("高量級 (6-7)", "#EF6C00", v => v >= 6 && v < 8),
                ("過量級 (8-10)", "#C62828", v => v >= 8 && v < 11),
                ("危險級 (11+)", "#6A1B9A", v => v >= 11)
            };

            foreach (var def in uvLevels)
            {
                var bucket = rawValues.Select(v => def.Predicate(v) ? (double?)v : null).ToArray();
                if (bucket.Any(x => x.HasValue))
                {
                    newSeries.Add(new StackedColumnSeries<double?>
                    {
                        Name = def.Name,
                        Values = bucket,
                        Fill = new SolidColorPaint(SKColor.Parse(def.Hex)),
                        Stroke = null,
                        MaxBarWidth = 28,
                        YToolTipLabelFormatter = point =>
                            point.Model.HasValue ? $"{def.Name}: {point.Model.Value:0.00}" : string.Empty
                    });
                }
            }
        }
        else
        {
            for (int i = 0; i < activeFields.Count; i++)
            {
                var field = activeFields[i];
                var values = valueLookup(field.Key).Take(takeCount).ToArray();
                var color = SKColor.Parse(SeriesPalette[i % SeriesPalette.Length]);
                string unitSuffix = string.IsNullOrEmpty(field.Unit) ? string.Empty : $" {field.Unit}";

                ISeries series = SelectedChartType switch
                {
                    ChartTypeOption.Column => new ColumnSeries<double>
                    {
                        Name = field.DisplayName,
                        Values = values,
                        Fill = new SolidColorPaint(color),
                        Stroke = null,
                        MaxBarWidth = 22,
                        YToolTipLabelFormatter = p => $"{field.DisplayName}: {p.Model:0.##}{unitSuffix}"
                    },
                    ChartTypeOption.StackedColumn => new StackedColumnSeries<double>
                    {
                        Name = field.DisplayName,
                        Values = values,
                        Fill = new SolidColorPaint(color),
                        Stroke = null,
                        MaxBarWidth = 22,
                        YToolTipLabelFormatter = p => $"{field.DisplayName}: {p.Model:0.##}{unitSuffix}"
                    },
                    ChartTypeOption.Scatter => new ScatterSeries<double>
                    {
                        Name = field.DisplayName,
                        Values = values,
                        Fill = new SolidColorPaint(color.WithAlpha(200)),
                        Stroke = new SolidColorPaint(color, 1.5f),
                        GeometrySize = 10,
                        YToolTipLabelFormatter = p => $"{field.DisplayName}: {p.Model:0.##}{unitSuffix}"
                    },
                    _ => new LineSeries<double>
                    {
                        Name = field.DisplayName,
                        Values = values,
                        Stroke = new SolidColorPaint(color, 2.5f),
                        Fill = null,
                        GeometrySize = takeCount > 35 ? 4 : 7,
                        GeometryStroke = new SolidColorPaint(color, 2f),
                        GeometryFill = new SolidColorPaint(SKColors.White),
                        LineSmoothness = 0.25,
                        YToolTipLabelFormatter = p => $"{field.DisplayName}: {p.Model:0.##}{unitSuffix}"
                    }
                };

                newSeries.Add(series);
            }
        }

        ChartSeries = [.. newSeries];
        UpdateChartSections();
    }

    private (List<string> Labels, Func<string, IEnumerable<double>> ValueLookup, int Count) ExtractChartData()
    {
        return SelectedDataset switch
        {
            DatasetType.AqiRealtime => (
                FilteredAqiItems.Select(x => x.sitename).ToList(),
                key => FilteredAqiItems.Select(x => x.GetNumericValue(key)),
                FilteredAqiItems.Count),
            DatasetType.UvRealtime => (
                FilteredUvItems.Select(x => x.sitename).ToList(),
                key => FilteredUvItems.Select(x => x.GetNumericValue(key)),
                FilteredUvItems.Count),
            DatasetType.AqiHistory => (
                (SelectedHistorySite != "全部測站"
                    ? FilteredHistoryItems.OrderBy(x => x.Timestamp ?? DateTime.MinValue).Select(x => x.DisplayTime)
                    : FilteredHistoryItems.Select(x => $"{x.sitename} {x.Timestamp?.ToString("HH:mm")}")).ToList(),
                key => (SelectedHistorySite != "全部測站"
                    ? FilteredHistoryItems.OrderBy(x => x.Timestamp ?? DateTime.MinValue)
                    : FilteredHistoryItems.AsEnumerable()).Select(x => x.GetNumericValue(key)),
                FilteredHistoryItems.Count),
            DatasetType.CountySummary => (
                FilteredCountyItems.Select(x => x.County).ToList(),
                key => FilteredCountyItems.Select(x => x.GetNumericValue(key)),
                FilteredCountyItems.Count),
            _ => ([], _ => [], 0)
        };
    }

    private void UpdateChartSections()
    {
        if (!ShowThresholdLine)
        {
            ChartSections = [];
            return;
        }

        var sections = new List<RectangularSection>();
        var alertStroke = new SolidColorPaint(SKColor.Parse("#D32F2F"), 2f)
        {
            PathEffect = new DashEffect([6, 4])
        };

        if (SelectedDataset == DatasetType.UvRealtime)
        {
            sections.Add(new RectangularSection
            {
                Yi = Settings.UviAlertThreshold,
                Yj = Settings.UviAlertThreshold,
                Stroke = alertStroke,
                Label = $"UVI 警示線 ({Settings.UviAlertThreshold:0.#})",
                LabelSize = 11,
                LabelPaint = new SolidColorPaint(SKColor.Parse("#B71C1C"))
            });
        }
        else if (ChartFieldOptions.Any(f => f.IsChecked && f.Key is "aqi" or "avg_aqi" or "max_aqi"))
        {
            sections.Add(new RectangularSection
            {
                Yi = Settings.AqiAlertThreshold,
                Yj = Settings.AqiAlertThreshold,
                Stroke = alertStroke,
                Label = $"AQI 警示線 ({Settings.AqiAlertThreshold:0})",
                LabelSize = 11,
                LabelPaint = new SolidColorPaint(SKColor.Parse("#B71C1C"))
            });
        }
        else if (ChartFieldOptions.Any(f => f.IsChecked && f.Key is "pm25" or "avg_pm25"))
        {
            sections.Add(new RectangularSection
            {
                Yi = Settings.Pm25AlertThreshold,
                Yj = Settings.Pm25AlertThreshold,
                Stroke = alertStroke,
                Label = $"PM2.5 警示線 ({Settings.Pm25AlertThreshold:0.#})",
                LabelSize = 11,
                LabelPaint = new SolidColorPaint(SKColor.Parse("#B71C1C"))
            });
        }

        ChartSections = [.. sections];
    }

    // -----------------------------------------------------------------
    // 篩選重設、勾選快捷操作
    // -----------------------------------------------------------------
    [RelayCommand]
    private void ResetFilters()
    {
        _suppressFilterRefresh = true;
        SearchKeyword = string.Empty;
        SelectedCounty = "全部縣市";
        SelectedLevel = "全部等級";
        SelectedHistorySite = "全部測站";
        MinValueText = string.Empty;
        MaxValueText = string.Empty;
        OnlyAlerts = false;
        OnlyFavorites = false;
        SelectedSortBy = SortOptions.FirstOrDefault() ?? "預設順序";
        SortDescending = true;
        _suppressFilterRefresh = false;

        ApplyFiltersAndRefresh();
        StatusBarMessage = "已重設所有篩選條件。";
    }

    [RelayCommand]
    private void ToggleSortDirection()
    {
        SortDescending = !SortDescending;
    }

    [RelayCommand]
    private void SelectAllFiltered()
    {
        SetFilteredSelection(true);
    }

    [RelayCommand]
    private void ClearSelection()
    {
        foreach (var item in _allAqi) item.IsSelected = false;
        foreach (var item in _allUv) item.IsSelected = false;
        foreach (var item in _allHistory) item.IsSelected = false;
        foreach (var item in _allCountySummaries) item.IsSelected = false;
        RecalculateCheckedCount();
    }

    [RelayCommand]
    private void SelectAlertsOnly()
    {
        switch (SelectedDataset)
        {
            case DatasetType.AqiRealtime:
                foreach (var x in FilteredAqiItems) x.IsSelected = x.IsAlert;
                break;
            case DatasetType.UvRealtime:
                foreach (var x in FilteredUvItems) x.IsSelected = x.IsAlert;
                break;
            case DatasetType.AqiHistory:
                foreach (var x in FilteredHistoryItems) x.IsSelected = x.IsAlert;
                break;
            case DatasetType.CountySummary:
                foreach (var x in FilteredCountyItems) x.IsSelected = x.IsAlert;
                break;
        }
        RecalculateCheckedCount();
    }

    private void SetFilteredSelection(bool value)
    {
        switch (SelectedDataset)
        {
            case DatasetType.AqiRealtime:
                foreach (var x in FilteredAqiItems) x.IsSelected = value;
                break;
            case DatasetType.UvRealtime:
                foreach (var x in FilteredUvItems) x.IsSelected = value;
                break;
            case DatasetType.AqiHistory:
                foreach (var x in FilteredHistoryItems) x.IsSelected = value;
                break;
            case DatasetType.CountySummary:
                foreach (var x in FilteredCountyItems) x.IsSelected = value;
                break;
        }
        RecalculateCheckedCount();
    }

    private void RecalculateCheckedCount()
    {
        CheckedCount = SelectedDataset switch
        {
            DatasetType.AqiRealtime => FilteredAqiItems.Count(x => x.IsSelected),
            DatasetType.UvRealtime => FilteredUvItems.Count(x => x.IsSelected),
            DatasetType.AqiHistory => FilteredHistoryItems.Count(x => x.IsSelected),
            DatasetType.CountySummary => FilteredCountyItems.Count(x => x.IsSelected),
            _ => 0
        };
    }

    // -----------------------------------------------------------------
    // 匯出與設定對話框
    // -----------------------------------------------------------------
    [RelayCommand]
    private void OpenExportDialog()
    {
        if (ShowExportDialogAction is null) return;

        IReadOnlyList<object> checkedList = SelectedDataset switch
        {
            DatasetType.AqiRealtime => FilteredAqiItems.Where(x => x.IsSelected).Cast<object>().ToList(),
            DatasetType.UvRealtime => FilteredUvItems.Where(x => x.IsSelected).Cast<object>().ToList(),
            DatasetType.AqiHistory => FilteredHistoryItems.Where(x => x.IsSelected).Cast<object>().ToList(),
            DatasetType.CountySummary => FilteredCountyItems.Where(x => x.IsSelected).Cast<object>().ToList(),
            _ => []
        };

        IReadOnlyList<object> filteredList = SelectedDataset switch
        {
            DatasetType.AqiRealtime => FilteredAqiItems.Cast<object>().ToList(),
            DatasetType.UvRealtime => FilteredUvItems.Cast<object>().ToList(),
            DatasetType.AqiHistory => FilteredHistoryItems.Cast<object>().ToList(),
            DatasetType.CountySummary => FilteredCountyItems.Cast<object>().ToList(),
            _ => []
        };

        if (filteredList.Count == 0)
        {
            StatusBarMessage = "目前無可匯出之資料，請先載入資料或放寬篩選條件。";
            return;
        }

        var vm = new ExportDialogViewModel(
            _exportService,
            SelectedDataset,
            GetDatasetDisplayName(SelectedDataset),
            checkedList,
            filteredList,
            BuildFilterSummaryText(),
            Settings);

        ShowExportDialogAction(vm);

        if (vm.CompletedSummary is not null)
        {
            StatusBarMessage = $"匯出成功：{Path.GetFileName(vm.CompletedSummary.FilePath)}（{vm.CompletedSummary.RowCount} 筆，{vm.CompletedSummary.ColumnCount} 欄）";
            OnExportCompletedAction?.Invoke(vm.CompletedSummary);
        }
    }

    [RelayCommand]
    private void OpenSettingsDialog()
    {
        if (ShowSettingsDialogAction is null) return;

        var vm = new SettingsDialogViewModel(_settingsService, _cacheService, Settings);
        ShowSettingsDialogAction(vm);

        if (vm.SavedSettings is not null)
        {
            Settings = vm.SavedSettings;
            CustomUrl = Settings.ResolveUrl(Settings.AqiApiUrlTemplate);
            UpdateThresholdSummary();
            ApplyFavoritesFromSettings();
            EvaluateAllAlerts();
            RecordCurrentAlertsToLog();
            _allCountySummaries = _joinService.BuildCountySummaries(
                _allAqi, _allUv, Settings.AqiAlertThreshold, Settings.Pm25AlertThreshold);
            ApplyFiltersAndRefresh();
            ConfigureAutoRefreshTimer();
            ApplyVisualThemeAndNotify();
            StatusBarMessage = $"已儲存並套用新設定（AQI 警示：{Settings.AqiAlertThreshold:0}、PM2.5：{Settings.Pm25AlertThreshold:0.#}、UVI：{Settings.UviAlertThreshold:0.#}）";
        }
    }

    [RelayCommand]
    private void CopyRawJson()
    {
        if (!string.IsNullOrEmpty(RawJsonDisplay))
        {
            CopyTextToClipboardAction?.Invoke(RawJsonDisplay);
            StatusBarMessage = "已將原始 JSON 內容複製至剪貼簿。";
        }
    }

    [RelayCommand]
    private void ToggleAutoRefresh()
    {
        Settings.AutoRefreshEnabled = !Settings.AutoRefreshEnabled;
        _settingsService.Save(Settings);
        ConfigureAutoRefreshTimer();
        StatusBarMessage = Settings.AutoRefreshEnabled
            ? $"已開啟定時自動更新（每 {Settings.AutoRefreshIntervalMinutes} 分鐘）。"
            : "已關閉定時自動更新。";
    }

    [RelayCommand]
    private void ToggleVisualMode()
    {
        Settings.EnableLiquidGlassEffects = !Settings.EnableLiquidGlassEffects;
        _settingsService.Save(Settings);
        ApplyVisualThemeAndNotify();
        StatusBarMessage = Settings.EnableLiquidGlassEffects
            ? "已切換至「液態玻璃」視覺特效模式（30 FPS 極光＋光暈追蹤）。"
            : "已切換至「高效能／省電模式」（關閉背景動態模糊與陰影以節省資源）。";
    }

    private void ApplyVisualThemeAndNotify()
    {
        LiquidThemeManager.ApplyToApplication(Settings);
        OnPropertyChanged(nameof(IsLiquidGlassEnabled));
        OnPropertyChanged(nameof(VisualModeButtonText));
        VisualSettingsChanged?.Invoke(Settings);
    }

    // -----------------------------------------------------------------
    // v2.1 新增：關注測站、地理分佈圖、警示日誌、統計與健康建議
    // -----------------------------------------------------------------
    private void ApplyFavoritesFromSettings()
    {
        var favSet = new HashSet<string>(Settings.FavoriteSites ?? [], StringComparer.OrdinalIgnoreCase);
        foreach (var a in _allAqi)
            a.IsFavorite = favSet.Contains(a.sitename);
        foreach (var u in _allUv)
            u.IsFavorite = favSet.Contains(u.sitename);
        FavoriteCount = favSet.Count;
    }

    [RelayCommand]
    private void ToggleFavorite(object? item)
    {
        string? siteName = item switch
        {
            AQIdata a => a.sitename,
            UvData u => u.sitename,
            _ => null
        };
        if (string.IsNullOrWhiteSpace(siteName)) return;

        var favSet = new HashSet<string>(Settings.FavoriteSites ?? [], StringComparer.OrdinalIgnoreCase);
        bool nowFavorite;
        if (favSet.Contains(siteName))
        {
            favSet.Remove(siteName);
            nowFavorite = false;
        }
        else
        {
            favSet.Add(siteName);
            nowFavorite = true;
        }

        Settings.FavoriteSites = [.. favSet.OrderBy(x => x)];
        _settingsService.Save(Settings);
        ApplyFavoritesFromSettings();

        if (OnlyFavorites)
        {
            ApplyFiltersAndRefresh();
        }
        else
        {
            UpdateMapPoints();
            UpdateHealthAdvisory();
        }

        StatusBarMessage = nowFavorite
            ? $"已將「{siteName}」加入關注測站（★），目前已關注 {FavoriteCount} 站。"
            : $"已取消關注「{siteName}」。";
    }

    [RelayCommand]
    private void FocusMapStation(GeoMapPoint? pt)
    {
        if (pt is null) return;
        SelectedMapStationSummary = $"[{pt.County} {pt.SiteName}] {pt.MetricLabel} = {pt.MetricValue:0.##}（{pt.LevelText}）｜經度 {pt.Longitude:0.0000}、緯度 {pt.Latitude:0.0000}" +
                                    (pt.IsAlert ? "｜⚠ 超標警戒" : string.Empty) +
                                    (pt.IsFavorite ? "｜★ 已關注" : string.Empty);
        SearchKeyword = pt.SiteName;
        StatusBarMessage = $"已於地圖選取測站：{pt.County} {pt.SiteName}，並同步篩選資料表。";
    }

    private void RecordCurrentAlertsToLog()
    {
        var entries = new List<AlertLogEntry>();
        foreach (var a in _allAqi.Where(x => x.IsAlert))
        {
            entries.Add(new AlertLogEntry
            {
                RecordedAt = DateTime.Now,
                DataTimestamp = a.publishtime,
                Dataset = "即時 AQI",
                County = a.county,
                SiteName = a.sitename,
                MetricSummary = $"AQI {a.aqi} / PM2.5 {a.pm25}",
                Reason = a.AlertReason,
                ColorHex = a.AqiColorHex
            });
        }
        foreach (var u in _allUv.Where(x => x.IsAlert))
        {
            entries.Add(new AlertLogEntry
            {
                RecordedAt = DateTime.Now,
                DataTimestamp = u.datacreationdate,
                Dataset = "即時 UVI",
                County = u.county,
                SiteName = u.sitename,
                MetricSummary = $"UVI {u.uvi}",
                Reason = u.AlertReason,
                ColorHex = u.UviColorHex
            });
        }

        if (entries.Count > 0)
        {
            var merged = _alertLogService.RecordAlerts(entries);
            LoadAlertLogsToUi(merged);
        }
    }

    private void LoadAlertLogsToUi(List<AlertLogEntry> logs)
    {
        AlertLogs.Clear();
        foreach (var entry in logs)
        {
            AlertLogs.Add(entry);
        }
        OnPropertyChanged(nameof(AlertLogTabHeader));
    }

    [RelayCommand]
    private void ClearAlertLogs()
    {
        _alertLogService.ClearLogs();
        AlertLogs.Clear();
        OnPropertyChanged(nameof(AlertLogTabHeader));
        StatusBarMessage = "已清除所有超標警示事件日誌。";
    }

    [RelayCommand]
    private async Task ExportAlertLogsAsync()
    {
        if (AlertLogs.Count == 0)
        {
            StatusBarMessage = "目前尚無警示日誌可匯出。";
            return;
        }
        if (PickAlertLogExportPathFunc is null) return;

        string defaultName = $"TaiwanEnv_AlertLog_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
        string? path = PickAlertLogExportPathFunc(defaultName);
        if (string.IsNullOrWhiteSpace(path)) return;

        try
        {
            await _alertLogService.ExportLogsToCsvAsync(path, AlertLogs.ToList());
            StatusBarMessage = $"已匯出 {AlertLogs.Count} 筆警示日誌至 {Path.GetFileName(path)}（UTF-8 BOM CSV）。";
        }
        catch (Exception ex)
        {
            StatusBarMessage = $"匯出警示日誌失敗：{ex.Message}";
        }
    }

    private void UpdateMapPoints()
    {
        MapPoints.Clear();
        if (SelectedDataset == DatasetType.UvRealtime)
        {
            foreach (var u in FilteredUvItems)
            {
                if (u.LongitudeDecimal is double lon && u.LatitudeDecimal is double lat)
                {
                    MapPoints.Add(new GeoMapPoint
                    {
                        SiteName = u.sitename,
                        County = u.county,
                        Longitude = lon,
                        Latitude = lat,
                        MetricLabel = "UVI",
                        MetricValue = u.UviValue ?? 0,
                        LevelText = u.UviLevel,
                        ColorHex = u.UviColorHex,
                        IsAlert = u.IsAlert,
                        IsFavorite = u.IsFavorite,
                        TooltipText = $"{u.county} {u.sitename}{(u.IsFavorite ? " ★" : "")}\nUVI：{u.uvi}（{u.UviLevel}）\n發布：{u.unit}\n座標：{lon:0.0000}°E, {lat:0.0000}°N"
                    });
                }
            }
        }
        else
        {
            foreach (var a in FilteredAqiItems)
            {
                if (a.LongitudeValue is double lon && a.LatitudeValue is double lat)
                {
                    string uvText = a.LinkedUvi.HasValue ? $"\n關聯 UVI：{a.LinkedUvi:0.00}（{a.UviMatchMode}）" : string.Empty;
                    MapPoints.Add(new GeoMapPoint
                    {
                        SiteName = a.sitename,
                        County = a.county,
                        Longitude = lon,
                        Latitude = lat,
                        MetricLabel = "AQI",
                        MetricValue = a.AqiValue ?? 0,
                        LevelText = a.DisplayStatus,
                        ColorHex = a.AqiColorHex,
                        IsAlert = a.IsAlert,
                        IsFavorite = a.IsFavorite,
                        TooltipText = $"{a.county} {a.sitename}{(a.IsFavorite ? " ★" : "")}\nAQI：{a.aqi}（{a.DisplayStatus}）\nPM2.5：{a.pm25} μg/m³{uvText}\n座標：{lon:0.0000}°E, {lat:0.0000}°N" +
                                      (a.IsAlert ? $"\n⚠ {a.AlertReason}" : string.Empty)
                    });
                }
            }
        }
    }

    private void UpdateAnalyticsAndPieChart()
    {
        // 1. 描述性統計表格
        var rows = SelectedDataset switch
        {
            DatasetType.AqiRealtime => _statisticsService.BuildAqiStatistics(FilteredAqiItems),
            DatasetType.UvRealtime => _statisticsService.BuildUvStatistics(FilteredUvItems),
            DatasetType.AqiHistory => _statisticsService.BuildHistoryStatistics(FilteredHistoryItems),
            DatasetType.CountySummary => _statisticsService.BuildCountyStatistics(FilteredCountyItems),
            _ => []
        };
        ReplaceCollection(StatisticsRows, rows);

        // 2. LiveCharts2 分級圓餅圖
        var slices = _statisticsService.BuildLevelDistribution(
            SelectedDataset,
            FilteredAqiItems,
            FilteredUvItems,
            FilteredHistoryItems,
            FilteredCountyItems);

        int total = slices.Sum(s => s.Count);
        PieSeries = slices.Select(s =>
        {
            double pct = total > 0 ? s.Count * 100.0 / total : 0;
            return (ISeries)new PieSeries<int>
            {
                Name = $"{s.Label} ({s.Count})",
                Values = [s.Count],
                Fill = new SolidColorPaint(SKColor.Parse(s.ColorHex)),
                Stroke = new SolidColorPaint(SKColors.White, 1.5f),
                ToolTipLabelFormatter = _ => $"{s.Label}：{s.Count} 筆（{pct:0.0}%）"
            };
        }).ToArray();
    }

    private void UpdateHealthAdvisory()
    {
        CurrentAdvisory = _healthAdvisoryService.Evaluate(
            FilteredAqiItems,
            FilteredUvItems,
            Settings.AqiAlertThreshold,
            Settings.UviAlertThreshold);
    }

    // -----------------------------------------------------------------
    // 自動更新計時器
    // -----------------------------------------------------------------
    private void ConfigureAutoRefreshTimer()
    {
        if (Settings.AutoRefreshEnabled)
        {
            ResetCountdown();
            _autoRefreshTimer.Start();
        }
        else
        {
            _autoRefreshTimer.Stop();
            AutoRefreshStatusText = "自動更新：關閉";
        }
    }

    private void ResetCountdown()
    {
        _countdownSeconds = Math.Max(60, Settings.AutoRefreshIntervalMinutes * 60);
        UpdateAutoRefreshText();
    }

    private async void AutoRefreshTimer_Tick(object? sender, EventArgs e)
    {
        if (!Settings.AutoRefreshEnabled || IsLoading) return;

        _countdownSeconds--;
        if (_countdownSeconds <= 0)
        {
            ResetCountdown();
            await RefreshAllAsync();
        }
        else
        {
            UpdateAutoRefreshText();
        }
    }

    private void UpdateAutoRefreshText()
    {
        if (!Settings.AutoRefreshEnabled)
        {
            AutoRefreshStatusText = "自動更新：關閉";
            return;
        }
        var ts = TimeSpan.FromSeconds(Math.Max(0, _countdownSeconds));
        AutoRefreshStatusText = $"自動更新：{ts:mm\\:ss} 後";
    }

    private void UpdateThresholdSummary()
    {
        ThresholdSummaryText = $"警示門檻：AQI ≥ {Settings.AqiAlertThreshold:0} ｜ PM2.5 ≥ {Settings.Pm25AlertThreshold:0.#} ｜ UVI ≥ {Settings.UviAlertThreshold:0.#}";
    }

    private string BuildFilterSummaryText()
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(SearchKeyword)) parts.Add($"關鍵字={SearchKeyword.Trim()}");
        if (SelectedCounty != "全部縣市") parts.Add($"縣市={SelectedCounty}");
        if (SelectedLevel != "全部等級") parts.Add($"等級={SelectedLevel}");
        if (SelectedDataset == DatasetType.AqiHistory && SelectedHistorySite != "全部測站") parts.Add($"測站={SelectedHistorySite}");
        if (!string.IsNullOrWhiteSpace(MinValueText)) parts.Add($"最小值≥{MinValueText}");
        if (!string.IsNullOrWhiteSpace(MaxValueText)) parts.Add($"最大值≤{MaxValueText}");
        if (OnlyAlerts) parts.Add("僅看超標");
        return parts.Count > 0 ? string.Join("、", parts) : "無篩選（全部資料）";
    }

    private string GetSelectedChartFieldText()
    {
        var names = ChartFieldOptions.Where(x => x.IsChecked).Select(x => x.DisplayName).ToList();
        return names.Count > 0 ? string.Join("、", names) : "（無）";
    }

    public static string GetDatasetDisplayName(DatasetType dataset) => dataset switch
    {
        DatasetType.AqiRealtime => "即時空氣品質 (AQI)",
        DatasetType.UvRealtime => "即時紫外線 (UVI)",
        DatasetType.AqiHistory => "AQI 歷史小時趨勢",
        DatasetType.CountySummary => "縣市綜合比較 (AQI × UVI)",
        _ => dataset.ToString()
    };

    public static string GetChartTypeName(ChartTypeOption type) => type switch
    {
        ChartTypeOption.Column => "直條圖 (Column)",
        ChartTypeOption.Line => "折線圖 (Line)",
        ChartTypeOption.StackedColumn => "堆疊長條圖 (StackedColumn)",
        ChartTypeOption.Scatter => "散佈圖 (Scatter)",
        _ => type.ToString()
    };
}
