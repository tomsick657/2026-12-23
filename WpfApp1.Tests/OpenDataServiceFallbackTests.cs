using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using WpfApp1.Models;
using WpfApp1.Services;

namespace WpfApp1.Tests;

public class OpenDataServiceFallbackTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _cacheDir;
    private readonly string _fallbackDir;

    public OpenDataServiceFallbackTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"TaiwanEnvTests_{Guid.NewGuid():N}");
        _cacheDir = Path.Combine(_tempDir, "cache");
        _fallbackDir = Path.Combine(_tempDir, "fallback");
        Directory.CreateDirectory(_cacheDir);
        Directory.CreateDirectory(_fallbackDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, int, HttpResponseMessage> responder) : HttpMessageHandler
    {
        public int CallCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            CallCount++;
            return Task.FromResult(responder(request, CallCount));
        }
    }

    [Fact]
    public async Task FetchAqiAsync_LiveSuccess_SavesToCache()
    {
        string json = """[{"sitename":"基隆","county":"基隆市","aqi":"31","pm2.5":"8","status":"良好"}]""";
        var handler = new StubHttpMessageHandler((_, _) => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });
        var cache = new LocalCacheService(_cacheDir);
        var svc = new MoenvOpenDataService(new HttpClient(handler), cache, _fallbackDir, baseRetryDelayMs: 0);

        var result = await svc.FetchAqiAsync(new AppSettings { MaxRetryCount = 2 });

        Assert.Equal(DataSourceKind.LiveApi, result.SourceKind);
        Assert.Single(result.Data);
        Assert.Equal("基隆", result.Data[0].sitename);
        Assert.Equal(1, handler.CallCount);
        Assert.NotNull(await cache.TryLoadCacheAsync("aqi_realtime"));
    }

    [Fact]
    public async Task FetchAqiAsync_Http200QuotaText_FallsBackImmediatelyToCacheWithoutRetrying()
    {
        var cache = new LocalCacheService(_cacheDir);
        await cache.SaveCacheAsync(
            "aqi_realtime",
            """[{"sitename":"快取測站","county":"臺北市","aqi":"55","pm2.5":"12"}]""",
            1,
            "https://example.com");

        var handler = new StubHttpMessageHandler((_, _) => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("因受限於資源分配，每日呼叫API的次數不可大於5000次。", Encoding.UTF8, "text/plain")
        });
        var svc = new MoenvOpenDataService(new HttpClient(handler), cache, _fallbackDir, baseRetryDelayMs: 0);

        var result = await svc.FetchAqiAsync(new AppSettings { MaxRetryCount = 3 });

        Assert.Equal(DataSourceKind.LocalCache, result.SourceKind);
        Assert.Equal(1, handler.CallCount); // 配額超限不浪費重試
        Assert.Equal("快取測站", result.Data[0].sitename);
        Assert.Contains("配額受限", result.WarningMessage);
    }

    [Fact]
    public async Task FetchAqiAsync_Server500RetriesAndFallsBackToBundledJson()
    {
        await File.WriteAllTextAsync(
            Path.Combine(_fallbackDir, "aqi_fallback.json"),
            """[{"sitename":"備援測站","county":"高雄市","aqi":"70","pm2.5":"22"}]""",
            Encoding.UTF8);

        var handler = new StubHttpMessageHandler((_, _) => new HttpResponseMessage(HttpStatusCode.InternalServerError));
        var cache = new LocalCacheService(_cacheDir);
        var svc = new MoenvOpenDataService(new HttpClient(handler), cache, _fallbackDir, baseRetryDelayMs: 0);

        var result = await svc.FetchAqiAsync(new AppSettings { MaxRetryCount = 2 });

        Assert.Equal(DataSourceKind.BundledFallback, result.SourceKind);
        Assert.Equal(3, handler.CallCount); // 初次 + 2 次重試
        Assert.Equal(2, result.RetryAttempts);
        Assert.Equal("備援測站", result.Data[0].sitename);
    }

    [Fact]
    public void DeserializeFlexibleList_SupportsRecordsEnvelope()
    {
        string wrapped = """{"records":[{"sitename":"板橋","county":"新北市","aqi":"45","pm2.5":"10"}]}""";
        var list = MoenvOpenDataService.DeserializeFlexibleList<AQIdata>(wrapped);
        Assert.Single(list);
        Assert.Equal("板橋", list[0].sitename);
    }

    [Fact]
    public void DeduplicateLatestUv_KeepsLatestTimestampPerStation()
    {
        var raw = new List<UvData>
        {
            new() { sitename = "玉山", county = "南投縣", uvi = "3.2", datacreationdate = "2026-12-23 09:00" },
            new() { sitename = "玉山", county = "南投縣", uvi = "5.6", datacreationdate = "2026-12-23 11:00" },
            new() { sitename = "宜蘭", county = "宜蘭縣", uvi = "2.7", datacreationdate = "2026-12-23 11:00" }
        };

        var dedup = MoenvOpenDataService.DeduplicateLatestUv(raw);

        Assert.Equal(2, dedup.Count);
        var yushan = dedup.Single(x => x.sitename == "玉山");
        Assert.Equal("5.6", yushan.uvi);
    }
}
