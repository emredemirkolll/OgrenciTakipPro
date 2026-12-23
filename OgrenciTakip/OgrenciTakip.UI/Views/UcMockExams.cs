using Krypton.Toolkit;
using OgrenciTakip.Business.Services;
using OgrenciTakip.Data.Entities;
using OgrenciTakip.UI.Theme;
using ReaLTaiizor.Controls;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Panel = System.Windows.Forms.Panel;

namespace OgrenciTakip.UI.Views
{
    public class UcMockExams : UserControl
    {
        private readonly MockExamService _examService;
        private readonly User _currentUser;

        private KryptonComboBox _cmbStudent = null!;
        private Label _lblTotalExams = null!;
        private Label _lblAvgNet = null!;
        private Label _lblBestNet = null!;
        private Label _lblLastChange = null!;

        private Panel _pnlChart = null!;
        private KryptonDataGridView _gridExams = null!;

        // Yeni Deneme Ekleme Kontrolleri
        private KryptonTextBox _txtExamName = null!;
        private KryptonComboBox _cmbExamType = null!;
        private KryptonDateTimePicker _dtExamDate = null!;
        private KryptonNumericUpDown _numCorrect = null!;
        private KryptonNumericUpDown _numWrong = null!;
        private Label _lblPreviewNet = null!;
        private Label _lblFormStatus = null!;

        private List<MockExamDto> _currentExams = new();

        public UcMockExams(MockExamService examService, User currentUser)
        {
            _examService = examService;
            _currentUser = currentUser;

            this.Dock = DockStyle.Fill;
            this.BackColor = AppTheme.CanvasBg;
            AppTheme.EnableDoubleBuffer(this);

            BuildLayout();
            _ = LoadStudentsAsync();
        }

        private void BuildLayout()
        {
            // Üst Kontrol Çubuğu
            var pnlTopCard = new Panel
            {
                Dock = DockStyle.Top,
                Height = 68,
                Padding = new Padding(18, 12, 18, 12)
            };
            AppTheme.ApplyCardStyle(pnlTopCard, radius: 12);

            var lblStudent = new Label
            {
                Text = "Öğrenci:",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                Location = new Point(18, 22),
                AutoSize = true
            };

            _cmbStudent = new KryptonComboBox
            {
                Location = new Point(85, 18),
                Size = new Size(270, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            _cmbStudent.SelectedIndexChanged += async (s, e) => await RefreshExamsAsync();

            pnlTopCard.Controls.AddRange(new Control[] { lblStudent, _cmbStudent });

            // 4 KPI Özet Kartı
            var pnlStats = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 104,
                ColumnCount = 4,
                RowCount = 1,
                Padding = new Padding(0, 12, 0, 12),
                BackColor = AppTheme.CanvasBg
            };
            for (int i = 0; i < 4; i++)
                pnlStats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            pnlStats.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _lblTotalExams = CreateStatCard(pnlStats, 0, "TOPLAM DENEME", "0", AppTheme.IndigoAccent);
            _lblAvgNet = CreateStatCard(pnlStats, 1, "ORTALAMA NET", "0.00", AppTheme.PrimaryAccent);
            _lblBestNet = CreateStatCard(pnlStats, 2, "EN YÜKSEK NET", "0.00", AppTheme.SuccessAccent);
            _lblLastChange = CreateStatCard(pnlStats, 3, "SON DEĞİŞİM", "0.00", AppTheme.TextSecondary);

            // Ana İçerik Bölümü
            var pnlBody = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.CanvasBg
            };

            // Sağ: Yeni Deneme Kayıt Kartı
            var pnlRightWrap = new Panel
            {
                Dock = DockStyle.Right,
                Width = 310,
                Padding = new Padding(14, 0, 0, 0),
                BackColor = AppTheme.CanvasBg
            };

            var pnlFormCard = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(18)
            };
            AppTheme.ApplyCardStyle(pnlFormCard, radius: 12);

            var lblFormHeader = new Label
            {
                Text = "+ Yeni Deneme Kaydet",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                Location = new Point(18, 16),
                AutoSize = true
            };
            pnlFormCard.Controls.Add(lblFormHeader);

