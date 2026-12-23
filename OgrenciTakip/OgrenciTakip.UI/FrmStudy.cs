using OgrenciTakip.Business.Services;

namespace OgrenciTakip.UI;

public class FrmStudy : Form
{
    private readonly ICatalogService _catalog;
    private readonly IStudyService _study;
    private readonly UserSession _session;

    private readonly ComboBox _cmbTopic = new();
    private readonly DateTimePicker _dtDate = new();
    private readonly NumericUpDown _spnMinutes = new();
    private readonly NumericUpDown _spnQuestions = new();
    private readonly TextBox _txtNote = new();
    private readonly DataGridView _grid = new();

    public FrmStudy(ICatalogService catalog, IStudyService study, UserSession session)
    {
        _catalog = catalog;
        _study = study;
        _session = session;
        Text = "Günlük Soru Takibi";

        var top = new Panel { Dock = DockStyle.Top, Height = 104 };

        var lblTopic = new Label { AutoSize = true, Text = "Konu", Location = new Point(14, 10) };
        _cmbTopic.SetBounds(14, 30, 260, 26);
        _cmbTopic.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbTopic.Items.AddRange(_catalog.GetTopics().ToArray());
        if (_cmbTopic.Items.Count > 0) _cmbTopic.SelectedIndex = 0;

        var lblDate = new Label { AutoSize = true, Text = "Tarih", Location = new Point(284, 10) };
        _dtDate.SetBounds(284, 30, 120, 26);
        _dtDate.Format = DateTimePickerFormat.Short;
        _dtDate.Value = DateTime.Today;

        var lblMin = new Label { AutoSize = true, Text = "Süre (dk)", Location = new Point(414, 10) };
        _spnMinutes.SetBounds(414, 30, 95, 26);
        _spnMinutes.DecimalPlaces = 0;
        _spnMinutes.Minimum = 0;
        _spnMinutes.Maximum = 1440;
        _spnMinutes.Value = 45;

        var lblQ = new Label { AutoSize = true, Text = "Çözülen Soru", Location = new Point(519, 10) };
        _spnQuestions.SetBounds(519, 30, 105, 26);
        _spnQuestions.DecimalPlaces = 0;
        _spnQuestions.Minimum = 0;
        _spnQuestions.Maximum = 2000;
        _spnQuestions.Value = 25;

        var lblNote = new Label { AutoSize = true, Text = "Not", Location = new Point(634, 10) };
        _txtNote.SetBounds(634, 30, 230, 26);
        _txtNote.PlaceholderText = "Kaynak veya kısa not...";
        UiTheme.StyleInput(_txtNote, UiTheme.BorderSoft, Color.White);

        var btnAdd = new Button { Text = "+ Kaydet" };
        btnAdd.SetBounds(352, 66, 110, 28);
        UiTheme.StyleFlatButton(btnAdd, UiTheme.OrangeAccent, Color.White, new Font("Segoe UI", 9.5f, FontStyle.Bold));
        btnAdd.Click += (_, _) => AddEntry();

        var btnEdit = new Button { Text = "Seçili Kaydı Düzenle" };
        btnEdit.SetBounds(14, 66, 175, 28);
        UiTheme.StyleFlatButton(btnEdit, Color.FromArgb(70, 110, 235), Color.White, new Font("Segoe UI", 9f, FontStyle.Bold));
        btnEdit.Click += (_, _) => EditSelected();

        var btnDelete = new Button { Text = "Seçili Kaydı Sil" };
        btnDelete.SetBounds(198, 66, 145, 28);
        UiTheme.StyleFlatButton(btnDelete, UiTheme.LogoutRed, Color.White, new Font("Segoe UI", 9f, FontStyle.Bold));
        btnDelete.Click += (_, _) => DeleteSelected();

        top.Controls.AddRange(new Control[]
        {
            lblTopic, _cmbTopic, lblDate, _dtDate, lblMin, _spnMinutes,
            lblQ, _spnQuestions, lblNote, _txtNote, btnAdd, btnEdit, btnDelete
        });

        _grid.Dock = DockStyle.Fill;
        UiTheme.StyleGrid(_grid);
        UiTheme.AddColumn(_grid, nameof(StudyLogItem.StudyDate), "Tarih", "dd.MM.yyyy");
        UiTheme.AddColumn(_grid, nameof(StudyLogItem.Course), "Ders");
        UiTheme.AddColumn(_grid, nameof(StudyLogItem.Topic), "Konu");
        UiTheme.AddColumn(_grid, nameof(StudyLogItem.Minutes), "Süre (dk)");
        UiTheme.AddColumn(_grid, nameof(StudyLogItem.QuestionsSolved), "Çözülen Soru");
        UiTheme.AddColumn(_grid, nameof(StudyLogItem.Note), "Not");

        Controls.Add(_grid);
        Controls.Add(top);
        Load += (_, _) => LoadLogs();
    }

    private void LoadLogs() => _grid.DataSource = _study.GetMyLogs(_session.Id).ToList();

    private void AddEntry()
    {
        if (_cmbTopic.SelectedItem is not TopicListItem topic)
        {
            MessageBox.Show("Lütfen bir konu seçin.");
            return;
        }
        var res = _study.AddLog(_session.Id, topic.Id, _dtDate.Value,
            (int)_spnMinutes.Value, (int)_spnQuestions.Value, _txtNote.Text);
        if (!res.Success)
        {
            MessageBox.Show(res.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        _txtNote.Text = string.Empty;
        LoadLogs();
    }

    private void EditSelected()
    {
        if (_grid.CurrentRow?.DataBoundItem is not StudyLogItem item)
        {
            MessageBox.Show("Önce listeden bir kayıt seçin.");
            return;
        }

        string? minText = Ask("Kaydı Düzenle", "Yeni süre (dakika):", item.Minutes.ToString());
        if (minText is null || !int.TryParse(minText.Trim(), out int newMin)) return;

        string? qText = Ask("Kaydı Düzenle", "Yeni çözülen soru sayısı:", item.QuestionsSolved.ToString());
        if (qText is null || !int.TryParse(qText.Trim(), out int newQ)) return;

        string? newNote = Ask("Kaydı Düzenle", "Not:", item.Note) ?? item.Note;

        var res = _study.UpdateLog(_session.Id, item.Id, newMin, newQ, newNote);
        if (!res.Success)
            MessageBox.Show(res.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        else
            LoadLogs();
    }

    private string? Ask(string title, string prompt, string current)
    {
        using var dialog = new FrmInput(title, prompt, current);
        return dialog.ShowDialog(this) == DialogResult.OK ? dialog.Value : null;
    }

    private void DeleteSelected()
    {
        if (_grid.CurrentRow?.DataBoundItem is not StudyLogItem item)
        {
            MessageBox.Show("Önce listeden bir kayıt seçin.");
            return;
        }
        if (MessageBox.Show($"{item.StudyDate:dd.MM.yyyy} tarihli {item.Topic} kaydını silmek istiyor musunuz?",
            "Silme Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        var res = _study.DeleteLog(_session.Id, item.Id);
        if (!res.Success)
            MessageBox.Show(res.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        else
            LoadLogs();
    }
}
