using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace WpfApp1.Models;

/// <summary>
/// 環境部即時空氣品質指標（aqx_p_432）資料模型
/// 完整保留 ver2 所有 24 個 JSON 屬性，並擴充 MVVM 選取、跨表關聯 UVI 與超標警示狀態
/// </summary>
public partial class AQIdata : ObservableObject
{
    public string sitename { get; set; } = string.Empty;
    public string county { get; set; } = string.Empty;
    public string aqi { get; set; } = string.Empty;
    public string pollutant { get; set; } = string.Empty;
    public string status { get; set; } = string.Empty;
    public string so2 { get; set; } = string.Empty;
    public string co { get; set; } = string.Empty;
    public string o3 { get; set; } = string.Empty;
    public string o3_8hr { get; set; } = string.Empty;
    public string pm10 { get; set; } = string.Empty;

    [JsonPropertyName("pm2.5")]
    public string pm25 { get; set; } = string.Empty;

    public string no2 { get; set; } = string.Empty;
    public string nox { get; set; } = string.Empty;
    public string no { get; set; } = string.Empty;
    public string wind_speed { get; set; } = string.Empty;
    public string wind_direc { get; set; } = string.Empty;
    public string publishtime { get; set; } = string.Empty;
    public string co_8hr { get; set; } = string.Empty;

    [JsonPropertyName("pm2.5_avg")]
    public string pm25_avg { get; set; } = string.Empty;

    public string pm10_avg { get; set; } = string.Empty;
    public string so2_avg { get; set; } = string.Empty;
    public string longitude { get; set; } = string.Empty;
    public string latitude { get; set; } = string.Empty;
    public string siteid { get; set; } = string.Empty;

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
    [ObservableProperty]
    private double? _linkedUvi;

    [JsonIgnore]
    [ObservableProperty]
    private string _linkedUviLevel = "無資料";

    [JsonIgnore]
    [ObservableProperty]
    private string _uviMatchMode = "未關聯";

    [JsonIgnore]
    public double? AqiValue => DataValueParser.ParseNullableDouble(aqi);

    [JsonIgnore]
    public double? Pm25Value => DataValueParser.ParseNullableDouble(pm25);

    [JsonIgnore]
    public double? Pm10Value => DataValueParser.ParseNullableDouble(pm10);

    [JsonIgnore]
    public double? O3Value => DataValueParser.ParseNullableDouble(o3);

    [JsonIgnore]
    public double? O3_8hrValue => DataValueParser.ParseNullableDouble(o3_8hr);

    [JsonIgnore]
    public double? So2Value => DataValueParser.ParseNullableDouble(so2);

    [JsonIgnore]
    public double? CoValue => DataValueParser.ParseNullableDouble(co);

    [JsonIgnore]
    public double? No2Value => DataValueParser.ParseNullableDouble(no2);

    [JsonIgnore]
    public double? WindSpeedValue => DataValueParser.ParseNullableDouble(wind_speed);

    [JsonIgnore]
    public double? LongitudeValue => DataValueParser.ParseNullableDouble(longitude);

    [JsonIgnore]
    public double? LatitudeValue => DataValueParser.ParseNullableDouble(latitude);

    [JsonIgnore]
    public DateTime? PublishDateTime => DataValueParser.ParseDateTime(publishtime);

    [JsonIgnore]
    public string AqiLevelCategory => DataValueParser.GetAqiLevelCategory(AqiValue);

    [JsonIgnore]
    public string AqiColorHex => DataValueParser.GetAqiColorHex(AqiValue);

    [JsonIgnore]
    public string DisplayStatus => string.IsNullOrWhiteSpace(status) ? AqiLevelCategory : status;

    /// <summary>
    /// 依據欄位名稱安全取得數值（承襲 ver2，若為空字串、"-" 或 "ND" 則回傳 0）
    /// </summary>
    public double GetNumericValue(string fieldName)
    {
        string? raw = fieldName switch
        {
            "aqi" => aqi,
            "so2" => so2,
            "co" => co,
            "o3" => o3,
            "o3_8hr" => o3_8hr,
            "pm10" => pm10,
            "pm25" => pm25,
            "no2" => no2,
            "nox" => nox,
            "no" => no,
            "wind_speed" => wind_speed,
            "wind_direc" => wind_direc,
            "co_8hr" => co_8hr,
            "pm25_avg" => pm25_avg,
            "pm10_avg" => pm10_avg,
            "so2_avg" => so2_avg,
            "linked_uvi" => LinkedUvi?.ToString(System.Globalization.CultureInfo.InvariantCulture),
            _ => null
        };

        return DataValueParser.ParseDoubleOrZero(raw);
    }

    /// <summary>
    /// 依設定閾值評估此測站是否觸發超標警示
    /// </summary>
    public void EvaluateAlert(double aqiThreshold, double pm25Threshold)
    {
        var reasons = new List<string>();
        if (AqiValue is double a && a >= aqiThreshold)
        {
            reasons.Add($"AQI {a:0} ≥ {aqiThreshold:0}");
        }
        if (Pm25Value is double p && p >= pm25Threshold)
        {
            reasons.Add($"PM2.5 {p:0.#} ≥ {pm25Threshold:0.#}");
        }

        IsAlert = reasons.Count > 0;
        AlertReason = reasons.Count > 0 ? string.Join("；", reasons) : string.Empty;
    }
}
