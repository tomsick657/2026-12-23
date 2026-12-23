using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace WpfApp1.Views;

/// <summary>
/// 動態極光柔焦底圖與微噪點磨砂層（支援省電模式立即停止動畫與模糊）
/// </summary>
public partial class AuroraBackground : UserControl
{
    private Storyboard? _flowStoryboard;

    public AuroraBackground()
    {
        InitializeComponent();
        BuildNoiseTexture();
        Loaded += (_, _) =>
        {
            _flowStoryboard = TryFindResource("AuroraFlowStoryboard") as Storyboard;
            _flowStoryboard?.Begin(this, isControllable: true);
        };
    }

    /// <summary>
    /// 程式合成輕量 64×64 細微灰階噪點貼圖（避免外部圖片檔依賴，強化磨砂玻璃物理質感）
    /// </summary>
    private void BuildNoiseTexture()
    {
        const int size = 64;
        var wb = new WriteableBitmap(size, size, 96, 96, PixelFormats.Bgra32, null);
        byte[] pixels = new byte[size * size * 4];
        var rng = new Random(2026);

        for (int i = 0; i < pixels.Length; i += 4)
        {
            byte g = (byte)rng.Next(0, 256);
            pixels[i] = g;       // B
            pixels[i + 1] = g;   // G
            pixels[i + 2] = g;   // R
            pixels[i + 3] = 255; // A
        }

        wb.WritePixels(new Int32Rect(0, 0, size, size), pixels, size * 4, 0);
        wb.Freeze();

        var brush = new ImageBrush(wb)
        {
            TileMode = TileMode.Tile,
            Viewport = new Rect(0, 0, size, size),
            ViewportUnits = BrushMappingMode.Absolute
        };
        brush.Freeze();
        NoiseOverlay.Fill = brush;
    }

    /// <summary>
    /// 即時套用液態玻璃設定；關閉時進入省電模式（停止 Storyboard、隱藏光球層與模糊計算）
    /// </summary>
    public void ApplyVisualSettings(bool enableEffects, double blurRadius, double glowIntensity)
    {
        _flowStoryboard ??= TryFindResource("AuroraFlowStoryboard") as Storyboard;

        if (!enableEffects)
        {
            _flowStoryboard?.Stop(this);
            OrbLayer.Visibility = Visibility.Collapsed;
            NoiseOverlay.Visibility = Visibility.Collapsed;
            return;
        }

        OrbLayer.Visibility = Visibility.Visible;
        NoiseOverlay.Visibility = Visibility.Visible;
        AuroraBlur.Radius = Math.Clamp(blurRadius, 20, 120);
        OrbLayer.Opacity = Math.Clamp(0.35 + glowIntensity * 0.65, 0.35, 1.0);
        _flowStoryboard?.Begin(this, isControllable: true);
    }
}
