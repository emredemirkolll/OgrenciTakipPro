using OgrenciTakip.Business;
using OgrenciTakip.Business.Services;

namespace OgrenciTakip.UI;

public class FrmMain : Form
{
    public bool LoggedOut { get; private set; }

    private const int ExpandedWidth = 236;
    private const int CollapsedWidth = 62;

    // Bu bölümler başka sayfaya geçince kapanmaz, arka planda canlı kalır (ör. Pomodoro sayacı).
    private static readonly HashSet<string> KeepAliveTitles = new() { "Pomodoro" };

    private readonly AppServices _services;
    private readonly UserSession _session;

    private readonly Panel _topBar = new();
    private readonly Panel _sideBar = new();
    private readonly Panel _contentHost = new();
    private readonly FlowLayoutPanel _menuList = new();
    private readonly Label _lblPageTitle = new();
    private readonly Label _lblBrand = new();
    private readonly PictureBox _picLogo = new();
    private readonly Button _btnToggleSidebar = new();
    private readonly Button _btnSideLogout = new();
    private readonly Button _btnBack = new();

    private readonly List<(Button Button, string Icon, string Title, Func<Control> Factory)> _menuItems = new();
    private readonly Stack<string> _history = new();
    private readonly Dictionary<string, Control> _keepAlive = new();
    private Control? _activeView;
    private string? _currentTitle;
    private bool _sidebarExpanded = true;

    public FrmMain(UserSession session, AppServices services)
    {
        _session = session;
        _services = services;

        Text = $"{Branding.AppName} — {session.FullName} ({session.RoleName})";
        Icon = Branding.AppIcon;
        ClientSize = new Size(1240, 730);
        MinimumSize = new Size(960, 600);
        StartPosition = FormStartPosition.CenterScreen;

        // 1. Sol yan menü
        _sideBar.Dock = DockStyle.Left;
        _sideBar.Width = ExpandedWidth;
        _sideBar.BackColor = UiTheme.Sidebar;

        var sideHeader = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = UiTheme.SidebarDark };

        _btnToggleSidebar.Text = "☰";
        _btnToggleSidebar.SetBounds(11, 10, 40, 36);
        UiTheme.StyleFlatButton(_btnToggleSidebar, UiTheme.NavySoft, Color.White, new Font("Segoe UI", 12, FontStyle.Bold));
        _btnToggleSidebar.Cursor = Cursors.Hand;
        _btnToggleSidebar.Click += (_, _) => SetSidebarExpanded(!_sidebarExpanded);

