using OgrenciTakip.Business.Services;

namespace OgrenciTakip.UI;

public sealed record AnnouncementDisplayRow(
    int Id,
    DateTime CreatedAt,
    string Audience,
    string Title,
    string Content);

public class FrmAnnouncements : Form
{
    private readonly IPlannerService _planner;
    private readonly UserSession _session;

    private readonly DataGridView _gridAnn = new();
    private readonly ComboBox _cmbAudience = new();
    private readonly TextBox _txtAnnTitle = new();
    private readonly TextBox _txtAnnContent = new();

    public FrmAnnouncements(IPlannerService planner, UserSession session)
    {
        _planner = planner;
        _session = session;
        Text = "Duyurular";
        BackColor = UiTheme.PageBg;

        bool canPublish = _session.IsAdmin || _session.IsCoach;
        var header = new Panel { Dock = DockStyle.Top, Height = canPublish ? 172 : 44 };

        var lblHeader = new Label { Text = "📢 Sistem Duyuruları", Location = new Point(12, 12), AutoSize = true };
        lblHeader.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        lblHeader.ForeColor = UiTheme.NavyDark;
        header.Controls.Add(lblHeader);

        if (canPublish)
        {
            var lblAud = new Label { Text = "Kime Hitaben:", Location = new Point(12, 46), AutoSize = true };
            _cmbAudience.SetBounds(115, 42, 185, 26);
            _cmbAudience.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbAudience.Items.AddRange(new object[] { "Herkes", "Sadece Öğrenciler", "Sadece Koçlar" });
            _cmbAudience.SelectedIndex = 0;

            var lblTitle = new Label { Text = "Başlık:", Location = new Point(314, 46), AutoSize = true };
            _txtAnnTitle.SetBounds(366, 42, 300, 26);
            UiTheme.StyleInput(_txtAnnTitle, UiTheme.BorderSoft, Color.White);

            var lblBody = new Label { Text = "Duyuru İçeriği:", Location = new Point(12, 78), AutoSize = true };
            _txtAnnContent.SetBounds(115, 76, 551, 52);
            _txtAnnContent.Multiline = true;
            _txtAnnContent.ScrollBars = ScrollBars.Vertical;

            var btnPublish = new Button { Text = "📢 Duyuru Yayınla" };
            btnPublish.SetBounds(516, 134, 150, 28);
            UiTheme.StyleFlatButton(btnPublish, UiTheme.OrangeAccent, Color.White, new Font("Segoe UI", 9f, FontStyle.Bold));
            btnPublish.Click += (_, _) => PublishAnnouncement();

            header.Controls.AddRange(new Control[]
            {
                lblAud, _cmbAudience, lblTitle, _txtAnnTitle, lblBody, _txtAnnContent, btnPublish
            });
        }

        _gridAnn.Dock = DockStyle.Fill;
        _gridAnn.AutoGenerateColumns = false;
        UiTheme.StyleGrid(_gridAnn);
        _gridAnn.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        _gridAnn.DefaultCellStyle.WrapMode = DataGridViewTriState.True;

        AddColumn(nameof(AnnouncementDisplayRow.CreatedAt), "Tarih", 15);
        _gridAnn.Columns[0].DefaultCellStyle.Format = "dd.MM.yyyy";
        AddColumn(nameof(AnnouncementDisplayRow.Audience), "Hedef Kitle", 18);
        AddColumn(nameof(AnnouncementDisplayRow.Title), "Başlık", 22);
        AddColumn(nameof(AnnouncementDisplayRow.Content), "İçerik (Tam Metin)", 45);

        Controls.Add(_gridAnn);
        Controls.Add(header);
        Load += (_, _) => LoadAnnouncements();
    }

    private void AddColumn(string property, string header, int weight)
    {
        _gridAnn.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = property,
            HeaderText = header,
            FillWeight = weight
        });
    }

    private void PublishAnnouncement()
    {
        string audience = _cmbAudience.Text;
        string rawTitle = (_txtAnnTitle.Text ?? string.Empty).Trim();
        if (rawTitle.Length < 2)
        {
            MessageBox.Show("Lütfen duyuru başlığı girin.");
            return;
        }

        string taggedTitle = $"[{audience}] {rawTitle}";
        var res = _planner.AddAnnouncement(_session, taggedTitle, _txtAnnContent.Text);
        if (!res.Success)
        {
            MessageBox.Show(res.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        _txtAnnTitle.Text = _txtAnnContent.Text = string.Empty;
        LoadAnnouncements();
    }

    private void LoadAnnouncements()
    {
        var raw = _planner.GetAnnouncements();
        var list = new List<AnnouncementDisplayRow>();

        foreach (var a in raw)
        {
            string audience = "Herkes";
            string cleanTitle = a.Title ?? string.Empty;

            if (cleanTitle.StartsWith("[") && cleanTitle.Contains("] "))
            {
                int end = cleanTitle.IndexOf("] ", StringComparison.Ordinal);
                audience = cleanTitle.Substring(1, end - 1);
                cleanTitle = cleanTitle.Substring(end + 2);
            }

            if (_session.IsStudent && audience == "Sadece Koçlar") continue;
            if (_session.IsCoach && audience == "Sadece Öğrenciler") continue;

            list.Add(new AnnouncementDisplayRow(a.Id, a.CreatedAt, audience, cleanTitle, a.Content));
        }

        _gridAnn.DataSource = list;
    }
}
