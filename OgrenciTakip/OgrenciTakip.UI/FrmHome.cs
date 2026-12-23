using OgrenciTakip.Business.Services;

namespace OgrenciTakip.UI;

// İç içe Form yerine doğrudan Panel tabanlı UserControl — giriş anında kesin görünür
public class HomeDashboardControl : UserControl
{
    private readonly IDashboardService _dashboard;
    private readonly IPlannerService _planner;
    private readonly IExamService _exams;
    private readonly UserSession _session;
    private readonly Action<string> _navigate;

    public HomeDashboardControl(IDashboardService dashboard, IPlannerService planner, IExamService exams, UserSession session, Action<string> navigate)
    {
        _dashboard = dashboard;
        _planner = planner;
        _exams = exams;
        _session = session;
        _navigate = navigate;

        Dock = DockStyle.Fill;
        BackColor = UiTheme.PageBg;
        AutoScroll = true;

        RenderDashboard();
        Resize += (_, _) =>
        {
            if (Width > 300) RenderDashboard();
        };
    }

    public void RenderDashboard()
    {
        Controls.Clear();

        var summary = _dashboard.GetSummary(_session);
        int hostW = Width > 300 ? Width : 940;
        int width = Math.Max(740, hostW - 48);

        // 1. Üst Karşılama Kartı & Sağ Üst Koyu Lacivert Sayaç Rozetleri
        var banner = new Panel
        {
            Location = new Point(24, 18),
            Size = new Size(width, 96),
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };

        string greeting = DateTime.Now.Hour < 12 ? "Günaydın" : (DateTime.Now.Hour < 18 ? "Merhaba" : "İyi Akşamlar");
        var lblHead = new Label
        {
            Text = $"{greeting}, {_session.FullName}!",
            Location = new Point(22, 18),
            AutoSize = true,
            Font = new Font("Segoe UI", 15.5f, FontStyle.Bold),
            ForeColor = UiTheme.NavyDark
        };

        var lblSub = new Label
        {
            Text = $"{DateTime.Today:dd MMMM yyyy dddd}   •   {summary.Subheadline}",
            Location = new Point(24, 54),
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5f),
            ForeColor = UiTheme.TextMuted
        };

        banner.Controls.AddRange(new Control[] { lblHead, lblSub });

        int badgeX = width - 352;
        for (int i = 0; i < Math.Min(3, summary.Cards.Count); i++)
        {
            var c = summary.Cards[i];
            var badge = new Panel
            {
                Location = new Point(badgeX + (i * 112), 14),
                Size = new Size(104, 66),
                BackColor = UiTheme.NavyDark
            };

            var lblVal = new Label
            {
                Text = c.Value,
                Dock = DockStyle.Top,
                Height = 38,
                TextAlign = ContentAlignment.BottomCenter,
                ForeColor = i == 0 ? Color.FromArgb(250, 150, 105) : Color.White,
                Font = new Font("Segoe UI", 12, FontStyle.Bold)
            };
            var lblTit = new Label
            {
                Text = c.Title,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.TopCenter,
                ForeColor = Color.FromArgb(203, 213, 225),
                Font = new Font("Segoe UI", 7.5f)
            };
            badge.Controls.Add(lblTit);
            badge.Controls.Add(lblVal);
            banner.Controls.Add(badge);
        }

        Controls.Add(banner);

        // 2. Orta Sol: Bugünün Görevleri ve Ödevler
        int leftW = (int)(width * 0.61);
        int rightW = width - leftW - 18;

        var pnlTasks = new Panel
        {
            Location = new Point(24, 130),
            Size = new Size(leftW, 248),
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };

        var tasks = _planner.GetTasks(_session);
        int doneCount = tasks.Count(t => t.IsCompleted);
        int pct = tasks.Count == 0 ? 0 : (int)Math.Round(100.0 * doneCount / tasks.Count);

        var lblTaskHead = new Label
        {
            Text = _session.IsStudent ? "Bugünün Görevleri ve Ödevler" : "Atanan Öğrenci Görevleri",
            Location = new Point(18, 16),
            AutoSize = true,
            Font = new Font("Segoe UI", 11, FontStyle.Bold),
            ForeColor = UiTheme.NavyDark
        };

        var btnAllProgram = new Button { Text = "Tüm Program →" };
        btnAllProgram.SetBounds(leftW - 142, 12, 124, 30);
        UiTheme.StyleFlatButton(btnAllProgram, Color.FromArgb(255, 238, 230), Color.FromArgb(220, 85, 52), new Font("Segoe UI", 8.5f, FontStyle.Bold));
        btnAllProgram.Cursor = Cursors.Hand;
        btnAllProgram.Click += (_, _) => _navigate("Programım");

        var lblPct = new Label
        {
            Text = $"{doneCount}/{tasks.Count} görev tamamlandı   (%{pct})",
            Location = new Point(18, 46),
            AutoSize = true,
            ForeColor = Color.FromArgb(30, 170, 120),
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
        };

        pnlTasks.Controls.AddRange(new Control[] { lblTaskHead, btnAllProgram, lblPct });