            int y = 52;
            AddFieldLabel(pnlFormCard, "Deneme Adı *", ref y);
            _txtExamName = new KryptonTextBox
            {
                Location = new Point(18, y),
                Size = new Size(256, 28),
                Text = "Türkiye Geneli TYT - 1",
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            pnlFormCard.Controls.Add(_txtExamName);
            y += 38;

            AddFieldLabel(pnlFormCard, "Sınav Türü", ref y);
            _cmbExamType = new KryptonComboBox
            {
                Location = new Point(18, y),
                Size = new Size(256, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            _cmbExamType.Items.AddRange(new object[] { "TYT", "AYT", "LGS" });
            _cmbExamType.SelectedIndex = 0;
            pnlFormCard.Controls.Add(_cmbExamType);
            y += 38;

            AddFieldLabel(pnlFormCard, "Tarih", ref y);
            _dtExamDate = new KryptonDateTimePicker
            {
                Location = new Point(18, y),
                Size = new Size(256, 28),
                Format = DateTimePickerFormat.Short,
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            pnlFormCard.Controls.Add(_dtExamDate);
            y += 38;

            AddFieldLabel(pnlFormCard, "Doğru Sayısı", ref y);
            _numCorrect = new KryptonNumericUpDown
            {
                Location = new Point(18, y),
                Size = new Size(120, 28),
                Minimum = 0,
                Maximum = 200,
                Value = 65,
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            _numCorrect.ValueChanged += (s, e) => UpdatePreviewNet();
            pnlFormCard.Controls.Add(_numCorrect);
            y += 38;

            AddFieldLabel(pnlFormCard, "Yanlış Sayısı", ref y);
            _numWrong = new KryptonNumericUpDown
            {
                Location = new Point(18, y),
                Size = new Size(120, 28),
                Minimum = 0,
                Maximum = 200,
                Value = 8,
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            _numWrong.ValueChanged += (s, e) => UpdatePreviewNet();
            pnlFormCard.Controls.Add(_numWrong);
            y += 40;

            _lblPreviewNet = new Label
            {
                Text = "Tahmini Net: 63.00",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = AppTheme.PrimaryAccent,
                Location = new Point(18, y),
                AutoSize = true
            };
            pnlFormCard.Controls.Add(_lblPreviewNet);
            y += 32;

            var btnSave = new HopeButton
            {
                Text = "Denemeyi Kaydet",
                Location = new Point(18, y),
                Size = new Size(256, 38),
                PrimaryColor = AppTheme.PrimaryAccent,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
            };
            btnSave.Click += BtnSave_Click;
            pnlFormCard.Controls.Add(btnSave);
            y += 46;

            _lblFormStatus = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Location = new Point(18, y),
                Size = new Size(256, 30)
            };
            pnlFormCard.Controls.Add(_lblFormStatus);

            pnlRightWrap.Controls.Add(pnlFormCard);

            // Sol: Üstte GDI+ Net Gelişim Grafiği + Altta Deneme Geçmişi Tablosu
            var pnlLeftArea = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.CanvasBg
            };

            // GDI+ Grafik Kartı
            var pnlChartCard = new Panel
            {
                Dock = DockStyle.Top,
                Height = 230,
                Padding = new Padding(16)
            };
            AppTheme.ApplyCardStyle(pnlChartCard, radius: 12);

            var lblChartTitle = new Label
            {
                Text = "📈  Net Gelişim Grafiği",
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                Dock = DockStyle.Top,
                Height = 28
            };

            _pnlChart = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White
            };
            AppTheme.EnableDoubleBuffer(_pnlChart);
            _pnlChart.Paint += PnlChart_Paint;
            _pnlChart.Resize += (s, e) => _pnlChart.Invalidate();

            pnlChartCard.Controls.Add(_pnlChart);
            pnlChartCard.Controls.Add(lblChartTitle);

            // Araya ufak boşluk
            var pnlSpacer = new Panel
            {
                Dock = DockStyle.Top,
                Height = 12,
                BackColor = AppTheme.CanvasBg
            };

            // Tablo Kartı
            var pnlTableCard = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16)
            };
            AppTheme.ApplyCardStyle(pnlTableCard, radius: 12);

            var pnlTableHeader = new Panel { Dock = DockStyle.Top, Height = 36, BackColor = Color.Transparent };
            var lblTableTitle = new Label
            {
                Text = "📋  Kayıtlı Deneme Sonuçları",
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                Location = new Point(0, 6),
                AutoSize = true
            };

            var btnDelete = new HopeButton
            {
                Text = "Seçili Kaydı Sil",
                Size = new Size(130, 30),
                PrimaryColor = AppTheme.DangerAccent,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnDelete.Click += BtnDelete_Click;
            pnlTableHeader.Resize += (s, e) =>
            {
                btnDelete.Location = new Point(pnlTableHeader.Width - btnDelete.Width, 2);
            };

            pnlTableHeader.Controls.AddRange(new Control[] { lblTableTitle, btnDelete });

            _gridExams = new KryptonDataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            AppTheme.StyleDataGrid(_gridExams);

            pnlTableCard.Controls.Add(_gridExams);
            pnlTableCard.Controls.Add(pnlTableHeader);

            pnlLeftArea.Controls.Add(pnlTableCard);
            pnlLeftArea.Controls.Add(pnlSpacer);
            pnlLeftArea.Controls.Add(pnlChartCard);

            pnlBody.Controls.Add(pnlLeftArea);
            pnlBody.Controls.Add(pnlRightWrap);

            this.Controls.Add(pnlBody);
            this.Controls.Add(pnlStats);
            this.Controls.Add(pnlTopCard);
        }

        private static Label CreateStatCard(TableLayoutPanel parent, int colIndex, string title, string value, Color accent)
        {
            var card = new Panel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(colIndex == 0 ? 0 : 7, 0, colIndex == 3 ? 0 : 7, 0)
            };
            AppTheme.ApplyCardStyle(card, radius: 10, leftAccentBar: accent);

            var lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = AppTheme.TextSecondary,
                Location = new Point(16, 12),
                AutoSize = true
            };