        _lblBrand.Text = Branding.AppName.ToUpper(new System.Globalization.CultureInfo("tr-TR"));
        _lblBrand.AutoSize = true;
        _lblBrand.Location = new Point(104, 18);
        _lblBrand.ForeColor = Color.White;
        _lblBrand.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);

        _picLogo.Image = Branding.CreateLogo(34);
        _picLogo.SizeMode = PictureBoxSizeMode.Zoom;
        _picLogo.BackColor = Color.Transparent;
        _picLogo.SetBounds(60, 11, 34, 34);
        sideHeader.Controls.AddRange(new Control[] { _btnToggleSidebar, _picLogo, _lblBrand });

        var sideFooter = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 56,
            Padding = new Padding(9, 8, 9, 8),
            BackColor = UiTheme.SidebarDark
        };

        _btnSideLogout.Text = "⏻   Çıkış Yap";
        _btnSideLogout.Dock = DockStyle.Fill;
        _btnSideLogout.Cursor = Cursors.Hand;
        UiTheme.StyleFlatButton(_btnSideLogout, UiTheme.LogoutRed, Color.White, new Font("Segoe UI", 9.5f, FontStyle.Bold));
        _btnSideLogout.Click += (_, _) =>
        {
            LoggedOut = true;
            Close();
        };
        sideFooter.Controls.Add(_btnSideLogout);

        _menuList.Dock = DockStyle.Fill;
        _menuList.FlowDirection = FlowDirection.TopDown;
        _menuList.WrapContents = false;
        _menuList.AutoScroll = true;
        _menuList.Padding = new Padding(9, 10, 9, 8);
        _menuList.BackColor = Color.Transparent;

        _sideBar.Controls.Add(_menuList);
        _sideBar.Controls.Add(sideFooter);
        _sideBar.Controls.Add(sideHeader);

        // 2. Üst bilgi çubuğu (geri tuşu + sayfa başlığı + kullanıcı)
        _topBar.Dock = DockStyle.Top;
        _topBar.Height = 54;
        _topBar.BackColor = Color.White;
        _topBar.Padding = new Padding(18, 8, 16, 8);

        var topBorder = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = UiTheme.BorderSoft };

        _btnBack.Text = "←  Geri";
        _btnBack.SetBounds(14, 10, 88, 34);
        _btnBack.Cursor = Cursors.Hand;
        _btnBack.Click += (_, _) => GoBack();

        _lblPageTitle.AutoSize = true;
        _lblPageTitle.Text = "Ana Sayfa";
        _lblPageTitle.Location = new Point(118, 15);
        _lblPageTitle.Font = new Font("Segoe UI", 12, FontStyle.Bold);
        _lblPageTitle.ForeColor = UiTheme.NavyDark;

        var lblUser = new Label
        {
            AutoSize = true,
            Text = $"{session.FullName} ({session.RoleName})",
            Dock = DockStyle.Right,
            Padding = new Padding(0, 10, 12, 0)
        };
        lblUser.ForeColor = UiTheme.TextMuted;
        lblUser.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);

        _topBar.Controls.Add(_btnBack);
        _topBar.Controls.Add(_lblPageTitle);
        _topBar.Controls.Add(lblUser);
        _topBar.Controls.Add(topBorder);

        // 3. Ana içerik alanı
        _contentHost.Dock = DockStyle.Fill;
        _contentHost.BackColor = UiTheme.PageBg;
        _contentHost.Padding = new Padding(16, 12, 16, 14);

        Controls.Add(_contentHost);
        Controls.Add(_topBar);
        Controls.Add(_sideBar);

        // İlk sekme her zaman Ana Sayfa
        AddMenuItem("🏠", "Ana Sayfa", () => new HomeDashboardControl(_services.Dashboard, _services.Planner, _services.Exams, _session, NavigateToTitle));

        if (session.IsAdmin)
        {
            AddMenuItem("👥", "Kullanıcı Yönetimi", () => new FrmUsers(services.Users, services.Auth, session));
            AddMenuItem("🎓", "Öğrenciler", () => new FrmStudents(services.Students, session));
            AddMenuItem("🧭", "Koçlar", () => new FrmCoaches(services.Students, session));
            AddMenuItem("📚", "Dersler ve Konular", () => new FrmCourses(services.Catalog, session));
            AddMenuItem("📅", "Programım", () => new FrmPlanner(services.Planner, services.Catalog, services.Students, session));
            AddMenuItem("📊", "Deneme Sonuçları", () => new FrmExams(services.Exams, session));
            AddMenuItem("💬", "Koçluk", () => new FrmCoaching(services.Planner, services.Students, session));
            AddMenuItem("📢", "Duyurular", () => new FrmAnnouncements(services.Planner, session));
            AddMenuItem("⚙️", "Ayarlar", () => new FrmSettings(services.Planner, services.Auth, session));
        }
        else if (session.IsCoach)
        {
            AddMenuItem("🎓", "Öğrencilerim", () => new FrmStudents(services.Students, session));
            AddMenuItem("📅", "Programım", () => new FrmPlanner(services.Planner, services.Catalog, services.Students, session));
            AddMenuItem("📚", "Dersler ve Konular", () => new FrmCourses(services.Catalog, session));
            AddMenuItem("📊", "Deneme Sonuçları", () => new FrmExams(services.Exams, session));
            AddMenuItem("💬", "Koçluk", () => new FrmCoaching(services.Planner, services.Students, session));
            AddMenuItem("📢", "Duyurular", () => new FrmAnnouncements(services.Planner, session));
            AddMenuItem("⚙️", "Ayarlar", () => new FrmSettings(services.Planner, services.Auth, session));
        }
        else if (session.IsStudent)
        {
            AddMenuItem("🤖", "AI Soru Üret ve Çöz", Placeholder);
            AddMenuItem("📘", "Konu İlerlemesi", () => new FrmTopicProgress(services.Planner, session));
            AddMenuItem("📅", "Programım", () => new FrmPlanner(services.Planner, services.Catalog, services.Students, session));
            AddMenuItem("⏱️", "Günlük Soru Takibi", () => new FrmStudy(services.Catalog, services.Study, session));
            AddMenuItem("📊", "Denemelerim", () => new FrmExams(services.Exams, session));
            AddMenuItem("📈", "Performans Raporu", () => new FrmPerformanceReport(services.Study, services.Planner, session));
            AddMenuItem("📕", "Hata Defteri", () => new FrmMistakes(services.Planner, session));
            AddMenuItem("⏳", "Pomodoro", Placeholder);
            AddMenuItem("💬", "Koçluk", () => new FrmCoaching(services.Planner, services.Students, session));
            AddMenuItem("📢", "Duyurular", () => new FrmAnnouncements(services.Planner, session));
            AddMenuItem("⚙️", "Ayarlar", () => new FrmSettings(services.Planner, services.Auth, session));
        }

        UpdateBackButton();

        if (_menuItems.Count > 0)
        {
            var homeItem = _menuItems[0];
            OpenSection(homeItem.Button, homeItem.Title, homeItem.Factory);
        }
    }

    private void AddMenuItem(string icon, string title, Func<Control> factory)
    {
        var btn = new Button
        {
            Text = $"  {icon}   {title}",
            Width = ExpandedWidth - 18,
            Height = 40,
            Margin = new Padding(0, 0, 0, 5),
            Cursor = Cursors.Hand
        };
        btn.TextAlign = ContentAlignment.MiddleLeft;
        StyleMenuButton(btn, active: false);

        btn.Click += (_, _) => OpenSection(btn, title, factory);

        _menuItems.Add((btn, icon, title, factory));
        _menuList.Controls.Add(btn);
    }

    private void NavigateToTitle(string title)
    {
        var match = _menuItems.FirstOrDefault(m => m.Title == title);
        if (match.Button is not null)
            OpenSection(match.Button, match.Title, match.Factory);
    }

    private void GoBack()
    {
        while (_history.Count > 0)
        {
            string title = _history.Pop();
            var match = _menuItems.FirstOrDefault(m => m.Title == title);
            if (match.Button is null) continue;

            OpenSection(match.Button, match.Title, match.Factory, recordHistory: false);
            break;
        }
        UpdateBackButton();
    }

    private void UpdateBackButton()
    {
        bool can = _history.Count > 0;
        _btnBack.Enabled = can;
        UiTheme.StyleFlatButton(
            _btnBack,
            can ? UiTheme.NavySoft : Color.FromArgb(222, 227, 247),
            can ? Color.White : Color.FromArgb(150, 158, 195),
            new Font("Segoe UI", 9.5f, FontStyle.Bold));
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Alt | Keys.Left))
        {
            GoBack();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void SetSidebarExpanded(bool expanded)
    {
        if (_sidebarExpanded == expanded) return;
        _sidebarExpanded = expanded;
        _sideBar.Width = _sidebarExpanded ? ExpandedWidth : CollapsedWidth;
        _lblBrand.Visible = _sidebarExpanded;
        _picLogo.Visible = _sidebarExpanded;
        _btnSideLogout.Text = _sidebarExpanded ? "⏻   Çıkış Yap" : "⏻";

        foreach (var (btn, icon, title, _) in _menuItems)
        {
            btn.Width = (_sidebarExpanded ? ExpandedWidth : CollapsedWidth) - 18;
            btn.Text = _sidebarExpanded ? $"  {icon}   {title}" : $" {icon}";
        }
    }

    private void OpenSection(Button activeBtn, string title, Func<Control> factory, bool recordHistory = true)
    {
        try
        {
            Control? cached = null;
            if (KeepAliveTitles.Contains(title))
                _keepAlive.TryGetValue(title, out cached);

            bool isNew = cached is null;
            Control next = cached ?? factory();

            if (_activeView is not null)
            {
                _contentHost.Controls.Remove(_activeView);
                if (!_keepAlive.ContainsValue(_activeView))
                    _activeView.Dispose();
                _activeView = null;
            }

            if (next is Form form)
            {
                form.TopLevel = false;
                form.FormBorderStyle = FormBorderStyle.None;
                form.Dock = DockStyle.Fill;
                _contentHost.Controls.Add(form);
                form.Show();
            }
            else
            {
                next.Dock = DockStyle.Fill;
                _contentHost.Controls.Add(next);
                next.Show();
            }

            _activeView = next;
            if (isNew && KeepAliveTitles.Contains(title))
                _keepAlive[title] = next;

            _lblPageTitle.Text = title;
            foreach (var (btn, _, _, _) in _menuItems)
                StyleMenuButton(btn, btn == activeBtn);

            if (recordHistory && _currentTitle is not null && _currentTitle != title
                && (_history.Count == 0 || _history.Peek() != _currentTitle))
                _history.Push(_currentTitle);
            _currentTitle = title;
            UpdateBackButton();
        }
        catch (UnauthorizedAccessException ex)
        {
            MessageBox.Show(ex.Message, "Yetki", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Bölüm açılamadı:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            foreach (var view in _keepAlive.Values)
                view.Dispose();
            _keepAlive.Clear();
        }
        base.Dispose(disposing);
    }

    private static void StyleMenuButton(Button btn, bool active)
    {
        if (active)
        {
            UiTheme.StyleFlatButton(btn, UiTheme.OrangeAccent, Color.White,
                new Font("Segoe UI", 9.5f, FontStyle.Bold));
        }
        else
        {
            UiTheme.StyleFlatButton(btn, UiTheme.Sidebar, UiTheme.MenuText,
                new Font("Segoe UI", 9.5f, FontStyle.Regular));
        }
    }

    private static Control Placeholder() => new Label
    {
        Text = "Bu bölüm henüz taşınmadı.",
        TextAlign = ContentAlignment.MiddleCenter
    };
}
