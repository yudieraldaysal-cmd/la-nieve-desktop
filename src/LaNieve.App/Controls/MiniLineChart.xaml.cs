using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace LaNieve.App.Controls;

public partial class MiniLineChart : UserControl
{
    public static readonly DependencyProperty DataPointsProperty =
        DependencyProperty.Register(nameof(DataPoints), typeof(IReadOnlyList<ChartDataPoint>),
            typeof(MiniLineChart), new PropertyMetadata(null, OnDataChanged));

    public static readonly DependencyProperty FormatStringProperty =
        DependencyProperty.Register(nameof(FormatString), typeof(string),
            typeof(MiniLineChart), new PropertyMetadata("${0:N0}", OnDataChanged));

    public static readonly DependencyProperty LineColorUpProperty =
        DependencyProperty.Register(nameof(LineColorUp), typeof(Brush),
            typeof(MiniLineChart), new PropertyMetadata(new SolidColorBrush(Color.FromRgb(0x4C, 0xAF, 0x50))));

    public static readonly DependencyProperty LineColorDownProperty =
        DependencyProperty.Register(nameof(LineColorDown), typeof(Brush),
            typeof(MiniLineChart), new PropertyMetadata(new SolidColorBrush(Color.FromRgb(0xF4, 0x43, 0x36))));

    public static readonly DependencyProperty LineColorEqualProperty =
        DependencyProperty.Register(nameof(LineColorEqual), typeof(Brush),
            typeof(MiniLineChart), new PropertyMetadata(new SolidColorBrush(Color.FromRgb(0x21, 0x96, 0xF3))));

    private const double W = 300;
    private const double H = 120;
    private const double PadL = 45;
    private const double PadR = 10;
    private const double PadT = 8;
    private const double PadB = 22;
    private const double DotRadius = 3.5;
    private const double CurrentDotRadius = 5;

    public MiniLineChart()
    {
        InitializeComponent();
    }

    public IReadOnlyList<ChartDataPoint>? DataPoints
    {
        get => (IReadOnlyList<ChartDataPoint>?)GetValue(DataPointsProperty);
        set => SetValue(DataPointsProperty, value);
    }

    public string FormatString
    {
        get => (string)GetValue(FormatStringProperty);
        set => SetValue(FormatStringProperty, value);
    }

    public Brush LineColorUp
    {
        get => (Brush)GetValue(LineColorUpProperty);
        set => SetValue(LineColorUpProperty, value);
    }

    public Brush LineColorDown
    {
        get => (Brush)GetValue(LineColorDownProperty);
        set => SetValue(LineColorDownProperty, value);
    }

    public Brush LineColorEqual
    {
        get => (Brush)GetValue(LineColorEqualProperty);
        set => SetValue(LineColorEqualProperty, value);
    }

    private static void OnDataChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is MiniLineChart chart)
            chart.DrawChart();
    }

    private void DrawChart()
    {
        ChartCanvas.Children.Clear();

        var points = DataPoints;
        if (points is null || points.Count < 2) return;

        var values = points.Select(p => (double)p.Value).ToArray();
        var labels = points.Select(p => p.Label).ToArray();
        var count = points.Count;

        double minVal = values.Min();
        double maxVal = values.Max();
        double range = maxVal - minVal;
        if (range == 0) range = Math.Max(Math.Abs(maxVal) * 0.2, 1);
        double margin = range * 0.1;
        double yMin = minVal - margin;
        double yMax = maxVal + margin;
        double yRange = yMax - yMin;

        double chartW = W - PadL - PadR;
        double chartH = H - PadT - PadB;

        DrawGrid(yMin, yMax, yRange, chartW, chartH);

        var pts = new Point[count];
        for (int i = 0; i < count; i++)
        {
            double x = PadL + (i / (double)(count - 1)) * chartW;
            double y = PadT + chartH - ((values[i] - yMin) / yRange) * chartH;
            pts[i] = new Point(x, y);
        }

        for (int i = 1; i < count; i++)
        {
            var brush = GetLineBrush(values[i - 1], values[i]);
            ChartCanvas.Children.Add(new Line
            {
                X1 = pts[i - 1].X, Y1 = pts[i - 1].Y,
                X2 = pts[i].X, Y2 = pts[i].Y,
                Stroke = brush,
                StrokeThickness = 2.5,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeStartLineCap = PenLineCap.Round
            });
        }

        for (int i = 0; i < count; i++)
        {
            bool isLast = i == count - 1;
            double r = isLast ? CurrentDotRadius : DotRadius;

            var dot = new Ellipse
            {
                Width = r * 2, Height = r * 2,
                Fill = Brushes.White,
                Stroke = GetLineBrush(i > 0 ? values[i - 1] : values[i], values[i]),
                StrokeThickness = isLast ? 3 : 2
            };
            Canvas.SetLeft(dot, pts[i].X - r);
            Canvas.SetTop(dot, pts[i].Y - r);
            ChartCanvas.Children.Add(dot);

            var label = new TextBlock
            {
                Text = labels[i],
                FontSize = 9,
                Foreground = Brushes.Gray,
                TextAlignment = TextAlignment.Center
            };
            Canvas.SetLeft(label, pts[i].X - 14);
            Canvas.SetTop(label, PadT + chartH + 4);
            ChartCanvas.Children.Add(label);
        }

        if (count > 0)
        {
            var lastVal = new TextBlock
            {
                Text = string.Format("${0:F0}", values[^1]),
                FontSize = 10,
                FontWeight = FontWeights.SemiBold,
                Foreground = GetLineBrush(count > 1 ? values[^2] : values[^1], values[^1])
            };
            Canvas.SetLeft(lastVal, pts[^1].X - 10);
            Canvas.SetTop(lastVal, pts[^1].Y - 18);
            ChartCanvas.Children.Add(lastVal);
        }
    }

    private void DrawGrid(double yMin, double yMax, double yRange, double chartW, double chartH)
    {
        int lines = 3;
        for (int i = 0; i <= lines; i++)
        {
            double val = yMin + (yRange * i / lines);
            double y = PadT + chartH - ((val - yMin) / yRange) * chartH;

            ChartCanvas.Children.Add(new Line
            {
                X1 = PadL, Y1 = y,
                X2 = PadL + chartW, Y2 = y,
                Stroke = new SolidColorBrush(Color.FromArgb(0x30, 0x00, 0x00, 0x00)),
                StrokeThickness = 0.5
            });

            var lbl = new TextBlock
            {
                Text = string.Format("${0:F0}", val),
                FontSize = 8,
                Foreground = Brushes.Gray
            };
            Canvas.SetLeft(lbl, 2);
            Canvas.SetTop(lbl, y - 6);
            ChartCanvas.Children.Add(lbl);
        }
    }

    private Brush GetLineBrush(double prev, double curr)
    {
        if (curr > prev) return LineColorUp;
        if (curr < prev) return LineColorDown;
        return LineColorEqual;
    }
}
