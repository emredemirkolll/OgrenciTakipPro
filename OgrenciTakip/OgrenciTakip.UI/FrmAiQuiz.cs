using OgrenciTakip.Business.Services;

namespace OgrenciTakip.UI;

public class FrmAiQuiz : Form
{
    private readonly ICatalogService _catalog;
    private readonly IAiQuizService _aiService;
    private readonly UserSession _session;

    private readonly ComboBox _cmbTopic = new();
    private readonly ComboBox _cmbDifficulty = new();
    private readonly NumericUpDown _spnCount = new();
    private readonly TextBox _txtApiKey = new();
    private readonly Button _btnGenerate = new();
    private readonly Button _btnSubmit = new();
    private readonly Button _btnBackToHistory = new();
    private readonly Label _lblStatus = new();

    private readonly Panel _pnlHistoryView = new();
    private readonly DataGridView _gridHistory = new();
    private readonly Panel _pnlQuestions = new();

    private AiQuizDetail? _currentQuiz;
    private readonly Dictionary<int, string> _selectedAnswers = new();

    public FrmAiQuiz(ICatalogService catalog, IAiQuizService aiService, UserSession session)
    {
        _catalog = catalog;
        _aiService = aiService;
        _session = session;

        Text = "Yapay Zekâ Soru Üretimi ve Çözümü";
        BackColor = UiTheme.PageBg;
        ClientSize = new Size(1080, 650);

        // Üst soru üretme ve kontrol şeridi
        var pnlTop = new Panel { Dock = DockStyle.Top, Height = _aiService.HasEnvironmentApiKey() ? 96 : 122 };

        var lblTopic = new Label { AutoSize = true, Text = "Konu / Kapsam", Location = new Point(15, 12) };
        _cmbTopic.SetBounds(15, 32, 265, 24);
        _cmbTopic.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbTopic.Items.Add(new TopicListItem(0, 0, "Karışık Deneme", "🌐 Tüm Konular (Karışık Test)"));
        _cmbTopic.Items.AddRange(_catalog.GetTopics().ToArray());
        if (_cmbTopic.Items.Count > 0) _cmbTopic.SelectedIndex = 0;

        var lblDiff = new Label { AutoSize = true, Text = "Zorluk", Location = new Point(290, 12) };
        _cmbDifficulty.SetBounds(290, 32, 105, 24);
        _cmbDifficulty.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbDifficulty.Items.AddRange(new[] { "Kolay", "Orta", "Zor" });
        _cmbDifficulty.SelectedIndex = 1;

        var lblCount = new Label { AutoSize = true, Text = "Soru (1-30)", Location = new Point(405, 12) };
        _spnCount.SetBounds(405, 32, 80, 24);
        _spnCount.DecimalPlaces = 0;
        _spnCount.Minimum = 1;
        _spnCount.Maximum = 30;
        _spnCount.Value = 5;

        _btnGenerate.Text = "✨ AI ile Soru Üret";
        _btnGenerate.SetBounds(498, 26, 152, 34);
        _btnGenerate.Cursor = Cursors.Hand;
        UiTheme.StyleFlatButton(_btnGenerate, UiTheme.NavySoft, Color.White, new Font("Segoe UI", 9.5f, FontStyle.Bold));
        _btnGenerate.Click += async (_, _) => await GenerateAsync();

        _btnSubmit.Text = "✔ Testi Bitir";
        _btnSubmit.SetBounds(660, 26, 140, 34);
        _btnSubmit.Cursor = Cursors.Hand;
        _btnSubmit.Visible = false;
        UiTheme.StyleFlatButton(_btnSubmit, Color.FromArgb(30, 170, 120), Color.White, new Font("Segoe UI", 9.5f, FontStyle.Bold));
        _btnSubmit.Click += (_, _) => SubmitQuiz();

        _btnBackToHistory.Text = "← Listeye Dön";
        _btnBackToHistory.SetBounds(808, 26, 130, 34);
        _btnBackToHistory.Cursor = Cursors.Hand;
        _btnBackToHistory.Visible = false;
        UiTheme.StyleFlatButton(_btnBackToHistory, UiTheme.OrangeAccent, Color.White, new Font("Segoe UI", 9.5f, FontStyle.Bold));
        _btnBackToHistory.Click += (_, _) => ShowHistoryView();

        _lblStatus.Location = new Point(15, 68);
        _lblStatus.AutoSize = true;
        _lblStatus.ForeColor = UiTheme.TextMuted;

        pnlTop.Controls.AddRange(new Control[]
        {
            lblTopic, _cmbTopic, lblDiff, _cmbDifficulty, lblCount, _spnCount,
            _btnGenerate, _btnSubmit, _btnBackToHistory, _lblStatus
        });

        if (!_aiService.HasEnvironmentApiKey())
        {
            var lblKey = new Label { AutoSize = true, Text = "Gemini API Key", Location = new Point(15, 94) };
            _txtApiKey.SetBounds(120, 90, 260, 24);
            _txtApiKey.UseSystemPasswordChar = true;
            pnlTop.Controls.AddRange(new Control[] { lblKey, _txtApiKey });
            _lblStatus.Text = "Ortam değişkeninde GEMINI_API_KEY görülmedi; kutuya anahtarınızı yapıştırabilirsiniz.";
        }
        else
        {
            _lblStatus.Text = "Konu (veya 'Tüm Konular') seçip yeni test üretebilir ya da aşağıdaki listeden bir teste tıklayarak açabilirsiniz.";
        }

        // 1. Tam genislik Uretilen Test Gecmisi gorunumu (ilk acilista acik olan ekran)
        _pnlHistoryView.Dock = DockStyle.Fill;
        _pnlHistoryView.BackColor = UiTheme.PageBg;
        _pnlHistoryView.Padding = new Padding(0, 10, 0, 0);

        var lblHist = new Label { AutoSize = true,
            Text = "📋 Üretilen Test Geçmişim (Açmak istediğiniz testin üzerine tıklayın)",
            Dock = DockStyle.Top,
            Padding = new Padding(6, 4, 6, 8)
        };
        lblHist.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        lblHist.ForeColor = UiTheme.NavyDark;

        _gridHistory.Dock = DockStyle.Fill;
        UiTheme.StyleGrid(_gridHistory);
        UiTheme.AddColumn(_gridHistory, nameof(AiQuizSummary.CreatedAt), "Tarih", "dd.MM.yyyy HH:mm");
        UiTheme.AddColumn(_gridHistory, nameof(AiQuizSummary.CourseName), "Ders");
        UiTheme.AddColumn(_gridHistory, nameof(AiQuizSummary.TopicName), "Konu");
        UiTheme.AddColumn(_gridHistory, nameof(AiQuizSummary.Difficulty), "Zorluk");
        UiTheme.AddColumn(_gridHistory, nameof(AiQuizSummary.QuestionCount), "Soru Sayısı");
        UiTheme.AddColumn(_gridHistory, nameof(AiQuizSummary.CorrectCount), "Doğru Sayısı");
        UiTheme.AddCheckColumn(_gridHistory, nameof(AiQuizSummary.IsCompleted), "Tamamlandı");

        _gridHistory.CellClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && _gridHistory.Rows[e.RowIndex].DataBoundItem is AiQuizSummary summary)
                OpenQuiz(summary.QuizId);
        };

        _pnlHistoryView.Controls.Add(_gridHistory);
        _pnlHistoryView.Controls.Add(lblHist);

        // 2. Soru cozme/inceleme ekrani (ilk acilista gizli; teste tiklaninca veya uretilince acilir)
        _pnlQuestions.Dock = DockStyle.Fill;
        _pnlQuestions.AutoScroll = true;
        _pnlQuestions.Padding = new Padding(16);
        _pnlQuestions.Visible = false;

        Controls.Add(_pnlQuestions);
        Controls.Add(_pnlHistoryView);
        Controls.Add(pnlTop);

        Load += (_, _) =>
        {
            LoadHistory();
            ShowHistoryView();
        };
    }

    private void ShowHistoryView()
    {
        _currentQuiz = null;
        _pnlQuestions.Visible = false;
        _pnlHistoryView.Visible = true;
        _btnSubmit.Visible = false;
        _btnBackToHistory.Visible = false;
        _gridHistory.ClearSelection();
    }

    private void LoadHistory()
    {
        _gridHistory.DataSource = _aiService.GetHistory(_session.Id).ToList();
    }

    private void OpenQuiz(int quizId)
    {
        var detail = _aiService.GetQuizDetail(_session.Id, quizId);
        if (detail is not null)
            RenderQuiz(detail);
    }

    private async Task GenerateAsync()
    {
        if (_cmbTopic.SelectedItem is not TopicListItem topic)
        {
            MessageBox.Show("Lütfen önce bir konu seçin.");
            return;
        }

        _btnGenerate.Enabled = false;
        _btnSubmit.Visible = false;
        _lblStatus.ForeColor = UiTheme.NavySoft;
        _lblStatus.Text = "Gemini yapay zekâ soruları hazırlıyor, lütfen bekleyin (5-15 sn)...";

        var (quiz, message) = await _aiService.GenerateQuizAsync(
            _session.Id, topic.Id, _cmbDifficulty.Text, (int)_spnCount.Value, _txtApiKey.Text);

        _btnGenerate.Enabled = true;

        if (quiz is null)
        {
            _lblStatus.ForeColor = Color.Firebrick;
            _lblStatus.Text = message;
            MessageBox.Show(message, "AI Soru Üretimi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _lblStatus.ForeColor = Color.ForestGreen;
        _lblStatus.Text = message;
        LoadHistory();
        RenderQuiz(quiz);
    }

    private void RenderQuiz(AiQuizDetail quiz)
    {
        _currentQuiz = quiz;
        _selectedAnswers.Clear();

        _pnlHistoryView.Visible = false;
        _pnlQuestions.Visible = true;
        _btnBackToHistory.Visible = true;
        _btnSubmit.Visible = !quiz.IsCompleted && quiz.Questions.Count > 0;
        _btnSubmit.Enabled = _btnSubmit.Visible;

        _pnlQuestions.SuspendLayout();
        _pnlQuestions.Controls.Clear();
        _pnlQuestions.AutoScrollPosition = Point.Empty;

        int y = 12;
        var header = new Label {
            Text = quiz.IsCompleted
                ? $"{quiz.CourseName} / {quiz.TopicName} ({quiz.Difficulty}) — Sonuç: {quiz.CorrectCount} / {quiz.QuestionCount} Doğru"
                : $"{quiz.CourseName} / {quiz.TopicName} ({quiz.Difficulty}) — {quiz.QuestionCount} Soru (Şıkları işaretleyip testi bitirin)",
            Location = new Point(16, y),
            AutoSize = true
        };
        header.Font = new Font("Segoe UI", 11, FontStyle.Bold);
        header.ForeColor = quiz.IsCompleted ? Color.ForestGreen : UiTheme.NavyDark;
        _pnlQuestions.Controls.Add(header);
        y += 38;

        foreach (var q in quiz.Questions)
        {
            var card = new Panel
            {
                Location = new Point(16, y),
                Width = Math.Max(700, _pnlQuestions.ClientSize.Width - 55),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            var questionFont = new Font("Segoe UI", 10, FontStyle.Bold);
            string question = $"{q.OrderNo}. {q.QuestionText}";
            var lblQ = new Label
            {
                Text = question,
                Font = questionFont,
                UseMnemonic = false,
                Location = new Point(14, 12),
                Size = new Size(card.Width - 28, TextHeight(question, questionFont, card.Width - 28))
            };
            card.Controls.Add(lblQ);

            int innerY = lblQ.Bottom + 10;
            var options = new[]
            {
                ("A", q.OptionA),
                ("B", q.OptionB),
                ("C", q.OptionC),
                ("D", q.OptionD)
            };

            foreach (var (letter, text) in options)
            {
                var rb = new RadioButton
                {
                    Text = $"{letter}) {text}",
                    Location = new Point(22, innerY),
                    Width = card.Width - 44,
                    AutoSize = false,
                    UseMnemonic = false,
                    Height = TextHeight($"{letter}) {text}", new Font("Segoe UI", 9.5f, FontStyle.Bold), card.Width - 70),
                    Font = new Font("Segoe UI", 9.5f),
                    Enabled = !quiz.IsCompleted
                };

                if (quiz.IsCompleted)
                {
                    rb.Checked = q.StudentAnswer == letter;
                    if (letter == q.CorrectOption)
                    {
                        rb.ForeColor = Color.ForestGreen;
                        rb.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
                    }
                    else if (q.StudentAnswer == letter && letter != q.CorrectOption)
                    {
                        rb.ForeColor = Color.Firebrick;
                    }
                }
                else
                {
                    int qId = q.Id;
                    string opt = letter;
                    rb.CheckedChanged += (_, _) =>
                    {
                        if (rb.Checked) _selectedAnswers[qId] = opt;
                    };
                }

                card.Controls.Add(rb);
                innerY += rb.Height + 2;
            }

            if (quiz.IsCompleted)
            {
                bool isRight = q.StudentAnswer == q.CorrectOption;
                string explanation = (isRight ? "✔ Doğru! " : $"✘ Yanlış (Doğru cevap: {q.CorrectOption}). ") + q.Explanation;
                var lblExp = new Label
                {
                    Text = explanation,
                    UseMnemonic = false,
                    Location = new Point(22, innerY + 4),
                    Size = new Size(card.Width - 44, TextHeight(explanation, Font, card.Width - 44)),
                    ForeColor = isRight ? Color.DarkGreen : Color.Firebrick
                };
                card.Controls.Add(lblExp);
                innerY = lblExp.Bottom + 8;
            }

            card.Height = innerY + 10;
            _pnlQuestions.Controls.Add(card);
            y += card.Height + 12;
        }

        _pnlQuestions.ResumeLayout();
    }

    private static int TextHeight(string text, Font font, int width) =>
        Math.Max(24, TextRenderer.MeasureText(text, font, new Size(width, int.MaxValue), TextFormatFlags.WordBreak).Height + 6);

    private void SubmitQuiz()
    {
        if (_currentQuiz is null) return;

        if (_selectedAnswers.Count < _currentQuiz.Questions.Count)
        {
            var ask = MessageBox.Show(
                $"{_currentQuiz.Questions.Count} sorudan {_selectedAnswers.Count} tanesini işaretlediniz. Yine de testi bitirmek istiyor musunuz?",
                "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (ask != DialogResult.Yes) return;
        }

        var result = _aiService.SubmitAnswers(_session.Id, _currentQuiz.QuizId, _selectedAnswers);
        if (!result.Success)
        {
            MessageBox.Show(result.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _lblStatus.ForeColor = Color.ForestGreen;
        _lblStatus.Text = result.Message;
        LoadHistory();
        var updated = _aiService.GetQuizDetail(_session.Id, _currentQuiz.QuizId);
        if (updated is not null) RenderQuiz(updated);
    }
}
