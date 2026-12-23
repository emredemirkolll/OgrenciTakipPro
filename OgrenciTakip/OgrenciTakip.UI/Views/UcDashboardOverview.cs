using Krypton.Toolkit;
using OgrenciTakip.Business.Services;
using OgrenciTakip.Data.Entities;
using OgrenciTakip.UI.Theme;
using ReaLTaiizor.Controls;
using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Panel = System.Windows.Forms.Panel;
using ProgressBar = System.Windows.Forms.ProgressBar;

namespace OgrenciTakip.UI.Views
{
    public class UcDashboardOverview : UserControl
    {
        private readonly DashboardService _dashboardService;
        private readonly User _currentUser;
        private readonly Action<string> _onNavigate;

        private Label _lblFirstKpiValue = null!;
        private Label _lblTasksValue = null!;
        private Label _lblQuizzesValue = null!;
        private Label _lblNetValue = null!;
        private ProgressBar _pbTaskRatio = null!;
        private Label _lblTaskRatioText = null!;
        private KryptonDataGridView _gridRecentExams = null!;
        private Label _lblNoExams = null!;

        private bool IsStudent => _currentUser.Role == UserRole.Student;

        public UcDashboardOverview(DashboardService dashboardService, User currentUser, Action<string> onNavigate)
        {
            _dashboardService = dashboardService;
            _currentUser = currentUser;
            _onNavigate = onNavigate;

            this.Dock = DockStyle.Fill;
            this.BackColor = AppTheme.CanvasBg;
            AppTheme.EnableDoubleBuffer(this);

            BuildLayout();
            _ = LoadSummaryAsync();
        }

        private int Px(int value) => LogicalToDeviceUnits(value);

        private void BuildLayout()
        {
            // 1. ÜST KARŞILAMA BANNER KARTI
            var pnlHero = new Panel
            {
                Dock = DockStyle.Top,
                Height = Px(86),
                Padding = new Padding(22, 14, 22, 14)
            };
            AppTheme.ApplyCardStyle(pnlHero, radius: 12);

            string greeting = DateTime.Now.Hour switch
            {
                < 12 => "Günaydın",
                < 18 => "İyi Günler",
                _ => "İyi Akşamlar"
            };

            var lblWelcome = new Label
            {
                Text = $"{greeting}, {_currentUser.FullName}",
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                Location = new Point(22, 12),
                AutoSize = true,
                UseMnemonic = false
            };

            var lblWelcomeSub = new Label
            {
                Text = IsStudent
                    ? "Bugünkü hedeflerini, deneme netlerini ve haftalık çalışma ilerlemeni buradan takip edebilirsin."
                    : "Öğrencilerinin çalışma ilerlemesini ve deneme sonuçlarını buradan takip edebilirsin.",
                Font = new Font("Segoe UI", 9F),
                ForeColor = AppTheme.TextSecondary,
                Location = new Point(23, Px(46)),
                AutoSize = false,
                AutoEllipsis = true,
                Height = Px(20),
                UseMnemonic = false
            };

            var btnQuickPomodoro = new HopeButton
            {
                Text = "Odaklanmayı Başlat",
                Size = new Size(Px(185), Px(38)),
                PrimaryColor = AppTheme.PrimaryAccent,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnQuickPomodoro.Click += (s, e) => _onNavigate("FOCUS");

            pnlHero.Controls.AddRange(new Control[] { lblWelcome, lblWelcomeSub, btnQuickPomodoro });
            pnlHero.Resize += (s, e) =>
            {
                btnQuickPomodoro.Location = new Point(pnlHero.Width - btnQuickPomodoro.Width - 22, Px(22));
                // Açıklama yazısı butonun altına taşmasın
                lblWelcomeSub.Width = Math.Max(100, btnQuickPomodoro.Left - lblWelcomeSub.Left - 16);
            };

            // 2. 4 KPI ÖZET KARTI (Sol Kenarı Renkli Vurgulu)
            var pnlCardsRow = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = Px(128),
                ColumnCount = 4,
                RowCount = 1,
                Padding = new Padding(0, 14, 0, 14),
                BackColor = AppTheme.CanvasBg
            };
            for (int i = 0; i < 4; i++)
                pnlCardsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            pnlCardsRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            // Öğrenciye "kayıtlı öğrenci sayısı" göstermek anlamsız; bekleyen görev gösterilir
            _lblFirstKpiValue = IsStudent
                ? CreateKpiCard(pnlCardsRow, 0, "BEKLEYEN GÖREV", "—", "Tamamlanmayı bekleyen çalışma", AppTheme.IndigoAccent)
                : CreateKpiCard(pnlCardsRow, 0, "AKTİF ÖĞRENCİ", "—", "Sistemdeki kayıtlı öğrenci", AppTheme.IndigoAccent);
            _lblTasksValue = CreateKpiCard(pnlCardsRow, 1, "GÖREV TAMAMLAMA", "—", "Haftalık çalışma planı", AppTheme.SuccessAccent);
            _lblQuizzesValue = CreateKpiCard(pnlCardsRow, 2, "AI SORU SETİ", "—", "Yapay zekâ destekli test", AppTheme.PurpleAccent);
            _lblNetValue = CreateKpiCard(pnlCardsRow, 3, "ORTALAMA DENEME NETİ", "—", "Tüm sınav türlerinin ortalaması", AppTheme.PrimaryAccent);

            // 3. ALT BÖLÜM: SOLDA SON DENEMELER TABLOSU, SAĞDA HAFTALIK İLERLEME & HIZLI ERİŞİM
            var pnlBottomArea = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.CanvasBg
            };