            var lblVal = new Label
            {
                Text = value,
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = accent,
                Location = new Point(16, 34),
                Size = new Size(195, 32)
            };

            card.Controls.AddRange(new Control[] { lblTitle, lblVal });
            parent.Controls.Add(card, colIndex, 0);
            return lblVal;
        }

        private static void AddFieldLabel(Control parent, string text, ref int y)
        {
            parent.Controls.Add(new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = AppTheme.TextSecondary,
                Location = new Point(18, y),
                AutoSize = true
            });
            y += 18;
        }

        private void UpdatePreviewNet()
        {
            double net = (double)_numCorrect.Value - ((double)_numWrong.Value / 4.0);
            _lblPreviewNet.Text = $"Tahmini Net: {net:0.00}";
        }

        private async Task LoadStudentsAsync()
        {
            var students = await _examService.GetSelectableStudentsAsync(_currentUser);
            _cmbStudent.DisplayMember = "DisplayName";
            _cmbStudent.ValueMember = "StudentProfileId";
            _cmbStudent.DataSource = students;

            if (_currentUser.Role == UserRole.Student)
                _cmbStudent.Enabled = false;

            await RefreshExamsAsync();
        }

        private async Task RefreshExamsAsync()
        {
            if (_cmbStudent.SelectedValue is not int profileId)
            {
                _currentExams.Clear();
                _pnlChart.Invalidate();
                return;
            }

            _currentExams = await _examService.GetExamsForStudentAsync(profileId);

            int total = _currentExams.Count;
            double avg = total == 0 ? 0 : _currentExams.Average(e => e.NetScore);
            double best = total == 0 ? 0 : _currentExams.Max(e => e.NetScore);

            _lblTotalExams.Text = total.ToString();
            _lblAvgNet.Text = avg.ToString("0.00");
            _lblBestNet.Text = best.ToString("0.00");

            // Son değişimi hesapla ve eksi ise kırmızı renkle vurgula
            if (total >= 2)
            {
                var ordered = _currentExams.OrderBy(e => e.ExamDate).ThenBy(e => e.Id).ToList();
                double diff = Math.Round(ordered[^1].NetScore - ordered[^2].NetScore, 2);
                _lblLastChange.Text = diff >= 0 ? $"+{diff:0.00}" : $"{diff:0.00}";
                _lblLastChange.ForeColor = diff >= 0 ? AppTheme.SuccessAccent : AppTheme.DangerAccent;
            }
            else
            {
                _lblLastChange.Text = "—";
                _lblLastChange.ForeColor = AppTheme.TextSecondary;
            }

            _gridExams.DataSource = _currentExams.Select(e => new
            {
                e.Id,
                Tarih = e.ExamDate.ToLocalTime().ToString("dd.MM.yyyy"),
                Deneme = e.ExamName,
                Tur = e.ExamType,
                Dogru = e.CorrectCount,
                Yanlis = e.WrongCount,
                Net = e.NetScore.ToString("0.00")
            }).ToList();

            if (_gridExams.Columns["Id"] != null)
                _gridExams.Columns["Id"]!.Visible = false;

            _pnlChart.Invalidate();
        }

        private void PnlChart_Paint(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.White);

            var data = _currentExams.OrderBy(x => x.ExamDate).ThenBy(x => x.Id).ToList();
            if (data.Count == 0)
            {
                using var emptyFont = new Font("Segoe UI", 9.5F, FontStyle.Italic);
                using var emptyBrush = new SolidBrush(AppTheme.TextSecondary);
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("Grafik oluşturmak için en az bir deneme sınavı kaydedin.", emptyFont, emptyBrush, _pnlChart.ClientRectangle, sf);
                return;
            }

            int padLeft = 46;
            int padRight = 28;
            int padTop = 26;
            int padBottom = 34;

            int chartW = _pnlChart.Width - padLeft - padRight;
            int chartH = _pnlChart.Height - padTop - padBottom;
            if (chartW <= 20 || chartH <= 20) return;

            double minNet = Math.Max(0, Math.Floor(data.Min(d => d.NetScore) - 5));
            double maxNet = Math.Ceiling(data.Max(d => d.NetScore) + 5);
            if (maxNet - minNet < 10) maxNet = minNet + 10;

            // Yatay ızgara çizgileri
            using var gridPen = new Pen(Color.FromArgb(226, 232, 240), 1f) { DashStyle = DashStyle.Dash };
            using var axisFont = new Font("Segoe UI", 7.5F);
            using var axisBrush = new SolidBrush(AppTheme.TextSecondary);

            int gridLines = 4;
            for (int i = 0; i <= gridLines; i++)
            {
                float y = padTop + (chartH * i / (float)gridLines);
                double val = maxNet - ((maxNet - minNet) * i / gridLines);
                g.DrawLine(gridPen, padLeft, y, padLeft + chartW, y);
                g.DrawString(val.ToString("0"), axisFont, axisBrush, 6, y - 7);
            }

            // Veri noktalarını hesapla
            var points = new PointF[data.Count];
            for (int i = 0; i < data.Count; i++)
            {
                float x = data.Count == 1
                    ? padLeft + chartW / 2f
                    : padLeft + (chartW * i / (float)(data.Count - 1));
                float ratio = (float)((data[i].NetScore - minNet) / (maxNet - minNet));
                float y = padTop + chartH - (ratio * chartH);
                points[i] = new PointF(x, y);
            }

            // Alt gölgeli alan (Area fill)
            if (points.Length >= 2)
            {
                using var areaPath = new GraphicsPath();
                areaPath.AddLine(points[0].X, padTop + chartH, points[0].X, points[0].Y);
                areaPath.AddLines(points);
                areaPath.AddLine(points[^1].X, points[^1].Y, points[^1].X, padTop + chartH);
                areaPath.CloseFigure();

                using var areaBrush = new LinearGradientBrush(
                    new Rectangle(padLeft, padTop, chartW, chartH),
                    Color.FromArgb(65, AppTheme.PrimaryAccent),
                    Color.FromArgb(8, AppTheme.PrimaryAccent),
                    LinearGradientMode.Vertical);
                g.FillPath(areaBrush, areaPath);

                using var linePen = new Pen(AppTheme.PrimaryAccent, 2.5f);
                g.DrawLines(linePen, points);
            }

            // Noktalar ve etiketler
            using var dotBrush = new SolidBrush(AppTheme.PrimaryAccent);
            using var dotBorder = new Pen(Color.White, 2f);
            using var valFont = new Font("Segoe UI", 8F, FontStyle.Bold);
            using var valBrush = new SolidBrush(AppTheme.TextPrimary);

            for (int i = 0; i < points.Length; i++)
            {
                var p = points[i];
                g.FillEllipse(dotBrush, p.X - 5, p.Y - 5, 10, 10);
                g.DrawEllipse(dotBorder, p.X - 5, p.Y - 5, 10, 10);

                string netStr = data[i].NetScore.ToString("0.0");
                var netSize = g.MeasureString(netStr, valFont);
                g.DrawString(netStr, valFont, valBrush, p.X - netSize.Width / 2f, p.Y - 22);

                string dateStr = data[i].ExamDate.ToLocalTime().ToString("dd.MM");
                var dateSize = g.MeasureString(dateStr, axisFont);
                g.DrawString(dateStr, axisFont, axisBrush, p.X - dateSize.Width / 2f, padTop + chartH + 8);
            }
        }

        private async void BtnSave_Click(object? sender, EventArgs e)
        {
            if (_cmbStudent.SelectedValue is not int profileId) return;

            var res = await _examService.AddMockExamAsync(
                profileId,
                _txtExamName.Text,
                _cmbExamType.SelectedItem?.ToString() ?? "TYT",
                _dtExamDate.Value,
                (int)_numCorrect.Value,
                (int)_numWrong.Value);

            _lblFormStatus.ForeColor = res.Success ? AppTheme.SuccessAccent : AppTheme.DangerAccent;
            _lblFormStatus.Text = res.Message;

            if (res.Success)
            {
                await RefreshExamsAsync();
            }
        }

        private async void BtnDelete_Click(object? sender, EventArgs e)
        {
            if (_gridExams.CurrentRow?.Cells["Id"]?.Value is not int examId) return;
            await _examService.DeleteMockExamAsync(examId);
            await RefreshExamsAsync();
        }
    }
}