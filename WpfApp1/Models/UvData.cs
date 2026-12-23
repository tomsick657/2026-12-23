using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace WpfApp1.Models;

/// <summary>
/// 環境部紫外線即時監測資料（uv_s_01）資料模型
/// </summary>
public partial class UvData : ObservableObject
{
    public string sitename { get; set; } = string.Empty;
    public string uvi { get; set; } = string.Empty;
    public string unit { get; set; } = string.Empty;
    public string county { get; set; } = string.Empty;
    public string wgs84_lon { get; set; } = string.Empty;
    public string wgs84_lat { get; set; } = string.Empty;
    public string datacreationdate { get; set; } = string.Empty;

    [JsonIgnore]
    [ObservableProperty]
    private bool _isSelected;

    [JsonIgnore]
    [ObservableProperty]
    private bool _isFavorite;

    partial void OnIsFavoriteChanged(bool value)
    {
        OnPropertyChanged(nameof(FavoriteStarText));
    }

    [JsonIgnore]
    public string FavoriteStarText => IsFavorite ? "★" : "☆";

    [JsonIgnore]
    [ObservableProperty]
    private bool _isAlert;

    [JsonIgnore]
    [ObservableProperty]
    private string _alertReason = string.Empty;

    [JsonIgnore]
    public double? UviValue
    {
        get
        {
            double? v = DataValueParser.ParseNullableDouble(uvi);
            // 環境部/氣象署常以 -999、-99 等負數代表缺值或儀器異常，統一清洗為 null
            return v.HasValue && v.Value >= 0 && v.Value <= 30 ? v.Value : null;
        }
    }

    [JsonIgnore]
    public double? LongitudeDecimal => DataValueParser.ParseDmsToDecimal(wgs84_lon);

    [JsonIgnore]
    public double? LatitudeDecimal => DataValueParser.ParseDmsToDecimal(wgs84_lat);

    [JsonIgnore]
    public DateTime? CreatedAt => DataValueParser.ParseDateTime(datacreationdate);

    [JsonIgnore]
    public string UviLevel => DataValueParser.GetUviLevelCategory(UviValue);

    [JsonIgnore]
    public string UviColorHex => DataValueParser.GetUviColorHex(UviValue);

    public double GetNumericValue(string fieldName)
    {
        return fieldName switch
        {
            "uvi" => UviValue ?? 0,
            _ => 0
        };
    }

    public void EvaluateAlert(double uviThreshold)
    {
        if (UviValue is double v && v >= uviThreshold)
        {
            IsAlert = true;
            AlertReason = $"UVI {v:0.##} ≥ {uviThreshold:0.#}";
        }
        else
        {
            IsAlert = false;
            AlertReason = string.Empty;
        }
    }
}
