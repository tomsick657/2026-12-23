namespace WpfApp1.Models;

/// <summary>
/// 台灣測站地理分佈圖繪製點位模型
/// </summary>
public class GeoMapPoint
{
    public string SiteName { get; init; } = string.Empty;
    public string County { get; init; } = string.Empty;
    public double Longitude { get; init; }
    public double Latitude { get; init; }
    public string MetricLabel { get; init; } = "AQI";
    public double MetricValue { get; init; }
    public string LevelText { get; init; } = string.Empty;
    public string ColorHex { get; init; } = "#757575";
    public bool IsAlert { get; init; }
    public bool IsFavorite { get; init; }
    public string TooltipText { get; init; } = string.Empty;
}

/// <summary>
/// 超標警示事件日誌紀錄（持久化至 %LocalAppData%\TaiwanEnvMonitor\alert_log.json）
/// </summary>
public class AlertLogEntry
{
    public DateTime RecordedAt { get; set; } = DateTime.Now;
    public string DataTimestamp { get; set; } = string.Empty;
    public string Dataset { get; set; } = string.Empty;
    public string County { get; set; } = string.Empty;
    public string SiteName { get; set; } = string.Empty;
    public string MetricSummary { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string ColorHex { get; set; } = "#C62828";
    public string DedupKey { get; set; } = string.Empty;

    public string DisplayRecordedAt => RecordedAt.ToString("MM/dd HH:mm:ss");
}

/// <summary>
/// 描述性統計分析列（Mean / Median / StdDev / P90 / Min / Max / 缺失率）
/// </summary>
public class MetricStatisticsRow
{
    public string MetricName { get; init; } = string.Empty;
    public string Unit { get; init; } = string.Empty;
    public int ValidCount { get; init; }
    public int TotalCount { get; init; }
    public string MissingRateText { get; init; } = "0.0%";
    public double Min { get; init; }
    public double Max { get; init; }
    public double Mean { get; init; }
    public double Median { get; init; }
    public double StdDev { get; init; }
    public double P90 { get; init; }
}

/// <summary>
/// 智慧健康防護建議結果
/// </summary>
public class HealthAdvisory
{
    public string OverallLevel { get; init; } = "尚無資料";
    public string BadgeColorHex { get; init; } = "#607D8B";
    public string Headline { get; init; } = "請先載入開放資料以產生健康防護建議";
    public string GeneralPublicAdvice { get; init; } = "—";
    public string SensitiveGroupAdvice { get; init; } = "—";
    public string UvProtectionAdvice { get; init; } = "—";
    public string FocusStationSummary { get; init; } = "—";
}

/// <summary>
/// 官方等級分佈統計項目（供 LiveCharts2 PieChart 綁定）
/// </summary>
public record LevelDistributionSlice(string Label, int Count, string ColorHex);
