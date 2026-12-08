using Krypton.Toolkit;
using OgrenciTakip.Business.Services;
using OgrenciTakip.Data.Entities;
using ReaLTaiizor.Controls;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace OgrenciTakip.UI
{
    public partial class FrmLogin : KryptonForm
    {
        private readonly AuthService _authService;
        private MaterialTextBoxEdit _txtEmail = null!;
        private MaterialTextBoxEdit _txtPassword = null!;
        private HopeButton _btnLogin = null!;
        private Label _lblStatus = null!;

        public User? AuthenticatedUser { get; private set; }

        public FrmLogin(AuthService authService)
        {
            _authService = authService;
            BuildModernLoginUi();
        }

        private void BuildModernLoginUi()
        {
            this.Text = "Öğrenci Takip Pro - Giriş";
            this.Size = new Size(460, 460);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.PaletteMode = PaletteMode.Microsoft365White;
            this.BackColor = Color.FromArgb(245, 247, 250);

            var cardPanel = new KryptonPanel
            {
                Location = new Point(25, 20),
                Size = new Size(394, 385),
                PaletteMode = PaletteMode.Microsoft365White
            };

            var lblTitle = new Label
            {
                Text = "Öğrenci Takip Pro",
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                AutoSize = true,
                Location = new Point(24, 22)
            };

            var lblSubtitle = new Label
            {
                Text = "Koçluk ve Yapay Zekâ Destekli Sınav Hazırlık Sistemi",
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                ForeColor = Color.FromArgb(100, 116, 139),
                AutoSize = true,
                Location = new Point(26, 54)
            };

            _txtEmail = new MaterialTextBoxEdit
            {
                Location = new Point(26, 92),
                Size = new Size(342, 48),
                Hint = "E-posta Adresi (ör. koc@koclukpro.com)"
            };

            _txtPassword = new MaterialTextBoxEdit
            {
                Location = new Point(26, 152),
                Size = new Size(342, 48),
                Hint = "Parola",
                UseSystemPasswordChar = true
            };
            _txtPassword.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    BtnLogin_Click(s, EventArgs.Empty);
                }
            };

            _btnLogin = new HopeButton
            {
                Text = "Giriş Yap",
                Location = new Point(26, 218),
                Size = new Size(342, 42),
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                PrimaryColor = Color.FromArgb(37, 99, 235),
                HoverTextColor = Color.White
            };
            _btnLogin.Click += BtnLogin_Click;

            _lblStatus = new Label
            {
                Text = "Hızlı Test Girişi (Şifre: 123456):",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                ForeColor = Color.FromArgb(71, 85, 105),
                Location = new Point(26, 272),
                Size = new Size(342, 36)
            };

            var btnQuickAdmin = CreateQuickFillButton("Yönetici", "admin@koclukpro.com", new Point(26, 315));
            var btnQuickCoach = CreateQuickFillButton("Koç", "koc@koclukpro.com", new Point(143, 315));
            var btnQuickStudent = CreateQuickFillButton("Öğrenci", "ogrenci@koclukpro.com", new Point(260, 315));

            cardPanel.Controls.AddRange(new Control[]
            {
                lblTitle, lblSubtitle, _txtEmail, _txtPassword, _btnLogin, _lblStatus,
                btnQuickAdmin, btnQuickCoach, btnQuickStudent
            });

            this.Controls.Add(cardPanel);
        }

        private HopeButton CreateQuickFillButton(string title, string email, Point location)
        {
            var btn = new HopeButton
            {
                Text = title,
                Location = location,
                Size = new Size(108, 30),
                Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                PrimaryColor = Color.FromArgb(100, 116, 139)
            };
            btn.Click += (s, e) =>
            {
                _txtEmail.Text = email;
                _txtPassword.Text = "123456";
                _lblStatus.ForeColor = Color.FromArgb(37, 99, 235);
                _lblStatus.Text = $"{title} hesabı dolduruldu. Giriş Yap'a basabilirsin.";
            };
            return btn;
        }

        private async void BtnLogin_Click(object? sender, EventArgs e)
        {
            _btnLogin.Enabled = false;
            _lblStatus.ForeColor = Color.FromArgb(71, 85, 105);
            _lblStatus.Text = "Kimlik doğrulanıyor...";

            try
            {
                var result = await _authService.LoginAsync(_txtEmail.Text, _txtPassword.Text);
                if (!result.Success || result.User == null)
                {
                    _lblStatus.ForeColor = Color.Crimson;
                    _lblStatus.Text = result.ErrorMessage;
                    return;
                }

                AuthenticatedUser = result.User;
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                _lblStatus.ForeColor = Color.Crimson;
                _lblStatus.Text = $"Sistem hatası: {ex.Message}";
            }
            finally
            {
                _btnLogin.Enabled = true;
            }
        }
    }
}