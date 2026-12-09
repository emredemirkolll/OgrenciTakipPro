using Krypton.Toolkit;
using OgrenciTakip.Business.Services;
using OgrenciTakip.Data.Entities;
using ReaLTaiizor.Controls;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Panel = System.Windows.Forms.Panel;
using RadioButton = System.Windows.Forms.RadioButton;

namespace OgrenciTakip.UI.Views
{
    public class UcAiQuizEngine : UserControl
    {
        private readonly AiQuizService _quizService;
        private readonly User _currentUser;

        private KryptonComboBox _cmbExamType = null!;
        private KryptonTextBox _txtSubject = null!;
        private KryptonTextBox _txtTopic = null!;
        private KryptonComboBox _cmbDifficulty = null!;
        private KryptonNumericUpDown _numCount = null!;
        private HopeButton _btnGenerate = null!;
        private Label _lblStatus = null!;

        private FlowLayoutPanel _flowQuestions = null!;
        private HopeButton _btnSubmitTest = null!;
        private AiQuizSet? _activeQuiz;
        private readonly Dictionary<int, string> _selectedOptions = new();
        private readonly Dictionary<int, Label> _explanationLabels = new();

        public UcAiQuizEngine(AiQuizService quizService, User currentUser)
        {
            _quizService = quizService;
            _currentUser = currentUser;
            this.Dock = DockStyle.Fill;
            this.BackColor = Color.FromArgb(241, 245, 249);

            BuildLayout();
        }

        private void BuildLayout()
        {
            // Üst Beyaz Modern Kart Panel
            var pnlTopConfig = new Panel
            {
                Dock = DockStyle.Top,
                Height = 114,
                BackColor = Color.White,
                Padding = new Padding(20, 14, 20, 10)
            };

            var pnlDivider = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 1,
                BackColor = Color.FromArgb(226, 232, 240)
            };
            pnlTopConfig.Controls.Add(pnlDivider);

            // 1. Sınav Türü
            AddFieldLabel(pnlTopConfig, "Sınav Türü", 20);
            _cmbExamType = new KryptonComboBox
            {
                Location = new Point(20, 34),
                Size = new Size(100, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            _cmbExamType.Items.AddRange(new object[] { "YKS", "LGS", "KPSS", "DGS" });
            _cmbExamType.SelectedIndex = 0;

            // 2. Ders
            AddFieldLabel(pnlTopConfig, "Ders", 134);
            _txtSubject = new KryptonTextBox
            {
                Location = new Point(134, 34),
                Size = new Size(185, 28),
                Text = "Matematik",
                PaletteMode = PaletteMode.Microsoft365Blue
            };

            // 3. Konu / Kazanım
            AddFieldLabel(pnlTopConfig, "Konu / Kazanım", 333);
            _txtTopic = new KryptonTextBox
            {
                Location = new Point(333, 34),
                Size = new Size(240, 28),
                Text = "Limit ve Süreklilik",
                PaletteMode = PaletteMode.Microsoft365Blue
            };

            // 4. Zorluk
            AddFieldLabel(pnlTopConfig, "Zorluk", 587);
            _cmbDifficulty = new KryptonComboBox
            {
                Location = new Point(587, 34),
                Size = new Size(115, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            _cmbDifficulty.Items.AddRange(new object[] { "Kolay", "Orta", "Zor", "ÖSYM Tarzı" });
            _cmbDifficulty.SelectedIndex = 1;

            // 5. Soru Sayısı
            AddFieldLabel(pnlTopConfig, "Soru Adedi", 716);
            _numCount = new KryptonNumericUpDown
            {
                Location = new Point(716, 34),
                Size = new Size(70, 28),
                Minimum = 1,
                Maximum = 10,
                Value = 3,
                PaletteMode = PaletteMode.Microsoft365Blue
            };

            // 6. Üret Butonu
            _btnGenerate = new HopeButton
            {
                Text = "AI ile Soru Üret",
                Location = new Point(804, 29),
                Size = new Size(165, 36),
                PrimaryColor = Color.FromArgb(37, 99, 235),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
            };
            _btnGenerate.Click += BtnGenerate_Click;

            // Durum / Bilgi Satırı (Tamamen temiz alt satır)
            _lblStatus = new Label
            {
                Text = "Konu ve zorluk seçerek yapay zekâ destekli özgün test oluşturabilirsin.",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(20, 76),
                Size = new Size(960, 22)
            };

            pnlTopConfig.Controls.AddRange(new Control[]
            {
                _cmbExamType, _txtSubject, _txtTopic, _cmbDifficulty, _numCount, _btnGenerate, _lblStatus
            });

            // Alt Kontrol Çubuğu
            var pnlBottom = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 60,
                BackColor = Color.White,
                Padding = new Padding(20, 10, 20, 10)
            };

            var pnlTopBorder = new Panel
            {
                Dock = DockStyle.Top,
                Height = 1,
                BackColor = Color.FromArgb(226, 232, 240)
            };
            pnlBottom.Controls.Add(pnlTopBorder);

            _btnSubmitTest = new HopeButton
            {
                Text = "Testi Bitir ve Çözümleri Gör",
                Location = new Point(20, 11),
                Size = new Size(245, 38),
                PrimaryColor = Color.FromArgb(22, 163, 74),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Enabled = false
            };
            _btnSubmitTest.Click += BtnSubmitTest_Click;
            pnlBottom.Controls.Add(_btnSubmitTest);

            // Orta Alan: Soru Kartları
            _flowQuestions = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(20)
            };

            this.Controls.Add(_flowQuestions);
            this.Controls.Add(pnlBottom);
            this.Controls.Add(pnlTopConfig);
        }

        private static void AddFieldLabel(Control parent, string text, int x)
        {
            parent.Controls.Add(new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105),
                Location = new Point(x, 14),
                AutoSize = true
            });
        }

