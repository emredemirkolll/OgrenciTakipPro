using OgrenciTakip.Business.Services;

namespace OgrenciTakip.UI;

public class FrmCoaching : Form
{
    private readonly IPlannerService _planner;
    private readonly IStudentService _students;
    private readonly UserSession _session;

    private readonly DataGridView _gridNotes = new();
    private readonly ComboBox _cmbStudent = new();
    private readonly TextBox _txtSummary = new();
    private readonly TextBox _txtNextGoal = new();

    public FrmCoaching(IPlannerService planner, IStudentService students, UserSession session)
    {
        _planner = planner;
        _students = students;
        _session = session;
        Text = "Koçluk";
        BackColor = UiTheme.PageBg;

        var header = new Panel { Dock = DockStyle.Top, Height = _session.IsStudent ? 44 : 134 };
        var lblHeader = new Label { AutoSize = true, Text = "💬 Koçluk Görüşme Notları", Location = new Point(12, 12) };
        lblHeader.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        lblHeader.ForeColor = UiTheme.NavyDark;
        header.Controls.Add(lblHeader);

        if (!_session.IsStudent)
        {
            var lblSt = new Label { AutoSize = true, Text = "Öğrenci:", Location = new Point(12, 46) };
            _cmbStudent.SetBounds(115, 42, 240, 26);
            _cmbStudent.DropDownStyle = ComboBoxStyle.DropDownList;
            foreach (var s in _students.GetStudents(_session))
                _cmbStudent.Items.Add(new StudentChoice(s.StudentProfileId, s.FullName));
            if (_cmbStudent.Items.Count > 0) _cmbStudent.SelectedIndex = 0;

            var lblSum = new Label { AutoSize = true, Text = "Görüşme Özeti:", Location = new Point(12, 76) };
            _txtSummary.SetBounds(115, 72, 520, 24);
            UiTheme.StyleInput(_txtSummary, UiTheme.BorderSoft, Color.White);

            var lblGoal = new Label { AutoSize = true, Text = "Sonraki Hedef:", Location = new Point(12, 104) };
            _txtNextGoal.SetBounds(115, 100, 390, 24);
            UiTheme.StyleInput(_txtNextGoal, UiTheme.BorderSoft, Color.White);

            var btnAddNote = new Button { Text = "+ Not Ekle" };
            btnAddNote.SetBounds(515, 98, 120, 28);
            UiTheme.StyleFlatButton(btnAddNote, UiTheme.NavySoft, Color.White, new Font("Segoe UI", 9f, FontStyle.Bold));
            btnAddNote.Click += (_, _) => AddCoachingNote();

            header.Controls.AddRange(new Control[]
            {
                lblSt, _cmbStudent, lblSum, _txtSummary, lblGoal, _txtNextGoal, btnAddNote
            });
        }

        _gridNotes.Dock = DockStyle.Fill;
        UiTheme.StyleGrid(_gridNotes);
        _gridNotes.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        _gridNotes.DefaultCellStyle.WrapMode = DataGridViewTriState.True;

        UiTheme.AddColumn(_gridNotes, nameof(CoachingNoteItem.MeetingDate), "Tarih", "dd.MM.yyyy");
        if (_session.IsStudent)
            UiTheme.AddColumn(_gridNotes, nameof(CoachingNoteItem.CoachName), "Koç");
        else
            UiTheme.AddColumn(_gridNotes, nameof(CoachingNoteItem.StudentName), "Öğrenci");
        UiTheme.AddColumn(_gridNotes, nameof(CoachingNoteItem.Summary), "Görüşme Özeti");
        UiTheme.AddColumn(_gridNotes, nameof(CoachingNoteItem.NextGoal), "Sonraki Hedef");

        Controls.Add(_gridNotes);
        Controls.Add(header);
        Load += (_, _) => LoadNotes();
    }

    private void LoadNotes()
    {
        _gridNotes.DataSource = _planner.GetCoachingNotes(_session).ToList();
    }

    private void AddCoachingNote()
    {
        if (_cmbStudent.SelectedItem is not StudentChoice st)
        {
            MessageBox.Show("Lütfen bir öğrenci seçin.");
            return;
        }
        var res = _planner.AddCoachingNote(_session, st.ProfileId, DateTime.Today, _txtSummary.Text, _txtNextGoal.Text);
        if (!res.Success)
        {
            MessageBox.Show(res.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        _txtSummary.Text = _txtNextGoal.Text = string.Empty;
        LoadNotes();
    }

    private sealed record StudentChoice(int ProfileId, string FullName)
    {
        public override string ToString() => FullName;
    }
}
