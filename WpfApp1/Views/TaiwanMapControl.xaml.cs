using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using WpfApp1.Models;

namespace WpfApp1.Views;

/// <summary>
/// 輕量級離線向量台灣測站地理分佈圖控制項（免 WebView2、免外部圖磚，支援真實 WGS84 投影、超標外環與點擊互動）
/// </summary>
public partial class TaiwanMapControl : UserControl
{
    // 投影地理範圍：涵蓋台灣本島與澎湖／金門／馬祖離島
    public const double MinLon = 118.1;
    public const double MaxLon = 122.2;
    public const double MinLat = 21.75;
    public const double MaxLat = 26.45;

    // 簡化台灣本島輪廓（經度, 緯度）
    private static readonly (double Lon, double Lat)[] TaiwanMainIsland =
    [
        (121.55, 25.30), (121.75, 25.17), (121.95, 25.02), (121.99, 24.85),
        (121.84, 24.62), (121.76, 24.30), (121.62, 23.98), (121.54, 23.62),
        (121.40, 23.22), (121.22, 22.86), (121.02, 22.52), (120.89, 22.24),
        (120.85, 21.91), (120.72, 21.96), (120.66, 22.15), (120.53, 22.38),
        (120.38, 22.50), (120.26, 22.64), (120.19, 22.90), (120.06, 23.16),
        (120.15, 23.45), (120.19, 23.75), (120.30, 24.04), (120.50, 24.28),
        (120.72, 24.58), (120.88, 24.84), (121.02, 25.04), (121.26, 25.16)
    ];

    private static readonly (double Lon, double Lat)[] Penghu =
    [
        (119.47, 23.64), (119.68, 23.66), (119.69, 23.48), (119.50, 23.44), (119.42, 23.54)
    ];

    private static readonly (double Lon, double Lat)[] Kinmen =
    [
        (118.28, 24.47), (118.45, 24.50), (118.48, 24.41), (118.30, 24.39)
    ];

    private static readonly (double Lon, double Lat)[] Matsu =
    [
        (119.91, 26.22), (120.03, 26.22), (120.01, 26.13), (119.90, 26.14)
    ];

    public static readonly DependencyProperty PointsProperty = DependencyProperty.Register(
        nameof(Points),
        typeof(IEnumerable<GeoMapPoint>),
        typeof(TaiwanMapControl),
        new PropertyMetadata(null, OnPointsChanged));

    public static readonly DependencyProperty StationClickedCommandProperty = DependencyProperty.Register(
        nameof(StationClickedCommand),
        typeof(ICommand),
        typeof(TaiwanMapControl),
        new PropertyMetadata(null));

    public IEnumerable<GeoMapPoint>? Points
    {
        get => (IEnumerable<GeoMapPoint>?)GetValue(PointsProperty);
        set => SetValue(PointsProperty, value);
    }

    public ICommand? StationClickedCommand
    {
        get => (ICommand?)GetValue(StationClickedCommandProperty);
        set => SetValue(StationClickedCommandProperty, value);
    }

    public TaiwanMapControl()
    {
        InitializeComponent();
        Loaded += (_, _) => Redraw();
    }

