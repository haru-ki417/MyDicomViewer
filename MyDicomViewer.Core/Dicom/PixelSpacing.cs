using FellowOakDicom;

namespace MyDicomViewer.Core.Dicom;

/// <summary>ピクセル間隔がどのタグから得られたか</summary>
public enum PixelSpacingSource
{
    /// <summary>(0028,0030) Pixel Spacing: 患者の体内での実寸（CT・MR など）</summary>
    PixelSpacing,

    /// <summary>(0018,1164) Imager Pixel Spacing: 検出器面での寸法（X線撮影。拡大率の補正前）</summary>
    ImagerPixelSpacing,
}

/// <summary>
/// 1画素あたりの実寸（mm）。DICOM の値は「行の間隔\列の間隔」の順なので、
/// 縦方向（行）の間隔が Row、横方向（列）の間隔が Column になる。
/// </summary>
public sealed record PixelSpacing(double Row, double Column, PixelSpacingSource Source)
{
    /// <summary>Pixel Spacing を優先し、無ければ Imager Pixel Spacing を使う。どちらも無ければ null。</summary>
    public static PixelSpacing? TryRead(DicomDataset dataset)
    {
        return TryReadTag(dataset, DicomTag.PixelSpacing, PixelSpacingSource.PixelSpacing)
            ?? TryReadTag(dataset, DicomTag.ImagerPixelSpacing, PixelSpacingSource.ImagerPixelSpacing);
    }

    /// <summary>画像上の2点（画素座標）間の距離 [mm]</summary>
    public double Distance(double x1, double y1, double x2, double y2)
    {
        double dx = (x2 - x1) * Column;
        double dy = (y2 - y1) * Row;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    /// <summary>
    /// 頂点 (vx, vy) で 2 本の線（→ (x1, y1) と → (x2, y2)）がなす角度 [度、0〜180]（画素座標）。
    /// 縦と横の画素間隔が違う画像でも正しい角度になるよう、実際の長さ（mm）に直してから計算する。
    /// spacing が null なら縦横同じ間隔とみなす。どちらかの線の長さが 0 なら NaN。
    /// </summary>
    public static double AngleDegrees(PixelSpacing? spacing, double x1, double y1, double vx, double vy, double x2, double y2)
    {
        double col = spacing?.Column ?? 1, row = spacing?.Row ?? 1;
        double ax = (x1 - vx) * col, ay = (y1 - vy) * row, bx = (x2 - vx) * col, by = (y2 - vy) * row;
        double la = Math.Sqrt(ax * ax + ay * ay), lb = Math.Sqrt(bx * bx + by * by);
        if (la == 0 || lb == 0) return double.NaN;
        // acos より誤差が小さい atan2 で求める
        return Math.Atan2(Math.Abs(ax * by - ay * bx), ax * bx + ay * by) * 180 / Math.PI;
    }

    private static PixelSpacing? TryReadTag(DicomDataset dataset, DicomTag tag, PixelSpacingSource source)
    {
        try
        {
            if (dataset.TryGetValues<double>(tag, out var values) && values is { Length: >= 2 } && values[0] > 0 && values[1] > 0)
            {
                return new PixelSpacing(values[0], values[1], source);
            }
        }
        catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException or DicomDataException)
        {
            // 値が壊れている場合は「間隔なし」として扱う
        }
        return null;
    }
}
