using System.IO;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WpfApp1.Models;
using WpfApp1.Services;

namespace WpfApp1.ViewModels;

/// <summary>
/// 部分資料存檔對話框 ViewModel
/// </summary>
public partial class ExportDialogViewModel : ObservableObject
{
    private readonly IDataExportService _exportService;
    private readonly DatasetType _dataset;
    private readonly IReadOnlyList<object> _checkedItems;
    private readonly IReadOnlyList<object> _filteredItems;
    private readonly string _filterSummary;
    private readonly string _defaultDirectory;

    [ObservableProperty]
    private ExportFormat _selectedFormat;

    [ObservableProperty]
    private bool _exportOnlyChecked;

    [ObservableProperty]
    private string _filePath = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    public string DatasetDisplayName { get; }
    public int CheckedCount => _checkedItems.Count;
    public int FilteredCount => _filteredItems.Count;
    public string FilterSummary => _filterSummary;
    public int TargetRowCount => ExportOnlyChecked ? CheckedCount : FilteredCount;
    public int SelectedColumnCount => Columns.Count(c => c.IsSelected);

    public ObservableCollection<ExportColumnOption> Columns { get; } = [];
    public ExportSummary? CompletedSummary { get; private set; }

    public event Action<bool>? RequestClose;
    public Func<string, ExportFormat, string?>? BrowseFilePathCallback { get; set; }

    public ExportDialogViewModel(
        IDataExportService exportService,
        DatasetType dataset,
        string datasetDisplayName,
        IReadOnlyList<object> checkedItems,
        IReadOnlyList<object> filteredItems,
        string filterSummary,
        AppSettings settings)
    {
        _exportService = exportService;
        _dataset = dataset;
        DatasetDisplayName = datasetDisplayName;
        _checkedItems = checkedItems;
        _filteredItems = filteredItems;
        _filterSummary = filterSummary;
        _defaultDirectory = settings.DefaultExportDirectory;

        _selectedFormat = settings.DefaultExportFormat;
        _exportOnlyChecked = checkedItems.Count > 0;

        foreach (var col in DataExportService.GetDefaultColumns(dataset))
        {
            col.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(ExportColumnOption.IsSelected))
                {
                    OnPropertyChanged(nameof(SelectedColumnCount));
                }
            };
            Columns.Add(col);
        }

        UpdateSuggestedFilePath();
    }

    partial void OnSelectedFormatChanged(ExportFormat value)
    {
        UpdateSuggestedFilePath();
    }

    partial void OnExportOnlyCheckedChanged(bool value)
    {
        OnPropertyChanged(nameof(TargetRowCount));
    }

    private void UpdateSuggestedFilePath()
    {
        string dir = string.IsNullOrWhiteSpace(FilePath)
            ? _defaultDirectory
            : (Path.GetDirectoryName(FilePath) ?? _defaultDirectory);

        string fileName = DataExportService.BuildDefaultFileName(_dataset, SelectedFormat);
        FilePath = Path.Combine(dir, fileName);
    }

    [RelayCommand]
    private void SelectAllColumns()
    {
        foreach (var col in Columns) col.IsSelected = true;
    }

    [RelayCommand]
    private void ClearAllColumns()
    {
        foreach (var col in Columns) col.IsSelected = false;
    }

    [RelayCommand]
    private void ResetDefaultColumns()
    {
        var defaults = DataExportService.GetDefaultColumns(_dataset)
            .ToDictionary(c => c.Key, c => c.IsSelected);
        foreach (var col in Columns)
        {
            if (defaults.TryGetValue(col.Key, out bool selected))
            {
                col.IsSelected = selected;
            }
        }
    }

    [RelayCommand]
    private void BrowsePath()
    {
        if (BrowseFilePathCallback is null) return;
        string? picked = BrowseFilePathCallback(FilePath, SelectedFormat);
        if (!string.IsNullOrWhiteSpace(picked))
        {
            FilePath = picked;
        }
    }

    [RelayCommand]
    private async Task ExecuteExportAsync()
    {
        var sourceItems = ExportOnlyChecked ? _checkedItems : _filteredItems;
        if (sourceItems.Count == 0)
        {
            StatusMessage = ExportOnlyChecked
                ? "目前沒有任何勾選資料，請改選「目前篩選結果全部」。"
                : "目前沒有可匯出的資料。";
            return;
        }

        if (Columns.All(c => !c.IsSelected))
        {
            StatusMessage = "請至少勾選 1 個匯出欄位。";
            return;
        }

        if (string.IsNullOrWhiteSpace(FilePath))
        {
            StatusMessage = "請指定有效的存檔路徑。";
            return;
        }

        IsBusy = true;
        StatusMessage = "正在寫入檔案...";

        try
        {
            var (rows, alertIndices) = DataExportService.MapRowsForExport(_dataset, sourceItems);
            var req = new ExportRequest
            {
                Format = SelectedFormat,
                FilePath = FilePath,
                SelectedColumns = Columns.ToList(),
                DatasetName = DatasetDisplayName,
                FilterSummary = _filterSummary,
                OnlyCheckedRows = ExportOnlyChecked
            };

            CompletedSummary = await _exportService.ExportAsync(req, rows, alertIndices);
            RequestClose?.Invoke(true);
        }
        catch (Exception ex)
        {
            StatusMessage = $"匯出失敗：{ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void Cancel()
    {
        RequestClose?.Invoke(false);
    }
}
