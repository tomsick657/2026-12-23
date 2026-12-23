using CommunityToolkit.Mvvm.ComponentModel;

namespace WpfApp1.Models;

/// <summary>
/// 可供匯出的欄位勾選項目
/// </summary>
public partial class ExportColumnOption : ObservableObject
{
    public string Key { get; init; } = string.Empty;
    public string Header { get; init; } = string.Empty;

    [ObservableProperty]
    private bool _isSelected = true;

    public ExportColumnOption() { }

    public ExportColumnOption(string key, string header, bool isSelected = true)
    {
        Key = key;
        Header = header;
        _isSelected = isSelected;
    }
}

/// <summary>
/// 匯出作業請求參數
/// </summary>
public class ExportRequest
{
    public ExportFormat Format { get; init; } = ExportFormat.Csv;
    public string FilePath { get; init; } = string.Empty;
    public List<ExportColumnOption> SelectedColumns { get; init; } = [];
    public string DatasetName { get; init; } = string.Empty;
    public string FilterSummary { get; init; } = "無篩選";
    public bool OnlyCheckedRows { get; init; } = true;
}

/// <summary>
/// 匯出完成摘要資訊
/// </summary>
public record ExportSummary(
    string FilePath,
    ExportFormat Format,
    int RowCount,
    int ColumnCount,
    long FileSizeBytes,
    DateTime ExportedAt);

/// <summary>
/// 圖表欄位動態核取方塊項目
/// </summary>
public partial class ChartFieldOption : ObservableObject
{
    public string Key { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string Unit { get; init; } = string.Empty;

    [ObservableProperty]
    private bool _isChecked;

    public ChartFieldOption(string key, string displayName, string unit, bool isChecked)
    {
        Key = key;
        DisplayName = displayName;
        Unit = unit;
        _isChecked = isChecked;
    }
}
