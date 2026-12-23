using ClosedXML.Excel;
using OgrenciTakip.Business.Scoring;
using OgrenciTakip.Business.Services;

namespace OgrenciTakip.UI;

public class FrmExams : Form
{
    private readonly IExamService _exams;
    private readonly UserSession _session;

    private readonly TextBox _txtName = new();
    private readonly ComboBox _cmbType = new();
    private readonly ComboBox _cmbField = new();
    private readonly DateTimePicker _dtDate = new();
    private readonly NumericUpDown _spnTotal = new();
    private readonly NumericUpDown _spnCorrect = new();
    private readonly NumericUpDown _spnWrong = new();
    private readonly TextBox _txtBlank = new();
    private readonly Label _lblPreview = new();
    private readonly Label _lblSummary = new();

    private readonly DataGridView _grid = new();

    public FrmExams(IExamService exams, UserSession session)
    {
        _exams = exams;
        _session = session;

        Text = session.IsStudent ? "Deneme Sınavlarım" : "Deneme Sonuçları ve Performans";
        ClientSize = new Size(1040, 640);

        Panel? pnlEntry = null;

        if (session.IsStudent)
        {
            pnlEntry = new Panel { Dock = DockStyle.Top, Height = 128 };

            var lblName = new Label { AutoSize = true, Text = "Deneme Adı", Location = new Point(14, 12) };
            _txtName.SetBounds(14, 32, 195, 24);

            var lblType = new Label { AutoSize = true, Text = "Sınav Türü", Location = new Point(217, 12) };
            _cmbType.SetBounds(217, 32, 95, 24);
            _cmbType.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbType.Items.AddRange(ExamScoringFactory.All.Select(s => s.ExamType).ToArray());
            _cmbType.SelectedIndex = 0;

            var lblField = new Label { AutoSize = true, Text = "Alan (AYT)", Location = new Point(320, 12) };
            _cmbField.SetBounds(320, 32, 120, 24);
            _cmbField.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbField.Items.AddRange(ExamScoringFactory.AytFields);
            _cmbField.SelectedIndex = 0;
            _cmbField.Enabled = false;

            var lblDate = new Label { AutoSize = true, Text = "Tarih", Location = new Point(448, 12) };
            _dtDate.SetBounds(448, 32, 105, 24);
            _dtDate.Format = DateTimePickerFormat.Short;
            _dtDate.Value = DateTime.Today;

            var lblTotal = new Label { AutoSize = true, Text = "Toplam", Location = new Point(561, 12) };
            SetupSpin(_spnTotal, 561, 32, 65, 120);

            var lblCorrect = new Label { AutoSize = true, Text = "Doğru", Location = new Point(634, 12) };
            SetupSpin(_spnCorrect, 634, 32, 65, 0);

            var lblWrong = new Label { AutoSize = true, Text = "Yanlış", Location = new Point(707, 12) };
            SetupSpin(_spnWrong, 707, 32, 65, 0);

            var lblBlank = new Label { AutoSize = true, Text = "Boş (Oto)", Location = new Point(780, 12) };
            _txtBlank.SetBounds(780, 32, 65, 24);
            _txtBlank.ReadOnly = true;
            _txtBlank.BackColor = Color.FromArgb(232, 236, 252);
            _txtBlank.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            _txtBlank.TextAlign = HorizontalAlignment.Center;

            var btnSave = new Button { Text = "Denemeyi Kaydet" };
            btnSave.SetBounds(790, 68, 150, 34);
            btnSave.FlatStyle = FlatStyle.Flat;
            btnSave.BackColor = Color.FromArgb(70, 110, 235);
            btnSave.ForeColor = Color.White;
            btnSave.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            btnSave.Click += (s, e) => SaveExam();

            _lblPreview.Location = new Point(14, 72);
            _lblPreview.AutoSize = true;
            _lblPreview.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);

            _cmbType.SelectedIndexChanged += (s, e) => OnExamTypeChanged();
            _spnTotal.ValueChanged += (s, e) => UpdatePreview();
            _spnCorrect.ValueChanged += (s, e) => UpdatePreview();
            _spnWrong.ValueChanged += (s, e) => UpdatePreview();

            pnlEntry.Controls.AddRange(new Control[]
            {
                lblName, _txtName, lblType, _cmbType, lblField, _cmbField, lblDate, _dtDate,
                lblTotal, _spnTotal, lblCorrect, _spnCorrect, lblWrong, _spnWrong,
                lblBlank, _txtBlank, btnSave, _lblPreview
            });

            OnExamTypeChanged();
        }

