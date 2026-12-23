using System.Drawing.Drawing2D;
using OgrenciTakip.Business.Services;

namespace OgrenciTakip.UI;

public class FrmUserDetail : Form
{
    public FrmUserDetail(string fullName, string roleBadge, Color badgeColor, IReadOnlyList<(string Label, string Value)> rows)
    {
        Text = $"{fullName} — Kullanıcı Detay Kartı";
        Icon = Branding.AppIcon;
        int rowHeight = 42;
        int infoHeight = Math.Max(180, rows.Count * rowHeight + 24);
        ClientSize = new Size(560, infoHeight + 190);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = UiTheme.PageBg;

        var headerCard = new RoundedCardPanel(UiTheme.Sidebar, 18)
        {
            Location = new Point(20, 18),
            Size = new Size(520, 88)
        };

        var lblTitle = new Label { AutoSize = true,
            Text = fullName,
            Location = new Point(22, 16)
        };
        lblTitle.Font = new Font("Segoe UI", 14f, FontStyle.Bold);
        lblTitle.ForeColor = Color.White;

        var lblRole = new Label { AutoSize = true,
            Text = roleBadge,
            Location = new Point(22, 50)
        };
        lblRole.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        lblRole.ForeColor = badgeColor;

        headerCard.Controls.AddRange(new Control[] { lblTitle, lblRole });

        var infoCard = new RoundedCardPanel(Color.White, 18)
        {
            Location = new Point(20, 120),
            Size = new Size(520, infoHeight)
        };

        int y = 14;
        for (int i = 0; i < rows.Count; i++)
        {
            var lblKey = new Label { AutoSize = true,
                Text = rows[i].Label,
                Location = new Point(22, y + 6)
            };
            lblKey.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblKey.ForeColor = UiTheme.TextMuted;

            var lblVal = new Label {
                Text = string.IsNullOrWhiteSpace(rows[i].Value) ? "-" : rows[i].Value,
                Location = new Point(210, y + 6),
                AutoSize = false,
                Size = new Size(290, 24)
            };
            lblVal.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblVal.ForeColor = UiTheme.NavyDark;

            infoCard.Controls.AddRange(new Control[] { lblKey, lblVal });

            if (i < rows.Count - 1)
            {
                var line = new Panel
                {
                    Location = new Point(20, y + 36),
                    Size = new Size(480, 1),
                    BackColor = UiTheme.BorderSoft
                };
                infoCard.Controls.Add(line);
            }
            y += rowHeight;
        }

        var btnClose = new Button { Text = "Kapat" };
        btnClose.SetBounds(410, infoCard.Bottom + 16, 130, 38);
        UiTheme.StyleFlatButton(btnClose, UiTheme.NavySoft, Color.White, new Font("Segoe UI", 9.5f, FontStyle.Bold));
        btnClose.Cursor = Cursors.Hand;
        btnClose.Click += (_, _) => Close();
        AcceptButton = btnClose;

        Controls.AddRange(new Control[] { headerCard, infoCard, btnClose });
    }

    public static FrmUserDetail ForStudent(StudentListItem s, int logCount)
    {
        var rows = new List<(string, string)>
        {
            ("Ad Soyad", s.FullName),
            ("Öğrenci Numarası", s.StudentNumber),
            ("E-posta Adresi", s.Email),
            ("Atanan Koç(lar)", string.IsNullOrWhiteSpace(s.Coaches) ? "Henüz koç atanmamış" : s.Coaches),
            ("Toplam Çalışma Süresi", $"{s.TotalMinutes} dakika ({s.TotalMinutes / 60.0:0.0} saat)"),
            ("Toplam Çözülen Soru", $"{s.TotalQuestions} soru"),
            ("Kayıtlı Çalışma Oturumu", $"{logCount} adet çalışma kaydı"),
            ("Son Çalışma Tarihi", s.LastStudyDate.HasValue ? s.LastStudyDate.Value.ToString("dd.MM.yyyy") : "Henüz çalışma kaydı yok"),
            ("Hesap Durumu", s.IsActive ? "✔ Aktif" : "✖ Pasif")
        };
        return new FrmUserDetail(s.FullName, $"🎓 Öğrenci   •   No: {s.StudentNumber}", Color.FromArgb(140, 235, 195), rows);
    }

    public static FrmUserDetail ForCoach(CoachListItem c)
    {
        var rows = new List<(string, string)>
        {
            ("Ad Soyad", c.FullName),
            ("Rol", "🧭 Koç"),
            ("E-posta Adresi", c.Email),
            ("Sorumlu Olduğu Öğrenci Sayısı", $"{c.StudentCount} öğrenci"),
            ("Atanmış Öğrenciler", string.IsNullOrWhiteSpace(c.Students) ? "Henüz atanmış öğrenci yok" : c.Students),
            ("Hesap Durumu", c.IsActive ? "✔ Aktif" : "✖ Pasif")
        };
        return new FrmUserDetail(c.FullName, $"🧭 Koç   •   {c.StudentCount} Sorumlu Öğrenci", Color.FromArgb(255, 200, 130), rows);
    }

    public static FrmUserDetail ForUserAccount(UserListItem u)
    {
        var rows = new List<(string, string)>
        {
            ("Kullanıcı ID", $"#{u.Id}"),
            ("Ad Soyad", u.FullName),
            ("Sistem Rolü", u.Role),
            ("E-posta Adresi", u.Email),
            ("Öğrenci Numarası", string.IsNullOrWhiteSpace(u.StudentNumber) ? "Rol gereği yok" : u.StudentNumber),
            ("Kayıt Tarihi", u.CreatedAt.ToString("dd.MM.yyyy HH:mm")),
            ("Hesap Durumu", u.IsActive ? "✔ Aktif" : "✖ Pasif")
        };
        return new FrmUserDetail(u.FullName, $"👤 {u.Role} Hesabı", Color.FromArgb(190, 210, 255), rows);
    }

    private sealed class RoundedCardPanel : Panel
    {
        private readonly Color _fill;
        private readonly int _radius;

        public RoundedCardPanel(Color fill, int radius)
        {
            _fill = fill;
            _radius = radius;
            BackColor = Color.Transparent;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                     | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using var path = UiTheme.CreateRoundPath(Rectangle.Round(rect), _radius);
            using var brush = new SolidBrush(_fill);
            g.FillPath(brush, path);
        }
    }
}
