using WpfApp1.Models;

namespace WpfApp1.Services;

/// <summary>
/// 跨資料集關聯（AQI × UVI）、縣市綜合彙總與資料品質統計服務
/// </summary>
public class DatasetJoinService
{
    /// <summary>
    /// 將紫外線即時資料關聯至各 AQI 測站：優先「測站精確比對」，次之「同縣市平均回退」
    /// </summary>
    public void EnrichAqiWithUv(IList<AQIdata> aqiList, IReadOnlyList<UvData> uvList)
    {
        if (uvList.Count == 0)
        {
            foreach (var aqi in aqiList)
            {
                aqi.LinkedUvi = null;
                aqi.LinkedUviLevel = "無資料";
                aqi.UviMatchMode = "無資料";
            }
            return;
        }

        var uvBySite = uvList
            .Where(u => u.UviValue.HasValue && !string.IsNullOrWhiteSpace(u.sitename))
            .GroupBy(u => NormalizeStationName(u.sitename), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.CreatedAt ?? DateTime.MinValue).First().UviValue!.Value, StringComparer.OrdinalIgnoreCase);

        var uvByCounty = uvList
            .Where(u => u.UviValue.HasValue && !string.IsNullOrWhiteSpace(u.county))
            .GroupBy(u => NormalizeCountyName(u.county), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => Math.Round(g.Average(x => x.UviValue!.Value), 2), StringComparer.OrdinalIgnoreCase);

        foreach (var aqi in aqiList)
        {
            string siteKey = NormalizeStationName(aqi.sitename);
            string countyKey = NormalizeCountyName(aqi.county);

            if (uvBySite.TryGetValue(siteKey, out double exactUvi))
            {
                aqi.LinkedUvi = Math.Round(exactUvi, 2);
                aqi.LinkedUviLevel = DataValueParser.GetUviLevelCategory(exactUvi);
                aqi.UviMatchMode = "測站精確";
            }
            else if (uvByCounty.TryGetValue(countyKey, out double countyAvgUvi))
            {
                aqi.LinkedUvi = countyAvgUvi;
                aqi.LinkedUviLevel = DataValueParser.GetUviLevelCategory(countyAvgUvi);
                aqi.UviMatchMode = "縣市平均";
            }
            else
            {
                aqi.LinkedUvi = null;
                aqi.LinkedUviLevel = "無資料";
                aqi.UviMatchMode = "無資料";
            }
        }
    }

    /// <summary>
    /// 依據 AQI 與 UVI 建置各縣市綜合比較彙總表
    /// </summary>
    public List<CountySummaryItem> BuildCountySummaries(
        IReadOnlyList<AQIdata> aqiList,
        IReadOnlyList<UvData> uvList,
        double aqiThreshold,
        double pm25Threshold)
    {
        var uvByCounty = uvList
            .Where(u => u.UviValue.HasValue && !string.IsNullOrWhiteSpace(u.county))
            .GroupBy(u => NormalizeCountyName(u.county), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                g => g.Key,
                g => (Avg: Math.Round(g.Average(x => x.UviValue!.Value), 2), Count: g.Count()),
                StringComparer.OrdinalIgnoreCase);

        var summaries = aqiList
            .Where(a => !string.IsNullOrWhiteSpace(a.county))
            .GroupBy(a => NormalizeCountyName(a.county), StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                var validAqi = g.Where(x => x.AqiValue.HasValue).ToList();
                var validPm25 = g.Where(x => x.Pm25Value.HasValue).ToList();
                var maxItem = validAqi.OrderByDescending(x => x.AqiValue!.Value).FirstOrDefault();

                double avgAqi = validAqi.Count > 0 ? Math.Round(validAqi.Average(x => x.AqiValue!.Value), 1) : 0;
                double maxAqi = maxItem?.AqiValue ?? 0;
                double avgPm25 = validPm25.Count > 0 ? Math.Round(validPm25.Average(x => x.Pm25Value!.Value), 1) : 0;
                int alertCount = g.Count(x =>
                    (x.AqiValue.HasValue && x.AqiValue.Value >= aqiThreshold) ||
                    (x.Pm25Value.HasValue && x.Pm25Value.Value >= pm25Threshold));

                uvByCounty.TryGetValue(g.Key, out var uvInfo);

                bool isAlert = alertCount > 0 || avgAqi >= aqiThreshold;
                string reason = alertCount > 0
                    ? $"{alertCount} 站超標"
                    : avgAqi >= aqiThreshold
                        ? $"均 AQI {avgAqi:0.0} ≥ {aqiThreshold:0}"
                        : string.Empty;

                return new CountySummaryItem
                {
                    County = g.Key,
                    AqiStationCount = g.Count(),
                    AverageAqi = avgAqi,
                    MaxAqi = maxAqi,
                    MaxAqiSiteName = maxItem?.sitename ?? "-",
                    AveragePm25 = avgPm25,
                    AverageUvi = uvInfo.Count > 0 ? uvInfo.Avg : null,
                    UviStationCount = uvInfo.Count,
                    AlertStationCount = alertCount,
                    IsAlert = isAlert,
                    AlertReason = reason
                };
            })
            .OrderByDescending(s => s.AverageAqi)
            .ThenBy(s => s.County)
            .ToList();

        return summaries;
    }

    /// <summary>
    /// 統計 AQI 原始資料中缺失或無效的數值欄位數量
    /// </summary>
    public static int CountMissingNumericFields(IEnumerable<AQIdata> items)
    {
        int missing = 0;
        foreach (var item in items)
        {
            if (DataValueParser.ParseNullableDouble(item.aqi) is null) missing++;
            if (DataValueParser.ParseNullableDouble(item.pm25) is null) missing++;
            if (DataValueParser.ParseNullableDouble(item.pm10) is null) missing++;
            if (DataValueParser.ParseNullableDouble(item.o3) is null) missing++;
            if (DataValueParser.ParseNullableDouble(item.so2) is null) missing++;
            if (DataValueParser.ParseNullableDouble(item.co) is null) missing++;
            if (DataValueParser.ParseNullableDouble(item.no2) is null) missing++;
            if (DataValueParser.ParseNullableDouble(item.wind_speed) is null) missing++;
        }
        return missing;
    }

    /// <summary>
    /// 將台/臺統一標準化以提升跨資料集比對命中率
    /// </summary>
    public static string NormalizeCountyName(string county)
    {
        return county.Trim().Replace('台', '臺');
    }

    public static string NormalizeStationName(string name)
    {
        return name.Trim().Replace('台', '臺');
    }
}
