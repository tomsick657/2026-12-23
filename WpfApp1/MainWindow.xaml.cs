using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Microsoft.Win32;
using WpfApp1.Helpers;
using WpfApp1.Models;
using WpfApp1.ViewModels;
using WpfApp1.Views;

namespace WpfApp1;

/// <summary>
/// 主視窗 Code-Behind（僅負責視窗對話框開啟、剪貼簿與啟動觸發，所有業務邏輯皆位於 ViewModel）
/// </summary>
public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private bool _initialLoadDone;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;

        _viewModel.ShowExportDialogAction = vm =>
        {
            var dlg = new ExportDialog(vm) { Owner = this };
            dlg.ShowDialog();
        };

        _viewModel.ShowSettingsDialogAction = vm =>
        {
            var dlg = new SettingsDialog(vm) { Owner = this };
            dlg.ShowDialog();
        };

        _viewModel.PickManualJsonFileFunc = () =>
        {
            var dlg = new OpenFileDialog
            {
                Title = "手動選取政府開放資料 JSON 檔案",
                Filter = "JSON 檔案 (*.json)|*.json|所有檔案 (*.*)|*.*"
            };
            return dlg.ShowDialog(this) == true ? dlg.FileName : null;
        };

        _viewModel.OnExportCompletedAction = summary =>
        {
            double kb = summary.FileSizeBytes / 1024.0;
            var res = MessageBox.Show(
                this,
                $"檔案匯出成功！\n\n" +
                $"檔案：{summary.FilePath}\n" +
                $"格式：{summary.Format}\n" +
                $"筆數：{summary.RowCount} 筆 × {summary.ColumnCount} 欄\n" +
                $"大小：{kb:0.0} KB\n" +
                $"時間：{summary.ExportedAt:yyyy/MM/dd HH:mm:ss}\n\n" +
                $"是否立即開啟該檔案以檢視內容？",
                "匯出完成摘要",
                MessageBoxButton.YesNo,
                MessageBoxImage.Information);

            if (res == MessageBoxResult.Yes && File.Exists(summary.FilePath))
            {
                try
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = summary.FilePath,
                        UseShellExecute = true
                    });
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, $"無法自動開啟檔案：{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        };

        _viewModel.CopyTextToClipboardAction = text =>
        {
            Clipboard.SetText(text);
        };

        _viewModel.PickAlertLogExportPathFunc = defaultName =>
        {
            var dlg = new SaveFileDialog
            {
                Title = "匯出超標警示事件日誌 (CSV)",
                Filter = "CSV 檔案 (*.csv)|*.csv|所有檔案 (*.*)|*.*",
                FileName = defaultName
            };
            return dlg.ShowDialog(this) == true ? dlg.FileName : null;
        };

        PreviewKeyDown += MainWindow_PreviewKeyDown;
        SourceInitialized += MainWindow_SourceInitialized;
        _viewModel.VisualSettingsChanged += ApplyVisualSettings;
        FitWindowToWorkArea();
        ApplyVisualSettings(_viewModel.Settings);
    }

    private void MainWindow_SourceInitialized(object? sender, EventArgs e)
    {
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        DwmBackdropHelper.TryApplyBackdrop(hwnd, _viewModel.Settings.EnableLiquidGlassEffects);
    }

    private void ApplyVisualSettings(AppSettings settings)
    {
        AuroraBg.ApplyVisualSettings(
            settings.EnableLiquidGlassEffects,
            settings.GlassBlurRadius,
            settings.GlowIntensity);

        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero)
        {
            DwmBackdropHelper.TryApplyBackdrop(hwnd, settings.EnableLiquidGlassEffects);
        }
    }

    /// <summary>
    /// 依目前螢幕可用工作區（扣除工作列與 DPI 縮放）自動調整初始視窗大小並置中，避免視窗超出螢幕無法拖曳
    /// </summary>
    private void FitWindowToWorkArea()
    {
        Rect area = SystemParameters.WorkArea;
        if (area.Width > 0 && area.Height > 0)
        {
            if (Width > area.Width * 0.96) Width = Math.Max(MinWidth, area.Width * 0.94);
            if (Height > area.Height * 0.94) Height = Math.Max(MinHeight, area.Height * 0.92);
            Left = area.Left + (area.Width - Width) / 2.0;
            Top = area.Top + (area.Height - Height) / 2.0;
        }
    }

    /// <summary>
    /// 允許使用者拖曳頂部深藍工具列空白處移動視窗，或雙擊切換最大化／還原
    /// </summary>
    private void HeaderBorder_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            WindowState = WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;
            return;
        }

        if (e.ButtonState == MouseButtonState.Pressed)
        {
            try
            {
                DragMove();
            }
            catch (InvalidOperationException)
            {
                // 避免滑鼠狀態瞬間改變時 DragMove 拋出例外
            }
        }
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (_initialLoadDone) return;
        _initialLoadDone = true;
        await _viewModel.RefreshAllCommand.ExecuteAsync(null);
    }

    private void MainWindow_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            SearchTextBox.Focus();
            SearchTextBox.SelectAll();
            e.Handled = true;
        }
    }
}
