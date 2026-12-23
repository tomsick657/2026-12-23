using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using WpfApp1.Models;

namespace WpfApp1.Converters;

/// <summary>
/// 將十六進位色碼或 AQI/UVI 等級轉換為 SolidColorBrush
/// </summary>
public class LevelToBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        string hex = value switch
        {
            string s when s.StartsWith('#') => s,
            string s when s.Contains("良好") || s.Contains("低量") => "#2E7D32",
            string s when s.Contains("普通") || s.Contains("中量") => "#F9A825",
            string s when s.Contains("敏感") || s.Contains("高量") => "#EF6C00",
            string s when s.Contains("所有") || s.Contains("過量") => "#C62828",
            string s when s.Contains("非常") || s.Contains("危險") => "#6A1B9A",
            string s when s.Contains("危害") => "#4E0D14",
            double d => parameter?.ToString() == "uvi"
                ? DataValueParser.GetUviColorHex(d)
                : DataValueParser.GetAqiColorHex(d),
            _ => "#757575"
        };

        try
        {
            var color = (Color)ColorConverter.ConvertFromString(hex);
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }
        catch
        {
            return Brushes.Gray;
        }
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;
}

/// <summary>
/// 依據背景色深淺自動決定膠囊文字為深色或白色
/// </summary>
public class LevelToForegroundConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        string text = value?.ToString() ?? string.Empty;
        if (text.Contains("普通") || text.Contains("中量") || text == "#F9A825")
        {
            return new SolidColorBrush(Color.FromRgb(0x21, 0x21, 0x21));
        }

        return Brushes.White;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;
}

/// <summary>
/// 超標資料列淡紅警戒背景
/// </summary>
public class AlertToRowBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush AlertBrush;

    static AlertToRowBrushConverter()
    {
        AlertBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0xEB, 0xEE));
        AlertBrush.Freeze();
    }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is true ? AlertBrush : Brushes.Transparent;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;
}

/// <summary>
/// Boolean 與 Visibility 轉換（支援 ConverterParameter=Invert）
/// </summary>
public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool flag = value is true;
        if (string.Equals(parameter?.ToString(), "Invert", StringComparison.OrdinalIgnoreCase))
        {
            flag = !flag;
        }
        return flag ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => value is Visibility.Visible;
}

/// <summary>
/// 列舉與 Boolean 雙向綁定（適用於 RadioButton 群組）
/// </summary>
public class EnumToBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is null || parameter is null)
        {
            return false;
        }
        return string.Equals(value.ToString(), parameter.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is true && parameter is not null)
        {
            return Enum.Parse(targetType, parameter.ToString()!, ignoreCase: true);
        }
        return Binding.DoNothing;
    }
}

/// <summary>
/// 可空數值格式化
/// </summary>
public class NullableDoubleConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is double d)
        {
            string fmt = parameter?.ToString() ?? "0.##";
            return d.ToString(fmt, CultureInfo.InvariantCulture);
        }
        return "—";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;
}

/// <summary>
/// 布林值反轉轉換器（例如將 IsBusy 反轉綁定至按鈕 IsEnabled）
/// </summary>
public class InverseBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is bool b ? !b : true;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => value is bool b ? !b : false;
}

/// <summary>
/// 將等級名稱或 Hex 色碼轉為對應之 Color（供玻璃徽章 DropShadowEffect 光暈色彩綁定）
/// </summary>
public class LevelToGlowColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        string hex = ResolveHex(value, parameter?.ToString());
        try
        {
            return (Color)ColorConverter.ConvertFromString(hex);
        }
        catch
        {
            return Color.FromRgb(0x64, 0x74, 0x8B);
        }
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;

    internal static string ResolveHex(object? value, string? param) => value switch
    {
        string s when s.StartsWith('#') => s,
        string s when s.Contains("良好") || s.Contains("低量") => "#2E7D32",
        string s when s.Contains("普通") || s.Contains("中量") => "#F9A825",
        string s when s.Contains("敏感") || s.Contains("高量") => "#EF6C00",
        string s when s.Contains("所有") || s.Contains("過量") => "#C62828",
        string s when s.Contains("非常") || s.Contains("危險") => "#6A1B9A",
        string s when s.Contains("危害") => "#4E0D14",
        double d => param == "uvi"
            ? DataValueParser.GetUviColorHex(d)
            : DataValueParser.GetAqiColorHex(d),
        _ => "#64748B"
    };
}

/// <summary>
/// 將 AQI / UVI 等級轉換為具高光漸層折射感之液態玻璃膠囊畫刷（融合等級色票與高光層次）
/// </summary>
public class LevelToGlassBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        string hex = LevelToGlowColorConverter.ResolveHex(value, parameter?.ToString());
        Color baseColor;
        try
        {
            baseColor = (Color)ColorConverter.ConvertFromString(hex);
        }
        catch
        {
            baseColor = Color.FromRgb(0x64, 0x74, 0x8B);
        }

        Color topHighlight = Color.FromArgb(
            0xEB,
            (byte)Math.Min(255, baseColor.R + 42),
            (byte)Math.Min(255, baseColor.G + 42),
            (byte)Math.Min(255, baseColor.B + 42));
        Color mid = Color.FromArgb(0xE2, baseColor.R, baseColor.G, baseColor.B);
        Color bottomDepth = Color.FromArgb(
            0xF0,
            (byte)Math.Max(0, baseColor.R - 18),
            (byte)Math.Max(0, baseColor.G - 18),
            (byte)Math.Max(0, baseColor.B - 18));

        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(0, 1),
            GradientStops =
            [
                new GradientStop(topHighlight, 0.0),
                new GradientStop(mid, 0.45),
                new GradientStop(bottomDepth, 1.0)
            ]
        };
        brush.Freeze();
        return brush;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;
}
