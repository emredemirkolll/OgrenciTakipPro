using Krypton.Toolkit;
using OgrenciTakip.Business.Services;
using OgrenciTakip.Data.Entities;
using OgrenciTakip.UI.Theme;
using ReaLTaiizor.Controls;
using System;
using System.Drawing;
using System.Linq;
using System.Media;
using System.Threading.Tasks;
using System.Windows.Forms;
using Panel = System.Windows.Forms.Panel;
using Timer = System.Windows.Forms.Timer;

namespace OgrenciTakip.UI.Views
{
    public class UcFocusTimer : UserControl
    {
        private readonly FocusGamificationService _focusService;
        private readonly User _currentUser;

        private readonly Timer _timer;
        private int _totalSeconds = 25 * 60;
        private int _remainingSeconds = 25 * 60;
        private bool _isRunning = false;

        private Label _lblClock = null!;
        private Label _lblModeTag = null!;
        private KryptonComboBox _cmbPreset = null!;
        private KryptonTextBox _txtSubject = null!;
        private HopeButton _btnStartPause = null!;

        private Label _lblTodayMins = null!;
        private Label _lblTotalMins = null!;
        private Label _lblSessionCount = null!;
        private Label _lblBadgeCount = null!;

        private FlowLayoutPanel _pnlBadges = null!;
        private KryptonDataGridView _gridHistory = null!;

        public UcFocusTimer(FocusGamificationService focusService, User currentUser)
        {
            _focusService = focusService;
            _currentUser = currentUser;

            this.Dock = DockStyle.Fill;
            this.BackColor = AppTheme.CanvasBg;

            _timer = new Timer { Interval = 1000 };
            _timer.Tick += Timer_Tick;

            BuildLayout();
            _ = RefreshOverviewAsync();
        }

        private void BuildLayout()
        {
            // Üst 4 Özet Kartı
            var pnlStatsRow = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 96,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 0, 0, 12)
            };

            _lblTodayMins = CreateMiniStatCard(pnlStatsRow, "Bugünkü Odaklanma", "0 Dk", AppTheme.PrimaryAccent);
            _lblTotalMins = CreateMiniStatCard(pnlStatsRow, "Toplam Çalışma", "0 Dk", AppTheme.IndigoAccent);
            _lblSessionCount = CreateMiniStatCard(pnlStatsRow, "Tamamlanan Oturum", "0", AppTheme.SuccessAccent);
            _lblBadgeCount = CreateMiniStatCard(pnlStatsRow, "Kazanılan Rozet", "0 / 6", AppTheme.PurpleAccent);

