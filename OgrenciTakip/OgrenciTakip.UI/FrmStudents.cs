using OgrenciTakip.Business.Services;

namespace OgrenciTakip.UI;

public class FrmStudents : Form
{
    private readonly IStudentService _students;
    private readonly UserSession _session;
    private readonly DataGridView _gridStudents = new();
    private readonly DataGridView _gridLogs = new();
    private readonly Label _lblLogs = new();
    private List<StudyLogItem> _currentLogs = new();

    public FrmStudents(IStudentService students, UserSession session)
    {
        _students = students;
        _session = session;

        Text = session.IsAdmin ? "Öğrenciler" : "Öğrencilerim";
        BackColor = UiTheme.PageBg;

        var topBar = new Panel { Dock = DockStyle.Top, Height = 52, BackColor = UiTheme.PageBg };

        if (session.IsAdmin)
        {
            var btnAssign = new Button { Text = "+ Koç Ata" };
            btnAssign.SetBounds(4, 8, 122, 34);
            btnAssign.Cursor = Cursors.Hand;
            UiTheme.StyleFlatButton(btnAssign, UiTheme.NavySoft, Color.White, new Font("Segoe UI", 9f, FontStyle.Bold));
            btnAssign.Click += (_, _) => AssignCoach();

            var btnUnassign = new Button { Text = "Koç Atamasını Kaldır" };
            btnUnassign.SetBounds(136, 8, 176, 34);
            btnUnassign.Cursor = Cursors.Hand;
            UiTheme.StyleFlatButton(btnUnassign, UiTheme.OrangeAccent, Color.White, new Font("Segoe UI", 9f, FontStyle.Bold));
            btnUnassign.Click += (_, _) => UnassignCoach();

            var lblHint = new Label { AutoSize = true,
                Text = "Satır sonundaki (i) simgesine tıklayarak öğrenci kartını açabilirsiniz.",
                Location = new Point(326, 16)
            };
            lblHint.ForeColor = UiTheme.TextMuted;

            topBar.Controls.AddRange(new Control[] { btnAssign, btnUnassign, lblHint });
        }
        else
        {
            var lblInfo = new Label { AutoSize = true,
                Text = "Size atanmış öğrenciler listelenir. Detay kartı için satır sonundaki (i) simgesine tıklayın.",
                Location = new Point(6, 16)
            };
            lblInfo.ForeColor = UiTheme.TextMuted;
            topBar.Controls.Add(lblInfo);
        }

        var btnRefresh = new CircularRefreshButton
        {
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(topBar.Width - 40, 9)
        };
        btnRefresh.Click += (_, _) => LoadStudents();
        topBar.Controls.Add(btnRefresh);

        var pnlUpper = new Panel { Dock = DockStyle.Top, Height = 285, Padding = new Padding(4, 2, 4, 8), BackColor = UiTheme.PageBg };
        _gridStudents.Dock = DockStyle.Fill;
        UiTheme.StyleGrid(_gridStudents);
        UiTheme.AddColumn(_gridStudents, nameof(StudentListItem.FullName), "Ad Soyad");
        UiTheme.AddColumn(_gridStudents, nameof(StudentListItem.StudentNumber), "Öğrenci No");
        UiTheme.AddColumn(_gridStudents, nameof(StudentListItem.Email), "E-posta");
        UiTheme.AddColumn(_gridStudents, nameof(StudentListItem.Coaches), "Koç(lar)");
        UiTheme.AddColumn(_gridStudents, nameof(StudentListItem.TotalMinutes), "Süre (dk)");
        UiTheme.AddColumn(_gridStudents, nameof(StudentListItem.TotalQuestions), "Soru");
        UiTheme.AddColumn(_gridStudents, nameof(StudentListItem.LastStudyDate), "Son Çalışma", "dd.MM.yyyy");
        UiTheme.AddCheckColumn(_gridStudents, nameof(StudentListItem.IsActive), "Aktif");
        UiTheme.AddInfoColumn(_gridStudents, OpenStudentDetail);
        _gridStudents.SelectionChanged += (_, _) => LoadLogs();
        pnlUpper.Controls.Add(_gridStudents);

        var pnlMid = new Panel { Dock = DockStyle.Top, Height = 34, Padding = new Padding(4, 6, 4, 4), BackColor = UiTheme.PageBg };
        _lblLogs.Dock = DockStyle.Fill;
        _lblLogs.Text = "Bir öğrenci seçin.";
        _lblLogs.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        _lblLogs.ForeColor = UiTheme.NavyDark;
        pnlMid.Controls.Add(_lblLogs);

        var pnlLower = new Panel { Dock = DockStyle.Fill, Padding = new Padding(4, 2, 4, 4), BackColor = UiTheme.PageBg };
        _gridLogs.Dock = DockStyle.Fill;
        UiTheme.StyleGrid(_gridLogs);
        UiTheme.AddColumn(_gridLogs, nameof(StudyLogItem.StudyDate), "Tarih", "dd.MM.yyyy");
        UiTheme.AddColumn(_gridLogs, nameof(StudyLogItem.Course), "Ders");
        UiTheme.AddColumn(_gridLogs, nameof(StudyLogItem.Topic), "Konu");
        UiTheme.AddColumn(_gridLogs, nameof(StudyLogItem.Minutes), "Süre (dk)");
        UiTheme.AddColumn(_gridLogs, nameof(StudyLogItem.QuestionsSolved), "Soru");
        UiTheme.AddColumn(_gridLogs, nameof(StudyLogItem.Note), "Not");
        pnlLower.Controls.Add(_gridLogs);

        Controls.Add(pnlLower);
        Controls.Add(pnlMid);
        Controls.Add(pnlUpper);
        Controls.Add(topBar);

        Load += (_, _) => LoadStudents();
    }

