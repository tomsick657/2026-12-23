using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using WpfApp1.Models;

namespace WpfApp1.Services;

public interface IOpenDataService
{
    Task<FetchResult<AQIdata>> FetchAqiAsync(AppSettings settings, string? customUrlOverride = null, CancellationToken ct = default);
    Task<FetchResult<UvData>> FetchUvAsync(AppSettings settings, CancellationToken ct = default);
    Task<FetchResult<AqiHistoryPoint>> FetchHistoryAsync(AppSettings settings, CancellationToken ct = default);
    Task<FetchResult<T>> LoadFromManualFileAsync<T>(string filePath);
}

/// <summary>
/// 環境部開放資料（data.moenv.gov.tw）介接服務
/// 支援：JSON Array / records 物件相容解析、HTTP 200 配額超限純文字偵測、指數退避重試、4 層降級（即時 → 快取 → 內建備援 → 手動選檔）
/// </summary>
public class MoenvOpenDataService : IOpenDataService
{
    private readonly HttpClient _httpClient;
    private readonly ICacheService _cacheService;
    private readonly string _fallbackBaseDir;
    private readonly int _baseRetryDelayMs;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public MoenvOpenDataService(
        HttpClient httpClient,
        ICacheService cacheService,
        string? fallbackBaseDir = null,
        int baseRetryDelayMs = 400)
    {
        _httpClient = httpClient;
        _cacheService = cacheService;
        _fallbackBaseDir = fallbackBaseDir ?? Path.Combine(AppContext.BaseDirectory, "Data");
        _baseRetryDelayMs = Math.Max(0, baseRetryDelayMs);
    }

    public async Task<FetchResult<AQIdata>> FetchAqiAsync(
        AppSettings settings,
        string? customUrlOverride = null,
        CancellationToken ct = default)
    {
        string url = string.IsNullOrWhiteSpace(customUrlOverride)
            ? settings.ResolveUrl(settings.AqiApiUrlTemplate)
            : customUrlOverride.Trim();

        var result = await FetchWithFallbackAsync<AQIdata>(
            cacheKey: "aqi_realtime",
            fallbackFileName: "aqi_fallback.json",
            datasetLabel: "即時 AQI (aqx_p_432)",
            url: url,
            settings: settings,
            postProcess: DeduplicateLatestAqi,
            ct: ct);

        int missingCount = DatasetJoinService.CountMissingNumericFields(result.Data);
        return new FetchResult<AQIdata>
        {
            Data = result.Data,
            RawJson = result.RawJson,
            SourceKind = result.SourceKind,
            SourceDescription = result.SourceDescription,
            FetchedAt = result.FetchedAt,
            ElapsedMs = result.ElapsedMs,
            RetryAttempts = result.RetryAttempts,
            WarningMessage = result.WarningMessage,
            CleanedNullFieldCount = missingCount
        };
    }

    public Task<FetchResult<UvData>> FetchUvAsync(AppSettings settings, CancellationToken ct = default)
    {
        string url = settings.ResolveUrl(settings.UvApiUrlTemplate);
        return FetchWithFallbackAsync<UvData>(
            cacheKey: "uv_realtime",
            fallbackFileName: "uv_fallback.json",
            datasetLabel: "即時紫外線 (uv_s_01)",
            url: url,
            settings: settings,
            postProcess: DeduplicateLatestUv,
            ct: ct);
    }

    public Task<FetchResult<AqiHistoryPoint>> FetchHistoryAsync(AppSettings settings, CancellationToken ct = default)
    {
        string url = settings.ResolveUrl(settings.HistoryApiUrlTemplate);
        return FetchWithFallbackAsync<AqiHistoryPoint>(
            cacheKey: "aqi_history",
            fallbackFileName: "history_fallback.json",
            datasetLabel: "AQI 小時歷史 (aqx_p_488)",
            url: url,
            settings: settings,
            postProcess: list => list
                .OrderByDescending(x => x.Timestamp ?? DateTime.MinValue)
                .ThenBy(x => x.sitename)
                .ToList(),
            ct: ct);
    }

    public async Task<FetchResult<T>> LoadFromManualFileAsync<T>(string filePath)
    {
        var sw = Stopwatch.StartNew();
        string raw = await File.ReadAllTextAsync(filePath, Encoding.UTF8);
        var list = DeserializeFlexibleList<T>(raw);
        string pretty = JsonSerializer.Serialize(list, JsonOptions);
        sw.Stop();

        return new FetchResult<T>
        {
            Data = list,
            RawJson = pretty,
            SourceKind = DataSourceKind.ManualFile,
            SourceDescription = $"手動選取 ({Path.GetFileName(filePath)})",
            FetchedAt = DateTime.Now,
            ElapsedMs = sw.ElapsedMilliseconds,
            WarningMessage = $"已手動載入本機檔案：{Path.GetFileName(filePath)}"
        };
    }

