using OgrenciTakip.Business.Services;

namespace OgrenciTakip.UI;

public class FrmMistakes : Form
{
    private readonly IPlannerService _planner;
    private readonly UserSession _session;
    private readonly DataGridView _grid = new();

    public FrmMistakes(IPlannerService planner, UserSession session)
    {
        _planner = planner;
        _session = session;

        Text = "Hata Defteri";
        var pnlTop = new Panel { Dock = DockStyle.Top, Height = 56 };

        var lbl = new Label { AutoSize = true,
            Text = "Yanlış yaptığın sorular burada listelenir. Çözümü görmek için satır sonundaki (i) simgesine tıkla.",
            Location = new Point(16, 19)
        };
        lbl.ForeColor = UiTheme.TextMuted;

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 240,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 10, 12, 0),
            BackColor = Color.Transparent
        };

        var btnLearned = new Button { Text = "✔ Öğrendim (Listeden Çıkar)", Size = new Size(215, 34), Margin = new Padding(8, 0, 0, 0) };
        UiTheme.StyleFlatButton(btnLearned, Color.FromArgb(30, 170, 120), Color.White, new Font("Segoe UI", 9f, FontStyle.Bold));
        btnLearned.Click += (_, _) => MarkLearned();

        flow.Controls.Add(btnLearned);
        pnlTop.Controls.AddRange(new Control[] { lbl, flow });

        _grid.Dock = DockStyle.Fill;
        UiTheme.StyleGrid(_grid);
        UiTheme.AddColumn(_grid, nameof(MistakeItem.QuizDate), "Test Tarihi", "dd.MM.yyyy");
        UiTheme.AddColumn(_grid, nameof(MistakeItem.CourseName), "Ders");
        UiTheme.AddColumn(_grid, nameof(MistakeItem.TopicName), "Konu");
        UiTheme.AddColumn(_grid, nameof(MistakeItem.QuestionText), "Soru Özeti");
        UiTheme.AddColumn(_grid, nameof(MistakeItem.StudentAnswer), "Senin Cevabın");
        UiTheme.AddColumn(_grid, nameof(MistakeItem.CorrectOption), "Doğru");
        UiTheme.AddInfoColumn(_grid, OpenDetail);

        Controls.Add(_grid);
        Controls.Add(pnlTop);
        Load += (_, _) => LoadData();
    }

    private void LoadData() => _grid.DataSource = _planner.GetMistakes(_session.Id).ToList();

    private void OpenDetail()
    {
        if (_grid.CurrentRow?.DataBoundItem is not MistakeItem item) return;
        using var dialog = new FrmMistakeDetail(_planner, _session, item.QuestionId);
        if (dialog.ShowDialog(this) == DialogResult.OK)
            LoadData();
    }

    private void MarkLearned()
    {
        if (_grid.CurrentRow?.DataBoundItem is not MistakeItem item)
        {
            MessageBox.Show("Önce listeden bir soru seçin.");
            return;
        }
        var res = _planner.MarkMistakeReviewed(_session.Id, item.QuestionId);
        MessageBox.Show(res.Message, "Hata Defteri", MessageBoxButtons.OK, MessageBoxIcon.Information);
        LoadData();
    }
}
