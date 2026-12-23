using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace OgrenciTakip.UI.Controls
{
    /// <summary>
    /// Kullanım (tek sınav türünü, eskiden yeniye sıralı ver; TYT ile LGS'yi karıştırma):
    /// chart.SetData(exams.Select(x => (x.ExamDate, (double)x.TotalNet)));
    /// </summary>
    public class NetTrendChart : Control
    {
        private List<(DateTime Date, double Net)> _data = new List<(DateTime, double)>();

        public NetTrendChart()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.White;
            MinimumSize = new Size(300, 180);
        }

        public void SetData(IEnumerable<(DateTime Date, double Net)> data)
        {
            _data = data.ToList();
            Invalidate();
        }

        /// <summary>
        /// "Değişim" sütununda negatifi kırmızı, pozitifi yeşil gösterir.
        /// Sütunun değeri sayısal olmalı.
        /// </summary>
        public static void ColorDeltaColumn(DataGridView grid, string columnName)
        {
            grid.CellFormatting += (s, e) =>
            {
                if (e.ColumnIndex < 0 || grid.Columns[e.ColumnIndex].Name != columnName ||
                    !(e.Value is IConvertible value) || e.Value is DBNull || e.Value is string)
                    return;

                double delta = value.ToDouble(null);
                e.CellStyle.ForeColor =
                    delta < 0 ? ColorTranslator.FromHtml("#DC2626") :
                    delta > 0 ? ColorTranslator.FromHtml("#047857") :
                    grid.DefaultCellStyle.ForeColor;
            };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (_data.Count == 0)
            {
                TextRenderer.DrawText(g, "Henüz deneme kaydı yok", Font, ClientRectangle,
                    Color.Gray, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            int Px(int v) => LogicalToDeviceUnits(v);
            var plot = new Rectangle(Px(48), Px(24),
                                     Width - Px(72), Height - Px(56));
            if (plot.Width <= 0 || plot.Height <= 0) return;

            // Net negatif olabilir, bu yüzden alt sınır 0'a sabitlenmiyor.
            double min = Math.Floor(_data.Min(d => d.Net) / 5) * 5;
            double max = Math.Ceiling(_data.Max(d => d.Net) / 5) * 5;
            if (max <= min) max = min + 5;

            using (var gridPen = new Pen(ColorTranslator.FromHtml("#E2E8F0")))
            {
                for (int i = 0; i <= 4; i++)
                {
                    float y = plot.Bottom - plot.Height * i / 4f;
                    g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
                    double label = min + (max - min) * i / 4;
                    TextRenderer.DrawText(g, label.ToString("0.#"), Font,
                        new Point(Px(8), (int)y - Font.Height / 2), Color.Gray);
                }
            }

            var points = _data.Select((d, i) => new PointF(
                _data.Count == 1
                    ? plot.Left + plot.Width / 2f
                    : plot.Left + plot.Width * i / (float)(_data.Count - 1),
                plot.Bottom - (float)((d.Net - min) / (max - min)) * plot.Height)).ToArray();

            Color up = ColorTranslator.FromHtml("#10B981");
            Color down = ColorTranslator.FromHtml("#DC2626");

            // Düşüş olan parçalar kırmızı çizilir.
            for (int i = 1; i < points.Length; i++)
                using (var pen = new Pen(_data[i].Net < _data[i - 1].Net ? down : up, Px(3)))
                    g.DrawLine(pen, points[i - 1], points[i]);

            // Etiketlerin üst üste binmemesi için gerektiğinde atlanır.
            int step = Math.Max(1,
                (int)Math.Ceiling(_data.Count / Math.Max(1.0, plot.Width / (double)Px(56))));

            using (var dot = new SolidBrush(ColorTranslator.FromHtml("#4F46E5")))
            {
                for (int i = 0; i < points.Length; i++)
                {
                    var p = points[i];
                    g.FillEllipse(dot, p.X - Px(4), p.Y - Px(4), Px(8), Px(8));
                    if (i % step != 0) continue;

                    TextRenderer.DrawText(g, _data[i].Net.ToString("0.##"), Font,
                        new Point((int)p.X - Px(14), (int)p.Y - Px(22)), Color.Black);
                    TextRenderer.DrawText(g, _data[i].Date.ToString("dd.MM"), Font,
                        new Point((int)p.X - Px(18), plot.Bottom + Px(8)), Color.Gray);
                }
            }
        }
    }
}
