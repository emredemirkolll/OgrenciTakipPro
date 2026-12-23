
namespace OgrenciTakip.UI;

// Tek satırlık metin soran küçük pencere.
public class FrmInput : Form
{
    private readonly TextBox _txt = new();

    public string Value => _txt.Text.Trim();

    public FrmInput(string title, string prompt, string initial = "")
    {
        Text = title;
        ClientSize = new Size(340, 150);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var lbl = new Label { AutoSize = true, Text = prompt, Location = new Point(20, 15) };
        _txt.SetBounds(20, 38, 300, 24);
        _txt.Text = initial;

        var btnOk = new Button { Text = "Tamam" };
        btnOk.SetBounds(20, 90, 145, 38);
        btnOk.Click += (s, e) => { DialogResult = DialogResult.OK; Close(); };
        AcceptButton = btnOk;

        var btnCancel = new Button { Text = "Vazgeç" };
        btnCancel.SetBounds(175, 90, 145, 38);
        btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

        Controls.AddRange(new Control[] { lbl, _txt, btnOk, btnCancel });
    }
}