    private void LoadStudents()
    {
        int? keepId = (_gridStudents.CurrentRow?.DataBoundItem as StudentListItem)?.StudentProfileId;
        var list = _students.GetStudents(_session).ToList();
        _gridStudents.DataSource = list;

        int index = keepId is null ? 0 : list.FindIndex(x => x.StudentProfileId == keepId);
        if (index >= 0 && list.Count > 0) _gridStudents.CurrentCell = _gridStudents.Rows[index].Cells[0];
        LoadLogs();
    }

    private void LoadLogs()
    {
        if (_gridStudents.CurrentRow?.DataBoundItem is StudentListItem student)
        {
            _lblLogs.Text = $"📘 {student.FullName} — Çalışma Kayıtları";
            _currentLogs = _students.GetStudentLogs(_session, student.StudentProfileId).ToList();
            _gridLogs.DataSource = _currentLogs;
        }
        else
        {
            _lblLogs.Text = "Bir öğrenci seçin.";
            _currentLogs = new List<StudyLogItem>();
            _gridLogs.DataSource = _currentLogs;
        }
    }

    private void OpenStudentDetail()
    {
        if (_gridStudents.CurrentRow?.DataBoundItem is not StudentListItem student) return;
        using var dialog = FrmUserDetail.ForStudent(student, _currentLogs.Count);
        dialog.ShowDialog(this);
    }

    private void AssignCoach()
    {
        if (_gridStudents.CurrentRow?.DataBoundItem is not StudentListItem student)
        {
            MessageBox.Show("Önce listeden bir öğrenci seçin.");
            return;
        }
        var coaches = _students.GetCoaches(_session, onlyActive: true);
        if (coaches.Count == 0)
        {
            MessageBox.Show("Aktif koç yok. Önce Kullanıcı Yönetimi'nden bir koç ekleyin.");
            return;
        }
        using var pick = new FrmPickCoach("Koç Ata", student.FullName + " için koç seçin:", coaches);
        if (pick.ShowDialog(this) != DialogResult.OK || pick.SelectedCoach is null) return;
        ShowIfFailed(_students.AssignCoach(_session, student.StudentProfileId, pick.SelectedCoach.UserId));
        LoadStudents();
    }

    private void UnassignCoach()
    {
        if (_gridStudents.CurrentRow?.DataBoundItem is not StudentListItem student)
        {
            MessageBox.Show("Önce listeden bir öğrenci seçin.");
            return;
        }
        var coaches = _students.GetCoaches(_session, assignedToStudentProfileId: student.StudentProfileId);
        if (coaches.Count == 0)
        {
            MessageBox.Show("Bu öğrenciye atanmış koç yok.");
            return;
        }
        using var pick = new FrmPickCoach("Atamayı Kaldır", student.FullName + " için kaldırılacak koçu seçin:", coaches);
        if (pick.ShowDialog(this) != DialogResult.OK || pick.SelectedCoach is null) return;
        ShowIfFailed(_students.UnassignCoach(_session, student.StudentProfileId, pick.SelectedCoach.UserId));
        LoadStudents();
    }

    private static void ShowIfFailed(OperationResult result)
    {
        if (!result.Success)
            MessageBox.Show(result.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}
