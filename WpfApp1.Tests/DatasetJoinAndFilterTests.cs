using WpfApp1.Models;
using WpfApp1.Services;

namespace WpfApp1.Tests;

public class DatasetJoinAndFilterTests
{
    [Fact]
    public void EnrichAqiWithUv_PrioritizesExactSiteThenCountyAverageThenNone()
    {
        var service = new DatasetJoinService();

        var aqiList = new List<AQIdata>
        {
            new() { sitename = "新竹", county = "新竹市", aqi = "40", pm25 = "10" },
            new() { sitename = "左營", county = "高雄市", aqi = "112", pm25 = "36" },
            new() { sitename = "金門", county = "金門縣", aqi = "55", pm25 = "15" }
        };

        var uvList = new List<UvData>
        {
            new() { sitename = "新竹", county = "新竹縣", uvi = "4.20", datacreationdate = "2026-12-23 11:00" },
            new() { sitename = "前鎮", county = "高雄市", uvi = "6.00", datacreationdate = "2026-12-23 11:00" },
            new() { sitename = "高雄", county = "高雄市", uvi = "8.00", datacreationdate = "2026-12-23 11:00" }
        };

        service.EnrichAqiWithUv(aqiList, uvList);

        Assert.Equal("測站精確", aqiList[0].UviMatchMode);
        Assert.Equal(4.20, aqiList[0].LinkedUvi);

        Assert.Equal("縣市平均", aqiList[1].UviMatchMode);
        Assert.Equal(7.00, aqiList[1].LinkedUvi);

        Assert.Equal("無資料", aqiList[2].UviMatchMode);
        Assert.Null(aqiList[2].LinkedUvi);
    }

    [Fact]
    public void BuildCountySummaries_NormalizesTaiCharacterAndComputesStats()
    {
        var service = new DatasetJoinService();
        var aqiList = new List<AQIdata>
        {
            new() { sitename = "臺南", county = "台南市", aqi = "80", pm25 = "20" },
            new() { sitename = "安南", county = "臺南市", aqi = "120", pm25 = "40" }
        };
        var uvList = new List<UvData>
        {
            new() { sitename = "臺南", county = "臺南市", uvi = "5.5", datacreationdate = "2026-12-23 11:00" }
        };

        var summaries = service.BuildCountySummaries(aqiList, uvList, aqiThreshold: 100, pm25Threshold: 35);

        var tainan = Assert.Single(summaries);
        Assert.Equal("臺南市", tainan.County);
        Assert.Equal(2, tainan.AqiStationCount);
        Assert.Equal(100.0, tainan.AverageAqi);
        Assert.Equal(120.0, tainan.MaxAqi);
        Assert.Equal("安南", tainan.MaxAqiSiteName);
        Assert.Equal(30.0, tainan.AveragePm25);
        Assert.Equal(5.5, tainan.AverageUvi);
        Assert.Equal(1, tainan.AlertStationCount);
        Assert.True(tainan.IsAlert);
    }

    [Fact]
    public void CountMissingNumericFields_CountsNullAndDashValues()
    {
        var items = new List<AQIdata>
        {
            new() { aqi = "30", pm25 = "", pm10 = "-", o3 = "ND", so2 = "1.1", co = "0.2", no2 = "5", wind_speed = "2.1" }
        };

        int count = DatasetJoinService.CountMissingNumericFields(items);
        Assert.Equal(3, count);
    }
}
