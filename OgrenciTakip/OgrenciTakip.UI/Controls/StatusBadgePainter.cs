using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace OgrenciTakip.UI.Controls
{
    public static class StatusBadgePainter
    {
        /// <summary>
        /// Kullanım: StatusBadgePainter.Attach(dgvTopics, "colStatus");
        /// Metinler farklıysa (ör. enum adları) Colors metodunu güncelle.
        /// </summary>
        public static void Attach(DataGridView grid, string columnName)
        {
            grid.CellPainting += (s, e) =>
            {
                if (e.RowIndex < 0 || e.ColumnIndex < 0 ||
                    grid.Columns[e.ColumnIndex].Name != columnName)
                    return;

                string text = Convert.ToString(e.FormattedValue);
                if (string.IsNullOrWhiteSpace(text)) return;

                e.Paint(e.CellBounds, DataGridViewPaintParts.All
                                      & ~DataGridViewPaintParts.ContentForeground);

                var (back, fore) = Colors(text);
                var font = e.CellStyle.Font ?? grid.Font;
                Size textSize = TextRenderer.MeasureText(text, font);

                int width = Math.Min(textSize.Width + 20, e.CellBounds.Width - 8);
                int height = Math.Min(textSize.Height + 6, e.CellBounds.Height - 4);
                if (width <= height || height <= 0) { e.Handled = true; return; }

                var rect = new Rectangle(
                    e.CellBounds.X + (e.CellBounds.Width - width) / 2,
                    e.CellBounds.Y + (e.CellBounds.Height - height) / 2,
                    width, height);

                var oldMode = e.Graphics.SmoothingMode;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = new GraphicsPath())
                using (var brush = new SolidBrush(back))
                {
                    path.AddArc(rect.X, rect.Y, height, height, 90, 180);
                    path.AddArc(rect.Right - height, rect.Y, height, height, 270, 180);
                    path.CloseFigure();
                    e.Graphics.FillPath(brush, path);
                }
                e.Graphics.SmoothingMode = oldMode;

                TextRenderer.DrawText(e.Graphics, text, font, rect, fore,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.EndEllipsis);
                e.Handled = true;
            };
        }

        private static (Color Back, Color Fore) Colors(string status)
        {
            switch (status.Trim())
            {
                case "Tamamlandı":
                    return (ColorTranslator.FromHtml("#D1FAE5"), ColorTranslator.FromHtml("#065F46"));
                case "Devam Ediyor":
                    return (ColorTranslator.FromHtml("#FFEDD5"), ColorTranslator.FromHtml("#9A3412"));
                default: // Başlanmadı vb.
                    return (ColorTranslator.FromHtml("#E2E8F0"), ColorTranslator.FromHtml("#334155"));
            }
        }

        /// <summary>
        /// "Alt konu ekle" çubuğu: metin kutusu esner, buton sağda sabit kalır.
        /// </summary>
        public static TableLayoutPanel CreateAddTopicBar(Control input, Button add)
        {
            var bar = new TableLayoutPanel
            {
                Dock = DockStyle.Bottom,
                AutoSize = true,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(8)
            };
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            input.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            add.AutoSize = true;
            bar.Controls.Add(input, 0, 0);
            bar.Controls.Add(add, 1, 0);
            return bar;
        }
    }
}
