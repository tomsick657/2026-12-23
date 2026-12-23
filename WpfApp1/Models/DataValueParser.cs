using System.Globalization;

namespace WpfApp1.Models;

/// <summary>
/// 開放資料欄位型別轉換與異常值清洗工具
/// </summary>
public static class DataValueParser
{
    private static readonly string[] InvalidMarkers = ["-", "--", "ND", "N/A", "NA", "null", "NULL", "無", "維護"];

    private static readonly string[] DateFormats =
    [
        "yyyy/MM/dd HH:mm:ss",
        "yyyy/MM/dd HH:mm",
        "yyyy-MM-dd HH:mm:ss",
        "yyyy-MM-dd HH:mm",
        "yyyy-MM-ddTHH:mm:ss",
        "yyyy-MM-dd"
    ];

    /// <summary>
    /// 安全解析可能為空值、破折號或 ND 的數值字串
    /// </summary>
    public static double? ParseNullableDouble(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        string trimmed = raw.Trim();
        foreach (string marker in InvalidMarkers)
        {
            if (string.Equals(trimmed, marker, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
        }

        if (double.TryParse(trimmed, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out double value))
        {
            return double.IsFinite(value) ? value : null;
        }

        if (double.TryParse(trimmed, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out double localValue))
        {
            return double.IsFinite(localValue) ? localValue : null;
        }

        return null;
    }

    /// <summary>
    /// 依據 ver2 慣例，若無法解析則回傳 0
    /// </summary>
    public static double ParseDoubleOrZero(string? raw)
    {
        return ParseNullableDouble(raw) ?? 0.0;
    }

    /// <summary>
    /// 將度分秒格式（例如 "121,45,24"）轉為十進位經緯度；若已為十進位則直接解析
    /// </summary>
    public static double? ParseDmsToDecimal(string? dms)
    {
        if (string.IsNullOrWhiteSpace(dms))
        {
            return null;
        }

        string trimmed = dms.Trim();
        if (!trimmed.Contains(','))
        {
            return ParseNullableDouble(trimmed);
        }

        string[] parts = trimmed.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2 || parts.Length > 3)
        {
            return null;
        }

        double? deg = ParseNullableDouble(parts[0]);
        double? min = ParseNullableDouble(parts[1]);
        double? sec = parts.Length == 3 ? ParseNullableDouble(parts[2]) : 0.0;

        if (deg is null || min is null || sec is null)
        {
            return null;
        }

        double sign = deg.Value < 0 ? -1.0 : 1.0;
        double result = sign * (Math.Abs(deg.Value) + min.Value / 60.0 + sec.Value / 3600.0);
        return Math.Round(result, 6);
    }

    /// <summary>
    /// 解析政府開放資料常見的多種時間格式
    /// </summary>
    public static DateTime? ParseDateTime(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        string normalized = raw.Trim().Replace("\\/", "/");
        if (DateTime.TryParseExact(normalized, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out DateTime dt))
        {
            return dt;
        }

        if (DateTime.TryParse(normalized, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out DateTime fallback))
        {
            return fallback;
        }

        return null;
    }

    /// <summary>
    /// 依據 AQI 數值回傳環境部標準 6 級分類名稱
    /// </summary>
    public static string GetAqiLevelCategory(double? aqi)
    {
        if (aqi is null || aqi < 0)
        {
            return "無資料";
        }

        return aqi.Value switch
        {
            <= 50 => "良好",
            <= 100 => "普通",
            <= 150 => "對敏感族群不健康",
            <= 200 => "對所有族群不健康",
            <= 300 => "非常不健康",
            _ => "危害"
        };
    }

    /// <summary>
    /// 依據 AQI 等級分類回傳標準視覺代表色
    /// </summary>
    public static string GetAqiColorHex(double? aqi)
    {
        return GetAqiLevelCategory(aqi) switch
        {
            "良好" => "#2E7D32",
            "普通" => "#F9A825",
            "對敏感族群不健康" => "#EF6C00",
            "對所有族群不健康" => "#C62828",
            "非常不健康" => "#6A1B9A",
            "危害" => "#4E0D14",
            _ => "#757575"
        };
    }

    /// <summary>
    /// 依據 UVI 數值回傳環境部/氣象署 5 級分級
    /// </summary>
    public static string GetUviLevelCategory(double? uvi)
    {
        if (uvi is null || uvi < 0)
        {
            return "無資料";
        }

        return uvi.Value switch
        {
            < 3 => "低量級",
            < 6 => "中量級",
            < 8 => "高量級",
            < 11 => "過量級",
            _ => "危險級"
        };
    }

    /// <summary>
    /// 依據 UVI 等級回傳標準視覺代表色
    /// </summary>
    public static string GetUviColorHex(double? uvi)
    {
        return GetUviLevelCategory(uvi) switch
        {
            "低量級" => "#2E7D32",
            "中量級" => "#F9A825",
            "高量級" => "#EF6C00",
            "過量級" => "#C62828",
            "危險級" => "#6A1B9A",
            _ => "#757575"
        };
    }
}