        int ty = 78;
        if (tasks.Count == 0)
        {
            var empty = new Label
            {
                Text = "Henüz görev eklenmemiş. 'Tüm Program' butonundan yeni görev ekleyebilirsiniz.",
                Location = new Point(18, 92),
                AutoSize = true,
                ForeColor = UiTheme.TextMuted
            };
            pnlTasks.Controls.Add(empty);
        }
        else
        {
            foreach (var t in tasks.Take(4))
            {
                var task = t;
                var row = new Panel
                {
                    Location = new Point(18, ty),
                    Size = new Size(leftW - 38, 35),
                    BackColor = task.IsCompleted ? Color.FromArgb(228, 247, 238) : Color.FromArgb(243, 245, 255)
                };

                var chk = new CheckBox
                {
                    Checked = task.IsCompleted,
                    Text = $"  [{task.CourseName}] {task.Title} ({task.TargetMinutes} dk)",
                    Location = new Point(10, 6),
                    Width = row.Width - 20,
                    Font = new Font("Segoe UI", 9f, task.IsCompleted ? FontStyle.Strikeout : FontStyle.Regular),
                    ForeColor = task.IsCompleted ? Color.FromArgb(20, 110, 75) : UiTheme.TextMain
                };
                chk.CheckedChanged += (_, _) =>
                {
                    _planner.ToggleTask(_session, task.Id, chk.Checked);
                    RenderDashboard();
                };

                row.Controls.Add(chk);
                pnlTasks.Controls.Add(row);
                ty += 40;
            }
        }
        Controls.Add(pnlTasks);

        // 3. Orta Sağ: Durum Özeti
        var pnlRightBox = new Panel
        {
            Location = new Point(24 + leftW + 18, 130),
            Size = new Size(rightW, 248),
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };

        var lblStatHead = new Label
        {
            Text = "Durum Özeti",
            Location = new Point(18, 16),
            AutoSize = true,
            Font = new Font("Segoe UI", 11, FontStyle.Bold),
            ForeColor = UiTheme.NavyDark
        };
        pnlRightBox.Controls.Add(lblStatHead);

        int sy = 52;
        foreach (var card in summary.Cards)
        {
            var line = new Panel
            {
                Location = new Point(18, sy),
                Size = new Size(rightW - 38, 41),
                BackColor = Color.FromArgb(243, 245, 255)
            };

            var l1 = new Label
            {
                Text = card.Title,
                Location = new Point(12, 11),
                AutoSize = true,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = UiTheme.TextMain
            };
            var l2 = new Label
            {
                Text = card.Value,
                Location = new Point(line.Width - 130, 11),
                Size = new Size(118, 20),
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(220, 85, 52)
            };
            line.Controls.AddRange(new Control[] { l1, l2 });
            pnlRightBox.Controls.Add(line);
            sy += 46;
        }
        Controls.Add(pnlRightBox);

        // 4. Alt Sol: Deneme Net Gelişimi
        var pnlBottomLeft = new Panel
        {
            Location = new Point(24, 394),
            Size = new Size(leftW, 185),
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };

        var lblNetHead = new Label
        {
            Text = "Deneme Net Gelişimi",
            Location = new Point(18, 14),
            AutoSize = true,
            Font = new Font("Segoe UI", 11, FontStyle.Bold),
            ForeColor = UiTheme.NavyDark
        };
        pnlBottomLeft.Controls.Add(lblNetHead);

        var examList = _exams.GetResults(_session).Take(4).ToList();
        if (examList.Count == 0)
        {
            var lblNoExam = new Label
            {
                Text = "Henüz deneme kaydı yok. 'Denemelerim' sekmesinden ekleyebilirsiniz.",
                Location = new Point(18, 56),
                AutoSize = true,
                ForeColor = UiTheme.TextMuted
            };
            pnlBottomLeft.Controls.Add(lblNoExam);
        }
        else
        {
            int ey = 48;
            foreach (var ex in examList)
            {
                var lblEx = new Label
                {
                    Text = $"• {ex.ExamDate:dd.MM.yyyy}  |  {ex.ExamName} ({ex.ExamType})  →  {ex.CorrectCount}D {ex.WrongCount}Y  |  Net: {ex.NetScore:F2}",
                    Location = new Point(18, ey),
                    AutoSize = true,
                    Font = new Font("Segoe UI", 9.5f),
                    ForeColor = UiTheme.TextMain
                };
                pnlBottomLeft.Controls.Add(lblEx);
                ey += 30;
            }
        }
        Controls.Add(pnlBottomLeft);

        // 5. Alt Sağ: Son Duyurular
        var pnlBottomRight = new Panel
        {
            Location = new Point(24 + leftW + 18, 394),
            Size = new Size(rightW, 185),
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };

        var lblAnnHead = new Label
        {
            Text = "Son Duyurular",
            Location = new Point(18, 14),
            AutoSize = true,
            Font = new Font("Segoe UI", 11, FontStyle.Bold),
            ForeColor = UiTheme.NavyDark
        };
        pnlBottomRight.Controls.Add(lblAnnHead);

        var anns = _planner.GetAnnouncements().Take(2).ToList();
        int ay = 48;
        foreach (var a in anns)
        {
            var lblA = new Label
            {
                Text = $"📢 {a.Title}: {a.Content}",
                Location = new Point(18, ay),
                MaximumSize = new Size(rightW - 38, 0),
                AutoSize = true,
                Font = new Font("Segoe UI", 9f),
                ForeColor = UiTheme.TextMain
            };
            pnlBottomRight.Controls.Add(lblA);
            ay = lblA.Bottom + 10;
        }
        Controls.Add(pnlBottomRight);
    }
}
