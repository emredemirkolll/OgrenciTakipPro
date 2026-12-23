using Krypton.Toolkit;
using OgrenciTakip.Business;
using OgrenciTakip.Data.Entities;
using OgrenciTakip.UI.Theme;
using OgrenciTakip.UI.Controls;
using OgrenciTakip.UI.Views;
using ReaLTaiizor.Controls;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Panel = System.Windows.Forms.Panel;

namespace OgrenciTakip.UI
{
    public partial class FrmMain : KryptonForm
    {
        private readonly User _currentUser;
        private readonly string _connectionString;
        private readonly string _geminiApiKey;

        private Panel _pnlSidebar = null!;
        private Panel _pnlContent = null!;
        private Panel _pnlTopBar = null!;
        private Label _lblPageHeader = null!;
        private Label _lblPageSubtitle = null!;
        private Label _lblDateBadge = null!;

        private bool _isSidebarCollapsed = false;
        private Label _lblBrandIcon = null!;
        private Label _lblBrand = null!;
        private Label _lblProBadge = null!;
        private Label _lblMenuSection = null!;
        private Panel _pnlAvatar = null!;
        private Label _lblAvatar = null!;
        private Label _lblUserName = null!;
        private Label _lblUserRole = null!;
        private HopeButton _btnToggleSidebar = null!;
        private HopeButton _btnLogout = null!;

        private readonly List<(string Key, HopeButton Btn, string Icon, string Label)> _navItems = new();
        private readonly Dictionary<string, UserControl> _viewCache = new();

        public FrmMain(User currentUser, string connectionString, string geminiApiKey)
        {
            _currentUser = currentUser;
            _connectionString = connectionString;
            _geminiApiKey = geminiApiKey;

            AppTheme.EnableDoubleBuffer(this);
            BuildDashboardShell();
        }

        private void BuildDashboardShell()
        {
            string rolMetni = _currentUser.Role switch
            {
                UserRole.Admin => "Yönetici Hesabı",
                UserRole.Coach => "Eğitim Koçu",
                UserRole.Student => "Öğrenci Hesabı",
                _ => "Kullanıcı"
            };

            this.Text = $"Öğrenci Takip Pro — {rolMetni}";
            this.WindowState = FormWindowState.Maximized;
            this.MinimumSize = new Size(1180, 740);
            this.PaletteMode = PaletteMode.Microsoft365Blue;

            // 1. DARALTILABİLİR SOL MENÜ (SIDEBAR)
            _pnlSidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 252,
                BackColor = AppTheme.SidebarBg
            };
            AppTheme.EnableDoubleBuffer(_pnlSidebar);

            _lblBrandIcon = new Label
            {
                Text = "◆",
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = AppTheme.PrimaryAccent,
                Location = new Point(20, 22),
                AutoSize = true
            };

            _lblBrand = new Label
            {
                Text = "ÖĞRENCİ TAKİP",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(46, 25),
                AutoSize = true
            };

            _lblProBadge = new Label
            {
                Text = "PRO",
                Font = new Font("Segoe UI", 7F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = AppTheme.PrimaryAccent,
                Location = new Point(172, 28),
                Padding = new Padding(4, 1, 4, 1),
                AutoSize = true
            };

            _btnToggleSidebar = new HopeButton
            {
                Text = "‹",
                Size = new Size(28, 28),
                Location = new Point(214, 22),
                PrimaryColor = AppTheme.SidebarHover,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold)
            };
            _btnToggleSidebar.Click += (s, e) => ToggleSidebar();

            _pnlSidebar.Controls.AddRange(new Control[] { _lblBrandIcon, _lblBrand, _lblProBadge, _btnToggleSidebar });

            _lblMenuSection = new Label
            {
                Text = "ANA MENÜ",
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(22, 74),
                AutoSize = true
            };
            _pnlSidebar.Controls.Add(_lblMenuSection);

            int topY = 98;
            AddMenuButton("DASH", "⌂", "Genel Bakış", ref topY, OpenDashboardOverview, isDefaultActive: true);

            if (_currentUser.Role == UserRole.Admin || _currentUser.Role == UserRole.Coach)
            {
                AddMenuButton("STUDENTS", "☻", "Öğrenci Yönetimi", ref topY, OpenStudentManagement);
            }

