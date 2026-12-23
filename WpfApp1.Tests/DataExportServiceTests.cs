using System.IO;
using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using WpfApp1.Models;
using WpfApp1.Services;

namespace WpfApp1.Tests;

public class DataExportServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly DataExportService _exportService = new();

    public DataExportServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"TaiwanEnvExportTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    private static List<AQIdata> CreateSampleCheckedItems() =>
    [
        new()
        {
            sitename = "橋頭",
            county = "高雄市",
            aqi = "112",
            status = "對敏感族群不健康",
            pollutant = "細懸浮微粒, 臭氧",
            pm25 = "38",
            pm10 = "62",
            publishtime = "2026/12/23 11:00:00",
            IsSelected = true,
            IsAlert = true,
            AlertReason = "AQI 112 ≥ 100"
        },
        new()
        {
            sitename = "基隆",
            county = "基隆市",
            aqi = "31",
            status = "良好",
            pollutant = "無\"特殊\"",
            pm25 = "8",
            pm10 = "12",
            publishtime = "2026/12/23 11:00:00",
            IsSelected = true,
            IsAlert = false
        }
    ];

    [Fact]
    public async Task ExportCsv_IncludesUtf8BomAndEscapesSpecialCharacters()
    {
        string path = Path.Combine(_tempDir, "test_export.csv");
        var items = CreateSampleCheckedItems();
        var (rows, alerts) = DataExportService.MapRowsForExport(DatasetType.AqiRealtime, items);
        var cols = new List<ExportColumnOption>
        {
            new("sitename", "測站名稱", true),
            new("pollutant", "主要污染物", true),
            new("aqi", "AQI", true)
        };

        var summary = await _exportService.ExportAsync(new ExportRequest
        {
            Format = ExportFormat.Csv,
            FilePath = path,
            SelectedColumns = cols,
            DatasetName = "即時 AQI"
        }, rows, alerts);

        Assert.Equal(2, summary.RowCount);
        Assert.Equal(3, summary.ColumnCount);

        byte[] bytes = await File.ReadAllBytesAsync(path);
        Assert.True(bytes.Length > 3);
        Assert.Equal(0xEF, bytes[0]);
        Assert.Equal(0xBB, bytes[1]);
        Assert.Equal(0xBF, bytes[2]);

        string content = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        Assert.Contains("\"細懸浮微粒, 臭氧\"", content);
        Assert.Contains("\"無\"\"特殊\"\"\"", content);
    }

    [Fact]
    public async Task ExportJson_ContainsUnescapedChineseAndMetadata()
    {
        string path = Path.Combine(_tempDir, "test_export.json");
        var items = CreateSampleCheckedItems();
        var (rows, alerts) = DataExportService.MapRowsForExport(DatasetType.AqiRealtime, items);
        var cols = new List<ExportColumnOption>
        {
            new("sitename", "測站名稱", true),
            new("county", "縣市", true),
            new("aqi", "AQI", true)
        };

        await _exportService.ExportAsync(new ExportRequest
        {
            Format = ExportFormat.Json,
            FilePath = path,
            SelectedColumns = cols,
            DatasetName = "即時 AQI",
            FilterSummary = "縣市=高雄市"
        }, rows, alerts);

        string json = await File.ReadAllTextAsync(path, Encoding.UTF8);
        Assert.Contains("橋頭", json); // 驗證中文未轉為 \uXXXX
        Assert.DoesNotContain("\\u6a4b", json, StringComparison.OrdinalIgnoreCase);

        using var doc = JsonDocument.Parse(json);
        Assert.Equal(2, doc.RootElement.GetProperty("metadata").GetProperty("rowCount").GetInt32());
        Assert.Equal(2, doc.RootElement.GetProperty("records").GetArrayLength());
    }

    [Fact]
    public async Task ExportExcel_CreatesDataAndSummaryWorksheetsWithAlertHighlight()
    {
        string path = Path.Combine(_tempDir, "test_export.xlsx");
        var items = CreateSampleCheckedItems();
        var (rows, alerts) = DataExportService.MapRowsForExport(DatasetType.AqiRealtime, items);
        var cols = new List<ExportColumnOption>
        {
            new("sitename", "測站名稱", true),
            new("aqi", "AQI", true),
            new("is_alert", "是否超標", true)
        };

        var summary = await _exportService.ExportAsync(new ExportRequest
        {
            Format = ExportFormat.Excel,
            FilePath = path,
            SelectedColumns = cols,
            DatasetName = "即時 AQI"
        }, rows, alerts);

        Assert.True(summary.FileSizeBytes > 0);
        using var wb = new XLWorkbook(path);
        Assert.Equal(2, wb.Worksheets.Count);
        var wsData = wb.Worksheet("監測資料");
        Assert.Equal("測站名稱", wsData.Cell(1, 1).GetString());
        Assert.Equal("橋頭", wsData.Cell(2, 1).GetString());
        Assert.Equal(XLColor.FromHtml("#FFEBEE"), wsData.Cell(2, 1).Style.Fill.BackgroundColor);
        Assert.NotNull(wb.Worksheet("匯出摘要"));
    }

    [Fact]
    public void BuildDefaultFileName_ContainsDatasetAndTimestamp()
    {
        var ts = new DateTime(2026, 12, 23, 14, 5, 9);
        string name = DataExportService.BuildDefaultFileName(DatasetType.UvRealtime, ExportFormat.Excel, ts);
        Assert.Equal("TaiwanEnv_UVI_20261223_140509.xlsx", name);
    }
}
