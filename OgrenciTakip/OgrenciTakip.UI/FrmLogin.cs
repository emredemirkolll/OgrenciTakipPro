using Krypton.Toolkit;
using OgrenciTakip.Business.Services;
using OgrenciTakip.Data.Entities;
using OgrenciTakip.UI.Theme;
using ReaLTaiizor.Controls;
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Panel = System.Windows.Forms.Panel;

namespace OgrenciTakip.UI
{
    public partial class FrmLogin : Form
    {
        private readonly AuthService _authService;
        private KryptonTextBox _txtEmail = null!;
        private KryptonTextBox _txtPassword = null!;
        private HopeButton _btnLogin = null!;
        private Label _lblError = null!;

        public User? AuthenticatedUser { get; private set; }

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        public FrmLogin(AuthService authService)
        {
            _authService = authService;
            AppTheme.EnableDoubleBuffer(this);
            BuildModernLoginLayout();
        }

        private void BuildModernLoginLayout()
        {
            this.SuspendLayout();

            // Ölçüler %100 ekrana göre yazıldı; %125, %150 gibi ayarlarda otomatik büyür
            this.AutoScaleDimensions = new SizeF(96F, 96F);
            this.AutoScaleMode = AutoScaleMode.Dpi;

            this.Text = "Öğrenci Takip Pro — Oturum Aç";
            this.ClientSize = new Size(880, 520);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.None;
            this.BackColor = Color.White;

            // Dış çerçeve çizgisi
            this.Paint += (s, e) =>
            {
                using var pen = new Pen(AppTheme.CardBorder, 1.5f);
                e.Graphics.DrawRectangle(pen, 0, 0, this.Width - 1, this.Height - 1);
            };

            // 1. SOL VİTRİN PANELİ (Koyu Slate Marka Alanı)
            var pnlLeftBrand = new Panel
            {
                Dock = DockStyle.Left,
                Width = 360,
                BackColor = AppTheme.SidebarBg
            };
            pnlLeftBrand.MouseDown += DragForm_MouseDown;

            // Logo satırı: öğeler yan yana dizilir, üst üste binemez
            var pnlBrandRow = new FlowLayoutPanel
            {
                Location = new Point(28, 36),
                AutoSize = true,
                WrapContents = false,
                BackColor = Color.Transparent
            };

            var lblIcon = new Label
            {
                Text = "◆",
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                ForeColor = AppTheme.PrimaryAccent,
                AutoSize = true,
                Margin = new Padding(0)
            };

            var lblBrandName = new Label
            {
                Text = "ÖĞRENCİ TAKİP",
                Font = new Font("Segoe UI", 13.5F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Margin = new Padding(4, 5, 8, 0)
            };

            var lblProTag = new Label
            {
                Text = "PRO",
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = AppTheme.PrimaryAccent,
                Padding = new Padding(5, 2, 5, 2),
                AutoSize = true,
                Margin = new Padding(0, 9, 0, 0)
            };

            pnlBrandRow.Controls.AddRange(new Control[] { lblIcon, lblBrandName, lblProTag });

            // Başlık, açıklama ve maddeler alt alta akar; yazı uzarsa alttakiler kayar
            var pnlHero = new FlowLayoutPanel
            {
                Location = new Point(30, 108),
                AutoSize = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.Transparent
            };
            pnlHero.MouseDown += DragForm_MouseDown;

            var lblHeroTitle = new Label
            {
                Text = "Akademik Gelişimi\nVeri ve Yapay Zekâ\nile Yönetin.",
                Font = new Font("Segoe UI", 17.5F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                MaximumSize = new Size(310, 0),
                Margin = new Padding(0, 0, 0, 12)
            };
            lblHeroTitle.MouseDown += DragForm_MouseDown;

            var lblHeroDesc = new Label
            {
                Text = "Haftalık Kanban programları, konu ilerleme takibi, hata defteri ve AI soru motoru tek platformda.",
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Color.FromArgb(148, 163, 184),
                AutoSize = true,
                MaximumSize = new Size(300, 0),
                Margin = new Padding(0, 0, 0, 22)
            };

            pnlHero.Controls.Add(lblHeroTitle);
            pnlHero.Controls.Add(lblHeroDesc);
            AddFeatureBullet(pnlHero, "✓  7 Günlük Kanban Çalışma Planı");
            AddFeatureBullet(pnlHero, "✓  YKS / TYT / AYT Müfredat ve Hata Defteri");
            AddFeatureBullet(pnlHero, "✓  Gemini AI Destekli Özgün Soru Üretimi");

            var lblVersion = new Label
            {
                Text = "v2.0 • SaaS EdTech Koçluk Platformu",
                Font = new Font("Segoe UI", 8F),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(30, 478),
                AutoSize = true
            };

            pnlLeftBrand.Controls.AddRange(new Control[] { pnlBrandRow, pnlHero, lblVersion });

            // 2. SAĞ GİRİŞ FORMU PANELİ
            var pnlRightForm = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White
            };
            pnlRightForm.MouseDown += DragForm_MouseDown;

            // Sağ Üst Pencere Kontrolleri (Simge Durumu & Kapat)
            var btnMinimize = new Label
            {
                Text = "—",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = AppTheme.TextSecondary,
                Size = new Size(34, 30),
                Location = new Point(442, 10),
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand
            };
            btnMinimize.MouseEnter += (s, e) => btnMinimize.BackColor = AppTheme.CanvasBg;
            btnMinimize.MouseLeave += (s, e) => btnMinimize.BackColor = Color.White;
            btnMinimize.Click += (s, e) => this.WindowState = FormWindowState.Minimized;

            var btnClose = new Label
            {
                Text = "✕",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = AppTheme.TextSecondary,
                Size = new Size(34, 30),
                Location = new Point(478, 10),
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand
            };
            btnClose.MouseEnter += (s, e) =>
            {
                btnClose.BackColor = AppTheme.DangerAccent;
                btnClose.ForeColor = Color.White;
            };
            btnClose.MouseLeave += (s, e) =>
            {
                btnClose.BackColor = Color.White;
                btnClose.ForeColor = AppTheme.TextSecondary;
            };
            btnClose.Click += (s, e) => Application.Exit();

            var lblTitle = new Label
            {
                Text = "Hoş Geldiniz",
                Font = new Font("Segoe UI", 19F, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                Location = new Point(56, 46),
                AutoSize = true
            };

            var lblSubtitle = new Label
            {
                Text = "Devam etmek için hesap bilgilerinizle oturum açın.",
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = AppTheme.TextSecondary,
                Location = new Point(58, 92),
                AutoSize = true
            };

            // E-posta
            var lblEmail = new Label
            {
                Text = "E-posta Adresi",
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                Location = new Point(58, 130),
                AutoSize = true
            };

            _txtEmail = new KryptonTextBox
            {
                Location = new Point(58, 153),
                Size = new Size(404, 32),
                Font = new Font("Segoe UI", 10F),
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            _txtEmail.StateCommon.Border.Rounding = 8;
            _txtEmail.StateCommon.Border.Color1 = AppTheme.CardBorder;
            _txtEmail.StateActive.Border.Color1 = AppTheme.PrimaryAccent;
            _txtEmail.KeyDown += Input_KeyDown;

            // Parola
            var lblPassword = new Label
            {
                Text = "Parola",
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                Location = new Point(58, 200),
                AutoSize = true
            };

            _txtPassword = new KryptonTextBox
            {
                Location = new Point(58, 223),
                Size = new Size(404, 32),
                Font = new Font("Segoe UI", 10F),
                UseSystemPasswordChar = true,
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            _txtPassword.StateCommon.Border.Rounding = 8;
            _txtPassword.StateCommon.Border.Color1 = AppTheme.CardBorder;
            _txtPassword.StateActive.Border.Color1 = AppTheme.PrimaryAccent;
            _txtPassword.KeyDown += Input_KeyDown;

            _lblError = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = AppTheme.DangerAccent,
                Location = new Point(58, 262),
                Size = new Size(404, 20)
            };

            _btnLogin = new HopeButton
            {
                Text = "Giriş Yap",
                Location = new Point(58, 288),
                Size = new Size(404, 42),
                PrimaryColor = AppTheme.PrimaryAccent,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            };
            _btnLogin.Click += BtnLogin_Click;

            pnlRightForm.Controls.AddRange(new Control[]
            {
                btnMinimize, btnClose,
                lblTitle, lblSubtitle,
                lblEmail, _txtEmail,
                lblPassword, _txtPassword,
                _lblError, _btnLogin
            });

#if DEBUG
            // Test girişleri yalnızca geliştirme derlemesinde görünür
            var pnlDivider = new Panel
            {
                Location = new Point(58, 352),
                Size = new Size(404, 1),
                BackColor = AppTheme.CardBorder
            };

            var lblQuickTitle = new Label
            {
                Text = "Hızlı Test Girişi (Tek Tıkla Doldur)",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = AppTheme.TextSecondary,
                Location = new Point(58, 366),
                AutoSize = true
            };

            // 404px genişliğe tam oturan 3 eşit buton (126 + 13 + 126 + 13 + 126 = 404)
            pnlRightForm.Controls.AddRange(new Control[]
            {
                pnlDivider, lblQuickTitle,
                CreateQuickRoleButton("Yönetici", 58, 394, "admin@koclukpro.com"),
                CreateQuickRoleButton("Koç", 197, 394, "koc@koclukpro.com"),
                CreateQuickRoleButton("Öğrenci", 336, 394, "ogrenci@koclukpro.com")
            });
#endif

            this.Controls.Add(pnlRightForm);
            this.Controls.Add(pnlLeftBrand);

            this.ResumeLayout(false);
            this.PerformLayout();
        }

        private void DragForm_MouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(this.Handle, 0xA1, 0x2, 0);
            }
        }

        private static void AddFeatureBullet(Control parent, string text)
        {
            parent.Controls.Add(new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(226, 232, 240),
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 12)
            });
        }

#if DEBUG
        private HopeButton CreateQuickRoleButton(string title, int x, int y, string email)
        {
            var btn = new HopeButton
            {
                Text = title,
                Location = new Point(x, y),
                Size = new Size(126, 36),
                PrimaryColor = AppTheme.SidebarHover,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };
            btn.Click += (s, e) =>
            {
                _txtEmail.Text = email;
                _txtPassword.Text = "123456";
                _lblError.Text = "";
            };
            return btn;
        }
#endif

        private void Input_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                BtnLogin_Click(sender, EventArgs.Empty);
            }
        }

        private async void BtnLogin_Click(object? sender, EventArgs e)
        {
            _lblError.Text = "";
            _btnLogin.Enabled = false;
            _btnLogin.Text = "Kontrol ediliyor...";

            try
            {
                var result = await _authService.LoginAsync(_txtEmail.Text.Trim(), _txtPassword.Text);
                if (!result.Success || result.User == null)
                {
                    _lblError.Text = "E-posta adresi veya parola hatalı.";
                    return;
                }

                AuthenticatedUser = result.User;
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                _lblError.Text = $"Giriş hatası: {ex.Message}";
            }
            finally
            {
                _btnLogin.Enabled = true;
                _btnLogin.Text = "Giriş Yap";
            }
        }
    }
}