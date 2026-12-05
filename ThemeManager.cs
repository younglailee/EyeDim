using System.Drawing.Drawing2D;
using Microsoft.Win32;

namespace EyeDim;

internal static class ThemeManager
{
    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    private static readonly DarkMenuRenderer DarkRenderer = new();
    private static readonly ToolStripProfessionalRenderer LightRenderer = new();

    public static bool IsSystemDarkMode()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(PersonalizeKey, writable: false);
            object? value = key?.GetValue("SystemUsesLightTheme") ?? key?.GetValue("AppsUseLightTheme");
            if (value is int intValue)
            {
                return intValue == 0;
            }
        }
        catch
        {
            // Fall back to light mode if registry cannot be read.
        }

        return false;
    }

    public static void ApplyTheme(ContextMenuStrip menu)
    {
        bool dark = IsSystemDarkMode();
        menu.Renderer = dark ? DarkRenderer : LightRenderer;

        Color backColor = dark ? Color.FromArgb(44, 44, 44) : SystemColors.Menu;
        Color foreColor = dark ? Color.FromArgb(245, 245, 245) : SystemColors.ControlText;

        menu.BackColor = backColor;
        menu.ForeColor = foreColor;
        ApplyToItems(menu.Items, backColor, foreColor);
    }

    private static void ApplyToItems(ToolStripItemCollection items, Color backColor, Color foreColor)
    {
        foreach (ToolStripItem item in items)
        {
            item.BackColor = backColor;
            item.ForeColor = foreColor;

            if (item is ToolStripDropDownItem dropDown && dropDown.HasDropDownItems)
            {
                dropDown.DropDown.BackColor = backColor;
                dropDown.DropDown.ForeColor = foreColor;
                ApplyToItems(dropDown.DropDownItems, backColor, foreColor);
            }
        }
    }

    private sealed class DarkColorTable : ProfessionalColorTable
    {
        private static readonly Color Bg = Color.FromArgb(44, 44, 44);
        private static readonly Color Hover = Color.FromArgb(65, 65, 65);
        private static readonly Color Border = Color.FromArgb(72, 72, 72);

        public override Color ToolStripDropDownBackground => Bg;
        public override Color ImageMarginGradientBegin => Bg;
        public override Color ImageMarginGradientMiddle => Bg;
        public override Color ImageMarginGradientEnd => Bg;
        public override Color MenuBorder => Border;
        public override Color MenuItemBorder => Hover;
        public override Color MenuItemSelected => Hover;
        public override Color MenuItemSelectedGradientBegin => Hover;
        public override Color MenuItemSelectedGradientEnd => Hover;
        public override Color MenuItemPressedGradientBegin => Hover;
        public override Color MenuItemPressedGradientEnd => Hover;
        public override Color SeparatorDark => Border;
        public override Color SeparatorLight => Border;
        public override Color CheckBackground => Color.FromArgb(75, 75, 75);
        public override Color CheckSelectedBackground => Color.FromArgb(90, 90, 90);
        public override Color CheckPressedBackground => Color.FromArgb(90, 90, 90);
    }

    private sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        public DarkMenuRenderer() : base(new DarkColorTable())
        {
            RoundedEdges = true;
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = Color.FromArgb(220, 220, 220);
            base.OnRenderArrow(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Graphics g = e.Graphics;
            SmoothingMode prev = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle rect = e.ImageRectangle;
            using var pen = new Pen(Color.FromArgb(255, 214, 102), 2f);
            Point[] checkPoints =
            [
                new Point(rect.Left + 3, rect.Top + rect.Height / 2),
                new Point(rect.Left + rect.Width / 2 - 1, rect.Bottom - 4),
                new Point(rect.Right - 3, rect.Top + 4)
            ];
            g.DrawLines(pen, checkPoints);

            g.SmoothingMode = prev;
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = Color.FromArgb(245, 245, 245);
            base.OnRenderItemText(e);
        }
    }
}
