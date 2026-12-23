using OgrenciTakip.Business.Services;

namespace OgrenciTakip.UI;

public class FrmPlanner : Form
{
    private readonly IPlannerService _planner;
    private readonly ICatalogService _catalog;
    private readonly IStudentService _students;
    private readonly UserSession _session;

    private readonly ComboBox _cmbStudent = new();
    private readonly ComboBox _cmbCourse = new();
    private readonly TextBox _txtTitle = new();
    private readonly DateTimePicker _dtDue = new();
    private readonly NumericUpDown _spnMin = new();
    private readonly DataGridView _grid = new();

    public FrmPlanner(IPlannerService planner, ICatalogService catalog, IStudentService students, UserSession session)
    {
        _planner = planner;
        _catalog = catalog;
        _students = students;
        _session = session;

        Text = session.IsStudent ? "Programım ve Görevlerim" : "Öğrenci Programı ve Ödev Atama";
        ClientSize = new Size(1060, 620);

        var pnlTop = new Panel { Dock = DockStyle.Top, Height = 105 };
        int x = 16;

        if (!session.IsStudent)
        {
            var lblSt = new Label { AutoSize = true, Text = "Öğrenci Seç", Location = new Point(x, 12) };
            _cmbStudent.SetBounds(x, 32, 185, 24);
            _cmbStudent.DropDownStyle = ComboBoxStyle.DropDownList;
            var list = _students.GetStudents(session);
            foreach (var s in list)
                _cmbStudent.Items.Add(new StudentChoice(s.StudentProfileId, $"{s.FullName} ({s.StudentNumber})"));
            if (_cmbStudent.Items.Count > 0) _cmbStudent.SelectedIndex = 0;
            pnlTop.Controls.AddRange(new Control[] { lblSt, _cmbStudent });
            x += 195;
        }

        var lblCourse = new Label { AutoSize = true, Text = "Ders", Location = new Point(x, 12) };
        _cmbCourse.SetBounds(x, 32, 125, 24);
        _cmbCourse.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbCourse.Items.Add("Genel");
        foreach (var c in _catalog.GetCourses())
            _cmbCourse.Items.Add(c.Name);
        _cmbCourse.SelectedIndex = 0;
        x += 135;

        var lblTitle = new Label { AutoSize = true, Text = "Görev / Ödev Açıklaması", Location = new Point(x, 12) };
        _txtTitle.SetBounds(x, 32, session.IsStudent ? 360 : 225, 24);
        x += (session.IsStudent ? 370 : 235);

        var lblDate = new Label { AutoSize = true, Text = "Hedef Tarih", Location = new Point(x, 12) };
        _dtDue.SetBounds(x, 32, 108, 24);
        _dtDue.Format = DateTimePickerFormat.Short;
        _dtDue.Value = DateTime.Today;
        x += 116;

        var lblMin = new Label { AutoSize = true, Text = "Süre (dk)", Location = new Point(x, 12) };
        _spnMin.SetBounds(x, 32, 70, 24);
        _spnMin.DecimalPlaces = 0;
        _spnMin.Minimum = 5;
        _spnMin.Maximum = 600;
        _spnMin.Value = 45;
        x += 80;

        var btnAdd = new Button { Text = session.IsStudent ? "+ Görev Ekle" : "+ Ödev Ata" };
        btnAdd.SetBounds(x, 26, 124, 34);
        btnAdd.Cursor = Cursors.Hand;
        UiTheme.StyleFlatButton(btnAdd, UiTheme.OrangeAccent, Color.White, new Font("Segoe UI", 9.5f, FontStyle.Bold));
        btnAdd.Click += (_, _) => AddTask();
        x += 132;

        if (!session.IsStudent)
        {
            var btnDelete = new Button { Text = "🗑️ Görevi Sil" };
            btnDelete.SetBounds(x - 132, 66, 124, 34);
            btnDelete.Cursor = Cursors.Hand;
            UiTheme.StyleFlatButton(btnDelete, UiTheme.LogoutRed, Color.White, new Font("Segoe UI", 9.5f, FontStyle.Bold));
            btnDelete.Click += (_, _) => DeleteSelectedTask();
            pnlTop.Controls.Add(btnDelete);
        }

        var lblHint = new Label { AutoSize = true,
            Text = session.IsStudent
                ? "İpucu: Bir görevi tamamladığınızda tablodaki 'Tamamlandı' kutucuğuna tıklayabilirsiniz."
                : "İpucu: Atanan bir görevi kaldırmak için satır sonundaki (×) simgesine veya 'Görevi Sil' butonuna basabilirsiniz.",
            Location = new Point(16, 72)
        };
        lblHint.ForeColor = UiTheme.TextMuted;

        pnlTop.Controls.AddRange(new Control[]
        {
            lblCourse, _cmbCourse, lblTitle, _txtTitle, lblDate, _dtDue, lblMin, _spnMin, btnAdd, lblHint
        });

        _grid.Dock = DockStyle.Fill;
        UiTheme.StyleGrid(_grid);

        if (!session.IsStudent)
            UiTheme.AddColumn(_grid, nameof(TaskItem.StudentName), "Öğrenci");

        var colDone = UiTheme.AddCheckColumn(_grid, nameof(TaskItem.IsCompleted), "Tamamlandı");
        UiTheme.AddColumn(_grid, nameof(TaskItem.DueDate), "Tarih", "dd.MM.yyyy");
        UiTheme.AddColumn(_grid, nameof(TaskItem.CourseName), "Ders");
        UiTheme.AddColumn(_grid, nameof(TaskItem.Title), "Görev / Ödev");
        UiTheme.AddColumn(_grid, nameof(TaskItem.TargetMinutes), "Hedef (dk)");
        UiTheme.AddColumn(_grid, nameof(TaskItem.Source), "Kaynak");

        // Yalnızca "Tamamlandı" kutusu değiştirilebilir.
        _grid.ReadOnly = false;
        foreach (DataGridViewColumn col in _grid.Columns)
            col.ReadOnly = col != colDone;
        _grid.CurrentCellDirtyStateChanged += (_, _) =>
        {
            if (_grid.IsCurrentCellDirty) _grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
        };
        _grid.CellValueChanged += (_, e) =>
        {
            if (e.RowIndex < 0 || _grid.Rows[e.RowIndex].DataBoundItem is not TaskItem item) return;
            _planner.ToggleTask(_session, item.Id, item.IsCompleted);
            BeginInvoke(new Action(LoadData));
        };

        if (!session.IsStudent)
            UiTheme.AddIconColumn(_grid, "✖", UiTheme.LogoutRed, DeleteSelectedTask);

        Controls.Add(_grid);
        Controls.Add(pnlTop);
        Load += (_, _) => LoadData();
    }

    private void LoadData() => _grid.DataSource = _planner.GetTasks(_session).ToList();

    private void AddTask()
    {
        int? targetId = (_cmbStudent.SelectedItem as StudentChoice)?.ProfileId;
        var res = _planner.AddTask(_session, targetId, _txtTitle.Text, _cmbCourse.Text, _dtDue.Value, (int)_spnMin.Value);
        if (!res.Success)
        {
            MessageBox.Show(res.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        _txtTitle.Text = string.Empty;
        LoadData();
    }

    private void DeleteSelectedTask()
    {
        if (_grid.CurrentRow?.DataBoundItem is not TaskItem item)
        {
            MessageBox.Show("Önce listeden silinecek bir görev seçin.");
            return;
        }

        if (MessageBox.Show($"'{item.Title}' görevini silmek istediğinize emin misiniz?", "Görevi Sil",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        try
        {
            var res = _planner.DeleteTask(_session, item.Id);
            if (!res.Success)
                MessageBox.Show(res.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            else
                LoadData();
        }
        catch (UnauthorizedAccessException ex)
        {
            MessageBox.Show(ex.Message, "Yetki", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private sealed record StudentChoice(int ProfileId, string Label)
    {
        public override string ToString() => Label;
    }
}
