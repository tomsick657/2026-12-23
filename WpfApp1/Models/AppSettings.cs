using System.IO;

namespace WpfApp1.Models;

/// <summary>
/// 系統組態設定模型（序列化至 %LocalAppData%\TaiwanEnvMonitor\settings.json）
/// </summary>
public class AppSettings
{
    /// <summary>
    /// 環境部公開測試 API Key。若配額耗盡，請至 https://data.moenv.gov.tw/api_term 註冊個人金鑰並於設定頁替換。
    /// </summary>
    public const string DefaultPublicApiKey = "58d6040c-dca7-407f-a244-d0bfdfa8144a";

    public string ApiKey { get; set; } = DefaultPublicApiKey;

    public string AqiApiUrlTemplate { get; set; } =
        "https://data.moenv.gov.tw/api/v2/aqx_p_432?api_key={api_key}&limit=1000&sort=ImportDate%20desc&format=JSON";

    public string UvApiUrlTemplate { get; set; } =
        "https://data.moenv.gov.tw/api/v2/uv_s_01?api_key={api_key}&limit=200&format=JSON";

    public string HistoryApiUrlTemplate { get; set; } =
        "https://data.moenv.gov.tw/api/v2/aqx_p_488?api_key={api_key}&limit=500&format=JSON";

    public bool AutoRefreshEnabled { get; set; } = false;
    public int AutoRefreshIntervalMinutes { get; set; } = 10;

    public double AqiAlertThreshold { get; set; } = 100;
    public double Pm25AlertThreshold { get; set; } = 35;
    public double UviAlertThreshold { get; set; } = 8;

    public int HttpTimeoutSeconds { get; set; } = 10;
    public int MaxRetryCount { get; set; } = 3;

    public string DefaultExportDirectory { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "TaiwanEnvExports");

    public ExportFormat DefaultExportFormat { get; set; } = ExportFormat.Csv;

    /// <summary>
    /// 模擬離線模式開關（便於測試或展示快取降級情境）
    /// </summary>
    public bool SimulateOfflineMode { get; set; } = false;

    /// <summary>
    /// 使用者關注（釘選 ★）的測站名稱清單
    /// </summary>
    public List<string> FavoriteSites { get; set; } = [];

    /// <summary>
    /// 是否啟用液態玻璃（Liquid Glass）動態極光與光影特效；關閉即切換為「高效能／省電模式」
    /// </summary>
    public bool EnableLiquidGlassEffects { get; set; } = true;

    /// <summary>
    /// 背景極光柔焦模糊半徑（20 ~ 120）
    /// </summary>
    public double GlassBlurRadius { get; set; } = 70;

    /// <summary>
    /// 玻璃卡片基底不透明度（0.60 ~ 0.96；高對比保護區將自動保底 >= 0.91）
    /// </summary>
    public double GlassOpacity { get; set; } = 0.84;

    /// <summary>
    /// 光暈、投影與高光掃過強度（0.0 ~ 1.0）
    /// </summary>
    public double GlowIntensity { get; set; } = 0.75;

    public string ResolveUrl(string template)
    {
        string key = string.IsNullOrWhiteSpace(ApiKey) ? DefaultPublicApiKey : ApiKey.Trim();
        return template.Replace("{api_key}", Uri.EscapeDataString(key), StringComparison.OrdinalIgnoreCase);
    }

    public AppSettings Clone()
    {
        return new AppSettings
        {
            ApiKey = ApiKey,
            AqiApiUrlTemplate = AqiApiUrlTemplate,
            UvApiUrlTemplate = UvApiUrlTemplate,
            HistoryApiUrlTemplate = HistoryApiUrlTemplate,
            AutoRefreshEnabled = AutoRefreshEnabled,
            AutoRefreshIntervalMinutes = AutoRefreshIntervalMinutes,
            AqiAlertThreshold = AqiAlertThreshold,
            Pm25AlertThreshold = Pm25AlertThreshold,
            UviAlertThreshold = UviAlertThreshold,
            HttpTimeoutSeconds = HttpTimeoutSeconds,
            MaxRetryCount = MaxRetryCount,
            DefaultExportDirectory = DefaultExportDirectory,
            DefaultExportFormat = DefaultExportFormat,
            SimulateOfflineMode = SimulateOfflineMode,
            FavoriteSites = [.. FavoriteSites],
            EnableLiquidGlassEffects = EnableLiquidGlassEffects,
            GlassBlurRadius = GlassBlurRadius,
            GlassOpacity = GlassOpacity,
            GlowIntensity = GlowIntensity
        };
    }
}
