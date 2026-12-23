using OgrenciTakip.Business.Services;

namespace OgrenciTakip.UI;

// Koç listesinden birini seçtiren küçük pencere.
public class FrmPickCoach : Form
{
    private readonly ComboBox _cmb = new();

    public CoachListItem? SelectedCoach => _cmb.SelectedItem as CoachListItem;

    public FrmPickCoach(string title, string prompt, IReadOnlyList<CoachListItem> coaches)
    {
        Text = title;
        ClientSize = new Size(400, 150);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var lbl = new Label { AutoSize = true, Text = prompt, Location = new Point(20, 15) };
        _cmb.SetBounds(20, 38, 360, 24);
        _cmb.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmb.Items.AddRange(coaches.ToArray());
        if (coaches.Count > 0)
            _cmb.SelectedIndex = 0;

        var btnOk = new Button { Text = "Tamam" };
        btnOk.SetBounds(20, 90, 175, 38);
        btnOk.Click += (s, e) => { DialogResult = DialogResult.OK; Close(); };
        AcceptButton = btnOk;

        var btnCancel = new Button { Text = "Vazgeç" };
        btnCancel.SetBounds(205, 90, 175, 38);
        btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

        Controls.AddRange(new Control[] { lbl, _cmb, btnOk, btnCancel });
    }
}
