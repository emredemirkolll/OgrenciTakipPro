using Krypton.Toolkit;
using OgrenciTakip.Business.Services;
using OgrenciTakip.Data.Entities;
using OgrenciTakip.UI.Theme;
using ReaLTaiizor.Controls;
using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Panel = System.Windows.Forms.Panel;

namespace OgrenciTakip.UI.Views
{
    public class UcProfileSettings : UserControl
    {
        private readonly ProfileService _profileService;
        private readonly User _currentUser;
        private readonly Action<string>? _onFullNameUpdated;

        private Label _lblAvatarInitials = null!;
        private Label _lblDisplayFullName = null!;
        private Label _lblRoleBadge = null!;
        private Label _lblExtraInfo = null!;

        private KryptonTextBox _txtFullName = null!;
        private KryptonTextBox _txtEmail = null!;
        private KryptonTextBox _txtCurrentPassword = null!;
        private KryptonTextBox _txtNewPassword = null!;
        private HopeButton _btnSaveProfile = null!;
        private Panel _pnlLockNotice = null!;
        private Label _lblStatus = null!;

        public UcProfileSettings(ProfileService profileService, User currentUser, Action<string>? onFullNameUpdated = null)
        {
            _profileService = profileService;
            _currentUser = currentUser;
            _onFullNameUpdated = onFullNameUpdated;

            this.Dock = DockStyle.Fill;
            this.BackColor = AppTheme.CanvasBg;

            BuildLayout();
            _ = LoadProfileAsync();
        }

        private void BuildLayout()
        {
            // SOL KART: KULLANICI KİMLİK & ROL ÖZETİ
            var pnlLeftWrap = new Panel
            {
                Dock = DockStyle.Left,
                Width = 340,
                Padding = new Padding(0, 0, 16, 0),
                BackColor = AppTheme.CanvasBg
            };

            var pnlIdentityCard = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(24)
            };
            AppTheme.ApplyCardStyle(pnlIdentityCard, radius: 14);

            // Baş harflerden oluşan yuvarlak görünümlü avatar kutusu
            var pnlAvatar = new Panel
            {
                Size = new Size(76, 76),
                Location = new Point(124, 28)
            };
            AppTheme.ApplyCardStyle(pnlAvatar, radius: 38, drawBorder: false);
            pnlAvatar.BackColor = AppTheme.PrimaryAccent;

            _lblAvatarInitials = new Label
            {
                Text = "ÖT",
                Font = new Font("Segoe UI", 22F, FontStyle.Bold),
                ForeColor = Color.White,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            };
            pnlAvatar.Controls.Add(_lblAvatarInitials);

            _lblDisplayFullName = new Label
            {
                Text = _currentUser.FullName,
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                Location = new Point(20, 118),
                Size = new Size(284, 28),
                TextAlign = ContentAlignment.MiddleCenter
            };

            _lblRoleBadge = new Label
            {
                Text = "Kullanıcı",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = AppTheme.IndigoAccent,
                BackColor = Color.FromArgb(238, 242, 255),
                Padding = new Padding(10, 4, 10, 4),
                Location = new Point(105, 152),
                AutoSize = true
            };

            var pnlDivider = new Panel
            {
                Location = new Point(24, 194),
                Size = new Size(276, 1),
                BackColor = AppTheme.CardBorder
            };

            _lblExtraInfo = new Label
            {
                Text = "Hesap detayları yükleniyor...",
                Font = new Font("Segoe UI", 9F),
                ForeColor = AppTheme.TextSecondary,
                Location = new Point(24, 212),
                Size = new Size(276, 170)
            };

            pnlIdentityCard.Controls.AddRange(new Control[]
            {
                pnlAvatar, _lblDisplayFullName, _lblRoleBadge, pnlDivider, _lblExtraInfo
            });
            pnlLeftWrap.Controls.Add(pnlIdentityCard);

            // SAĞ KART: HESAP BİLGİLERİ & GÜVENLİK FORMU
            var pnlFormCard = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(28)
            };
            AppTheme.ApplyCardStyle(pnlFormCard, radius: 14);

            var lblFormTitle = new Label
            {
                Text = "⚙️  Hesap Bilgileri ve Güvenlik",
                Font = new Font("Segoe UI", 12.5F, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                Location = new Point(28, 24),
                AutoSize = true
            };

            var lblFormSub = new Label
            {
                Text = "Kişisel kimlik bilgilerinizi ve oturum parolanızı buradan yönetebilirsiniz.",
                Font = new Font("Segoe UI", 9F),
                ForeColor = AppTheme.TextSecondary,
                Location = new Point(28, 52),
                AutoSize = true
            };

            // Öğrenciler için Kilit Bilgilendirme Kutusu
            _pnlLockNotice = new Panel
            {
                Location = new Point(28, 86),
                Size = new Size(520, 46),
                Visible = false
            };
            AppTheme.ApplyCardStyle(_pnlLockNotice, radius: 8, customBorder: AppTheme.WarningAccent);
            _pnlLockNotice.BackColor = Color.FromArgb(255, 251, 235);

            var lblLockMsg = new Label
            {
                Text = "🔒  Öğrenci hesaplarında Ad Soyad, E-posta ve Parola değişikliği kapalıdır.\n       Bilgi güncellemesi için eğitim koçunuz veya sistem yöneticiniz ile iletişime geçin.",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(146, 64, 14),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 10, 0)
            };
            _pnlLockNotice.Controls.Add(lblLockMsg);