        // Araç çubuğu (Özet + Sil + Excel'e Aktar)
        var pnlTools = new Panel { Dock = DockStyle.Top, Height = 48 };

        _lblSummary.Location = new Point(16, 15);
        _lblSummary.AutoSize = true;
        _lblSummary.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        _lblSummary.ForeColor = Color.FromArgb(55, 62, 150);

        pnlTools.Width = 1040;
        var btnExcel = new Button { Text = "Excel'e Aktar (.xlsx)" };
        btnExcel.SetBounds(840, 8, 165, 32);
        btnExcel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnExcel.FlatStyle = FlatStyle.Flat;
            btnExcel.BackColor = Color.FromArgb(25, 150, 105);
        btnExcel.ForeColor = Color.White;
        btnExcel.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
        btnExcel.Click += (s, e) => ExportExcel();

        pnlTools.Controls.AddRange(new Control[] { _lblSummary, btnExcel });

        if (session.IsStudent || session.IsAdmin)
        {
            var btnDelete = new Button { Text = "Seçili Kaydı Sil" };
            btnDelete.SetBounds(695, 8, 135, 32);
            btnDelete.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnDelete.Click += (s, e) => DeleteSelected();
            pnlTools.Controls.Add(btnDelete);
        }

        // Grid
        _grid.Dock = DockStyle.Fill;
        UiTheme.StyleGrid(_grid);

        if (!session.IsStudent)
        {
            UiTheme.AddColumn(_grid, nameof(ExamResultItem.StudentName), "Öğrenci");
            UiTheme.AddColumn(_grid, nameof(ExamResultItem.StudentNumber), "Öğrenci No");
        }

        UiTheme.AddColumn(_grid, nameof(ExamResultItem.ExamDate), "Tarih", "dd.MM.yyyy");
        UiTheme.AddColumn(_grid, nameof(ExamResultItem.ExamName), "Deneme Adı");
        UiTheme.AddColumn(_grid, nameof(ExamResultItem.ExamType), "Tür");
        UiTheme.AddColumn(_grid, nameof(ExamResultItem.Field), "Alan");
        UiTheme.AddColumn(_grid, nameof(ExamResultItem.TotalQuestions), "Toplam");
        UiTheme.AddColumn(_grid, nameof(ExamResultItem.CorrectCount), "Doğru");
        UiTheme.AddColumn(_grid, nameof(ExamResultItem.WrongCount), "Yanlış");
        UiTheme.AddColumn(_grid, nameof(ExamResultItem.BlankCount), "Boş");
        UiTheme.AddColumn(_grid, nameof(ExamResultItem.NetScore), "Net", "n2");

        Controls.Add(_grid);
        Controls.Add(pnlTools);
        if (pnlEntry is not null)
            Controls.Add(pnlEntry);

