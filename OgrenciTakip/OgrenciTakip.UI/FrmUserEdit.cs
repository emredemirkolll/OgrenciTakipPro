using OgrenciTakip.Business.Services;
using OgrenciTakip.Data.Entities;

namespace OgrenciTakip.UI;

public class FrmUserEdit : Form
{
    private static readonly UserRole[] Roles = { UserRole.Student, UserRole.Coach, UserRole.Admin };

    private readonly IAuthService _auth;
    private readonly TextBox _txtName = new();
    private readonly TextBox _txtEmail = new();
    private readonly TextBox _txtPassword = new();
    private readonly ComboBox _cmbRole = new();

    public FrmUserEdit(IAuthService auth)
    {
        _auth = auth;

        Text = "Yeni Kullanıcı";
        ClientSize = new Size(340, 350);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var lblName = new Label { AutoSize = true, Text = "Ad Soyad", Location = new Point(20, 15) };
        _txtName.SetBounds(20, 36, 300, 24);

        var lblEmail = new Label { AutoSize = true, Text = "E-posta", Location = new Point(20, 75) };
        _txtEmail.SetBounds(20, 96, 300, 24);

        var lblPassword = new Label { AutoSize = true, Text = "Parola (en az 8 karakter, harf ve rakam)", Location = new Point(20, 135) };
        _txtPassword.SetBounds(20, 156, 300, 24);
        _txtPassword.UseSystemPasswordChar = true;

        var lblRole = new Label { AutoSize = true, Text = "Rol", Location = new Point(20, 195) };
        _cmbRole.Items.AddRange(Roles.Select(RoleText.Of).ToArray());
        _cmbRole.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbRole.SelectedIndex = 0;
        _cmbRole.SetBounds(20, 216, 300, 24);

        var lblInfo = new Label { AutoSize = true,
            Text = "Öğrenci numarası otomatik atanır (örn. 20260001).",
            Location = new Point(20, 252)
        };

        var btnSave = new Button { Text = "Kaydet" };
        btnSave.SetBounds(20, 290, 145, 38);
        btnSave.Click += OnSaveClick;

        var btnCancel = new Button { Text = "Vazgeç" };
        btnCancel.SetBounds(175, 290, 145, 38);
        btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

        Controls.AddRange(new Control[]
        {
            lblName, _txtName, lblEmail, _txtEmail, lblPassword, _txtPassword,
            lblRole, _cmbRole, lblInfo, btnSave, btnCancel
        });
    }

    private void OnSaveClick(object? sender, EventArgs e)
    {
        var role = Roles[_cmbRole.SelectedIndex];
        var result = _auth.Register(_txtName.Text, _txtEmail.Text, _txtPassword.Text, role);

        if (!result.Success)
        {
            MessageBox.Show(result.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        MessageBox.Show(result.Message, "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        DialogResult = DialogResult.OK;
        Close();
    }
}