    private async Task<FetchResult<T>> FetchWithFallbackAsync<T>(
        string cacheKey,
        string fallbackFileName,
        string datasetLabel,
        string url,
        AppSettings settings,
        Func<List<T>, List<T>>? postProcess,
        CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        int retryAttempts = 0;
        string? failureReason = null;

        // 1. 若未啟用模擬離線模式，嘗試連線至即時 API（含指數退避重試）
        if (settings.SimulateOfflineMode)
        {
            failureReason = "目前處於「模擬離線模式」（可於系統設定中關閉）。";
        }
        else if (string.IsNullOrWhiteSpace(url))
        {
            failureReason = "API 端點網址為空。";
        }
        else
        {
            int maxAttempts = Math.Max(1, settings.MaxRetryCount + 1);
            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                    timeoutCts.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(settings.HttpTimeoutSeconds, 2, 60)));

                    using var response = await _httpClient.GetAsync(url, timeoutCts.Token);
                    string body = await ReadUtf8BodyAsync(response, timeoutCts.Token);

                    if (!response.IsSuccessStatusCode)
                    {
                        bool transient = response.StatusCode == HttpStatusCode.TooManyRequests ||
                                         (int)response.StatusCode >= 500;
                        failureReason = $"HTTP {(int)response.StatusCode} ({response.ReasonPhrase})";
                        if (transient && attempt < maxAttempts)
                        {
                            retryAttempts++;
                            await DelayBackoffAsync(attempt, ct);
                            continue;
                        }
                        break;
                    }

                    // 關鍵防雷：環境部 API 配額超限時仍回傳 HTTP 200 與中文純文字訊息
                    ValidateJsonPayload(body);

                    var parsed = DeserializeFlexibleList<T>(body);
                    if (parsed.Count == 0)
                    {
                        failureReason = "API 回傳成功但資料陣列為空。";
                        break;
                    }

                    var finalList = postProcess is not null ? postProcess(parsed) : parsed;
                    string prettyJson = JsonSerializer.Serialize(finalList, JsonOptions);

                    // 寫入本機快取（存原始 JSON 以利偵錯與一致性）
                    await _cacheService.SaveCacheAsync(cacheKey, body, parsed.Count, url);
                    sw.Stop();