            AddMenuButton("PLAN", "▦", "Haftalık Planlar", ref topY, OpenStudyPlan);
            AddMenuButton("CURRICULUM", "≡", "Konu İlerlemesi", ref topY, OpenCurriculumTracker);
            AddMenuButton("MISTAKE", "✎", "Soru & Hata Defteri", ref topY, OpenQuestionAndMistake);
            AddMenuButton("AI", "✦", "AI Soru Üret & Çöz", ref topY, OpenAiQuizEngine);
            AddMenuButton("EXAM", "▲", "Deneme & Analiz", ref topY, OpenMockExams);
            AddMenuButton("LIBRARY", "❐", "Kitaplığım", ref topY, OpenLibraryTracker);
            AddMenuButton("FOCUS", "◷", "Odaklanma & Rozetler", ref topY, OpenFocusTimer);
            AddMenuButton("PROFILE", "⚙", "Profil & Ayarlar", ref topY, OpenProfileSettings);

            // Alt Sabit Profil & Çıkış Alanı
            var pnlBottomUser = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 114,
                BackColor = AppTheme.SidebarDarker
            };
            AppTheme.EnableDoubleBuffer(pnlBottomUser);

            _pnlAvatar = new Panel
            {
                Size = new Size(36, 36),
                Location = new Point(16, 12)
            };
            AppTheme.ApplyCardStyle(_pnlAvatar, radius: 18, drawBorder: false);
            _pnlAvatar.BackColor = AppTheme.PrimaryAccent;

            _lblAvatar = new Label
            {
                Text = GetInitials(_currentUser.FullName),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.White,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            };
            _pnlAvatar.Controls.Add(_lblAvatar);

            _lblUserName = new Label
            {
                Text = _currentUser.FullName,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(60, 11),
                Size = new Size(176, 20)
            };

            _lblUserRole = new Label
            {
                Text = $"● {rolMetni}",
                Font = new Font("Segoe UI", 8F),
                ForeColor = AppTheme.SuccessAccent,
                Location = new Point(60, 31),
                Size = new Size(176, 18)
            };

            _btnLogout = new HopeButton
            {
                Text = "Oturumu Kapat",
                Size = new Size(220, 36),
                Location = new Point(16, 62),
                PrimaryColor = AppTheme.SidebarHover,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };
            _btnLogout.Click += (s, e) =>
            {
                this.DialogResult = DialogResult.Retry;
                this.Close();
            };

            pnlBottomUser.Controls.AddRange(new Control[] { _pnlAvatar, _lblUserName, _lblUserRole, _btnLogout });
            _pnlSidebar.Controls.Add(pnlBottomUser);

