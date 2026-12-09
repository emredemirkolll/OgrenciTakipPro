using Krypton.Toolkit;
using OgrenciTakip.Business;
using OgrenciTakip.Data.Entities;
using OgrenciTakip.UI.Views;
using ReaLTaiizor.Controls;
using System;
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
        private Label _lblPageHeader = null!;

        public FrmMain(User currentUser, string connectionString, string geminiApiKey)
        {
            _currentUser = currentUser;
            _connectionString = connectionString;
            _geminiApiKey = geminiApiKey;
            BuildDashboardShell();
        }

        private void BuildDashboardShell()
        {
            string rolMetni = _currentUser.Role switch
            {
                UserRole.Admin => "Yönetici Paneli",
                UserRole.Coach => "Koçluk Paneli",
                UserRole.Student => "Öğrenci Paneli",
                _ => "Kullanıcı"
            };

            this.Text = $"Öğrenci Takip Pro — {rolMetni}";
            this.WindowState = FormWindowState.Maximized;
            this.MinimumSize = new Size(1024, 680);
            this.PaletteMode = PaletteMode.Microsoft365Blue;

            _pnlSidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 240,
                BackColor = Color.FromArgb(15, 23, 42)
            };

            var lblBrand = new Label
            {
                Text = "ÖĞRENCİ TAKİP PRO",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(20, 24),
                AutoSize = true
            };

            var lblUserBadge = new Label
            {
                Text = $"{_currentUser.FullName}\n({rolMetni})",
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                ForeColor = Color.FromArgb(148, 163, 184),
                Location = new Point(20, 56),
                Size = new Size(200, 42)
            };

            _pnlSidebar.Controls.Add(lblBrand);
            _pnlSidebar.Controls.Add(lblUserBadge);

            int topY = 120;
            AddMenuButton("Genel Bakış", ref topY, () => ShowPlaceholderView("Genel Bakış", "Özet istatistikler ve günlük hedefler burada görünecek."));

            if (_currentUser.Role == UserRole.Admin || _currentUser.Role == UserRole.Coach)
            {
                AddMenuButton("Öğrenci Yönetimi", ref topY, OpenStudentManagement);
            }

            AddMenuButton("Haftalık Planlar", ref topY, OpenStudyPlan);
            AddMenuButton("AI Soru Üret & Çöz", ref topY, OpenAiQuizEngine);
            AddMenuButton("Deneme & Analiz", ref topY, OpenMockExams);

            var btnLogout = new HopeButton
            {
                Text = "Oturumu Kapat",
                Size = new Size(208, 38),
                Location = new Point(16, topY + 24),
                PrimaryColor = Color.FromArgb(220, 38, 38),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
            };
            btnLogout.Click += (s, e) =>
            {
                this.DialogResult = DialogResult.Retry;
                this.Close();
            };
            _pnlSidebar.Controls.Add(btnLogout);

            var pnlTopBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 60,
                BackColor = Color.White
            };

            _lblPageHeader = new Label
            {
                Text = "Genel Bakış",
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                Location = new Point(24, 16),
                AutoSize = true
            };
            pnlTopBar.Controls.Add(_lblPageHeader);

            _pnlContent = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(241, 245, 249),
                Padding = new Padding(24)
            };

            this.Controls.Add(_pnlContent);
            this.Controls.Add(pnlTopBar);
            this.Controls.Add(_pnlSidebar);

            ShowPlaceholderView("Genel Bakış", $"Hoş geldin {_currentUser.FullName}! Sol menüden modüllere geçiş yapabilirsin.");
        }

        private void AddMenuButton(string text, ref int topY, Action onClick)
        {
            var btn = new HopeButton
            {
                Text = text,
                Location = new Point(16, topY),
                Size = new Size(208, 38),
                PrimaryColor = Color.FromArgb(30, 41, 59),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Regular)
            };
            btn.Click += (s, e) => onClick();
            _pnlSidebar.Controls.Add(btn);
            topY += 46;
        }

        private void OpenStudentManagement()
        {
            _lblPageHeader.Text = "Öğrenci Yönetimi";
            _pnlContent.Controls.Clear();

            var studentService = ServiceFactory.CreateStudentManagementService(_connectionString);
            var view = new UcStudentManagement(studentService, _currentUser);
            _pnlContent.Controls.Add(view);
        }

        private void OpenStudyPlan()
        {
            _lblPageHeader.Text = "Haftalık Çalışma Planı & Görev Takibi";
            _pnlContent.Controls.Clear();

            var planService = ServiceFactory.CreateStudyPlanService(_connectionString);
            var view = new UcStudyPlan(planService, _currentUser);
            _pnlContent.Controls.Add(view);
        }

        private void OpenAiQuizEngine()
        {
            _lblPageHeader.Text = "Yapay Zekâ Soru Üret & Çöz";
            _pnlContent.Controls.Clear();

            var quizService = ServiceFactory.CreateAiQuizService(_connectionString, _geminiApiKey);
            var view = new UcAiQuizEngine(quizService, _currentUser);
            _pnlContent.Controls.Add(view);
        }

        private void OpenMockExams()
        {
            _lblPageHeader.Text = "Deneme Sınavı & Net Analizi";
            _pnlContent.Controls.Clear();

            var examService = ServiceFactory.CreateMockExamService(_connectionString);
            var view = new UcMockExams(examService, _currentUser);
            _pnlContent.Controls.Add(view);
        }

        private void ShowPlaceholderView(string title, string description)
        {
            _lblPageHeader.Text = title;
            _pnlContent.Controls.Clear();

            var card = new KryptonPanel
            {
                Location = new Point(24, 24),
                Size = new Size(760, 180),
                PaletteMode = PaletteMode.Microsoft365Blue
            };

            var lblDesc = new Label
            {
                Text = description,
                Font = new Font("Segoe UI", 11F, FontStyle.Regular),
                ForeColor = Color.FromArgb(51, 65, 85),
                Location = new Point(24, 24),
                Size = new Size(700, 120)
            };

            card.Controls.Add(lblDesc);
            _pnlContent.Controls.Add(card);
        }
    }
}