                    return new FetchResult<T>
                    {
                        Data = finalList,
                        RawJson = prettyJson,
                        SourceKind = DataSourceKind.LiveApi,
                        SourceDescription = $"即時 API（{datasetLabel}）",
                        FetchedAt = DateTime.Now,
                        ElapsedMs = sw.ElapsedMilliseconds,
                        RetryAttempts = retryAttempts
                    };
                }
                catch (ApiQuotaExceededException ex)
                {
                    // 配額超限無需重試，立即降級
                    failureReason = ex.Message;
                    break;
                }
                catch (OperationCanceledException) when (!ct.IsCancellationRequested)
                {
                    failureReason = $"連線逾時（超過 {settings.HttpTimeoutSeconds} 秒）";
                    if (attempt < maxAttempts)
                    {
                        retryAttempts++;
                        await DelayBackoffAsync(attempt, ct);
                        continue;
                    }
                }
                catch (HttpRequestException ex)
                {
                    failureReason = $"網路連線失敗：{ex.Message}";
                    if (attempt < maxAttempts)
                    {
                        retryAttempts++;
                        await DelayBackoffAsync(attempt, ct);
                        continue;
                    }
                }
                catch (JsonException ex)
                {
                    failureReason = $"JSON 格式解析失敗：{ex.Message}";
                    break;
                }
                catch (UriFormatException ex)
                {
                    failureReason = $"網址格式無效：{ex.Message}";
                    break;
                }
                catch (InvalidOperationException ex)
                {
                    failureReason = $"無效的請求設定：{ex.Message}";
                    break;
                }
            }
        }

        // 2. 降級至本機快取
        var cache = await _cacheService.TryLoadCacheAsync(cacheKey);
        if (cache is not null)
        {
            try
            {
                var cachedList = DeserializeFlexibleList<T>(cache.RawJson);
                if (cachedList.Count > 0)
                {
                    var finalList = postProcess is not null ? postProcess(cachedList) : cachedList;
                    string prettyJson = JsonSerializer.Serialize(finalList, JsonOptions);
                    sw.Stop();
                    return new FetchResult<T>
                    {
                        Data = finalList,
                        RawJson = prettyJson,
                        SourceKind = DataSourceKind.LocalCache,
                        SourceDescription = $"本機快取（{cache.CachedAt:MM/dd HH:mm}）",
                        FetchedAt = cache.CachedAt,
                        ElapsedMs = sw.ElapsedMilliseconds,
                        RetryAttempts = retryAttempts,
                        WarningMessage = $"無法取得即時資料（{failureReason}），已自動降級至本機快取（快取時間：{cache.CachedAt:yyyy/MM/dd HH:mm:ss}）。"
                    };
                }
            }
            catch
            {
                // 快取損毀時繼續嘗試內建備援
            }
        }

        // 3. 降級至隨附內建備援 JSON（Data\*_fallback.json）
        string fallbackPath = Path.Combine(_fallbackBaseDir, fallbackFileName);
        if (File.Exists(fallbackPath))
        {
            string fallbackJson = await File.ReadAllTextAsync(fallbackPath, Encoding.UTF8);
            var fallbackList = DeserializeFlexibleList<T>(fallbackJson);
            var finalList = postProcess is not null ? postProcess(fallbackList) : fallbackList;
            string prettyJson = JsonSerializer.Serialize(finalList, JsonOptions);
            sw.Stop();

            return new FetchResult<T>
            {
                Data = finalList,
                RawJson = prettyJson,
                SourceKind = DataSourceKind.BundledFallback,
                SourceDescription = $"內建備援 ({fallbackFileName})",
                FetchedAt = File.GetLastWriteTime(fallbackPath),
                ElapsedMs = sw.ElapsedMilliseconds,
                RetryAttempts = retryAttempts,
                WarningMessage = $"無法取得即時資料（{failureReason}），且尚無有效快取，已自動載入內建離線快照（{fallbackFileName}）。"
            };
        }

        throw new IOException($"無法取得「{datasetLabel}」資料：{failureReason}，且找不到本機快取或備援檔案 {fallbackFileName}。");
    }

    private async Task DelayBackoffAsync(int attempt, CancellationToken ct)
    {
        if (_baseRetryDelayMs <= 0)
        {
            return;
        }

        int delayMs = (int)(_baseRetryDelayMs * Math.Pow(2, attempt - 1));
        await Task.Delay(delayMs, ct);
    }

    private static async Task<string> ReadUtf8BodyAsync(HttpResponseMessage response, CancellationToken ct)
    {
        byte[] bytes = await response.Content.ReadAsByteArrayAsync(ct);
        return Encoding.UTF8.GetString(bytes);
    }

    /// <summary>
    /// 檢查回應內容是否為有效 JSON，若為環境部每日配額超限中文訊息則拋出 ApiQuotaExceededException
    /// </summary>
    public static void ValidateJsonPayload(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            throw new JsonException("伺服器回傳空白內容。");
        }

        string trimmed = body.TrimStart();
        if (trimmed.StartsWith('[') || trimmed.StartsWith('{'))
        {
            return;
        }

        string snippet = trimmed.Length > 120 ? trimmed[..120] + "..." : trimmed;
        if (snippet.Contains("不可大於", StringComparison.OrdinalIgnoreCase) ||
            snippet.Contains("超過", StringComparison.OrdinalIgnoreCase) ||
            snippet.Contains("配額", StringComparison.OrdinalIgnoreCase) ||
            snippet.Contains("limit", StringComparison.OrdinalIgnoreCase) ||
            snippet.Contains("api_key", StringComparison.OrdinalIgnoreCase))
        {
            throw new ApiQuotaExceededException($"API 配額受限或金鑰異常：{snippet}");
        }

        throw new JsonException($"API 回傳非預期純文字內容：{snippet}");
    }

    /// <summary>
    /// 相容解析頂層 JSON Array ([...]) 或包裹於 records 屬性的物件 ({ "records": [...] })
    /// </summary>
    public static List<T> DeserializeFlexibleList<T>(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind == JsonValueKind.Array)
        {
            return JsonSerializer.Deserialize<List<T>>(json, JsonOptions) ?? [];
        }

        if (doc.RootElement.ValueKind == JsonValueKind.Object)
        {
            if (doc.RootElement.TryGetProperty("records", out var recordsEl) &&
                recordsEl.ValueKind == JsonValueKind.Array)
            {
                return JsonSerializer.Deserialize<List<T>>(recordsEl.GetRawText(), JsonOptions) ?? [];
            }

            if (doc.RootElement.TryGetProperty("data", out var dataEl) &&
                dataEl.ValueKind == JsonValueKind.Array)
            {
                return JsonSerializer.Deserialize<List<T>>(dataEl.GetRawText(), JsonOptions) ?? [];
            }
        }

        throw new JsonException("JSON 結構不含預期陣列或 records 節點。");
    }

    /// <summary>
    /// 將 aqx_p_432 可能出現的重複測站列依測站名稱去重，保留最新發布時間的一筆
    /// </summary>
    public static List<AQIdata> DeduplicateLatestAqi(List<AQIdata> rawList)
    {
        return rawList
            .Where(a => !string.IsNullOrWhiteSpace(a.sitename))
            .GroupBy(a => DatasetJoinService.NormalizeStationName(a.sitename), StringComparer.OrdinalIgnoreCase)
            .Select(g => g
                .OrderByDescending(x => x.PublishDateTime ?? DateTime.MinValue)
                .ThenByDescending(x => x.AqiValue.HasValue)
                .First())
            .ToList();
    }

    /// <summary>
    /// 將 uv_s_01 的多時段資料依測站名稱去重，保留各測站最新發布時間的一筆
    /// </summary>
    public static List<UvData> DeduplicateLatestUv(List<UvData> rawList)
    {
        return rawList
            .Where(u => !string.IsNullOrWhiteSpace(u.sitename))
            .GroupBy(u => u.sitename.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(g => g
                .OrderByDescending(x => x.CreatedAt ?? DateTime.MinValue)
                .First())
            .OrderBy(u => u.county)
            .ThenBy(u => u.sitename)
            .ToList();
    }
}