            // Alt Ana Alan (Sol: Pomodoro Sayacı, Sağ: Başarı Rozetleri & Geçmiş)
            var pnlBody = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.CanvasBg
            };

            // SOL SÜTUN: POMODORO SAYAÇ KARTI
            var pnlLeftWrapper = new Panel
            {
                Dock = DockStyle.Left,
                Width = 390,
                Padding = new Padding(0, 0, 16, 0),
                BackColor = AppTheme.CanvasBg
            };

            var pnlTimerCard = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(24)
            };
            AppTheme.ApplyCardStyle(pnlTimerCard, radius: 14);

            var lblCardHeader = new Label
            {
                Text = "⏱️  Odaklanma Zamanlayıcısı",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                Location = new Point(24, 20),
                AutoSize = true
            };

            _lblModeTag = new Label
            {
                Text = "POMODORO SEANSI • 25 DAKİKA",
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = AppTheme.PrimaryAccent,
                BackColor = Color.FromArgb(255, 247, 237),
                Padding = new Padding(10, 4, 10, 4),
                Location = new Point(82, 64),
                AutoSize = true
            };

            // Büyük Dijital Saat Alanı
            var pnlClockBox = new Panel
            {
                Location = new Point(24, 102),
                Size = new Size(326, 128),
                BackColor = AppTheme.SidebarBg
            };
            AppTheme.ApplyCardStyle(pnlClockBox, radius: 12, drawBorder: false);
            pnlClockBox.BackColor = AppTheme.SidebarBg;

            _lblClock = new Label
            {
                Text = "25:00",
                Font = new Font("Segoe UI", 42F, FontStyle.Bold),
                ForeColor = Color.White,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            };
            pnlClockBox.Controls.Add(_lblClock);

            // Süre Modu Seçimi
            var lblPreset = new Label
            {
                Text = "Çalışma Modu",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = AppTheme.TextSecondary,
                Location = new Point(24, 248),
                AutoSize = true
            };

            _cmbPreset = new KryptonComboBox
            {
                Location = new Point(24, 269),
                Size = new Size(326, 30),
                DropDownStyle = ComboBoxStyle.DropDownList,
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            _cmbPreset.Items.AddRange(new object[]
            {
                "Pomodoro (25 dk)",
                "Derin Odak (50 dk)",
                "Hızlı Tekrar (15 dk)",
                "Kısa Mola (5 dk)"
            });
            _cmbPreset.SelectedIndex = 0;
            _cmbPreset.SelectedIndexChanged += CmbPreset_SelectedIndexChanged;

            // Çalışılan Ders
            var lblSubject = new Label
            {
                Text = "Çalışılan Ders / Konu",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = AppTheme.TextSecondary,
                Location = new Point(24, 312),
                AutoSize = true
            };

            _txtSubject = new KryptonTextBox
            {
                Location = new Point(24, 333),
                Size = new Size(326, 30),
                Text = "TYT Matematik",
                PaletteMode = PaletteMode.Microsoft365Blue
            };

            // Başlat / Duraklat & Sıfırla Butonları
            _btnStartPause = new HopeButton
            {
                Text = "▶  Odaklanmayı Başlat",
                Location = new Point(24, 382),
                Size = new Size(214, 42),
                PrimaryColor = AppTheme.PrimaryAccent,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            };
            _btnStartPause.Click += BtnStartPause_Click;

            var btnReset = new HopeButton
            {
                Text = "↺ Sıfırla",
                Location = new Point(246, 382),
                Size = new Size(104, 42),
                PrimaryColor = Color.FromArgb(100, 116, 139),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
            };
            btnReset.Click += BtnReset_Click;

            // Hızlı Test Tamamlama Butonu (Demo/Test kolaylığı için)
            var btnCompleteNow = new HopeButton
            {
                Text = "✓ Seansı Şimdi Tamamla (Test Kaydı)",
                Location = new Point(24, 434),
                Size = new Size(326, 32),
                PrimaryColor = AppTheme.SuccessAccent,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold)
            };
            btnCompleteNow.Click += async (s, e) => await CompleteCurrentSessionAsync();

            pnlTimerCard.Controls.AddRange(new Control[]
            {
                lblCardHeader, _lblModeTag, pnlClockBox,
                lblPreset, _cmbPreset,
                lblSubject, _txtSubject,
                _btnStartPause, btnReset, btnCompleteNow
            });
            pnlLeftWrapper.Controls.Add(pnlTimerCard);

            // SAĞ SÜTUN: BAŞARI ROZETLERİ + OTURUM GEÇMİŞİ
            var pnlRightColumn = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.CanvasBg
            };

            // Üst Sağ: Başarı Rozetleri Kartı
            var pnlBadgesCard = new Panel
            {
                Dock = DockStyle.Top,
                Height = 250,
                Padding = new Padding(18, 14, 18, 14)
            };
            AppTheme.ApplyCardStyle(pnlBadgesCard, radius: 12);

            var lblBadgesHeader = new Label
            {
                Text = "🏅  Başarı Rozetleri & Seviyeler",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                Dock = DockStyle.Top,
                Height = 32
            };

            _pnlBadges = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoScroll = true,
                BackColor = Color.Transparent
            };

            pnlBadgesCard.Controls.Add(_pnlBadges);
            pnlBadgesCard.Controls.Add(lblBadgesHeader);

            var spacer = new Panel { Dock = DockStyle.Top, Height = 14, BackColor = AppTheme.CanvasBg };

            // Alt Sağ: Tamamlanan Oturum Geçmişi
            var pnlHistoryCard = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(18, 14, 18, 14)
            };
            AppTheme.ApplyCardStyle(pnlHistoryCard, radius: 12);

            var lblHistoryHeader = new Label
            {
                Text = "📋  Son Odaklanma Oturumları",
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                Dock = DockStyle.Top,
                Height = 32
            };

            _gridHistory = new KryptonDataGridView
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
            AppTheme.StyleDataGrid(_gridHistory);

            pnlHistoryCard.Controls.Add(_gridHistory);
            pnlHistoryCard.Controls.Add(lblHistoryHeader);

            pnlRightColumn.Controls.Add(pnlHistoryCard);
            pnlRightColumn.Controls.Add(spacer);
            pnlRightColumn.Controls.Add(pnlBadgesCard);

            pnlBody.Controls.Add(pnlRightColumn);
            pnlBody.Controls.Add(pnlLeftWrapper);

            this.Controls.Add(pnlBody);
            this.Controls.Add(pnlStatsRow);
        }

        private static Label CreateMiniStatCard(Control parent, string title, string initialVal, Color accent)
        {
            var card = new Panel
            {
                Width = 225,
                Height = 80,
                Margin = new Padding(0, 0, 14, 0)
            };
            AppTheme.ApplyCardStyle(card, radius: 12);

            var lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = AppTheme.TextSecondary,
                Location = new Point(16, 14),
                AutoSize = true
            };

            var lblVal = new Label
            {
                Text = initialVal,
                Font = new Font("Segoe UI", 15F, FontStyle.Bold),
                ForeColor = accent,
                Location = new Point(16, 38),
                Size = new Size(190, 28)
            };

            card.Controls.AddRange(new Control[] { lblTitle, lblVal });
            parent.Controls.Add(card);
            return lblVal;
        }

        private void CmbPreset_SelectedIndexChanged(object? sender, EventArgs e)
        {
            _timer.Stop();
            _isRunning = false;
            _btnStartPause.Text = "▶  Odaklanmayı Başlat";
            _btnStartPause.PrimaryColor = AppTheme.PrimaryAccent;

            int mins = _cmbPreset.SelectedIndex switch
            {
                1 => 50,
                2 => 15,
                3 => 5,
                _ => 25
            };

            _totalSeconds = mins * 60;
            _remainingSeconds = _totalSeconds;
            _lblModeTag.Text = $"{(_cmbPreset.SelectedItem?.ToString() ?? "POMODORO").ToUpperInvariant()}";
            UpdateClockDisplay();
        }

        private void BtnStartPause_Click(object? sender, EventArgs e)
        {
            if (_isRunning)
            {
                _timer.Stop();
                _isRunning = false;
                _btnStartPause.Text = "▶  Devam Et";
                _btnStartPause.PrimaryColor = AppTheme.PrimaryAccent;
            }
            else
            {
                _timer.Start();
                _isRunning = true;
                _btnStartPause.Text = "⏸  Duraklat";
                _btnStartPause.PrimaryColor = AppTheme.WarningAccent;
            }
        }

        private void BtnReset_Click(object? sender, EventArgs e)
        {
            _timer.Stop();
            _isRunning = false;
            _remainingSeconds = _totalSeconds;
            _btnStartPause.Text = "▶  Odaklanmayı Başlat";
            _btnStartPause.PrimaryColor = AppTheme.PrimaryAccent;
            UpdateClockDisplay();
        }

        private async void Timer_Tick(object? sender, EventArgs e)
        {
            if (_remainingSeconds > 0)
            {
                _remainingSeconds--;
                UpdateClockDisplay();
                return;
            }

            _timer.Stop();
            _isRunning = false;
            SystemSounds.Exclamation.Play();
            await CompleteCurrentSessionAsync();
        }

        private async Task CompleteCurrentSessionAsync()
        {
            int durationMins = Math.Max(1, _totalSeconds / 60);
            string mode = _cmbPreset.SelectedItem?.ToString() ?? "Pomodoro (25 dk)";

            await _focusService.LogCompletedSessionAsync(_currentUser.Id, _txtSubject.Text, mode, durationMins);

            _remainingSeconds = _totalSeconds;
            _btnStartPause.Text = "▶  Odaklanmayı Başlat";
            _btnStartPause.PrimaryColor = AppTheme.PrimaryAccent;
            UpdateClockDisplay();

            await RefreshOverviewAsync();
            MessageBox.Show($"Tebrikler! {durationMins} dakikalık odaklanma oturumun kaydedildi.", "Oturum Tamamlandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void UpdateClockDisplay()
        {
            int mins = _remainingSeconds / 60;
            int secs = _remainingSeconds % 60;
            _lblClock.Text = $"{mins:00}:{secs:00}";
        }

        private async Task RefreshOverviewAsync()
        {
            var data = await _focusService.GetOverviewAsync(_currentUser);

            _lblTodayMins.Text = $"{data.TodayMinutes} Dk";
            _lblTotalMins.Text = $"{data.TotalMinutes} Dk";
            _lblSessionCount.Text = data.CompletedSessionCount.ToString();
            _lblBadgeCount.Text = $"{data.UnlockedBadgeCount} / {data.Badges.Count}";

            RenderBadges(data);

            _gridHistory.DataSource = data.RecentSessions.Select(s => new
            {
                Tarih = s.DateText,
                Ders = s.Subject,
                Mod = s.SessionType,
                Sure = s.DurationText
            }).ToList();
        }

        private void RenderBadges(FocusOverviewDto data)
        {
            _pnlBadges.SuspendLayout();
            _pnlBadges.Controls.Clear();

            foreach (var b in data.Badges)
            {
                var card = new Panel
                {
                    Width = 215,
                    Height = 86,
                    Margin = new Padding(0, 0, 10, 10),
                    Padding = new Padding(10)
                };
                AppTheme.ApplyCardStyle(card, radius: 10, customBorder: b.IsUnlocked ? AppTheme.SuccessAccent : AppTheme.CardBorder);
                card.BackColor = b.IsUnlocked ? Color.FromArgb(240, 253, 244) : Color.FromArgb(248, 250, 252);

                var lblIcon = new Label
                {
                    Text = b.IsUnlocked ? b.Icon : "🔒",
                    Font = new Font("Segoe UI", 16F),
                    Location = new Point(10, 12),
                    Size = new Size(34, 34)
                };

                var lblTitle = new Label
                {
                    Text = b.Title,
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                    ForeColor = b.IsUnlocked ? AppTheme.TextPrimary : AppTheme.TextSecondary,
                    Location = new Point(48, 10),
                    Size = new Size(155, 20)
                };

                var lblDesc = new Label
                {
                    Text = b.Description,
                    Font = new Font("Segoe UI", 7.5F),
                    ForeColor = AppTheme.TextSecondary,
                    Location = new Point(48, 31),
                    Size = new Size(158, 28)
                };

                var lblProg = new Label
                {
                    Text = b.IsUnlocked ? $"✅ Kazanıldı ({b.ProgressText})" : b.ProgressText,
                    Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                    ForeColor = b.IsUnlocked ? AppTheme.SuccessAccent : AppTheme.PrimaryAccent,
                    Location = new Point(48, 61),
                    AutoSize = true
                };

                card.Controls.AddRange(new Control[] { lblIcon, lblTitle, lblDesc, lblProg });
                _pnlBadges.Controls.Add(card);
            }

            _pnlBadges.ResumeLayout();
        }
    }
}   