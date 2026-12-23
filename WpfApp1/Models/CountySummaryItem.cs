using CommunityToolkit.Mvvm.ComponentModel;

namespace WpfApp1.Models;

/// <summary>
/// 跨資料集關聯（AQI + UVI）後的縣市綜合比較列
/// </summary>
public partial class CountySummaryItem : ObservableObject
{
    public string County { get; set; } = string.Empty;
    public int AqiStationCount { get; set; }
    public double AverageAqi { get; set; }
    public double MaxAqi { get; set; }
    public string MaxAqiSiteName { get; set; } = string.Empty;
    public double AveragePm25 { get; set; }
    public double? AverageUvi { get; set; }
    public int UviStationCount { get; set; }
    public int AlertStationCount { get; set; }

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private bool _isAlert;

    [ObservableProperty]
    private string _alertReason = string.Empty;

    public string AqiLevel => DataValueParser.GetAqiLevelCategory(AverageAqi);
    public string AqiColorHex => DataValueParser.GetAqiColorHex(AverageAqi);
    public string UviLevel => DataValueParser.GetUviLevelCategory(AverageUvi);
    public string UviDisplay => AverageUvi.HasValue ? $"{AverageUvi.Value:0.00}" : "無資料";

    public double GetNumericValue(string fieldName)
    {
        return fieldName switch
        {
            "avg_aqi" => Math.Round(AverageAqi, 1),
            "max_aqi" => Math.Round(MaxAqi, 1),
            "avg_pm25" => Math.Round(AveragePm25, 1),
            "avg_uvi" => Math.Round(AverageUvi ?? 0, 2),
            "alert_count" => AlertStationCount,
            _ => 0
        };
    }
}
