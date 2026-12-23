using System.Windows;
using System.Windows.Interop;
using Microsoft.Win32;
using WpfApp1.Helpers;
using WpfApp1.ViewModels;

namespace WpfApp1.Views;

public partial class SettingsDialog : Window
{
    public SettingsDialog(SettingsDialogViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        SourceInitialized += (_, _) =>
            DwmBackdropHelper.TryApplyBackdrop(new WindowInteropHelper(this).Handle, viewModel.EnableLiquidGlassEffects);

        viewModel.BrowseFolderCallback = currentDir =>
        {
            var dlg = new OpenFolderDialog
            {
                Title = "選擇預設匯出資料夾",
                InitialDirectory = System.IO.Directory.Exists(currentDir) ? currentDir : null
            };
            return dlg.ShowDialog(this) == true ? dlg.FolderName : null;
        };

        viewModel.RequestClose += ok =>
        {
            DialogResult = ok;
            Close();
        };
    }
}