        private async void BtnGenerate_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_txtSubject.Text) || string.IsNullOrWhiteSpace(_txtTopic.Text))
            {
                _lblStatus.ForeColor = Color.Crimson;
                _lblStatus.Text = "Lütfen ders ve konu alanlarını doldurun.";
                return;
            }

            _btnGenerate.Enabled = false;
            _btnSubmitTest.Enabled = false;
            _lblStatus.ForeColor = Color.FromArgb(37, 99, 235);
            _lblStatus.Text = "Sorular hazırlanıyor, lütfen bekleyin...";

            try
            {
                _activeQuiz = await _quizService.GenerateAndSaveQuizAsync(new GenerateQuizRequest
                {
                    UserId = _currentUser.Id,
                    ExamType = _cmbExamType.SelectedItem?.ToString() ?? "YKS",
                    Subject = _txtSubject.Text.Trim(),
                    Topic = _txtTopic.Text.Trim(),
                    Difficulty = _cmbDifficulty.SelectedItem?.ToString() ?? "Orta",
                    QuestionCount = (int)_numCount.Value
                });

                RenderQuestions(_activeQuiz);
                _btnSubmitTest.Enabled = true;
                _lblStatus.ForeColor = Color.FromArgb(22, 163, 74);
                _lblStatus.Text = $"{_activeQuiz.Questions.Count} adet soru başarıyla üretildi ve veritabanına kaydedildi.";
            }
            catch (Exception ex)
            {
                _lblStatus.ForeColor = Color.Crimson;
                _lblStatus.Text = $"Hata: {ex.Message}";
            }
            finally
            {
                _btnGenerate.Enabled = true;
            }
        }

        private void RenderQuestions(AiQuizSet quiz)
        {
            _flowQuestions.Controls.Clear();
            _selectedOptions.Clear();
            _explanationLabels.Clear();

            foreach (var q in quiz.Questions.OrderBy(x => x.QuestionOrder))
            {
                // Temiz beyaz soru kartı
                var card = new Panel
                {
                    Width = 920,
                    Height = 275,
                    BackColor = Color.White,
                    Margin = new Padding(0, 0, 0, 16),
                    Padding = new Padding(20)
                };

                var leftAccent = new Panel
                {
                    Dock = DockStyle.Left,
                    Width = 4,
                    BackColor = Color.FromArgb(37, 99, 235)
                };
                card.Controls.Add(leftAccent);

                var lblQ = new Label
                {
                    Text = $"Soru {q.QuestionOrder}: {q.QuestionText}",
                    Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(15, 23, 42),
                    Location = new Point(22, 14),
                    Size = new Size(875, 48)
                };
                card.Controls.Add(lblQ);

                var options = new[]
                {
                    ("A", q.OptionA),
                    ("B", q.OptionB),
                    ("C", q.OptionC),
                    ("D", q.OptionD),
                    ("E", q.OptionE)
                };

                int optY = 68;
                foreach (var (code, text) in options)
                {
                    var rb = new RadioButton
                    {
                        Text = $"{code}) {text}",
                        Font = new Font("Segoe UI", 9.5F),
                        ForeColor = Color.FromArgb(51, 65, 85),
                        Location = new Point(26, optY),
                        Size = new Size(865, 25)
                    };
                    rb.CheckedChanged += (s, ev) =>
                    {
                        if (rb.Checked)
                            _selectedOptions[q.Id] = code;
                    };
                    card.Controls.Add(rb);
                    optY += 28;
                }

                var lblExp = new Label
                {
                    Text = "",
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Italic),
                    Location = new Point(22, 214),
                    Size = new Size(875, 48),
                    Visible = false
                };
                card.Controls.Add(lblExp);
                _explanationLabels[q.Id] = lblExp;

                _flowQuestions.Controls.Add(card);
            }
        }

        private async void BtnSubmitTest_Click(object? sender, EventArgs e)
        {
            if (_activeQuiz == null) return;

            _btnSubmitTest.Enabled = false;
            int score = await _quizService.SubmitQuizAnswersAsync(_activeQuiz.Id, _selectedOptions);

            foreach (var q in _activeQuiz.Questions)
            {
                if (_explanationLabels.TryGetValue(q.Id, out var lbl))
                {
                    _selectedOptions.TryGetValue(q.Id, out var chosen);
                    bool isCorrect = string.Equals(chosen, q.CorrectOption, StringComparison.OrdinalIgnoreCase);

                    lbl.ForeColor = isCorrect ? Color.FromArgb(22, 163, 74) : Color.Crimson;
                    lbl.Text = isCorrect
                        ? $"DOĞRU! ({q.CorrectOption}) — {q.Explanation}"
                        : $"YANLIŞ! Seçiminiz: {chosen ?? "Boş"} | Doğru Cevap: {q.CorrectOption} — {q.Explanation}";
                    lbl.Visible = true;
                }
            }

            _lblStatus.ForeColor = Color.FromArgb(37, 99, 235);
            _lblStatus.Text = $"Test tamamlandı! Başarı Puanınız: %{score}";
        }
    }
}