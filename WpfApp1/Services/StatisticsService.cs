using WpfApp1.Models;

namespace WpfApp1.Services;

/// <summary>
/// 描述性統計分析與官方等級分佈計算服務
/// </summary>
public class StatisticsService
{
    /// <summary>
    /// 計算單一指標之有效筆數、缺失率、最小值、最大值、平均數、中位數、母體標準差與 P90 百分位數
    /// </summary>
    public MetricStatisticsRow ComputeMetricRow(string metricName, string unit, IReadOnlyList<double?> values)
    {
        int total = values.Count;
        var valid = values
            .Where(v => v.HasValue && double.IsFinite(v.Value))
            .Select(v => v!.Value)
            .OrderBy(v => v)
            .ToList();

        if (valid.Count == 0)
        {
            return new MetricStatisticsRow
            {
                MetricName = metricName,
                Unit = unit,
                ValidCount = 0,
                TotalCount = total,
                MissingRateText = total == 0 ? "0.0%" : "100.0%"
            };
        }

        int n = valid.Count;
        double min = valid[0];
        double max = valid[n - 1];
        double mean = valid.Average();
        double median = n % 2 == 1
            ? valid[n / 2]
            : (valid[(n / 2) - 1] + valid[n / 2]) / 2.0;

        double variance = valid.Sum(v => Math.Pow(v - mean, 2)) / n;
        double stdDev = Math.Sqrt(variance);
        double p90 = ComputePercentile(valid, 0.90);
        double missingRate = total > 0 ? (total - n) * 100.0 / total : 0.0;

        return new MetricStatisticsRow
        {
            MetricName = metricName,
            Unit = unit,
            ValidCount = n,
            TotalCount = total,
            MissingRateText = $"{missingRate:0.0}%",
            Min = Math.Round(min, 2),
            Max = Math.Round(max, 2),
            Mean = Math.Round(mean, 2),
            Median = Math.Round(median, 2),
            StdDev = Math.Round(stdDev, 2),
            P90 = Math.Round(p90, 2)
        };
    }

    private static double ComputePercentile(IReadOnlyList<double> sortedValues, double p)
    {
        if (sortedValues.Count == 0) return 0;
        if (sortedValues.Count == 1) return sortedValues[0];

        double rank = p * (sortedValues.Count - 1);
        int low = (int)Math.Floor(rank);
        int high = (int)Math.Ceiling(rank);
        double fraction = rank - low;

        return sortedValues[low] + fraction * (sortedValues[high] - sortedValues[low]);
    }

    public List<MetricStatisticsRow> BuildAqiStatistics(IReadOnlyList<AQIdata> items) =>
    [
        ComputeMetricRow("AQI", "指標", items.Select(x => x.AqiValue).ToList()),
        ComputeMetricRow("PM2.5", "μg/m³", items.Select(x => x.Pm25Value).ToList()),
        ComputeMetricRow("PM10", "μg/m³", items.Select(x => x.Pm10Value).ToList()),
        ComputeMetricRow("O3", "ppb", items.Select(x => x.O3Value).ToList()),
        ComputeMetricRow("關聯 UVI", "指數", items.Select(x => x.LinkedUvi).ToList())
    ];

    public List<MetricStatisticsRow> BuildUvStatistics(IReadOnlyList<UvData> items) =>
    [
        ComputeMetricRow("紫外線指數 (UVI)", "指數", items.Select(x => x.UviValue).ToList())
    ];

    public List<MetricStatisticsRow> BuildHistoryStatistics(IReadOnlyList<AqiHistoryPoint> items) =>
    [
        ComputeMetricRow("AQI", "指標", items.Select(x => x.AqiValue).ToList()),
        ComputeMetricRow("PM2.5", "μg/m³", items.Select(x => x.Pm25Value).ToList()),
        ComputeMetricRow("PM10", "μg/m³", items.Select(x => x.Pm10Value).ToList()),
        ComputeMetricRow("O3", "ppb", items.Select(x => x.O3Value).ToList())
    ];

    public List<MetricStatisticsRow> BuildCountyStatistics(IReadOnlyList<CountySummaryItem> items) =>
    [
        ComputeMetricRow("平均 AQI", "指標", items.Select(x => (double?)x.AverageAqi).ToList()),
        ComputeMetricRow("最高 AQI", "指標", items.Select(x => (double?)x.MaxAqi).ToList()),
        ComputeMetricRow("平均 PM2.5", "μg/m³", items.Select(x => (double?)x.AveragePm25).ToList()),
        ComputeMetricRow("平均 UVI", "指數", items.Select(x => x.AverageUvi).ToList())
    ];

    /// <summary>
    /// 計算各官方等級筆數分佈（供 LiveCharts2 PieChart 繪製）
    /// </summary>
    public List<LevelDistributionSlice> BuildLevelDistribution(
        DatasetType dataset,
        IReadOnlyList<AQIdata> aqiItems,
        IReadOnlyList<UvData> uvItems,
        IReadOnlyList<AqiHistoryPoint> historyItems,
        IReadOnlyList<CountySummaryItem> countyItems)
    {
        if (dataset == DatasetType.UvRealtime)
        {
            string[] order = ["低量級", "中量級", "高量級", "過量級", "危險級", "無資料"];
            string[] colors = ["#2E7D32", "#F9A825", "#EF6C00", "#C62828", "#6A1B9A", "#757575"];
            var groups = uvItems.GroupBy(x => x.UviLevel).ToDictionary(g => g.Key, g => g.Count());
            return order
                .Select((label, idx) => new LevelDistributionSlice(label, groups.GetValueOrDefault(label, 0), colors[idx]))
                .Where(s => s.Count > 0)
                .ToList();
        }

        IEnumerable<string> categories = dataset switch
        {
            DatasetType.AqiRealtime => aqiItems.Select(x => x.AqiLevelCategory),
            DatasetType.AqiHistory => historyItems.Select(x => x.AqiLevelCategory),
            DatasetType.CountySummary => countyItems.Select(x => x.AqiLevel),
            _ => []
        };

        string[] aqiOrder = ["良好", "普通", "對敏感族群不健康", "對所有族群不健康", "非常不健康", "危害", "無資料"];
        string[] aqiColors = ["#2E7D32", "#F9A825", "#EF6C00", "#C62828", "#6A1B9A", "#4E0D14", "#757575"];
        var map = categories.GroupBy(c => c).ToDictionary(g => g.Key, g => g.Count());

        return aqiOrder
            .Select((label, idx) => new LevelDistributionSlice(label, map.GetValueOrDefault(label, 0), aqiColors[idx]))
            .Where(s => s.Count > 0)
            .ToList();
    }
}
