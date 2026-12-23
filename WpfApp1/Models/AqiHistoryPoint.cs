using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace WpfApp1.Models;

/// <summary>
/// 環境部空氣品質指標（小時值歷史趨勢 aqx_p_488）資料模型
/// 注意：aqx_p_488 的欄位命名為 windspeed/winddirec/datacreationdate，與 aqx_p_432 不同
/// </summary>
public partial class AqiHistoryPoint : ObservableObject
{
    public string sitename { get; set; } = string.Empty;
    public string county { get; set; } = string.Empty;
    public string aqi { get; set; } = string.Empty;
    public string pollutant { get; set; } = string.Empty;
    public string status { get; set; } = string.Empty;
    public string so2 { get; set; } = string.Empty;
    public string so2_avg { get; set; } = string.Empty;
    public string co { get; set; } = string.Empty;
    public string co_8hr { get; set; } = string.Empty;
    public string o3 { get; set; } = string.Empty;
    public string o3_8hr { get; set; } = string.Empty;
    public string pm10 { get; set; } = string.Empty;
    public string pm10_avg { get; set; } = string.Empty;

    [JsonPropertyName("pm2.5")]
    public string pm25 { get; set; } = string.Empty;

    [JsonPropertyName("pm2.5_avg")]
    public string pm25_avg { get; set; } = string.Empty;

    public string no2 { get; set; } = string.Empty;
    public string nox { get; set; } = string.Empty;
    public string no { get; set; } = string.Empty;
    public string windspeed { get; set; } = string.Empty;
    public string winddirec { get; set; } = string.Empty;
    public string datacreationdate { get; set; } = string.Empty;
    public string longitude { get; set; } = string.Empty;
    public string latitude { get; set; } = string.Empty;
    public string siteid { get; set; } = string.Empty;
    public string unit { get; set; } = string.Empty;

    [JsonIgnore]
    [ObservableProperty]
    private bool _isSelected;

    [JsonIgnore]
    [ObservableProperty]
    private bool _isAlert;

    [JsonIgnore]
    [ObservableProperty]
    private string _alertReason = string.Empty;

    [JsonIgnore]
    public DateTime? Timestamp => DataValueParser.ParseDateTime(datacreationdate);

    [JsonIgnore]
    public string DisplayTime => Timestamp?.ToString("MM/dd HH:mm") ?? datacreationdate;

    [JsonIgnore]
    public double? AqiValue => DataValueParser.ParseNullableDouble(aqi);

    [JsonIgnore]
    public double? Pm25Value => DataValueParser.ParseNullableDouble(pm25);

    [JsonIgnore]
    public double? Pm10Value => DataValueParser.ParseNullableDouble(pm10);

    [JsonIgnore]
    public double? O3Value => DataValueParser.ParseNullableDouble(o3);

    [JsonIgnore]
    public string AqiLevelCategory => DataValueParser.GetAqiLevelCategory(AqiValue);

    [JsonIgnore]
    public string AqiColorHex => DataValueParser.GetAqiColorHex(AqiValue);

    public double GetNumericValue(string fieldName)
    {
        string? raw = fieldName switch
        {
            "aqi" => aqi,
            "pm25" => pm25,
            "pm10" => pm10,
            "o3" => o3,
            "o3_8hr" => o3_8hr,
            "so2" => so2,
            "co" => co,
            "no2" => no2,
            "windspeed" => windspeed,
            _ => null
        };

        return DataValueParser.ParseDoubleOrZero(raw);
    }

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
