using System.IO;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Win32;
using WpfApp1.Helpers;
using WpfApp1.Models;
using WpfApp1.ViewModels;

namespace WpfApp1.Views;

public partial class ExportDialog : Window
{
    private readonly ExportDialogViewModel _vm;

    public ExportDialog(ExportDialogViewModel viewModel)
    {
        InitializeComponent();
        _vm = viewModel;
        DataContext = _vm;
        SourceInitialized += (_, _) =>
            DwmBackdropHelper.TryApplyBackdrop(new WindowInteropHelper(this).Handle, GlassEffects.IsEffectsEnabled);

        AllFilteredRadio.IsChecked = !_vm.ExportOnlyChecked;

        _vm.BrowseFilePathCallback = (currentPath, format) =>
        {
            string filter = format switch
            {
                ExportFormat.Csv => "CSV 檔案 (*.csv)|*.csv|所有檔案 (*.*)|*.*",
                ExportFormat.Json => "JSON 檔案 (*.json)|*.json|所有檔案 (*.*)|*.*",
                ExportFormat.Excel => "Excel 活頁簿 (*.xlsx)|*.xlsx|所有檔案 (*.*)|*.*",
                _ => "所有檔案 (*.*)|*.*"
            };

            var dlg = new SaveFileDialog
            {
                Title = "選擇存檔位置與檔名",
                Filter = filter,
                FileName = Path.GetFileName(currentPath),
                InitialDirectory = Directory.Exists(Path.GetDirectoryName(currentPath))
                    ? Path.GetDirectoryName(currentPath)
                    : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                OverwritePrompt = false
            };

            return dlg.ShowDialog(this) == true ? dlg.FileName : null;
        };

        _vm.RequestClose += ok =>
        {
            DialogResult = ok;
            Close();
        };
    }

    private void AllFilteredRadio_Checked(object sender, RoutedEventArgs e)
    {
        if (_vm is not null) _vm.ExportOnlyChecked = false;
    }

    private void AllFilteredRadio_Unchecked(object sender, RoutedEventArgs e)
    {
        if (_vm is not null) _vm.ExportOnlyChecked = true;
    }

    private async void ExportButton_Click(object sender, RoutedEventArgs e)
    {
        if (File.Exists(_vm.FilePath))
        {
            var confirm = MessageBox.Show(
                this,
                $"檔案已存在：\n{_vm.FilePath}\n\n是否確定覆寫原檔案？",
                "覆寫確認",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.Yes)
            {
                return;
            }
        }

        await _vm.ExecuteExportCommand.ExecuteAsync(null);
    }
}
