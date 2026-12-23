using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace OgrenciTakip.UI.Controls
{
    /// <summary>
    /// board: 7 sütunlu TableLayoutPanel, her hücrede bir gün sütunu (FlowLayoutPanel).
    /// host: board'u içeren Panel. Görev atama paneli Dock=Right, host Dock=Fill olmalı
    /// ve host.BringToFront() çağrılmalı.
    /// </summary>
    public static class KanbanLayoutHelper
    {
        public static void Attach(Panel host, TableLayoutPanel board,
                                  FlowLayoutPanel[] days, int minColumnWidth = 150)
        {
            host.AutoScroll = true;
            board.Dock = DockStyle.None;

            board.ColumnStyles.Clear();
            board.ColumnCount = days.Length;
            foreach (var _ in days)
                board.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / days.Length));

            foreach (var day in days)
            {
                day.Dock = DockStyle.Fill;
                day.FlowDirection = FlowDirection.TopDown;
                day.WrapContents = false;
                day.AutoScroll = true;
                day.ClientSizeChanged += (s, e) => FitCards(day);
                day.ControlAdded += (s, e) => FitCards(day);
            }

            void FitBoard()
            {
                // Sığmıyorsa sütunları ezmek yerine yatay kaydırma açılır.
                int min = host.LogicalToDeviceUnits(minColumnWidth) * days.Length;
                int width = Math.Max(host.ClientSize.Width, min);
                int height = host.ClientSize.Height;
                if (width > host.ClientSize.Width)
                    height -= SystemInformation.HorizontalScrollBarHeight;

                board.Size = new Size(width, Math.Max(0, height));
                foreach (var day in days) FitCards(day);
            }

            host.Resize += (s, e) => FitBoard();
            FitBoard();
        }

        private static void FitCards(FlowLayoutPanel day)
        {
            // Dikey kaydırma çubuğunun yeri baştan ayrılır; böylece titreme olmaz.
            int available = day.Width - day.Padding.Horizontal
                            - SystemInformation.VerticalScrollBarWidth;

            day.SuspendLayout();
            foreach (Control card in day.Controls)
                card.Width = Math.Max(0, available - card.Margin.Horizontal);
            day.ResumeLayout();
        }

        /// <summary>Kart altına eşit genişlikte, taşmayan buton satırı üretir.</summary>
        public static TableLayoutPanel CreateButtonBar(params Button[] buttons)
        {
            var bar = new TableLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 32,
                RowCount = 1,
                ColumnCount = buttons.Length
            };

            foreach (var button in buttons.Select((b, i) => new { b, i }))
            {
                bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / buttons.Length));
                button.b.Dock = DockStyle.Fill;
                button.b.Margin = new Padding(2);
                button.b.AutoEllipsis = true;
                bar.Controls.Add(button.b, button.i, 0);
            }
            return bar;
        }
    }
}
