using Krypton.Toolkit;
using OgrenciTakip.Business.Services;
using OgrenciTakip.Data.Entities;
using ReaLTaiizor.Controls;
using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Panel = System.Windows.Forms.Panel;

namespace OgrenciTakip.UI.Views
{
    public class UcMockExams : UserControl
    {
        private readonly MockExamService _examService;
        private readonly User _currentUser;

        private KryptonComboBox _cmbStudent = null!;
        private KryptonDataGridView _gridExams = null!;

        private Label _lblTotalExams = null!;
        private Label _lblAvgNet = null!;
        private Label _lblMaxNet = null!;
        private Label _lblTrend = null!;

        // Yeni deneme giriş alanları
        private KryptonTextBox _txtExamName = null!;
        private KryptonComboBox _cmbExamType = null!;
        private KryptonTextBox _txtSubject = null!;
        private DateTimePicker _dtpExamDate = null!;
        private KryptonNumericUpDown _numCorrect = null!;
        private KryptonNumericUpDown _numWrong = null!;
        private KryptonNumericUpDown _numEmpty = null!;
        private Label _lblLiveNetPreview = null!;
        private Label _lblFormStatus = null!;

        public UcMockExams(MockExamService examService, User currentUser)
        {
            _examService = examService;
            _currentUser = currentUser;
            this.Dock = DockStyle.Fill;
            this.BackColor = Color.FromArgb(241, 245, 249);

            BuildLayout();
            _ = LoadStudentsAsync();
        }

        private void BuildLayout()
        {
            // Sağ Panel: Yeni Deneme Sonucu Ekleme Formu (Hem Öğrenci hem Koç/Yönetici girebilir)
            var pnlRightForm = new Panel
            {
                Dock = DockStyle.Right,
                Width = 340,
                BackColor = Color.White,
                Padding = new Padding(20)
            };

            var leftBorder = new Panel
            {
                Dock = DockStyle.Left,
                Width = 1,
                BackColor = Color.FromArgb(226, 232, 240)
            };
            pnlRightForm.Controls.Add(leftBorder);

            var lblFormTitle = new Label
            {
                Text = "Deneme Sonucu Gir",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                Location = new Point(20, 16),
                AutoSize = true
            };
            pnlRightForm.Controls.Add(lblFormTitle);

            int y = 50;
            AddLabel(pnlRightForm, "Deneme Adı *", ref y);
            _txtExamName = new KryptonTextBox
            {
                Location = new Point(20, y),
                Size = new Size(300, 28),
                Text = "Türkiye Geneli TYT-1",
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            pnlRightForm.Controls.Add(_txtExamName);
            y += 36;

            AddLabel(pnlRightForm, "Sınav Türü & Alan", ref y);
            _cmbExamType = new KryptonComboBox
            {
                Location = new Point(20, y),
                Size = new Size(105, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            _cmbExamType.Items.AddRange(new object[] { "YKS", "LGS", "KPSS", "DGS" });
            _cmbExamType.SelectedIndex = 0;
            _cmbExamType.SelectedIndexChanged += (s, e) => UpdateLiveNetPreview();

            _txtSubject = new KryptonTextBox
            {
                Location = new Point(135, y),
                Size = new Size(185, 28),
                Text = "Genel",
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            pnlRightForm.Controls.Add(_cmbExamType);
            pnlRightForm.Controls.Add(_txtSubject);
            y += 36;

            AddLabel(pnlRightForm, "Sınav Tarihi", ref y);
            _dtpExamDate = new DateTimePicker
            {
                Location = new Point(20, y),
                Size = new Size(300, 28),
                Format = DateTimePickerFormat.Short,
                Font = new Font("Segoe UI", 9.5F)
            };
            pnlRightForm.Controls.Add(_dtpExamDate);
            y += 36;

            AddLabel(pnlRightForm, "Doğru / Yanlış / Boş", ref y);
            _numCorrect = CreateCountBox(20, y, 65);
            _numWrong = CreateCountBox(125, y, 8);
            _numEmpty = CreateCountBox(230, y, 7);

            _numCorrect.ValueChanged += (s, e) => UpdateLiveNetPreview();
            _numWrong.ValueChanged += (s, e) => UpdateLiveNetPreview();

            pnlRightForm.Controls.Add(_numCorrect);
            pnlRightForm.Controls.Add(_numWrong);
            pnlRightForm.Controls.Add(_numEmpty);
            y += 38;

            _lblLiveNetPreview = new Label
            {
                Text = "Hesaplanan Net: 63,00",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(37, 99, 235),
                Location = new Point(20, y),
                AutoSize = true
            };
            pnlRightForm.Controls.Add(_lblLiveNetPreview);
            y += 32;

            var btnSaveExam = new HopeButton
            {
                Text = "Deneme Sonucunu Kaydet",
                Location = new Point(20, y),
                Size = new Size(300, 40),
                PrimaryColor = Color.FromArgb(37, 99, 235),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
            };
            btnSaveExam.Click += BtnSaveExam_Click;
            pnlRightForm.Controls.Add(btnSaveExam);
            y += 48;

            _lblFormStatus = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 8.5F),
                Location = new Point(20, y),
                Size = new Size(300, 40)
            };
            pnlRightForm.Controls.Add(_lblFormStatus);

            this.Controls.Add(pnlRightForm);

            // Ana Sol Alan
            var pnlMain = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 0, 16, 0)
            };

            // Üst Öğrenci Seçim Çubuğu
            var pnlStudentBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 56,
                BackColor = Color.White,
                Padding = new Padding(16, 12, 16, 12)
            };