            // Sağ Panel: Hızlı Aksiyonlar & Görev İlerleme Özeti
            var pnlRightWrap = new Panel
            {
                Dock = DockStyle.Right,
                Width = Px(340),
                Padding = new Padding(14, 0, 0, 0),
                BackColor = AppTheme.CanvasBg
            };

            var pnlActionCard = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(20)
            };
            AppTheme.ApplyCardStyle(pnlActionCard, radius: 12);

            // Tek sütunlu tablo: öğeler kart genişliğine yayılır, üst üste binmez
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                BackColor = Color.White
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            var lblActionTitle = new Label
            {
                Text = "Hızlı Erişim & Durum",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 14),
                UseMnemonic = false
            };

            _lblTaskRatioText = new Label
            {
                Text = "Haftalık Program Tamamlama: %0",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = AppTheme.TextSecondary,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 6)
            };

            _pbTaskRatio = new ProgressBar
            {
                Dock = DockStyle.Fill,
                Height = Px(14),
                Margin = new Padding(0, 0, 0, 16),
                Minimum = 0,
                Maximum = 100,
                Value = 0
            };

            var pnlLine = new Panel
            {
                Dock = DockStyle.Fill,
                Height = 1,
                BackColor = AppTheme.CardBorder,
                Margin = new Padding(0, 0, 0, 16)
            };

            layout.Controls.Add(lblActionTitle);
            layout.Controls.Add(_lblTaskRatioText);
            layout.Controls.Add(_pbTaskRatio);
            layout.Controls.Add(pnlLine);
            layout.Controls.Add(CreateQuickActionBtn("Haftalık Kanban Programına Git", AppTheme.IndigoAccent, "PLAN"));
            layout.Controls.Add(CreateQuickActionBtn("AI ile Yeni Soru Seti Üret", AppTheme.PurpleAccent, "AI"));
            layout.Controls.Add(CreateQuickActionBtn("Yeni Deneme Neti Kaydet", AppTheme.SuccessAccent, "EXAM"));

            pnlActionCard.Controls.Add(layout);
            pnlRightWrap.Controls.Add(pnlActionCard);

            // Sol Panel: Son Deneme Sonuçları Tablosu
            var pnlTableCard = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(20)
            };
            AppTheme.ApplyCardStyle(pnlTableCard, radius: 12);

            var lblTableTitle = new Label
            {
                Text = "Son Deneme Sınavı Performansları",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                Dock = DockStyle.Top,
                Height = Px(36),
                UseMnemonic = false
            };

            _gridRecentExams = new KryptonDataGridView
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
            AppTheme.StyleDataGrid(_gridRecentExams);

            // Kayıt yokken boş tablo yerine açıklayıcı mesaj gösterilir
            _lblNoExams = new Label
            {
                Text = "Henüz deneme kaydı yok.\nSağdaki \"Yeni Deneme Neti Kaydet\" ile ilk sonucunu ekleyebilirsin.",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Italic),
                ForeColor = AppTheme.TextSecondary,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Visible = false,
                UseMnemonic = false
            };

            pnlTableCard.Controls.Add(_gridRecentExams);
            pnlTableCard.Controls.Add(_lblNoExams);
            pnlTableCard.Controls.Add(lblTableTitle);

            pnlBottomArea.Controls.Add(pnlTableCard);
            pnlBottomArea.Controls.Add(pnlRightWrap);

            this.Controls.Add(pnlBottomArea);
            this.Controls.Add(pnlCardsRow);
            this.Controls.Add(pnlHero);
        }

        private HopeButton CreateQuickActionBtn(string text, Color color, string targetKey)
        {
            var btn = new HopeButton
            {
                Text = text,
                Dock = DockStyle.Fill,
                Height = Px(40),
                Margin = new Padding(0, 0, 0, 10),
                PrimaryColor = color,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };
            btn.Click += (s, e) => _onNavigate(targetKey);
            return btn;
        }

        private Label CreateKpiCard(TableLayoutPanel parent, int colIndex, string title, string value, string subText, Color accentColor)
        {
            var card = new Panel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(colIndex == 0 ? 0 : 7, 0, colIndex == 3 ? 0 : 7, 0)
            };
            AppTheme.ApplyCardStyle(card, radius: 12, leftAccentBar: accentColor);

            // Üç satır alt alta akar; yazı tipi büyüse bile birbirine girmez
            var stack = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(16, 10, 6, 6),
                BackColor = Color.White
            };

            var lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = AppTheme.TextSecondary,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 2)
            };

            var lblVal = new Label
            {
                Text = value,
                Font = new Font("Segoe UI", 17F, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 2)
            };

            var lblSub = new Label
            {
                Text = subText,
                Font = new Font("Segoe UI", 8F),
                ForeColor = accentColor,
                AutoSize = true
            };

            stack.Controls.AddRange(new Control[] { lblTitle, lblVal, lblSub });
            card.Controls.Add(stack);
            parent.Controls.Add(card, colIndex, 0);
            return lblVal;
        }

        private async Task LoadSummaryAsync()
        {
            try
            {
                var summary = await _dashboardService.GetSummaryAsync(_currentUser);

                // Ekran bu sırada kapatıldıysa (sayfa değişti) hiçbir şeye dokunma
                if (IsDisposed) return;

                _lblFirstKpiValue.Text = IsStudent
                    ? Math.Max(0, summary.TotalTaskCount - summary.CompletedTaskCount).ToString()
                    : summary.ActiveStudentCount.ToString();
                _lblTasksValue.Text = $"{summary.CompletedTaskCount} / {summary.TotalTaskCount}";
                _lblQuizzesValue.Text = summary.CompletedQuizCount.ToString();
                _lblNetValue.Text = summary.AverageMockExamNet.ToString("0.00");

                int pct = summary.TotalTaskCount == 0
                    ? 0
                    : (int)Math.Round((double)summary.CompletedTaskCount / summary.TotalTaskCount * 100);
                _pbTaskRatio.Value = Math.Clamp(pct, 0, 100);
                _lblTaskRatioText.Text = $"Haftalık Program Tamamlama: %{pct}";

                var rows = summary.RecentExams.Select(e => new
                {
                    Tarih = e.ExamDateText,
                    Ogrenci = e.StudentName,
                    Sinav = e.ExamTitle,
                    Tur = e.ExamType,
                    Net = e.NetScore.ToString("0.00")
                }).ToList();

                _gridRecentExams.Visible = rows.Count > 0;
                _lblNoExams.Visible = rows.Count == 0;
                _gridRecentExams.DataSource = rows;
            }
            catch (Exception ex)
            {
                if (IsDisposed) return;
                MessageBox.Show($"Özet veriler yüklenirken hata oluştu: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}