using OgrenciTakip.Business.Services;

namespace OgrenciTakip.UI;

// Yanlış yapılan sorunun tam metni, seçenekleri ve çözümü.
public class FrmMistakeDetail : Form
{
    private readonly IPlannerService _planner;
    private readonly UserSession _session;
    private readonly MistakeDetail? _detail;

    public FrmMistakeDetail(IPlannerService planner, UserSession session, int questionId)
    {
        _planner = planner;
        _session = session;
        _detail = planner.GetMistakeDetail(session.Id, questionId);

        Text = "Soru Detayı";
        Icon = Branding.AppIcon;
        ClientSize = new Size(780, 720);
        MinimumSize = new Size(560, 480);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = UiTheme.PageBg;

        if (_detail is null)
        {
            Load += (s, e) =>
            {
                MessageBox.Show("Soru bulunamadı.");
                Close();
            };
            return;
        }

        var d = _detail;
        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(20, 14, 20, 8),
            BackColor = UiTheme.PageBg
        };
        var wide = new List<Control>();

        void AddWide(Control c, int bottomMargin = 10)
        {
            c.Margin = new Padding(0, 0, 0, bottomMargin);
            flow.Controls.Add(c);
            wide.Add(c);
        }

        Label Heading(string text, float size, Color color) => new()
        {
            Text = text,
            AutoSize = true,
            MaximumSize = new Size(700, 0),
            Font = new Font("Segoe UI", size, FontStyle.Bold),
            ForeColor = color
        };

        TextBox ReadOnlyMemo(string text, int height, Color back, Color fore) => new()
        {
            Multiline = true,
            ReadOnly = true,
            Height = height,
            Text = text.ReplaceLineEndings(),
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.None,
            BackColor = back,
            ForeColor = fore,
            Font = new Font("Segoe UI", 10.5f),
            TabStop = false
        };

        AddWide(Heading($"{d.CourseName}  ›  {d.TopicName}", 12f, UiTheme.NavyDark), 4);
        AddWide(Heading(d.StudentAnswer == "Boş"
            ? "Bu soruyu boş bıraktın."
            : $"Senin cevabın: {d.StudentAnswer}     •     Doğru cevap: {d.CorrectOption}", 9.5f, UiTheme.TextMuted), 12);

        AddWide(Heading("Soru", 10f, UiTheme.NavySoft), 4);
        AddWide(ReadOnlyMemo(d.QuestionText, 130, Color.White, UiTheme.TextMain), 14);

        AddWide(Heading("Seçenekler", 10f, UiTheme.NavySoft), 4);
        string[] letters = { "A", "B", "C", "D" };
        string[] texts = { d.OptionA, d.OptionB, d.OptionC, d.OptionD };
        for (int i = 0; i < 4; i++)
        {
            bool correct = letters[i] == d.CorrectOption;
            bool picked = letters[i] == d.StudentAnswer;
            string suffix = correct ? "   ✔ Doğru cevap" : picked ? "   ✘ Senin cevabın" : string.Empty;
            Color back = correct ? Color.FromArgb(222, 247, 236) : picked ? Color.FromArgb(255, 230, 235) : Color.White;
            Color fore = correct ? Color.FromArgb(20, 110, 75) : picked ? Color.FromArgb(170, 35, 60) : UiTheme.TextMain;
            AddWide(ReadOnlyMemo($"{letters[i]})  {texts[i]}{suffix}", 56, back, fore), 6);
        }

        AddWide(Heading("Çözüm açıklaması", 10f, UiTheme.NavySoft), 4);
        string explanation = string.IsNullOrWhiteSpace(d.Explanation) ? "Bu soru için açıklama yok." : d.Explanation;
        AddWide(ReadOnlyMemo(explanation, 210, Color.White, UiTheme.TextMain), 10);

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 66, BackColor = Color.White };

        var btnLearned = new Button { Text = "✔ Öğrendim (listeden çıkar)" };
        btnLearned.SetBounds(20, 14, 250, 38);
        UiTheme.StyleFlatButton(btnLearned, Color.FromArgb(30, 170, 120), Color.White, new Font("Segoe UI", 9.5f, FontStyle.Bold));
        btnLearned.Click += (s, e) =>
        {
            var res = _planner.MarkMistakeReviewed(_session.Id, d.QuestionId);
            MessageBox.Show(res.Message, "Hata Defteri", MessageBoxButtons.OK,
                res.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            if (res.Success)
            {
                DialogResult = DialogResult.OK;
                Close();
            }
        };

        var btnClose = new Button { Text = "Kapat" };
        btnClose.SetBounds(280, 14, 120, 38);
        UiTheme.StyleFlatButton(btnClose, UiTheme.NavySoft, Color.White, new Font("Segoe UI", 9.5f, FontStyle.Bold));
        btnClose.Click += (s, e) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        bottom.Controls.AddRange(new Control[] { btnLearned, btnClose });
        Controls.Add(flow);
        Controls.Add(bottom);

        void FitWidth()
        {
            int width = Math.Max(280, flow.ClientSize.Width - flow.Padding.Horizontal - 4);
            foreach (var c in wide)
                c.Width = width;
        }
        flow.Resize += (s, e) => FitWidth();
        Load += (s, e) => FitWidth();
    }
}
