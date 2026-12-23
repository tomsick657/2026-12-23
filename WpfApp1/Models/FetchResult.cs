namespace WpfApp1.Models;

/// <summary>
/// 開放資料擷取結果包裝物件，包含資料來源、耗時、重試次數與降級警告
/// </summary>
public class FetchResult<T>
{
    public List<T> Data { get; init; } = [];
    public string RawJson { get; init; } = string.Empty;
    public DataSourceKind SourceKind { get; init; } = DataSourceKind.LiveApi;
    public string SourceDescription { get; init; } = string.Empty;
    public DateTime FetchedAt { get; init; } = DateTime.Now;
    public long ElapsedMs { get; init; }
    public int RetryAttempts { get; init; }
    public string? WarningMessage { get; init; }
    public int CleanedNullFieldCount { get; init; }

    public bool IsFallback => SourceKind != DataSourceKind.LiveApi;
}

/// <summary>
/// 快取讀取結果
/// </summary>
public record CacheEntry(string RawJson, DateTime CachedAt, int RecordCount, string SourceUrl);

/// <summary>
/// 快取統計資訊
/// </summary>
public record CacheStats(int FileCount, long TotalBytes, DateTime? LatestCachedAt);

/// <summary>
/// 環境部 API 回傳 HTTP 200 但內容為配額超限純文字訊息時拋出的例外
/// </summary>
public class ApiQuotaExceededException : Exception
{
    public ApiQuotaExceededException(string message) : base(message)
    {
    }
}