            var lblStudent = new Label
            {
                Text = "Öğrenci:",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                Location = new Point(16, 17),
                AutoSize = true
            };

            _cmbStudent = new KryptonComboBox
            {
                Location = new Point(85, 13),
                Size = new Size(280, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            _cmbStudent.SelectedIndexChanged += async (s, e) => await RefreshExamsAsync();

            var btnDelete = new HopeButton
            {
                Text = "Seçili Kaydı Sil",
                Location = new Point(380, 10),
                Size = new Size(135, 34),
                PrimaryColor = Color.FromArgb(220, 38, 38),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };
            btnDelete.Click += BtnDelete_Click;

            pnlStudentBar.Controls.Add(lblStudent);
            pnlStudentBar.Controls.Add(_cmbStudent);
            pnlStudentBar.Controls.Add(btnDelete);

            // 4'lü Analiz Özet Kartları
            var pnlKpiRow = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 92,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 12, 0, 8)
            };

            _lblTotalExams = CreateKpiCard(pnlKpiRow, "Toplam Deneme", "0", Color.FromArgb(37, 99, 235));
            _lblAvgNet = CreateKpiCard(pnlKpiRow, "Ortalama Net", "0,00", Color.FromArgb(22, 163, 74));
            _lblMaxNet = CreateKpiCard(pnlKpiRow, "En Yüksek Net", "0,00", Color.FromArgb(147, 51, 234));
            _lblTrend = CreateKpiCard(pnlKpiRow, "Son Değişim", "-", Color.FromArgb(234, 88, 12));

            // Deneme Geçmişi Tablosu
            _gridExams = new KryptonDataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                BackgroundColor = Color.White,
                PaletteMode = PaletteMode.Microsoft365Blue
            };

            pnlMain.Controls.Add(_gridExams);
            pnlMain.Controls.Add(pnlKpiRow);
            pnlMain.Controls.Add(pnlStudentBar);

