using System.Globalization;
using System.Windows;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MyDicomViewer.ViewModels;

/// <summary>マウスで操作するときの道具</summary>
public enum ViewerTool
{
    /// <summary>左ドラッグで画像を移動</summary>
    Pan,

    /// <summary>左ドラッグで距離を計測</summary>
    Measure,

    /// <summary>1 本目の線をドラッグで引き、もう一度ドラッグして 2 本目の向きを決め、角度を計測</summary>
    Angle,
}

/// <summary>
/// 画像上の計測 1 つ分（座標は画像の画素単位）。
/// 距離は (X1, Y1)→(X2, Y2) の線。角度は 端 (X1, Y1) → 頂点 (X2, Y2) → 端 (X3, Y3) の 2 本の線で、
/// 1 本目だけ引いた途中（Stage 1）と、2 本目まで引いた状態（Stage 2）がある。
/// </summary>
public partial class MeasurementItem : ObservableObject
{
    [ObservableProperty, NotifyPropertyChangedFor(nameof(LabelX), nameof(LabelY), nameof(ArcGeometry))] private double _x1;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(LabelX), nameof(LabelY), nameof(ArcGeometry))] private double _y1;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(LabelX), nameof(LabelY), nameof(ArcGeometry))] private double _x2;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(LabelX), nameof(LabelY), nameof(ArcGeometry))] private double _y2;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(LabelX), nameof(LabelY), nameof(ArcGeometry))] private double _x3;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(LabelX), nameof(LabelY), nameof(ArcGeometry))] private double _y3;
    [ObservableProperty] private string _label = "";

    /// <summary>角度の計測か（false なら距離）</summary>
    public bool IsAngle { get; init; }

    /// <summary>角度で 2 本目まで引いたか</summary>
    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasSecondArm), nameof(ArcGeometry), nameof(LabelX), nameof(LabelY))] private bool _secondArmPlaced;

    public bool HasSecondArm => IsAngle && SecondArmPlaced;

    /// <summary>ラベルは、距離なら線の中点の少し右下、角度なら頂点のそば（2 本の線の間）に置く</summary>
    public double LabelX => HasSecondArm ? X2 + (Bisector().X * 34) - 20 : (X1 + X2) / 2 + 8;
    public double LabelY => HasSecondArm ? Y2 + (Bisector().Y * 34) - 10 : (Y1 + Y2) / 2 + 8;

    public double LengthInPixels => Math.Sqrt((X2 - X1) * (X2 - X1) + (Y2 - Y1) * (Y2 - Y1));

    public double SecondArmLengthInPixels => Math.Sqrt((X3 - X2) * (X3 - X2) + (Y3 - Y2) * (Y3 - Y2));

    /// <summary>角度の頂点に描く弧（2 本の線の短い方の長さに合わせた半径）</summary>
    public Geometry? ArcGeometry
    {
        get
        {
            if (!HasSecondArm || LengthInPixels < 1 || SecondArmLengthInPixels < 1) return null;
            double r = Math.Clamp(Math.Min(LengthInPixels, SecondArmLengthInPixels) / 3, 6, 40);
            double t1 = Math.Atan2(Y1 - Y2, X1 - X2), t2 = Math.Atan2(Y3 - Y2, X3 - X2);
            double d = t2 - t1;
            while (d > Math.PI) d -= 2 * Math.PI;
            while (d < -Math.PI) d += 2 * Math.PI;
            var start = new Point(X2 + r * Math.Cos(t1), Y2 + r * Math.Sin(t1));
            var end = new Point(X2 + r * Math.Cos(t1 + d), Y2 + r * Math.Sin(t1 + d));
            var figure = new PathFigure { StartPoint = start, IsClosed = false };
            figure.Segments.Add(new ArcSegment(end, new Size(r, r), 0, false, d > 0 ? SweepDirection.Clockwise : SweepDirection.Counterclockwise, true));
            var g = new PathGeometry([figure]);
            g.Freeze();
            return g;
        }
    }

    /// <summary>2 本の線の間の向き（単位ベクトル）</summary>
    private Vector Bisector()
    {
        var a = new Vector(X1 - X2, Y1 - Y2);
        var b = new Vector(X3 - X2, Y3 - Y2);
        if (a.Length > 0) a.Normalize();
        if (b.Length > 0) b.Normalize();
        var v = a + b;
        if (v.Length < 1e-6) v = new Vector(-a.Y, a.X); // 一直線のときは線に垂直な向き
        if (v.Length > 0) v.Normalize();
        return v;
    }

    public static string FormatAngle(double degrees) =>
        double.IsNaN(degrees) ? "" : degrees.ToString("0.0", CultureInfo.InvariantCulture) + "°";
}
