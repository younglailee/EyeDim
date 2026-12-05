using System.Drawing.Drawing2D;

namespace EyeDim;

internal static class TrayIconGenerator
{
    public static Icon CreateMoonIcon(bool isDimmed)
    {
        const int size = 32;
        using var bitmap = new Bitmap(size, size);
        using var g = Graphics.FromImage(bitmap);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        Color primary = isDimmed ? Color.FromArgb(255, 214, 102) : Color.FromArgb(210, 218, 226);

        using var path = new GraphicsPath();
        path.AddEllipse(4, 4, 24, 24);

        using var cutRegion = new Region(path);
        using var innerPath = new GraphicsPath();
        innerPath.AddEllipse(12, 2, 20, 20);
        cutRegion.Exclude(innerPath);

        using var brush = new SolidBrush(primary);
        g.FillRegion(brush, cutRegion);

        IntPtr hIcon = bitmap.GetHicon();
        try
        {
            using Icon temp = Icon.FromHandle(hIcon);
            return (Icon)temp.Clone();
        }
        finally
        {
            NativeMethods.DestroyIcon(hIcon);
        }
    }
}