            this.Controls.Add(pnlMain);
        }

        private static KryptonNumericUpDown CreateCountBox(int x, int y, decimal defaultVal)
        {
            return new KryptonNumericUpDown
            {
                Location = new Point(x, y),
                Size = new Size(90, 28),
                Minimum = 0,
                Maximum = 200,
                Value = defaultVal,
                PaletteMode = PaletteMode.Microsoft365Blue
            };
        }

        private static Label CreateKpiCard(Control parent, string title, string initialValue, Color accentColor)
        {
            var card = new Panel
            {
                Width = 175,
                Height = 72,
                BackColor = Color.White,
                Margin = new Padding(0, 0, 12, 0)
            };

            var topBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 4,
                BackColor = accentColor
            };

            var lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(12, 12),
                AutoSize = true
            };

            var lblValue = new Label
            {
                Text = initialValue,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Location = new Point(12, 34),
                Size = new Size(155, 28)
            };

            card.Controls.Add(lblValue);
            card.Controls.Add(lblTitle);
            card.Controls.Add(topBar);
            parent.Controls.Add(card);
            return lblValue;
        }

        private static void AddLabel(Control parent, string text, ref int y)
        {
            parent.Controls.Add(new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105),
                Location = new Point(20, y),
                AutoSize = true
            });
            y += 19;
        }

        private void UpdateLiveNetPreview()
        {
            string type = _cmbExamType.SelectedItem?.ToString() ?? "YKS";
            double net = MockExamService.CalculateNet(type, (int)_numCorrect.Value, (int)_numWrong.Value);
            _lblLiveNetPreview.Text = $"Hesaplanan Net: {net:0.00}";
        }

        private async Task LoadStudentsAsync()
        {
            var students = await _examService.GetSelectableStudentsAsync(_currentUser);
            _cmbStudent.DisplayMember = "DisplayName";
            _cmbStudent.ValueMember = "StudentProfileId";
            _cmbStudent.DataSource = students;

            if (_currentUser.Role == UserRole.Student)
                _cmbStudent.Enabled = false;

            await RefreshExamsAsync();
        }

        private async Task RefreshExamsAsync()
        {
            if (_cmbStudent.SelectedValue is not int profileId)
            {
                _gridExams.DataSource = null;
                return;
            }

            var (results, summary) = await _examService.GetStudentExamsAsync(profileId);

            _lblTotalExams.Text = summary.TotalExamCount.ToString();
            _lblAvgNet.Text = $"{summary.AverageNet:0.00}";
            _lblMaxNet.Text = $"{summary.HighestNet:0.00}";
            _lblTrend.Text = summary.LatestTrendText;

            _gridExams.DataSource = results.Select(r => new
            {
                r.Id,
                Tarih = r.ExamDateText,
                DenemeAdi = r.ExamName,
                Tur = r.ExamType,
                Alan = r.Subject,
                Dogru = r.CorrectCount,
                Yanlis = r.WrongCount,
                Bos = r.EmptyCount,
                Net = $"{r.NetScore:0.00}"
            }).ToList();

            if (_gridExams.Columns["Id"] != null)
                _gridExams.Columns["Id"]!.Visible = false;
        }

        private async void BtnSaveExam_Click(object? sender, EventArgs e)
        {
            if (_cmbStudent.SelectedValue is not int profileId)
            {
                _lblFormStatus.ForeColor = Color.Crimson;
                _lblFormStatus.Text = "Önce bir öğrenci seçin.";
                return;
            }

            var res = await _examService.AddExamResultAsync(new AddMockExamRequest
            {
                StudentProfileId = profileId,
                ExamName = _txtExamName.Text,
                ExamType = _cmbExamType.SelectedItem?.ToString() ?? "YKS",
                Subject = _txtSubject.Text,
                ExamDate = _dtpExamDate.Value,
                CorrectCount = (int)_numCorrect.Value,
                WrongCount = (int)_numWrong.Value,
                EmptyCount = (int)_numEmpty.Value
            });

            _lblFormStatus.ForeColor = res.Success ? Color.FromArgb(22, 163, 74) : Color.Crimson;
            _lblFormStatus.Text = res.Message;

            if (res.Success)
                await RefreshExamsAsync();
        }

        private async void BtnDelete_Click(object? sender, EventArgs e)
        {
            if (_gridExams.CurrentRow?.Cells["Id"]?.Value is int examId)
            {
                await _examService.DeleteExamResultAsync(examId);
                await RefreshExamsAsync();
            }
        }
    }
}