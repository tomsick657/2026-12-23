using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace WpfApp1.Helpers;

/// <summary>
/// 液態玻璃微互動附加屬性引擎：提供滑鼠懸停局部光暈追蹤（Spotlight）與內容流體淡入上滑轉場
/// </summary>
public static class GlassEffects
{
    /// <summary>
    /// 全域特效開關（省電模式設為 false 時停止動態光暈與轉場）
    /// </summary>
    public static bool IsEffectsEnabled { get; set; } = true;

    /// <summary>
    /// 全域光暈強度（0.0 ~ 1.0）
    /// </summary>
    public static double GlowIntensity { get; set; } = 0.75;

    // -----------------------------------------------------------------
    // 附加屬性：EnableSpotlight（滑鼠懸停局部光暈追蹤）
    // -----------------------------------------------------------------
    public static readonly DependencyProperty EnableSpotlightProperty =
        DependencyProperty.RegisterAttached(
            "EnableSpotlight",
            typeof(bool),
            typeof(GlassEffects),
            new PropertyMetadata(false, OnEnableSpotlightChanged));

    public static bool GetEnableSpotlight(DependencyObject obj) => (bool)obj.GetValue(EnableSpotlightProperty);
    public static void SetEnableSpotlight(DependencyObject obj, bool value) => obj.SetValue(EnableSpotlightProperty, value);

    private static void OnEnableSpotlightChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not Border border) return;

        border.MouseEnter -= Border_MouseEnter;
        border.MouseMove -= Border_MouseMove;
        border.MouseLeave -= Border_MouseLeave;

        if (e.NewValue is true)
        {
            border.MouseEnter += Border_MouseEnter;
            border.MouseMove += Border_MouseMove;
            border.MouseLeave += Border_MouseLeave;
        }
    }

    private static void Border_MouseEnter(object sender, MouseEventArgs e)
    {
        if (!IsEffectsEnabled || sender is not Border border) return;
        UpdateSpotlight(border, e.GetPosition(border));
        AnimateLift(border, -2.0);
    }

    private static void Border_MouseMove(object sender, MouseEventArgs e)
    {
        if (!IsEffectsEnabled || sender is not Border border) return;
        UpdateSpotlight(border, e.GetPosition(border));
    }

    private static void Border_MouseLeave(object sender, MouseEventArgs e)
    {
        if (sender is not Border border) return;
        if (border.Background is LinearGradientBrush lgb && !lgb.IsFrozen)
        {
            border.SetResourceReference(Border.BackgroundProperty, "GlassCardBackgroundBrush");
        }
        AnimateLift(border, 0.0);
    }

    private static void UpdateSpotlight(Border border, Point pos)
    {
        if (border.ActualWidth <= 0 || border.ActualHeight <= 0) return;

        double nx = Math.Clamp(pos.X / border.ActualWidth, 0, 1);
        double ny = Math.Clamp(pos.Y / border.ActualHeight, 0, 1);
        byte spotAlpha = (byte)Math.Round(Math.Clamp(GlowIntensity, 0, 1) * 58);

        // 若模板內有獨立 SpotlightOverlay 則直接更新，否則以輕量 LinearGradient 高光模擬
        if (border.FindName("SpotlightOverlay") is Border overlay &&
            overlay.Background is RadialGradientBrush rgb && !rgb.IsFrozen)
        {
            rgb.Center = new Point(nx, ny);
            rgb.GradientOrigin = new Point(nx, ny);
            overlay.Opacity = GlowIntensity;
            return;
        }

        // 以不影響文字可讀性的柔和對角高光方向跟隨滑鼠
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(Math.Max(0, nx - 0.5), Math.Max(0, ny - 0.5)),
            EndPoint = new Point(Math.Min(1, nx + 0.6), Math.Min(1, ny + 0.6)),
            GradientStops =
            [
                new GradientStop(Color.FromArgb((byte)Math.Min(250, 212 + spotAlpha / 2), 255, 255, 255), 0.0),
                new GradientStop(Color.FromArgb(204, 240, 248, 255), 0.55),
                new GradientStop(Color.FromArgb(218, 246, 251, 255), 1.0)
            ]
        };
        border.Background = brush;
    }

    private static void AnimateLift(UIElement element, double targetY)
    {
        // WPF Style Setter 內的 Freezable 會自動凍結，必須檢查 IsFrozen 並建立獨立實例才能執行動畫
        if (element.RenderTransform is not TranslateTransform tt || tt.IsFrozen)
        {
            tt = new TranslateTransform();
            element.RenderTransform = tt;
        }

        if (!IsEffectsEnabled)
        {
            tt.BeginAnimation(TranslateTransform.YProperty, null);
            tt.Y = 0;
            return;
        }

        var anim = new DoubleAnimation(targetY, TimeSpan.FromMilliseconds(180))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        tt.BeginAnimation(TranslateTransform.YProperty, anim);
    }

    // -----------------------------------------------------------------
    // 附加屬性：EnableEntranceTransition（內容顯示流體淡入上滑轉場）
    // -----------------------------------------------------------------
    public static readonly DependencyProperty EnableEntranceTransitionProperty =
        DependencyProperty.RegisterAttached(
            "EnableEntranceTransition",
            typeof(bool),
            typeof(GlassEffects),
            new PropertyMetadata(false, OnEnableEntranceTransitionChanged));

    public static bool GetEnableEntranceTransition(DependencyObject obj) => (bool)obj.GetValue(EnableEntranceTransitionProperty);
    public static void SetEnableEntranceTransition(DependencyObject obj, bool value) => obj.SetValue(EnableEntranceTransitionProperty, value);

    private static void OnEnableEntranceTransitionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement fe) return;
        fe.Loaded -= Element_LoadedForTransition;
        if (e.NewValue is true)
        {
            fe.Loaded += Element_LoadedForTransition;
        }
    }

    private static void Element_LoadedForTransition(object sender, RoutedEventArgs e)
    {
        if (!IsEffectsEnabled || sender is not FrameworkElement fe) return;

        if (fe.RenderTransform is not TranslateTransform tt || tt.IsFrozen)
        {
            tt = new TranslateTransform(0, 8);
            fe.RenderTransform = tt;
        }

        fe.Opacity = 0.72;
        var fadeAnim = new DoubleAnimation(0.72, 1.0, TimeSpan.FromMilliseconds(260))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        var slideAnim = new DoubleAnimation(8.0, 0.0, TimeSpan.FromMilliseconds(280))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        fe.BeginAnimation(UIElement.OpacityProperty, fadeAnim);
        tt.BeginAnimation(TranslateTransform.YProperty, slideAnim);
    }
}
