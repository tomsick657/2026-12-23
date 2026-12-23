using WpfApp1.Models;

namespace WpfApp1.Tests;

public class DataParsingAndCleaningTests
{
    [Theory]
    [InlineData("42", 42.0)]
    [InlineData(" 23.5 ", 23.5)]
    [InlineData("1,234.5", 1234.5)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData("-", null)]
    [InlineData("--", null)]
    [InlineData("ND", null)]
    [InlineData("N/A", null)]
    [InlineData("維護", null)]
    [InlineData("abc", null)]
    public void ParseNullableDouble_HandlesValidAndInvalidMarkers(string? input, double? expected)
    {
        double? actual = DataValueParser.ParseNullableDouble(input);
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("121,45,24", 121.756667)]
    [InlineData("24,45,50", 24.763889)]
    [InlineData("120.30569", 120.30569)]
    [InlineData("", null)]
    [InlineData("invalid", null)]
    public void ParseDmsToDecimal_ConvertsCorrectly(string input, double? expected)
    {
        double? actual = DataValueParser.ParseDmsToDecimal(input);
        if (expected is null)
        {
            Assert.Null(actual);
        }
        else
        {
            Assert.NotNull(actual);
            Assert.InRange(Math.Abs(actual!.Value - expected.Value), 0, 0.0001);
        }
    }

    [Theory]
    [InlineData("2026/12/23 11:00:00", 2026, 12, 23, 11, 0)]
    [InlineData("2026-12-23 11:00", 2026, 12, 23, 11, 0)]
    [InlineData("2026\\/12\\/23 08:00:00", 2026, 12, 23, 8, 0)]
    public void ParseDateTime_SupportsMultipleMoenvFormats(string input, int y, int m, int d, int h, int min)
    {
        DateTime? dt = DataValueParser.ParseDateTime(input);
        Assert.Equal(new DateTime(y, m, d, h, min, 0), dt);
    }

    [Theory]
    [InlineData(25.0, "良好", "#2E7D32")]
    [InlineData(75.0, "普通", "#F9A825")]
    [InlineData(120.0, "對敏感族群不健康", "#EF6C00")]
    [InlineData(175.0, "對所有族群不健康", "#C62828")]
    [InlineData(250.0, "非常不健康", "#6A1B9A")]
    [InlineData(350.0, "危害", "#4E0D14")]
    [InlineData(null, "無資料", "#757575")]
    public void AqiClassificationAndColor_MatchesOfficialStandard(double? aqi, string expectedLevel, string expectedColor)
    {
        Assert.Equal(expectedLevel, DataValueParser.GetAqiLevelCategory(aqi));
        Assert.Equal(expectedColor, DataValueParser.GetAqiColorHex(aqi));
    }

    [Theory]
    [InlineData(1.5, "低量級")]
    [InlineData(4.0, "中量級")]
    [InlineData(6.5, "高量級")]
    [InlineData(9.2, "過量級")]
    [InlineData(11.4, "危險級")]
    [InlineData(null, "無資料")]
    public void UviClassification_MatchesOfficialStandard(double? uvi, string expectedLevel)
    {
        Assert.Equal(expectedLevel, DataValueParser.GetUviLevelCategory(uvi));
    }

    [Fact]
    public void AqiData_GetNumericValue_AndEvaluateAlert_WorkProperly()
    {
        var item = new AQIdata
        {
            sitename = "橋頭",
            county = "高雄市",
            aqi = "108",
            pm25 = "38",
            o3 = "-"
        };

        Assert.Equal(108, item.GetNumericValue("aqi"));
        Assert.Equal(38, item.GetNumericValue("pm25"));
        Assert.Equal(0, item.GetNumericValue("o3"));

        item.EvaluateAlert(100, 35);
        Assert.True(item.IsAlert);
        Assert.Contains("AQI 108 ≥ 100", item.AlertReason);
        Assert.Contains("PM2.5 38 ≥ 35", item.AlertReason);

        item.EvaluateAlert(150, 50);
        Assert.False(item.IsAlert);
        Assert.Equal(string.Empty, item.AlertReason);
    }
}
