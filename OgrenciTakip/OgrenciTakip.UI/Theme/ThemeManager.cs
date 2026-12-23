using Krypton.Toolkit;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;

namespace OgrenciTakip.UI.Theme
{
    public static class AppTheme
    {
        // Modern SaaS Renk Paleti (Koyu Slate & Canlı Turuncu + İndigo)
        public static readonly Color SidebarBg = Color.FromArgb(15, 23, 42);        // #0F172A
        public static readonly Color SidebarDarker = Color.FromArgb(9, 14, 28);     // #090E1C
        public static readonly Color SidebarHover = Color.FromArgb(30, 41, 59);     // #1E293B
        public static readonly Color SidebarActive = Color.FromArgb(249, 115, 22);  // #F97316
        public static readonly Color CanvasBg = Color.FromArgb(241, 245, 249);      // #F1F5F9 (Kartları öne çıkaran yumuşak zemin)
        public static readonly Color CardBg = Color.White;
        public static readonly Color CardBorder = Color.FromArgb(226, 232, 240);    // #E2E8F0

        public static readonly Color TextPrimary = Color.FromArgb(15, 23, 42);      // #0F172A
        public static readonly Color TextSecondary = Color.FromArgb(100, 116, 139); // #64748B
        public static readonly Color PrimaryAccent = Color.FromArgb(249, 115, 22);  // #F97316
        public static readonly Color IndigoAccent = Color.FromArgb(79, 70, 229);    // #4F46E5
        public static readonly Color SuccessAccent = Color.FromArgb(16, 185, 129);  // #10B981
        public static readonly Color PurpleAccent = Color.FromArgb(139, 92, 246);   // #8B5CF6
        public static readonly Color DangerAccent = Color.FromArgb(239, 68, 68);    // #EF4444
        public static readonly Color WarningAccent = Color.FromArgb(245, 158, 11);  // #F59E0B

        public static void EnableDoubleBuffer(Control control)
        {
            typeof(Control).InvokeMember(
                "DoubleBuffered",
                BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                control,
                new object[] { true });
        }

        public static void ApplyCardStyle(Panel panel, int radius = 12, bool drawBorder = true, Color? customBorder = null, Color? leftAccentBar = null)
        {
            EnableDoubleBuffer(panel);
            panel.BackColor = CardBg;

            // Not: Eskiden panel.Region her çizimde yeniden atanıyordu. Bu, kenarları
            // pürüzlü yapıyor ve eski ekranın izlerinin kalmasına yol açıyordu.
            // Artık köşeler, kartın arkasındaki rengin üzerine çizilerek yuvarlatılıyor.
            panel.Paint += (s, e) =>
            {
                if (panel.Width <= 2 || panel.Height <= 2) return;

                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;

                var fullRect = new Rectangle(0, 0, panel.Width - 1, panel.Height - 1);

                // 1) Dış köşeleri kartın arkasındaki zeminle boya
                Color outer = panel.Parent?.BackColor ?? CanvasBg;
                if (outer == Color.Transparent) outer = CanvasBg;
                using (var outerBrush = new SolidBrush(outer))
                    g.FillRectangle(outerBrush, 0, 0, panel.Width, panel.Height);

                using var path = GetRoundedRectPath(fullRect, radius);

                // 2) Kartın kendi zeminini yuvarlak şekle boya
                using (var fill = new SolidBrush(panel.BackColor))
                    g.FillPath(fill, path);

                // 3) Sol kenar vurgu şeridi (KPI kartları için), kartın şekliyle kırpılır
                if (leftAccentBar.HasValue)
                {
                    var state = g.Save();
                    g.SetClip(path);
                    using var barBrush = new SolidBrush(leftAccentBar.Value);
                    g.FillRectangle(barBrush, 0, 0, 5, panel.Height);
                    g.Restore(state);
                }

                if (drawBorder)
                {
                    using var pen = new Pen(customBorder ?? CardBorder, 1.2f);
                    g.DrawPath(pen, path);
                }
            };
            panel.Resize += (s, e) => panel.Invalidate();
        }

        public static void StyleDataGrid(KryptonDataGridView grid)
        {
            EnableDoubleBuffer(grid);
            grid.BorderStyle = BorderStyle.None;
            grid.BackgroundColor = CardBg;
            grid.StateCommon.Background.Color1 = CardBg; // Boş alan mavi-gri görünmesin
            grid.GridColor = Color.FromArgb(241, 245, 249);
            grid.RowTemplate.Height = 40;
            grid.ColumnHeadersHeight = 42;
            grid.EnableHeadersVisualStyles = false;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;

            grid.StateCommon.HeaderColumn.Back.Color1 = Color.FromArgb(248, 250, 252);
            grid.StateCommon.HeaderColumn.Back.Color2 = Color.FromArgb(248, 250, 252);
            grid.StateCommon.HeaderColumn.Border.Color1 = CardBorder;
            grid.StateCommon.HeaderColumn.Content.Color1 = TextSecondary;
            grid.StateCommon.HeaderColumn.Content.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);

            grid.StateCommon.DataCell.Back.Color1 = Color.White;
            grid.StateCommon.DataCell.Border.Color1 = Color.FromArgb(241, 245, 249);
            grid.StateCommon.DataCell.Content.Color1 = TextPrimary;
            grid.StateCommon.DataCell.Content.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);

            grid.StateSelected.DataCell.Back.Color1 = Color.FromArgb(255, 247, 237);
            grid.StateSelected.DataCell.Back.Color2 = Color.FromArgb(255, 247, 237);
            grid.StateSelected.DataCell.Content.Color1 = PrimaryAccent;
        }

        private static GraphicsPath GetRoundedRectPath(Rectangle bounds, int radius)
        {
            int diameter = radius * 2;
            var path = new GraphicsPath();
            if (diameter <= 0)
            {
                path.AddRectangle(bounds);
                return path;
            }

            path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}