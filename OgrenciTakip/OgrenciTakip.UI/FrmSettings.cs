using OgrenciTakip.Business.Services;

namespace OgrenciTakip.UI;

public class FrmSettings : Form
{
    private readonly IPlannerService _planner;
    private readonly IAuthService _auth;
    private readonly UserSession _session;

    private readonly TextBox _txtName = new();
    private readonly TextBox _txtCurrent = new();
    private readonly TextBox _txtNew = new();
    private readonly TextBox _txtRepeat = new();

    public FrmSettings(IPlannerService planner, IAuthService auth, UserSession session)
    {
        _planner = planner;
        _auth = auth;
        _session = session;

        Text = "Ayarlar";
        BackColor = UiTheme.PageBg;

        var cardProfile = new Panel { Location = new Point(24, 20), Size = new Size(640, 182) };
        cardProfile.BackColor = Color.White;

        var lblPHead = new Label { AutoSize = true, Text = "Profil Bilgileri", Location = new Point(20, 16) };
        lblPHead.Font = new Font("Segoe UI", 11.5f, FontStyle.Bold);
        lblPHead.ForeColor = UiTheme.Sidebar;

        var lblEmail = new Label { AutoSize = true, Text = $"E-posta: {session.Email}   |   Rol: {session.RoleName}", Location = new Point(20, 48) };
        lblEmail.ForeColor = Color.DimGray;

        var lblName = new Label { AutoSize = true, Text = "Ad Soyad", Location = new Point(20, 82) };
        _txtName.SetBounds(20, 104, 380, 26);
        _txtName.Text = session.FullName;
        _txtName.ReadOnly = !session.IsAdmin;

        if (session.IsAdmin)
        {
            var btnSaveName = new Button { Text = "Adı Güncelle" };
            btnSaveName.SetBounds(415, 102, 160, 30);
            UiTheme.StyleFlatButton(btnSaveName, UiTheme.OrangeAccent, Color.White, new Font("Segoe UI", 9f, FontStyle.Bold));
            btnSaveName.Click += (_, _) =>
            {
                var res = _planner.UpdateFullName(_session.Id, _txtName.Text);
                MessageBox.Show(res.Message, "Profil", MessageBoxButtons.OK,
                    res.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            };
            cardProfile.Controls.Add(btnSaveName);
        }
        else
        {
            var lblLock = new Label { AutoSize = true,
                Text = "ℹ️ Ad Soyad değişikliği yalnızca Sistem Yöneticisi tarafından yapılabilir.",
                Location = new Point(20, 140)
            };
            lblLock.ForeColor = UiTheme.TextMuted;
            cardProfile.Controls.Add(lblLock);
        }

        cardProfile.Controls.AddRange(new Control[] { lblPHead, lblEmail, lblName, _txtName });

        var cardPass = new Panel { Location = new Point(24, 218), Size = new Size(640, 255) };
        cardPass.BackColor = Color.White;

        var lblSHead = new Label { AutoSize = true, Text = "Şifre Değiştir", Location = new Point(20, 16) };
        lblSHead.Font = new Font("Segoe UI", 11.5f, FontStyle.Bold);
        lblSHead.ForeColor = UiTheme.Sidebar;

        var lblC = new Label { AutoSize = true, Text = "Mevcut Parola", Location = new Point(20, 54) };
        _txtCurrent.SetBounds(20, 74, 380, 24);
        _txtCurrent.UseSystemPasswordChar = true;

        var lblN = new Label { AutoSize = true, Text = "Yeni Parola (en az 8 karakter, harf ve rakam)", Location = new Point(20, 108) };
        _txtNew.SetBounds(20, 128, 380, 24);
        _txtNew.UseSystemPasswordChar = true;

        var lblR = new Label { AutoSize = true, Text = "Yeni Parola (Tekrar)", Location = new Point(20, 162) };
        _txtRepeat.SetBounds(20, 182, 380, 24);
        _txtRepeat.UseSystemPasswordChar = true;

        var btnPass = new Button { Text = "Şifreyi Güncelle" };
        btnPass.SetBounds(415, 180, 160, 30);
        UiTheme.StyleFlatButton(btnPass, UiTheme.Sidebar, Color.White, new Font("Segoe UI", 9f, FontStyle.Bold));
        btnPass.Click += (_, _) =>
        {
            if (_txtNew.Text != _txtRepeat.Text)
            {
                MessageBox.Show("Yeni parolalar aynı değil.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            var res = _auth.ChangePassword(_session.Id, _txtCurrent.Text, _txtNew.Text);
            MessageBox.Show(res.Message, "Güvenlik", MessageBoxButtons.OK,
                res.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            if (res.Success)
            {
                _txtCurrent.Text = string.Empty;
                _txtNew.Text = string.Empty;
                _txtRepeat.Text = string.Empty;
            }
        };

        cardPass.Controls.AddRange(new Control[] { lblSHead, lblC, _txtCurrent, lblN, _txtNew, lblR, _txtRepeat, btnPass });

        Controls.Add(cardProfile);
        Controls.Add(cardPass);
    }
}
