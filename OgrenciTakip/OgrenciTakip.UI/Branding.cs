using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace OgrenciTakip.UI;

// Uygulamanın adı, sloganı ve logosu tek yerde. Adı değiştirmek için AppName yeterli.
public static class Branding
{
    public const string AppName = "Rota";
    public const string Tagline = "Hedefe giden yolu birlikte çizelim";

    private static Icon? _appIcon;
    public static Icon AppIcon => _appIcon ??= CreateIcon();

    public static Bitmap CreateLogo(int size)
    {
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        float pad = size * 0.04f;
        var rect = new RectangleF(pad, pad, size - 2 * pad, size - 2 * pad);
        using (var path = RoundedRect(rect, size * 0.26f))
        using (var fill = new LinearGradientBrush(rect, Color.FromArgb(128, 142, 226), Color.FromArgb(76, 86, 158), 55f))
        {
            g.FillPath(fill, path);
        }

        var center = new PointF(size / 2f, size / 2f);
        float ring = size * 0.50f;
        using (var pen = new Pen(Color.FromArgb(230, 255, 255, 255), Math.Max(1.5f, size * 0.05f)))
        {
            g.DrawEllipse(pen, center.X - ring / 2, center.Y - ring / 2, ring, ring);
        }

        // Pusula iğnesi: üst yarı sıcak renk, alt yarı beyaz
        g.TranslateTransform(center.X, center.Y);
        g.RotateTransform(40f);
        float h = size * 0.27f;
        float w = size * 0.09f;
        using (var warm = new SolidBrush(Color.FromArgb(244, 162, 97)))
        {
            g.FillPolygon(warm, new[] { new PointF(0, -h), new PointF(w, 0), new PointF(-w, 0) });
        }
        using (var light = new SolidBrush(Color.White))
        {
            g.FillPolygon(light, new[] { new PointF(0, h), new PointF(w, 0), new PointF(-w, 0) });
        }
        g.ResetTransform();

        float dot = size * 0.07f;
        using (var dotBrush = new SolidBrush(Color.FromArgb(76, 86, 158)))
        {
            g.FillEllipse(dotBrush, center.X - dot / 2, center.Y - dot / 2, dot, dot);
        }

        return bmp;
    }

    private static Icon CreateIcon()
    {
        using var bmp = CreateLogo(64);
        IntPtr handle = bmp.GetHicon();
        try
        {
            using var temp = Icon.FromHandle(handle);
            return (Icon)temp.Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    private static GraphicsPath RoundedRect(RectangleF r, float radius)
    {
        float d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool DestroyIcon(IntPtr handle);
}