            // 2. ÜST BAŞLIK ÇUBUĞU
            _pnlTopBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 68,
                BackColor = Color.White
            };
            AppTheme.EnableDoubleBuffer(_pnlTopBar);

            var pnlTopBorder = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 1,
                BackColor = AppTheme.CardBorder
            };
            _pnlTopBar.Controls.Add(pnlTopBorder);

            _lblPageHeader = new Label
            {
                Text = "Genel Bakış",
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                Location = new Point(26, 12),
                AutoSize = true,
                UseMnemonic = false // "&" işareti görünsün
            };

            _lblPageSubtitle = new Label
            {
                Text = "Akademik performans özeti ve günlük takip ekranı",
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = AppTheme.TextSecondary,
                Location = new Point(27, 39),
                AutoSize = true,
                UseMnemonic = false
            };

            _lblDateBadge = new Label
            {
                Text = $"▣  {DateTime.Now:dd MMMM yyyy, dddd}",
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                BackColor = AppTheme.CanvasBg,
                Padding = new Padding(12, 6, 12, 6),
                AutoSize = true
            };

            _pnlTopBar.Controls.AddRange(new Control[] { _lblPageHeader, _lblPageSubtitle, _lblDateBadge });
            _pnlTopBar.Resize += (s, e) =>
            {
                _lblDateBadge.Location = new Point(_pnlTopBar.Width - _lblDateBadge.Width - 26, 20);
            };

            // 3. ANA İÇERİK ALANI
            _pnlContent = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.CanvasBg,
                Padding = new Padding(20)
            };
            AppTheme.EnableDoubleBuffer(_pnlContent);

            this.Controls.Add(_pnlContent);
            this.Controls.Add(_pnlTopBar);
            this.Controls.Add(_pnlSidebar);

            OpenDashboardOverview();
        }

        private static string GetInitials(string fullName)
        {
            var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2) return $"{parts[0][0]}{parts[^1][0]}".ToUpperInvariant();
            return fullName.Length >= 2 ? fullName[..2].ToUpperInvariant() : "ÖT";
        }

        private void ToggleSidebar()
        {
            _pnlSidebar.SuspendLayout();
            _isSidebarCollapsed = !_isSidebarCollapsed;

            if (_isSidebarCollapsed)
            {
                _pnlSidebar.Width = 74;
                _lblBrandIcon.Visible = false;
                _lblBrand.Visible = false;
                _lblProBadge.Visible = false;
                _lblMenuSection.Visible = false;
                _lblUserName.Visible = false;
                _lblUserRole.Visible = false;

                _btnToggleSidebar.Text = "›";
                _btnToggleSidebar.Size = new Size(44, 34);
                _btnToggleSidebar.Location = new Point(15, 22);

                _pnlAvatar.Location = new Point(19, 12);
                _btnLogout.Text = "⏻";
                _btnLogout.Size = new Size(44, 36);
                _btnLogout.Location = new Point(15, 62);

                foreach (var item in _navItems)
                {
                    item.Btn.Text = item.Icon;
                    item.Btn.Size = new Size(44, 38);
                    item.Btn.Location = new Point(15, item.Btn.Location.Y);
                }
            }
            else
            {
                _pnlSidebar.Width = 252;
                _lblBrandIcon.Visible = true;
                _lblBrand.Visible = true;
                _lblProBadge.Visible = true;
                _lblMenuSection.Visible = true;
                _lblUserName.Visible = true;
                _lblUserRole.Visible = true;

                _btnToggleSidebar.Text = "‹";
                _btnToggleSidebar.Size = new Size(28, 28);
                _btnToggleSidebar.Location = new Point(214, 22);

                _pnlAvatar.Location = new Point(16, 12);
                _btnLogout.Text = "Oturumu Kapat";
                _btnLogout.Size = new Size(220, 36);
                _btnLogout.Location = new Point(16, 62);

                foreach (var item in _navItems)
                {
                    item.Btn.Text = $"{item.Icon}  {item.Label}";
                    item.Btn.Size = new Size(220, 38);
                    item.Btn.Location = new Point(16, item.Btn.Location.Y);
                }
            }

            _pnlSidebar.ResumeLayout(true);
        }

        private void AddMenuButton(string key, string icon, string label, ref int topY, Action onClick, bool isDefaultActive = false)
        {
            var btn = new HopeButton
            {
                Text = $"{icon}  {label}",
                Location = new Point(16, topY),
                Size = new Size(220, 38),
                PrimaryColor = isDefaultActive ? AppTheme.SidebarActive : AppTheme.SidebarBg,
                Font = new Font("Segoe UI", 9.5F, isDefaultActive ? FontStyle.Bold : FontStyle.Regular)
            };

            btn.Click += (s, e) =>
            {
                SetActiveMenuButton(btn);
                onClick();
            };

            _navItems.Add((key, btn, icon, label));
            _pnlSidebar.Controls.Add(btn);
            topY += 42;
        }

        private void SetActiveMenuButton(HopeButton activeBtn)
        {
            foreach (var item in _navItems)
            {
                bool isSelected = item.Btn == activeBtn;
                item.Btn.PrimaryColor = isSelected ? AppTheme.SidebarActive : AppTheme.SidebarBg;
                item.Btn.Font = new Font("Segoe UI", 9.5F, isSelected ? FontStyle.Bold : FontStyle.Regular);
            }
        }

        // Önbellekli sayfa gösterici: içerik alanında aynı anda tek ekran durur
        private void ShowView(string key, string title, string subtitle, Func<UserControl> factory)
        {
            _lblPageHeader.Text = title;
            _lblPageSubtitle.Text = subtitle;

            if (!_viewCache.TryGetValue(key, out var targetView))
            {
                targetView = factory();
                AppTheme.EnableDoubleBuffer(targetView);
                GridPolish.Apply(targetView); // Tüm tabloları ortak görünüme getirir
                targetView.Dock = DockStyle.Fill;
                _viewCache[key] = targetView;
            }

            if (!_pnlContent.Controls.Contains(targetView))
            {
                _pnlContent.SuspendLayout();
                _pnlContent.Controls.Clear(); // Ekranları silmez, yalnızca panelden çıkarır
                _pnlContent.Controls.Add(targetView);
                _pnlContent.ResumeLayout(true);
                _pnlContent.Invalidate(true); // Önceki ekranın izleri temizlensin
            }
        }

        private void RemoveView(string key)
        {
            if (!_viewCache.TryGetValue(key, out var view)) return;

            ReleaseGrids(view);
            _viewCache.Remove(key);
            _pnlContent.Controls.Remove(view);
            view.Dispose();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (!e.Cancel)
                ReleaseGrids(this);
        }

        // Tablolar silinirken oluşan ArgumentOutOfRangeException'ı önler
        private static void ReleaseGrids(Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                if (child is DataGridView grid)
                {
                    grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
                    grid.DataSource = null;
                }
                else
                {
                    ReleaseGrids(child);
                }
            }
        }

        private void NavigateToKey(string key, Action openAction)
        {
            var nav = _navItems.Find(b => b.Key == key);
            if (nav.Btn != null) SetActiveMenuButton(nav.Btn);
            openAction();
        }

        private void OpenDashboardOverview()
        {
            // Özet veriler güncel kalsın diye eski panel silinip yeniden oluşturulur
            RemoveView("DASH");
            ShowView("DASH", "Genel Bakış", "Akademik performans özeti, günlük hedefler ve hızlı erişim", () =>
            {
                var dashService = ServiceFactory.CreateDashboardService(_connectionString);
                return new UcDashboardOverview(dashService, _currentUser, target =>
                {
                    if (target == "AI") NavigateToKey("AI", OpenAiQuizEngine);
                    else if (target == "EXAM") NavigateToKey("EXAM", OpenMockExams);
                    else if (target == "PLAN") NavigateToKey("PLAN", OpenStudyPlan);
                    else if (target == "FOCUS") NavigateToKey("FOCUS", OpenFocusTimer);
                });
            });
        }

        private void OpenStudentManagement()
        {
            ShowView("STUDENTS", "Öğrenci Yönetimi", "Öğrenci profilleri, hedef sınav türleri ve koçluk eşleştirmeleri", () =>
            {
                var studentService = ServiceFactory.CreateStudentManagementService(_connectionString);
                return new UcStudentManagement(studentService, _currentUser);
            });
        }

        private void OpenStudyPlan()
        {
            ShowView("PLAN", "Haftalık Çalışma Programı", "7 günlük Kanban görev panosu, ilerleme durumu ve gün erteleme", () =>
            {
                var planService = ServiceFactory.CreateStudyPlanService(_connectionString);
                return new UcStudyPlan(planService, _currentUser);
            });
        }

        private void OpenCurriculumTracker()
        {
            ShowView("CURRICULUM", "Konu İlerlemesi & Müfredat Takibi", "TYT / AYT ders bazlı konu tamamlama oranları ve müfredat yönetimi", () =>
            {
                var curriculumService = ServiceFactory.CreateCurriculumService(_connectionString);
                return new UcCurriculumTracker(curriculumService, _currentUser);
            });
        }

        private void OpenQuestionAndMistake()
        {
            ShowView("MISTAKE", "Soru Takip Çizelgesi & Hata Defteri", "Günlük çözülen soru istatistikleri ve yanlış soru çözüm arşivi", () =>
            {
                var service = ServiceFactory.CreateQuestionAndMistakeService(_connectionString);
                return new UcQuestionAndMistake(service, _currentUser);
            });
        }

        private void OpenAiQuizEngine()
        {
            ShowView("AI", "Yapay Zekâ Soru Üret & Çöz", "Sınav formatına ve zorluk seviyesine özel anlık soru üretimi", () =>
            {
                var quizService = ServiceFactory.CreateAiQuizService(_connectionString, _geminiApiKey);
                return new UcAiQuizEngine(quizService, _currentUser);
            });
        }

        private void OpenMockExams()
        {
            ShowView("EXAM", "Deneme Sınavı & Net Analizi", "TYT, AYT ve LGS net takibi, ortalama ve gelişim analizi", () =>
            {
                var examService = ServiceFactory.CreateMockExamService(_connectionString);
                return new UcMockExams(examService, _currentUser);
            });
        }

        private void OpenLibraryTracker()
        {
            ShowView("LIBRARY", "Kitaplığım & Okuma Takibi", "Okuma hedefleri, sayfa ilerlemesi ve koç kitap önerileri", () =>
            {
                var libraryService = ServiceFactory.CreateLibraryService(_connectionString);
                return new UcLibraryTracker(libraryService, _currentUser);
            });
        }

        private void OpenFocusTimer()
        {
            ShowView("FOCUS", "Odaklanma Modu & Başarı Rozetleri", "Pomodoro çalışma sayacı, günlük odak süresi ve oyunlaştırma rozetleri", () =>
            {
                var focusService = ServiceFactory.CreateFocusGamificationService(_connectionString);
                return new UcFocusTimer(focusService, _currentUser);
            });
        }

        private void OpenProfileSettings()
        {
            ShowView("PROFILE", "Profil & Hesap Ayarları", "Kullanıcı kimlik bilgileri, rol yetkileri ve güvenlik yönetimi", () =>
            {
                var profileService = ServiceFactory.CreateProfileService(_connectionString);
                return new UcProfileSettings(profileService, _currentUser, newName =>
                {
                    _lblUserName.Text = newName;
                    _lblAvatar.Text = GetInitials(newName);
                });
            });
        }
    }
}   