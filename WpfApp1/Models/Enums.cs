namespace WpfApp1.Models;

/// <summary>
/// 系統支援的資料集視圖類型
/// </summary>
public enum DatasetType
{
    AqiRealtime,
    UvRealtime,
    AqiHistory,
    CountySummary
}

/// <summary>
/// 圖表呈現類型（承襲 ver2 四種圖表）
/// </summary>
public enum ChartTypeOption
{
    Column,
    Line,
    StackedColumn,
    Scatter
}

/// <summary>
/// 匯出檔案格式
/// </summary>
public enum ExportFormat
{
    Csv,
    Json,
    Excel
}

/// <summary>
/// 資料取得來源類型
/// </summary>
public enum DataSourceKind
{
    LiveApi,
    LocalCache,
    BundledFallback,
    ManualFile
}
