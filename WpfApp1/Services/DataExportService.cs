using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using ClosedXML.Excel;
using WpfApp1.Models;

namespace WpfApp1.Services;

public interface IDataExportService
{
    Task<ExportSummary> ExportAsync(
        ExportRequest request,
        IReadOnlyList<Dictionary<string, object?>> rows,
        IReadOnlySet<int> alertRowIndices);
}

/// <summary>
/// 部分資料存檔服務：支援 CSV（UTF-8 BOM）、JSON（中文不逸出 + metadata）與 Excel .xlsx（雙工作表與超標醒目底色）
/// </summary>
public class DataExportService : IDataExportService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public async Task<ExportSummary> ExportAsync(
        ExportRequest request,
        IReadOnlyList<Dictionary<string, object?>> rows,
        IReadOnlySet<int> alertRowIndices)
    {
        var columns = request.SelectedColumns.Where(c => c.IsSelected).ToList();
        if (columns.Count == 0)
        {
            throw new InvalidOperationException("請至少選取 1 個匯出欄位。");
        }

        if (string.IsNullOrWhiteSpace(request.FilePath))
        {
            throw new InvalidOperationException("請指定有效的存檔路徑。");
        }

        string? directory = Path.GetDirectoryName(request.FilePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        DateTime exportedAt = DateTime.Now;

        switch (request.Format)
        {
            case ExportFormat.Csv:
                await ExportCsvAsync(request.FilePath, columns, rows);
                break;
            case ExportFormat.Json:
                await ExportJsonAsync(request, columns, rows, exportedAt);
                break;
            case ExportFormat.Excel:
                await Task.Run(() => ExportExcel(request, columns, rows, alertRowIndices, exportedAt));
                break;
            default:
                throw new NotSupportedException($"不支援的匯出格式：{request.Format}");
        }

        long fileSize = File.Exists(request.FilePath) ? new FileInfo(request.FilePath).Length : 0;
        return new ExportSummary(
            FilePath: request.FilePath,
            Format: request.Format,
            RowCount: rows.Count,
            ColumnCount: columns.Count,
            FileSizeBytes: fileSize,
            ExportedAt: exportedAt);
    }

    private static async Task ExportCsvAsync(
        string filePath,
        IReadOnlyList<ExportColumnOption> columns,
        IReadOnlyList<Dictionary<string, object?>> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", columns.Select(c => EscapeCsvCell(c.Header))));

        foreach (var row in rows)
        {
            var values = columns.Select(c =>
            {
                row.TryGetValue(c.Key, out object? val);
                return EscapeCsvCell(FormatCellValue(val));
            });
            sb.AppendLine(string.Join(",", values));
        }

        // 關鍵防雷：使用 UTF-8 BOM (0xEF, 0xBB, 0xBF) 避免 Microsoft Excel 開啟中文亂碼
        var utf8Bom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
        await File.WriteAllTextAsync(filePath, sb.ToString(), utf8Bom);
    }

    private static async Task ExportJsonAsync(
        ExportRequest request,
        IReadOnlyList<ExportColumnOption> columns,
        IReadOnlyList<Dictionary<string, object?>> rows,
        DateTime exportedAt)
    {
        var projectedRecords = rows.Select(row =>
        {
            var dict = new Dictionary<string, object?>();
            foreach (var col in columns)
            {
                row.TryGetValue(col.Key, out object? val);
                dict[col.Key] = val;
            }
            return dict;
        }).ToList();

        var envelope = new Dictionary<string, object?>
        {
            ["metadata"] = new Dictionary<string, object?>
            {
                ["dataset"] = request.DatasetName,
                ["exportedAt"] = exportedAt.ToString("yyyy-MM-dd HH:mm:ss"),
                ["onlyCheckedRows"] = request.OnlyCheckedRows,
                ["filterSummary"] = request.FilterSummary,
                ["rowCount"] = rows.Count,
                ["columnCount"] = columns.Count,
                ["columns"] = columns.Select(c => new { key = c.Key, header = c.Header }).ToList(),
                ["license"] = "政府資料開放授權條款－第1版 (OGDL-Taiwan-1.0)",
                ["source"] = "環境部環境資料開放平臺 (data.moenv.gov.tw)"
            },
            ["records"] = projectedRecords
        };

        string json = JsonSerializer.Serialize(envelope, JsonOptions);
        await File.WriteAllTextAsync(request.FilePath, json, new UTF8Encoding(false));
    }

    private static void ExportExcel(
        ExportRequest request,
        IReadOnlyList<ExportColumnOption> columns,
        IReadOnlyList<Dictionary<string, object?>> rows,
        IReadOnlySet<int> alertRowIndices,
        DateTime exportedAt)
    {
        using var workbook = new XLWorkbook();

        // 工作表 1：監測資料
        var wsData = workbook.Worksheets.Add("監測資料");
        for (int c = 0; c < columns.Count; c++)
        {
            var cell = wsData.Cell(1, c + 1);
            cell.Value = columns[c].Header;
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#1565C0");
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        }
        wsData.Row(1).Height = 24;

        for (int r = 0; r < rows.Count; r++)
        {
            bool isAlertRow = alertRowIndices.Contains(r);
            for (int c = 0; c < columns.Count; c++)
            {
                var cell = wsData.Cell(r + 2, c + 1);
                rows[r].TryGetValue(columns[c].Key, out object? val);
                AssignExcelCellValue(cell, val);

                if (isAlertRow)
                {
                    cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#FFEBEE");
                }
                else if (r % 2 == 1)
                {
                    cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#F5F8FC");
                }
            }
        }

        if (rows.Count > 0 || columns.Count > 0)
        {
            var range = wsData.Range(1, 1, Math.Max(1, rows.Count + 1), columns.Count);
            range.SetAutoFilter();
            range.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            range.Style.Border.InsideBorderColor = XLColor.FromHtml("#CFD8DC");
            range.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
            range.Style.Border.OutsideBorderColor = XLColor.FromHtml("#1565C0");
        }

        wsData.SheetView.FreezeRows(1);
        wsData.Columns(1, columns.Count).AdjustToContents(12, 40);

        // 工作表 2：匯出摘要
        var wsSummary = workbook.Worksheets.Add("匯出摘要");
        var summaryPairs = new (string Label, string Value)[]
        {
            ("系統名稱", "台灣環境開放資料即時監測與分析系統 v2.0"),
            ("資料集", request.DatasetName),
            ("匯出時間", exportedAt.ToString("yyyy/MM/dd HH:mm:ss")),
            ("匯出範圍", request.OnlyCheckedRows ? "僅勾選資料列" : "目前篩選結果全部資料列"),
            ("篩選條件摘要", request.FilterSummary),
            ("匯出資料筆數", $"{rows.Count} 筆"),
            ("超標警戒筆數", $"{alertRowIndices.Count} 筆（標示淡紅底色）"),
            ("匯出欄位數", $"{columns.Count} 欄"),
            ("匯出欄位清單", string.Join("、", columns.Select(c => c.Header))),
            ("資料來源", "環境部環境資料開放平臺 (https://data.moenv.gov.tw/)"),
            ("授權條款", "政府資料開放授權條款－第1版 (OGDL-Taiwan-1.0)")
        };

        wsSummary.Cell(1, 1).Value = "項目";
        wsSummary.Cell(1, 2).Value = "內容";
        wsSummary.Range(1, 1, 1, 2).Style.Font.Bold = true;
        wsSummary.Range(1, 1, 1, 2).Style.Font.FontColor = XLColor.White;
        wsSummary.Range(1, 1, 1, 2).Style.Fill.BackgroundColor = XLColor.FromHtml("#1565C0");

        for (int i = 0; i < summaryPairs.Length; i++)
        {
            wsSummary.Cell(i + 2, 1).Value = summaryPairs[i].Label;
            wsSummary.Cell(i + 2, 1).Style.Font.Bold = true;
            wsSummary.Cell(i + 2, 2).Value = summaryPairs[i].Value;
        }
        wsSummary.Columns(1, 2).AdjustToContents(16, 80);

        workbook.SaveAs(request.FilePath);
    }

    private static void AssignExcelCellValue(IXLCell cell, object? value)
    {
        switch (value)
        {
            case null:
                cell.Value = string.Empty;
                break;
            case int i:
                cell.Value = i;
                break;
            case long l:
                cell.Value = l;
                break;
            case double d:
                cell.Value = d;
                break;
            case float f:
                cell.Value = (double)f;
                break;
            case decimal m:
                cell.Value = (double)m;
                break;
            case bool b:
                cell.Value = b ? "是" : "否";
                break;
            case DateTime dt:
                cell.Value = dt;
                break;
            default:
                cell.Value = value.ToString() ?? string.Empty;
                break;
        }
    }

    public static string EscapeCsvCell(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        return value;
    }

    private static string FormatCellValue(object? val)
    {
        return val switch
        {
            null => string.Empty,
            bool b => b ? "是" : "否",
            DateTime dt => dt.ToString("yyyy-MM-dd HH:mm:ss"),
            double d => d.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
            _ => val.ToString() ?? string.Empty
        };
    }

    /// <summary>
    /// 依據資料集與副檔名產生含時間戳的預設檔名
    /// </summary>
    public static string BuildDefaultFileName(DatasetType dataset, ExportFormat format, DateTime? timestamp = null)
    {
        string tag = dataset switch
        {
            DatasetType.AqiRealtime => "AQI",
            DatasetType.UvRealtime => "UVI",
            DatasetType.AqiHistory => "AQI_History",
            DatasetType.CountySummary => "County_Summary",
            _ => "Data"
        };
        string ext = format switch
        {
            ExportFormat.Csv => "csv",
            ExportFormat.Json => "json",
            ExportFormat.Excel => "xlsx",
            _ => "csv"
        };
        string ts = (timestamp ?? DateTime.Now).ToString("yyyyMMdd_HHmmss");
        return $"TaiwanEnv_{tag}_{ts}.{ext}";
    }

    /// <summary>
    /// 建立各資料集的標準匯出欄位定義
    /// </summary>
    public static List<ExportColumnOption> GetDefaultColumns(DatasetType dataset) => dataset switch
    {
        DatasetType.AqiRealtime =>
        [
            new("sitename", "測站名稱", true),
            new("county", "縣市", true),
            new("aqi", "AQI", true),
            new("status", "狀態等級", true),
            new("pollutant", "主要污染物", true),
            new("pm25", "PM2.5 (μg/m³)", true),
            new("pm10", "PM10 (μg/m³)", true),
            new("o3", "O3 (ppb)", true),
            new("o3_8hr", "O3 8hr (ppb)", false),
            new("co", "CO (ppm)", false),
            new("so2", "SO2 (ppb)", false),
            new("no2", "NO2 (ppb)", false),
            new("wind_speed", "風速 (m/s)", true),
            new("wind_direc", "風向 (°)", false),
            new("linked_uvi", "關聯 UVI", true),
            new("uvi_match", "UVI 比對方式", true),
            new("is_alert", "是否超標", true),
            new("alert_reason", "超標原因", true),
            new("publishtime", "發布時間", true),
            new("longitude", "經度", false),
            new("latitude", "緯度", false)
        ],
        DatasetType.UvRealtime =>
        [
            new("sitename", "測站名稱", true),
            new("county", "縣市", true),
            new("uvi", "紫外線指數 (UVI)", true),
            new("level", "分級", true),
            new("unit", "發布單位", true),
            new("is_alert", "是否超標", true),
            new("alert_reason", "超標原因", true),
            new("lon_dec", "經度 (十進位)", true),
            new("lat_dec", "緯度 (十進位)", true),
            new("datacreationdate", "資料時間", true)
        ],
        DatasetType.AqiHistory =>
        [
            new("sitename", "測站名稱", true),
            new("county", "縣市", true),
            new("datacreationdate", "觀測時間", true),
            new("aqi", "AQI", true),
            new("status", "狀態等級", true),
            new("pm25", "PM2.5 (μg/m³)", true),
            new("pm10", "PM10 (μg/m³)", true),
            new("o3", "O3 (ppb)", true),
            new("so2", "SO2 (ppb)", false),
            new("co", "CO (ppm)", false),
            new("no2", "NO2 (ppb)", false),
            new("windspeed", "風速 (m/s)", false),
            new("is_alert", "是否超標", true),
            new("alert_reason", "超標原因", true)
        ],
        DatasetType.CountySummary =>
        [
            new("county", "縣市", true),
            new("aqi_count", "AQI 測站數", true),
            new("avg_aqi", "平均 AQI", true),
            new("max_aqi", "最高 AQI", true),
            new("max_site", "最高測站", true),
            new("avg_pm25", "平均 PM2.5", true),
            new("avg_uvi", "平均 UVI", true),
            new("uvi_count", "UV 測站數", true),
            new("alert_count", "超標站數", true),
            new("aqi_level", "整體等級", true)
        ],
        _ => []
    };

    /// <summary>
    /// 將強型別資料列轉換為匯出用字典與超標索引集合
    /// </summary>
    public static (List<Dictionary<string, object?>> Rows, HashSet<int> AlertIndices) MapRowsForExport(
        DatasetType dataset,
        IEnumerable<object> items)
    {
        var rows = new List<Dictionary<string, object?>>();
        var alerts = new HashSet<int>();
        int idx = 0;

        foreach (var obj in items)
        {
            switch (dataset, obj)
            {
                case (DatasetType.AqiRealtime, AQIdata a):
                    rows.Add(new Dictionary<string, object?>
                    {
                        ["sitename"] = a.sitename,
                        ["county"] = a.county,
                        ["aqi"] = a.AqiValue,
                        ["status"] = a.DisplayStatus,
                        ["pollutant"] = a.pollutant,
                        ["pm25"] = a.Pm25Value,
                        ["pm10"] = a.Pm10Value,
                        ["o3"] = a.O3Value,
                        ["o3_8hr"] = a.O3_8hrValue,
                        ["co"] = a.CoValue,
                        ["so2"] = a.So2Value,
                        ["no2"] = a.No2Value,
                        ["wind_speed"] = a.WindSpeedValue,
                        ["wind_direc"] = DataValueParser.ParseNullableDouble(a.wind_direc),
                        ["linked_uvi"] = a.LinkedUvi,
                        ["uvi_match"] = a.UviMatchMode,
                        ["is_alert"] = a.IsAlert,
                        ["alert_reason"] = a.AlertReason,
                        ["publishtime"] = a.publishtime,
                        ["longitude"] = a.LongitudeValue,
                        ["latitude"] = a.LatitudeValue
                    });
                    if (a.IsAlert) alerts.Add(idx);
                    idx++;
                    break;

                case (DatasetType.UvRealtime, UvData u):
                    rows.Add(new Dictionary<string, object?>
                    {
                        ["sitename"] = u.sitename,
                        ["county"] = u.county,
                        ["uvi"] = u.UviValue,
                        ["level"] = u.UviLevel,
                        ["unit"] = u.unit,
                        ["is_alert"] = u.IsAlert,
                        ["alert_reason"] = u.AlertReason,
                        ["lon_dec"] = u.LongitudeDecimal,
                        ["lat_dec"] = u.LatitudeDecimal,
                        ["datacreationdate"] = u.datacreationdate
                    });
                    if (u.IsAlert) alerts.Add(idx);
                    idx++;
                    break;

                case (DatasetType.AqiHistory, AqiHistoryPoint h):
                    rows.Add(new Dictionary<string, object?>
                    {
                        ["sitename"] = h.sitename,
                        ["county"] = h.county,
                        ["datacreationdate"] = h.datacreationdate,
                        ["aqi"] = h.AqiValue,
                        ["status"] = string.IsNullOrWhiteSpace(h.status) ? h.AqiLevelCategory : h.status,
                        ["pm25"] = h.Pm25Value,
                        ["pm10"] = h.Pm10Value,
                        ["o3"] = h.O3Value,
                        ["so2"] = DataValueParser.ParseNullableDouble(h.so2),
                        ["co"] = DataValueParser.ParseNullableDouble(h.co),
                        ["no2"] = DataValueParser.ParseNullableDouble(h.no2),
                        ["windspeed"] = DataValueParser.ParseNullableDouble(h.windspeed),
                        ["is_alert"] = h.IsAlert,
                        ["alert_reason"] = h.AlertReason
                    });
                    if (h.IsAlert) alerts.Add(idx);
                    idx++;
                    break;

                case (DatasetType.CountySummary, CountySummaryItem s):
                    rows.Add(new Dictionary<string, object?>
                    {
                        ["county"] = s.County,
                        ["aqi_count"] = s.AqiStationCount,
                        ["avg_aqi"] = s.AverageAqi,
                        ["max_aqi"] = s.MaxAqi,
                        ["max_site"] = s.MaxAqiSiteName,
                        ["avg_pm25"] = s.AveragePm25,
                        ["avg_uvi"] = s.AverageUvi,
                        ["uvi_count"] = s.UviStationCount,
                        ["alert_count"] = s.AlertStationCount,
                        ["aqi_level"] = s.AqiLevel
                    });
                    if (s.IsAlert) alerts.Add(idx);
                    idx++;
                    break;
            }
        }

        return (rows, alerts);
    }
}
