using OgrenciTakip.Business.Services;

namespace OgrenciTakip.UI;

public class FrmCoaches : Form
{
    private readonly IStudentService _students;
    private readonly UserSession _session;
    private readonly DataGridView _grid = new();

    public FrmCoaches(IStudentService students, UserSession session)
    {
        _students = students;
        _session = session;

        Text = "Koçlar";
        BackColor = UiTheme.PageBg;

        var topBar = new Panel { Dock = DockStyle.Top, Height = 48, BackColor = UiTheme.PageBg };

        var lblHint = new Label { AutoSize = true,
            Text = "Koç detay kartını açmak için satır sonundaki (i) simgesine tıklayın.",
            Location = new Point(6, 15)
        };
        lblHint.ForeColor = UiTheme.TextMuted;

        var btnRefresh = new CircularRefreshButton
        {
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(topBar.Width - 40, 7)
        };
        btnRefresh.Click += (_, _) => LoadData();

        topBar.Controls.AddRange(new Control[] { lblHint, btnRefresh });

        var gridHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(4), BackColor = UiTheme.PageBg };
        _grid.Dock = DockStyle.Fill;
        UiTheme.StyleGrid(_grid);
        UiTheme.AddColumn(_grid, nameof(CoachListItem.FullName), "Koç");
        UiTheme.AddColumn(_grid, nameof(CoachListItem.Email), "E-posta");
        UiTheme.AddCheckColumn(_grid, nameof(CoachListItem.IsActive), "Aktif");
        UiTheme.AddColumn(_grid, nameof(CoachListItem.StudentCount), "Öğrenci Sayısı");
        UiTheme.AddColumn(_grid, nameof(CoachListItem.Students), "Öğrenciler");
        UiTheme.AddInfoColumn(_grid, OpenCoachDetail);

        gridHost.Controls.Add(_grid);
        Controls.Add(gridHost);
        Controls.Add(topBar);
        Load += (_, _) => LoadData();
    }

    private void LoadData() => _grid.DataSource = _students.GetCoaches(_session).ToList();

    private void OpenCoachDetail()
    {
        if (_grid.CurrentRow?.DataBoundItem is not CoachListItem coach) return;
        using var dialog = FrmUserDetail.ForCoach(coach);
        dialog.ShowDialog(this);
    }
}