        Load += (s, e) => LoadData();
    }

    private static void SetupSpin(NumericUpDown spn, int x, int y, int width, int initialValue)
    {
        spn.SetBounds(x, y, width, 24);
        spn.Minimum = 0;
        spn.Maximum = 300;
        spn.Value = initialValue;
    }

    private void OnExamTypeChanged()
    {
        var strategy = ExamScoringFactory.Resolve(_cmbType.Text);
        _cmbField.Enabled = strategy.RequiresField;

        if (strategy.FixedTotalQuestions.HasValue)
        {
            _spnTotal.Value = strategy.FixedTotalQuestions.Value;
            _spnTotal.Enabled = false;
        }
        else
        {
            _spnTotal.Enabled = true;
            if (_spnTotal.Value == 0) _spnTotal.Value = 40;
        }

        UpdatePreview();
    }

    private void UpdatePreview()
    {
        var strategy = ExamScoringFactory.Resolve(_cmbType.Text);
        int total = strategy.FixedTotalQuestions ?? (int)_spnTotal.Value;
        int correct = (int)_spnCorrect.Value;
        int wrong = (int)_spnWrong.Value;
        int blank = total - (correct + wrong);

        if (blank < 0)
        {
            _txtBlank.Text = "HATA";
            _lblPreview.ForeColor = Color.Firebrick;
            _lblPreview.Text = $"Uyarı: Doğru + Yanlış ({correct + wrong}), toplam soru sayısını ({total}) aşıyor!";
            return;
        }

        _txtBlank.Text = blank.ToString();
        double net = strategy.CalculateNet(correct, wrong);
        _lblPreview.ForeColor = Color.FromArgb(25, 145, 100);
        _lblPreview.Text = $"Kural: {strategy.RuleDescription}   |   Otomatik Boş: {blank}   |   Hesaplanan Net: {net:F2}";
    }

    private void LoadData()
    {
        var list = _exams.GetResults(_session).ToList();
        _grid.DataSource = list;

        if (list.Count == 0)
        {
            _lblSummary.Text = "Henüz deneme kaydı bulunmuyor.";
        }
        else
        {
            double avg = list.Average(x => x.NetScore);
            double best = list.Max(x => x.NetScore);
            _lblSummary.Text = $"Toplam {list.Count} deneme   •   Ortalama Net: {avg:F2}   •   En Yüksek Net: {best:F2}";
        }
    }

    private void SaveExam()
    {
        string? field = _cmbField.Enabled ? _cmbField.Text : null;
        var result = _exams.AddResult(
            _session,
            _txtName.Text,
            _cmbType.Text,
            field,
            _dtDate.Value,
            (int)_spnTotal.Value,
            (int)_spnCorrect.Value,
            (int)_spnWrong.Value);

        if (!result.Success)
        {
            MessageBox.Show(result.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        MessageBox.Show(result.Message, "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        _txtName.Text = string.Empty;
        _spnCorrect.Value = 0;
        _spnWrong.Value = 0;
        UpdatePreview();
        LoadData();
    }

    private void DeleteSelected()
    {
        if (_grid.CurrentRow?.DataBoundItem is not ExamResultItem item)
        {
            MessageBox.Show("Önce listeden bir kayıt seçin.");
            return;
        }

        var ask = MessageBox.Show($"'{item.ExamName}' kaydını silmek istiyor musunuz?", "Onay",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (ask != DialogResult.Yes) return;

        var result = _exams.DeleteResult(_session, item.Id);
        if (!result.Success)
            MessageBox.Show(result.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);

        LoadData();
    }

    private void ExportExcel()
    {
        using var dialog = new SaveFileDialog
        {
            Filter = "Excel Dosyası (*.xlsx)|*.xlsx",
            FileName = $"Deneme_Sonuclari_{DateTime.Today:yyyyMMdd}.xlsx"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            using var book = new XLWorkbook();
            var sheet = book.Worksheets.Add("Denemeler");
            for (int c = 0; c < _grid.Columns.Count; c++)
            {
                var column = _grid.Columns[c];
                sheet.Cell(1, c + 1).Value = column.HeaderText;
                for (int r = 0; r < _grid.Rows.Count; r++)
                    sheet.Cell(r + 2, c + 1).Value = XLCellValue.FromObject(_grid.Rows[r].Cells[c].Value);

                string? format = column.DefaultCellStyle.Format;
                if (format == "n2") sheet.Column(c + 1).Style.NumberFormat.Format = "0.00";
                else if (!string.IsNullOrEmpty(format)) sheet.Column(c + 1).Style.DateFormat.Format = format;
            }
            sheet.Row(1).Style.Font.Bold = true;
            sheet.Columns().AdjustToContents();
            book.SaveAs(dialog.FileName);
        }
        catch (IOException ex)
        {
            MessageBox.Show("Dosya kaydedilemedi:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        MessageBox.Show("Excel dosyası oluşturuldu:\n" + dialog.FileName, "Dışa Aktarma",
            MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
