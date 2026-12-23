using System.Runtime.InteropServices;

namespace WpfApp1.Helpers;

/// <summary>
/// Windows 11 DWM 系統層圓角與 Acrylic / Mica Backdrop 輔助工具（Windows 10 自動優雅降級不報錯）
/// </summary>
public static class DwmBackdropHelper
{
    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
    private const int DWMWCP_ROUND = 2;
    private const int DWMSBT_NONE = 1;
    private const int DWMSBT_TRANSIENTWINDOW = 3; // Acrylic

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(
        IntPtr hwnd,
        int dwAttribute,
        ref int pvAttribute,
        int cbAttribute);

    /// <summary>
    /// 嘗試為視窗套用 Windows 11 圓角與 Acrylic Backdrop；於不支援的系統或無效句柄時安全回傳 false
    /// </summary>
    public static bool TryApplyBackdrop(IntPtr hwnd, bool enableAcrylic)
    {
        if (hwnd == IntPtr.Zero)
        {
            return false;
        }

        try
        {
            // 僅 Windows 11 (Build >= 22000) 支援圓角，Build >= 22621 支援 DWMWA_SYSTEMBACKDROP_TYPE
            var ver = Environment.OSVersion.Version;
            if (ver.Major < 10 || ver.Build < 22000)
            {
                return false;
            }

            int cornerPref = DWMWCP_ROUND;
            _ = DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref cornerPref, sizeof(int));

            if (ver.Build >= 22621)
            {
                int backdrop = enableAcrylic ? DWMSBT_TRANSIENTWINDOW : DWMSBT_NONE;
                int hr = DwmSetWindowAttribute(hwnd, DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, sizeof(int));
                return hr == 0;
            }

            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 計算玻璃卡片 Alpha 位元組：一般玻璃區介於 60%~96%，高對比保護區（DataGrid／Chart）保底 >= 91%
    /// </summary>
    public static byte ComputeCardAlpha(double glassOpacity, bool highContrastZone)
    {
        double clamped = Math.Clamp(glassOpacity, 0.60, 0.96);
        double effective = highContrastZone
            ? Math.Clamp(Math.Max(clamped + 0.08, 0.91), 0.91, 0.98)
            : clamped;
        return (byte)Math.Round(effective * 255.0);
    }
}
