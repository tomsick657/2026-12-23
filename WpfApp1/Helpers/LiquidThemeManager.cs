using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using WpfApp1.Models;

namespace WpfApp1.Helpers;

/// <summary>
/// 液態玻璃動態主題資源管理器：免重啟即時切換透明度、投影強度與省電模式
/// </summary>
public static class LiquidThemeManager
{
    public static void ApplyToApplication(AppSettings settings)
    {
        GlassEffects.IsEffectsEnabled = settings.EnableLiquidGlassEffects;
        GlassEffects.GlowIntensity = settings.GlowIntensity;

        var resources = Application.Current?.Resources;
        if (resources is null) return;

        bool fx = settings.EnableLiquidGlassEffects;
        double glow = fx ? Math.Clamp(settings.GlowIntensity, 0.0, 1.0) : 0.0;

        byte cardAlpha = fx ? DwmBackdropHelper.ComputeCardAlpha(settings.GlassOpacity, highContrastZone: false) : (byte)0xFA;
        byte cardAlphaBottom = fx ? (byte)Math.Clamp(cardAlpha - 12, 140, 250) : (byte)0xF7;
        byte highContrastAlpha = fx ? DwmBackdropHelper.ComputeCardAlpha(settings.GlassOpacity, highContrastZone: true) : (byte)0xFF;

        // 1. 一般磨砂玻璃卡片背景（半透明白 + 淡冰藍漸層）
        var cardBrush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1),
            GradientStops =
            [
                new GradientStop(Color.FromArgb(cardAlpha, 255, 255, 255), 0.0),
                new GradientStop(Color.FromArgb(cardAlphaBottom, 241, 248, 255), 0.6),
                new GradientStop(Color.FromArgb(cardAlpha, 247, 252, 255), 1.0)
            ]
        };
        cardBrush.Freeze();
        resources["GlassCardBackgroundBrush"] = cardBrush;

        // 2. 高對比保護區背景（DataGrid / LiveCharts2 / 地圖 / JSON，保底 >= 91% 不透明度）
        var hcBrush = new SolidColorBrush(Color.FromArgb(highContrastAlpha, 255, 255, 255));
        hcBrush.Freeze();
        resources["GlassHighContrastBackgroundBrush"] = hcBrush;

        // 3. 1px 光學亮邊漸層描邊
        byte edgeWhiteAlpha = fx ? (byte)Math.Round(160 + glow * 85) : (byte)0xE2;
        var borderBrush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1),
            GradientStops =
            [
                new GradientStop(fx ? Color.FromArgb(edgeWhiteAlpha, 255, 255, 255) : Color.FromRgb(0xCB, 0xD5, 0xE1), 0.0),
                new GradientStop(fx ? Color.FromArgb(0x90, 186, 220, 250) : Color.FromRgb(0xCB, 0xD5, 0xE1), 0.55),
                new GradientStop(fx ? Color.FromArgb(0xB8, 148, 163, 184) : Color.FromRgb(0xCB, 0xD5, 0xE1), 1.0)
            ]
        };
        borderBrush.Freeze();
        resources["GlassBorderBrush"] = borderBrush;

        // 4. 柔和環境投影（省電模式設為 null 以完全省去 GPU 陰影合成開銷）
        if (fx && glow > 0.02)
        {
            var shadow = new DropShadowEffect
            {
                Color = Color.FromRgb(0x0F, 0x17, 0x2A),
                Direction = 270,
                ShadowDepth = 3 + glow * 3,
                BlurRadius = 10 + glow * 12,
                Opacity = 0.06 + glow * 0.10,
                RenderingBias = RenderingBias.Performance
            };
            shadow.Freeze();
            resources["GlassDropShadowEffect"] = shadow;
        }
        else
        {
            resources["GlassDropShadowEffect"] = null;
        }
    }
}