    private static void OnPointsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TaiwanMapControl ctrl)
        {
            if (e.OldValue is System.Collections.Specialized.INotifyCollectionChanged oldCol)
            {
                oldCol.CollectionChanged -= ctrl.Points_CollectionChanged;
            }
            if (e.NewValue is System.Collections.Specialized.INotifyCollectionChanged newCol)
            {
                newCol.CollectionChanged += ctrl.Points_CollectionChanged;
            }
            ctrl.Redraw();
        }
    }

    private void Points_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        Redraw();
    }

    private void MapCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        Redraw();
    }

    /// <summary>
    /// 將 WGS84 經緯度等比例投影至 Canvas 像素座標（北緯較高者對應較小 Y 值）
    /// </summary>
    public static Point ProjectToCanvas(double lon, double lat, double canvasWidth, double canvasHeight, double padding = 28)
    {
        if (canvasWidth <= padding * 2 || canvasHeight <= padding * 2)
        {
            return new Point(0, 0);
        }

        double usableW = canvasWidth - padding * 2;
        double usableH = canvasHeight - padding * 2;

        // 考慮台灣中心緯度約 23.8° 之 cos(lat) 水平比例校正
        double lonScaleFactor = Math.Cos(23.8 * Math.PI / 180.0);
        double geoW = (MaxLon - MinLon) * lonScaleFactor;
        double geoH = MaxLat - MinLat;

        double scale = Math.Min(usableW / geoW, usableH / geoH);
        double mapPixelW = geoW * scale;
        double mapPixelH = geoH * scale;
        double offsetX = (canvasWidth - mapPixelW) / 2.0;
        double offsetY = (canvasHeight - mapPixelH) / 2.0;

        double x = offsetX + (lon - MinLon) * lonScaleFactor * scale;
        double y = offsetY + (MaxLat - lat) * scale;
        return new Point(x, y);
    }

    private void Redraw()
    {
        MapCanvas.Children.Clear();
        double w = MapCanvas.ActualWidth;
        double h = MapCanvas.ActualHeight;
        if (w <= 40 || h <= 40) return;

        DrawGraticule(w, h);
        DrawIslandPolygon(TaiwanMainIsland, w, h, "臺灣");
        DrawIslandPolygon(Penghu, w, h, "澎湖");
        DrawIslandPolygon(Kinmen, w, h, "金門");
        DrawIslandPolygon(Matsu, w, h, "馬祖");

        var list = Points?.ToList() ?? [];
        CountOverlayText.Text = $"共 {list.Count} 個地理測站（懸停查看數值，點擊聚焦測站）";

        // 先繪製一般點位，最後繪製超標與關注測站確保視覺位於最上層
        foreach (var pt in list.OrderBy(p => p.IsAlert).ThenBy(p => p.IsFavorite))
        {
            DrawStationPoint(pt, w, h);
        }
    }

    private void DrawGraticule(double w, double h)
    {
        var gridBrush = new SolidColorBrush(Color.FromRgb(0xDB, 0xEA, 0xFE));
        var labelBrush = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B));

        for (double lon = 119; lon <= 122; lon += 1)
        {
            var top = ProjectToCanvas(lon, MaxLat, w, h);
            var bot = ProjectToCanvas(lon, MinLat, w, h);
            MapCanvas.Children.Add(new Line
            {
                X1 = top.X, Y1 = top.Y, X2 = bot.X, Y2 = bot.Y,
                Stroke = gridBrush, StrokeThickness = 1, StrokeDashArray = [3, 3]
            });

            var lbl = new TextBlock { Text = $"{lon:0}°E", FontSize = 9.5, Foreground = labelBrush };
            Canvas.SetLeft(lbl, bot.X - 12);
            Canvas.SetTop(lbl, bot.Y + 2);
            MapCanvas.Children.Add(lbl);
        }

        for (double lat = 22; lat <= 26; lat += 1)
        {
            var left = ProjectToCanvas(MinLon, lat, w, h);
            var right = ProjectToCanvas(MaxLon, lat, w, h);
            MapCanvas.Children.Add(new Line
            {
                X1 = left.X, Y1 = left.Y, X2 = right.X, Y2 = right.Y,
                Stroke = gridBrush, StrokeThickness = 1, StrokeDashArray = [3, 3]
            });

            var lbl = new TextBlock { Text = $"{lat:0}°N", FontSize = 9.5, Foreground = labelBrush };
            Canvas.SetLeft(lbl, Math.Max(4, left.X - 28));
            Canvas.SetTop(lbl, left.Y - 7);
            MapCanvas.Children.Add(lbl);
        }
    }

    private void DrawIslandPolygon((double Lon, double Lat)[] coords, double w, double h, string label)
    {
        var poly = new Polygon
        {
            Fill = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)),
            Stroke = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B)),
            StrokeThickness = 1.4,
            StrokeLineJoin = PenLineJoin.Round
        };

        var pts = new PointCollection(coords.Select(c => ProjectToCanvas(c.Lon, c.Lat, w, h)));
        poly.Points = pts;
        MapCanvas.Children.Add(poly);

        if (label != "臺灣")
        {
            double cx = pts.Average(p => p.X);
            double cy = pts.Max(p => p.Y) + 2;
            var tb = new TextBlock
            {
                Text = label, FontSize = 9.5,
                Foreground = new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69))
            };
            Canvas.SetLeft(tb, cx - 10);
            Canvas.SetTop(tb, cy);
            MapCanvas.Children.Add(tb);
        }
    }

    private void DrawStationPoint(GeoMapPoint pt, double w, double h)
    {
        if (pt.Longitude < MinLon - 0.5 || pt.Longitude > MaxLon + 0.5 ||
            pt.Latitude < MinLat - 0.5 || pt.Latitude > MaxLat + 0.5)
        {
            return;
        }

        Point pos = ProjectToCanvas(pt.Longitude, pt.Latitude, w, h);
        double radius = pt.IsAlert ? 7.5 : 5.5;

        SolidColorBrush fillBrush;
        try
        {
            fillBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(pt.ColorHex));
        }
        catch
        {
            fillBrush = Brushes.Gray;
        }

        if (pt.IsAlert)
        {
            var ring = new Ellipse
            {
                Width = (radius + 3.5) * 2,
                Height = (radius + 3.5) * 2,
                Stroke = new SolidColorBrush(Color.FromRgb(0xC6, 0x28, 0x28)),
                StrokeThickness = 2.0,
                Fill = new SolidColorBrush(Color.FromArgb(40, 0xC6, 0x28, 0x28)),
                IsHitTestVisible = false
            };
            Canvas.SetLeft(ring, pos.X - radius - 3.5);
            Canvas.SetTop(ring, pos.Y - radius - 3.5);
            MapCanvas.Children.Add(ring);
        }

        var dot = new Ellipse
        {
            Width = radius * 2,
            Height = radius * 2,
            Fill = fillBrush,
            Stroke = Brushes.White,
            StrokeThickness = 1.2,
            Cursor = Cursors.Hand,
            ToolTip = pt.TooltipText
        };
        dot.MouseLeftButtonUp += (_, _) =>
        {
            if (StationClickedCommand?.CanExecute(pt) == true)
            {
                StationClickedCommand.Execute(pt);
            }
        };

        Canvas.SetLeft(dot, pos.X - radius);
        Canvas.SetTop(dot, pos.Y - radius);
        MapCanvas.Children.Add(dot);

        if (pt.IsFavorite)
        {
            var star = new TextBlock
            {
                Text = "★",
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0xD9, 0x77, 0x06)),
                IsHitTestVisible = false
            };
            Canvas.SetLeft(star, pos.X - 5);
            Canvas.SetTop(star, pos.Y - radius - 14);
            MapCanvas.Children.Add(star);
        }
    }
}