            int y = 148;
            AddLabel(pnlFormCard, "Ad Soyad", ref y);
            _txtFullName = new KryptonTextBox
            {
                Location = new Point(28, y),
                Size = new Size(420, 30),
                Font = new Font("Segoe UI", 10F),
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            pnlFormCard.Controls.Add(_txtFullName);
            y += 42;

            AddLabel(pnlFormCard, "E-posta Adresi", ref y);
            _txtEmail = new KryptonTextBox
            {
                Location = new Point(28, y),
                Size = new Size(420, 30),
                Font = new Font("Segoe UI", 10F),
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            pnlFormCard.Controls.Add(_txtEmail);
            y += 44;

            AddLabel(pnlFormCard, "Mevcut Parola (Parola değiştirmek için doldurun)", ref y);
            _txtCurrentPassword = new KryptonTextBox
            {
                Location = new Point(28, y),
                Size = new Size(420, 30),
                Font = new Font("Segoe UI", 10F),
                UseSystemPasswordChar = true,
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            pnlFormCard.Controls.Add(_txtCurrentPassword);
            y += 42;

            AddLabel(pnlFormCard, "Yeni Parola (En az 6 karakter)", ref y);
            _txtNewPassword = new KryptonTextBox
            {
                Location = new Point(28, y),
                Size = new Size(420, 30),
                Font = new Font("Segoe UI", 10F),
                UseSystemPasswordChar = true,
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            pnlFormCard.Controls.Add(_txtNewPassword);
            y += 48;

            _btnSaveProfile = new HopeButton
            {
                Text = "Değişiklikleri Kaydet",
                Location = new Point(28, y),
                Size = new Size(220, 40),
                PrimaryColor = AppTheme.PrimaryAccent,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
            };
            _btnSaveProfile.Click += BtnSaveProfile_Click;
            pnlFormCard.Controls.Add(_btnSaveProfile);
            y += 48;

            _lblStatus = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Location = new Point(28, y),
                Size = new Size(500, 26)
            };
            pnlFormCard.Controls.Add(_lblStatus);

            pnlFormCard.Controls.AddRange(new Control[] { lblFormTitle, lblFormSub, _pnlLockNotice });

            this.Controls.Add(pnlFormCard);
            this.Controls.Add(pnlLeftWrap);
        }

        private static void AddLabel(Control parent, string text, ref int y)
        {
            parent.Controls.Add(new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = AppTheme.TextSecondary,
                Location = new Point(28, y),
                AutoSize = true
            });
            y += 20;
        }

        private async Task LoadProfileAsync()
        {
            var profile = await _profileService.GetProfileAsync(_currentUser.Id);
            if (profile == null) return;

            var parts = profile.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            _lblAvatarInitials.Text = parts.Length >= 2
                ? $"{parts[0][0]}{parts[^1][0]}".ToUpperInvariant()
                : (profile.FullName.Length >= 2 ? profile.FullName[..2].ToUpperInvariant() : "ÖT");

            _lblDisplayFullName.Text = profile.FullName;
            _lblRoleBadge.Text = profile.RoleTitle;

            _txtFullName.Text = profile.FullName;
            _txtEmail.Text = profile.Email;

            if (profile.Role == UserRole.Student)
            {
                _lblExtraInfo.Text =
                    $"• Kayıt Tarihi: {profile.RegisteredDateText}\n\n" +
                    $"• Hedef Sınav: {profile.ExamType}\n\n" +
                    $"• Sınıf / Düzey: {profile.GradeLevel}\n\n" +
                    $"• Atanan Koç: {profile.AssignedCoachName}";
            }
            else
            {
                _lblExtraInfo.Text =
                    $"• Kayıt Tarihi: {profile.RegisteredDateText}\n\n" +
                    $"• Yetki Düzeyi: {profile.RoleTitle}\n\n" +
                    $"• Durum: Aktif Hesap";
            }

            // Öğrenci için tüm düzenleme alanlarını ve kaydet butonunu kilitle
            bool canEdit = profile.CanEditIdentity;
            _pnlLockNotice.Visible = !canEdit;
            _txtFullName.ReadOnly = !canEdit;
            _txtEmail.ReadOnly = !canEdit;
            _txtCurrentPassword.Enabled = canEdit;
            _txtNewPassword.Enabled = canEdit;
            _btnSaveProfile.Visible = canEdit;
        }

        private async void BtnSaveProfile_Click(object? sender, EventArgs e)
        {
            _lblStatus.Text = "";
            var res = await _profileService.UpdateProfileAsync(
                _currentUser.Id,
                _txtFullName.Text,
                _txtEmail.Text,
                _txtCurrentPassword.Text,
                _txtNewPassword.Text);

            _lblStatus.ForeColor = res.Success ? AppTheme.SuccessAccent : AppTheme.DangerAccent;
            _lblStatus.Text = res.Message;

            if (res.Success)
            {
                _currentUser.FullName = _txtFullName.Text.Trim();
                _currentUser.Email = _txtEmail.Text.Trim();
                _txtCurrentPassword.Text = "";
                _txtNewPassword.Text = "";
                _onFullNameUpdated?.Invoke(_currentUser.FullName);
                await LoadProfileAsync();
            }
        }
    }
}