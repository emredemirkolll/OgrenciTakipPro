using Krypton.Toolkit;
using OgrenciTakip.Business.Services;
using OgrenciTakip.Data.Entities;
using OgrenciTakip.UI.Theme;
using ReaLTaiizor.Controls;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Panel = System.Windows.Forms.Panel;

namespace OgrenciTakip.UI.Views
{
    public class UcQuestionAndMistake : UserControl
    {
        private readonly QuestionAndMistakeService _service;
        private readonly User _currentUser;

        private KryptonComboBox _cmbStudent = null!;
        private HopeButton _btnTabLogs = null!;
        private HopeButton _btnTabMistakes = null!;
        private Panel _pnlLogsView = null!;
        private Panel _pnlMistakesView = null!;

        // Sekme 1: Soru Takip Çizelgesi Kontrolleri
        private Label _lblTotalSolved = null!;
        private Label _lblTotalAccuracy = null!;
        private Label _lblUnresolvedMistakes = null!;
        private KryptonDateTimePicker _dtLogDate = null!;
        private KryptonTextBox _txtLogSubject = null!;
        private KryptonTextBox _txtLogTopic = null!;
        private KryptonNumericUpDown _numCorrect = null!;
        private KryptonNumericUpDown _numWrong = null!;
        private KryptonDataGridView _gridLogs = null!;

        // Sekme 2: Hata Defteri Kontrolleri
        private KryptonTextBox _txtMistakeSubject = null!;
        private KryptonTextBox _txtMistakeTopic = null!;
        private KryptonComboBox _cmbErrorReason = null!;
        private KryptonTextBox _txtQuestionNote = null!;
        private KryptonTextBox _txtSolutionNote = null!;
        private Label _lblSelectedImageName = null!;
        private string? _selectedImagePath;
        private KryptonCheckBox _chkOnlyUnresolved = null!;
        private KryptonDataGridView _gridMistakes = null!;
        private PictureBox _picPreview = null!;
        private Label _lblMistakeDetail = null!;
        private List<MistakeRecordDto> _currentMistakes = new();

        public UcQuestionAndMistake(QuestionAndMistakeService service, User currentUser)
        {
            _service = service;
            _currentUser = currentUser;

            this.Dock = DockStyle.Fill;
            this.BackColor = AppTheme.CanvasBg;

            BuildLayout();
            _ = LoadStudentsAsync();
        }

        private void BuildLayout()
        {
            // Üst Kontrol & Sekme Geçiş Çubuğu
            var pnlTopCard = new Panel
            {
                Dock = DockStyle.Top,
                Height = 72,
                Padding = new Padding(18, 12, 18, 12)
            };
            AppTheme.ApplyCardStyle(pnlTopCard, radius: 12);

            var lblStudent = new Label
            {
                Text = "Öğrenci:",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                Location = new Point(18, 24),
                AutoSize = true
            };

            _cmbStudent = new KryptonComboBox
            {
                Location = new Point(85, 20),
                Size = new Size(255, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            _cmbStudent.SelectedIndexChanged += async (s, e) => await RefreshAllAsync();

            _btnTabLogs = new HopeButton
            {
                Text = "📝  Soru Takip Çizelgesi",
                Location = new Point(365, 16),
                Size = new Size(195, 38),
                PrimaryColor = AppTheme.PrimaryAccent,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };
            _btnTabLogs.Click += (s, e) => SwitchTab(showLogs: true);

            _btnTabMistakes = new HopeButton
            {
                Text = "📕  Hata Defteri",
                Location = new Point(570, 16),
                Size = new Size(165, 38),
                PrimaryColor = Color.FromArgb(100, 116, 139),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };
            _btnTabMistakes.Click += (s, e) => SwitchTab(showLogs: false);

            pnlTopCard.Controls.AddRange(new Control[] { lblStudent, _cmbStudent, _btnTabLogs, _btnTabMistakes });

            // Özet KPI Şeridi
            var pnlStats = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 92,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 12, 0, 10)
            };

            _lblTotalSolved = CreateMiniStat(pnlStats, "Toplam Çözülen Soru", "0 Soru", AppTheme.PrimaryAccent);
            _lblTotalAccuracy = CreateMiniStat(pnlStats, "Genel Doğruluk Oranı", "%0", AppTheme.SuccessAccent);
            _lblUnresolvedMistakes = CreateMiniStat(pnlStats, "Tekrar Bekleyen Hata", "0 Soru", AppTheme.DangerAccent);

            // İçerik Kapsayıcı
            var pnlContainer = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.CanvasBg
            };

            _pnlLogsView = BuildLogsView();
            _pnlMistakesView = BuildMistakesView();
            _pnlMistakesView.Visible = false;

            pnlContainer.Controls.Add(_pnlMistakesView);
            pnlContainer.Controls.Add(_pnlLogsView);

            this.Controls.Add(pnlContainer);
            this.Controls.Add(pnlStats);
            this.Controls.Add(pnlTopCard);
        }

        private static Label CreateMiniStat(Control parent, string title, string val, Color accent)
        {
            var card = new Panel
            {
                Width = 235,
                Height = 70,
                Margin = new Padding(0, 0, 14, 0)
            };
            AppTheme.ApplyCardStyle(card, radius: 10);

            var lblT = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = AppTheme.TextSecondary,
                Location = new Point(14, 10),
                AutoSize = true
            };

            var lblV = new Label
            {
                Text = val,
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = accent,
                Location = new Point(14, 32),
                Size = new Size(205, 26)
            };

            card.Controls.AddRange(new Control[] { lblT, lblV });
            parent.Controls.Add(card);
            return lblV;
        }

        private Panel BuildLogsView()
        {
            var root = new Panel { Dock = DockStyle.Fill, BackColor = AppTheme.CanvasBg };

            // Sağ: Günlük Soru Giriş Kartı
            var pnlRightWrap = new Panel
            {
                Dock = DockStyle.Right,
                Width = 315,
                Padding = new Padding(14, 0, 0, 0),
                BackColor = AppTheme.CanvasBg
            };

            var pnlFormCard = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18) };
            AppTheme.ApplyCardStyle(pnlFormCard, radius: 12);

            var lblHeader = new Label
            {
                Text = "+ Günlük Soru Kaydı Ekle",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                Location = new Point(18, 16),
                AutoSize = true
            };
            pnlFormCard.Controls.Add(lblHeader);

            int y = 52;
            AddFieldLabel(pnlFormCard, "Tarih", ref y);
            _dtLogDate = new KryptonDateTimePicker
            {
                Location = new Point(18, y),
                Size = new Size(260, 28),
                Format = DateTimePickerFormat.Short,
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            pnlFormCard.Controls.Add(_dtLogDate);
            y += 38;

            AddFieldLabel(pnlFormCard, "Ders *", ref y);
            _txtLogSubject = new KryptonTextBox
            {
                Location = new Point(18, y),
                Size = new Size(260, 28),
                Text = "TYT Matematik",
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            pnlFormCard.Controls.Add(_txtLogSubject);
            y += 38;

            AddFieldLabel(pnlFormCard, "Konu", ref y);
            _txtLogTopic = new KryptonTextBox
            {
                Location = new Point(18, y),
                Size = new Size(260, 28),
                Text = "Problemler",
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            pnlFormCard.Controls.Add(_txtLogTopic);
            y += 38;

            AddFieldLabel(pnlFormCard, "Doğru Sayısı", ref y);
            _numCorrect = new KryptonNumericUpDown
            {
                Location = new Point(18, y),
                Size = new Size(120, 28),
                Minimum = 0,
                Maximum = 500,
                Value = 32,
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            pnlFormCard.Controls.Add(_numCorrect);
            y += 38;

            AddFieldLabel(pnlFormCard, "Yanlış Sayısı", ref y);
            _numWrong = new KryptonNumericUpDown
            {
                Location = new Point(18, y),
                Size = new Size(120, 28),
                Minimum = 0,
                Maximum = 500,
                Value = 8,
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            pnlFormCard.Controls.Add(_numWrong);
            y += 46;

            var btnSaveLog = new HopeButton
            {
                Text = "Çizelgeye Kaydet",
                Location = new Point(18, y),
                Size = new Size(260, 38),
                PrimaryColor = AppTheme.PrimaryAccent,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
            };
            btnSaveLog.Click += BtnSaveLog_Click;
            pnlFormCard.Controls.Add(btnSaveLog);

            pnlRightWrap.Controls.Add(pnlFormCard);

            // Sol: Çizelge Tablosu
            var pnlTableCard = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18) };
            AppTheme.ApplyCardStyle(pnlTableCard, radius: 12);

            var pnlTopBar = new Panel { Dock = DockStyle.Top, Height = 40, BackColor = Color.Transparent };
            var lblListTitle = new Label
            {
                Text = "Çözülen Soru Geçmişi",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                Location = new Point(0, 6),
                AutoSize = true
            };

            var btnDelLog = new HopeButton
            {
                Text = "Seçili Kaydı Sil",
                Location = new Point(450, 2),
                Size = new Size(140, 32),
                PrimaryColor = AppTheme.DangerAccent,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnDelLog.Click += BtnDelLog_Click;

            pnlTopBar.Controls.AddRange(new Control[] { lblListTitle, btnDelLog });

            _gridLogs = new KryptonDataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            AppTheme.StyleDataGrid(_gridLogs);

            pnlTableCard.Controls.Add(_gridLogs);
            pnlTableCard.Controls.Add(pnlTopBar);

            root.Controls.Add(pnlTableCard);
            root.Controls.Add(pnlRightWrap);
            return root;
        }

        private Panel BuildMistakesView()
        {
            var root = new Panel { Dock = DockStyle.Fill, BackColor = AppTheme.CanvasBg };

            // Sağ: Yeni Hata Kaydı & Görsel Ekleme Kartı
            var pnlRightWrap = new Panel
            {
                Dock = DockStyle.Right,
                Width = 330,
                Padding = new Padding(14, 0, 0, 0),
                BackColor = AppTheme.CanvasBg
            };

            var pnlFormCard = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18), AutoScroll = true };
            AppTheme.ApplyCardStyle(pnlFormCard, radius: 12);

            var lblHeader = new Label
            {
                Text = "+ Hata Defterine Soru Ekle",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                Location = new Point(18, 14),
                AutoSize = true
            };
            pnlFormCard.Controls.Add(lblHeader);

            int y = 46;
            AddFieldLabel(pnlFormCard, "Ders *", ref y);
            _txtMistakeSubject = new KryptonTextBox
            {
                Location = new Point(18, y),
                Size = new Size(275, 28),
                Text = "AYT Fizik",
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            pnlFormCard.Controls.Add(_txtMistakeSubject);
            y += 34;

            AddFieldLabel(pnlFormCard, "Konu *", ref y);
            _txtMistakeTopic = new KryptonTextBox
            {
                Location = new Point(18, y),
                Size = new Size(275, 28),
                Text = "Çembersel Hareket",
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            pnlFormCard.Controls.Add(_txtMistakeTopic);
            y += 34;

            AddFieldLabel(pnlFormCard, "Hata Nedeni", ref y);
            _cmbErrorReason = new KryptonComboBox
            {
                Location = new Point(18, y),
                Size = new Size(275, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            _cmbErrorReason.Items.AddRange(new object[] { "Konu Eksiği", "Dikkat Hatası", "İşlem Hatası", "Formül Unutma", "Süre Yetmedi" });
            _cmbErrorReason.SelectedIndex = 0;
            pnlFormCard.Controls.Add(_cmbErrorReason);
            y += 34;

            AddFieldLabel(pnlFormCard, "Soru Özeti / Nerede Takıldım?", ref y);
            _txtQuestionNote = new KryptonTextBox
            {
                Location = new Point(18, y),
                Size = new Size(275, 28),
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            pnlFormCard.Controls.Add(_txtQuestionNote);
            y += 34;

            AddFieldLabel(pnlFormCard, "Doğru Çözüm İpucu", ref y);
            _txtSolutionNote = new KryptonTextBox
            {
                Location = new Point(18, y),
                Size = new Size(275, 28),
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            pnlFormCard.Controls.Add(_txtSolutionNote);
            y += 36;

            var btnPickImage = new HopeButton
            {
                Text = "🖼️ Soru Görseli Seç (Opsiyonel)",
                Location = new Point(18, y),
                Size = new Size(275, 32),
                PrimaryColor = AppTheme.IndigoAccent,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold)
            };
            btnPickImage.Click += BtnPickImage_Click;
            pnlFormCard.Controls.Add(btnPickImage);
            y += 34;

            _lblSelectedImageName = new Label
            {
                Text = "Görsel seçilmedi",
                Font = new Font("Segoe UI", 7.5F, FontStyle.Italic),
                ForeColor = AppTheme.TextSecondary,
                Location = new Point(18, y),
                Size = new Size(275, 18)
            };
            pnlFormCard.Controls.Add(_lblSelectedImageName);
            y += 24;

            var btnSaveMistake = new HopeButton
            {
                Text = "Hata Defterine Kaydet",
                Location = new Point(18, y),
                Size = new Size(275, 38),
                PrimaryColor = AppTheme.DangerAccent,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
            };
            btnSaveMistake.Click += BtnSaveMistake_Click;
            pnlFormCard.Controls.Add(btnSaveMistake);

            pnlRightWrap.Controls.Add(pnlFormCard);

            // Sol: Hata Listesi + Alt Görsel/Çözüm Önizleme Kartı
            var pnlLeftCard = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18) };
            AppTheme.ApplyCardStyle(pnlLeftCard, radius: 12);

            var pnlHeaderBar = new Panel { Dock = DockStyle.Top, Height = 42, BackColor = Color.Transparent };

            _chkOnlyUnresolved = new KryptonCheckBox
            {
                Text = "Sadece Tekrar Bekleyenleri Göster",
                Location = new Point(0, 10),
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            _chkOnlyUnresolved.CheckedChanged += async (s, e) => await LoadMistakesAsync();

            var btnToggleResolved = new HopeButton
            {
                Text = "✓ Öğrenildi / Tekrar İşaretle",
                Location = new Point(260, 4),
                Size = new Size(205, 32),
                PrimaryColor = AppTheme.SuccessAccent,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold)
            };
            btnToggleResolved.Click += BtnToggleResolved_Click;

            var btnDelMistake = new HopeButton
            {
                Text = "Sil",
                Location = new Point(472, 4),
                Size = new Size(70, 32),
                PrimaryColor = AppTheme.DangerAccent,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold)
            };
            btnDelMistake.Click += BtnDelMistake_Click;

            pnlHeaderBar.Controls.AddRange(new Control[] { _chkOnlyUnresolved, btnToggleResolved, btnDelMistake });

            // Alt Önizleme Paneli (Seçilen sorunun notu ve varsa fotoğrafı)
            var pnlPreview = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 140,
                BackColor = AppTheme.CanvasBg,
                Padding = new Padding(10)
            };

            _picPreview = new PictureBox
            {
                Dock = DockStyle.Right,
                Width = 170,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            _lblMistakeDetail = new Label
            {
                Dock = DockStyle.Fill,
                Text = "Detayını ve çözüm notunu görmek için tablodan bir soru seçin.",
                Font = new Font("Segoe UI", 9F),
                ForeColor = AppTheme.TextPrimary
            };

            pnlPreview.Controls.Add(_lblMistakeDetail);
            pnlPreview.Controls.Add(_picPreview);

            _gridMistakes = new KryptonDataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            AppTheme.StyleDataGrid(_gridMistakes);
            _gridMistakes.SelectionChanged += GridMistakes_SelectionChanged;

            pnlLeftCard.Controls.Add(_gridMistakes);
            pnlLeftCard.Controls.Add(pnlPreview);
            pnlLeftCard.Controls.Add(pnlHeaderBar);

            root.Controls.Add(pnlLeftCard);
            root.Controls.Add(pnlRightWrap);
            return root;
        }

        private static void AddFieldLabel(Control parent, string text, ref int y)
        {
            parent.Controls.Add(new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = AppTheme.TextSecondary,
                Location = new Point(18, y),
                AutoSize = true
            });
            y += 18;
        }

        private void SwitchTab(bool showLogs)
        {
            _pnlLogsView.Visible = showLogs;
            _pnlMistakesView.Visible = !showLogs;

            _btnTabLogs.PrimaryColor = showLogs ? AppTheme.PrimaryAccent : Color.FromArgb(100, 116, 139);
            _btnTabMistakes.PrimaryColor = !showLogs ? AppTheme.DangerAccent : Color.FromArgb(100, 116, 139);
        }

        private async Task LoadStudentsAsync()
        {
            var students = await _service.GetSelectableStudentsAsync(_currentUser);
            _cmbStudent.DisplayMember = "DisplayName";
            _cmbStudent.ValueMember = "StudentProfileId";
            _cmbStudent.DataSource = students;

            if (_currentUser.Role == UserRole.Student)
                _cmbStudent.Enabled = false;

            await RefreshAllAsync();
        }

        private async Task RefreshAllAsync()
        {
            await LoadLogsAsync();
            await LoadMistakesAsync();
        }

        private async Task LoadLogsAsync()
        {
            if (_cmbStudent.SelectedValue is not int profileId) return;

            var logs = await _service.GetQuestionLogsAsync(profileId);
            int totalSolved = logs.Sum(x => x.SolvedCount);
            int totalCorrect = logs.Sum(x => x.CorrectCount);
            int accuracy = totalSolved == 0 ? 0 : (int)Math.Round((double)totalCorrect / totalSolved * 100);

            _lblTotalSolved.Text = $"{totalSolved} Soru";
            _lblTotalAccuracy.Text = $"%{accuracy}";

            _gridLogs.DataSource = logs.Select(x => new
            {
                x.Id,
                Tarih = x.DateText,
                Ders = x.Subject,
                Konu = x.Topic,
                Toplam = x.SolvedCount,
                Dogru = x.CorrectCount,
                Yanlis = x.WrongCount,
                Basari = x.AccuracyText
            }).ToList();

            if (_gridLogs.Columns["Id"] != null)
                _gridLogs.Columns["Id"]!.Visible = false;
        }

        private async Task LoadMistakesAsync()
        {
            if (_cmbStudent.SelectedValue is not int profileId) return;

            var allMistakes = await _service.GetMistakesAsync(profileId, onlyUnresolved: false);
            _lblUnresolvedMistakes.Text = $"{allMistakes.Count(x => !x.IsResolved)} Soru";

            _currentMistakes = _chkOnlyUnresolved.Checked
                ? allMistakes.Where(x => !x.IsResolved).ToList()
                : allMistakes;

            _gridMistakes.DataSource = _currentMistakes.Select(x => new
            {
                x.Id,
                Durum = x.StatusText,
                Tarih = x.DateText,
                Ders = x.Subject,
                Konu = x.Topic,
                HataNedeni = x.ErrorReason
            }).ToList();

            if (_gridMistakes.Columns["Id"] != null)
                _gridMistakes.Columns["Id"]!.Visible = false;
        }

        private void GridMistakes_SelectionChanged(object? sender, EventArgs e)
        {
            if (_gridMistakes.CurrentRow?.Cells["Id"]?.Value is not int id) return;
            var item = _currentMistakes.FirstOrDefault(x => x.Id == id);
            if (item == null) return;

            _lblMistakeDetail.Text =
                $"📌 {item.Subject} — {item.Topic} ({item.ErrorReason})\n" +
                $"• Takılınan Nokta: {(string.IsNullOrWhiteSpace(item.QuestionNote) ? "-" : item.QuestionNote)}\n" +
                $"• Çözüm İpucu: {(string.IsNullOrWhiteSpace(item.SolutionNote) ? "-" : item.SolutionNote)}";

            if (!string.IsNullOrWhiteSpace(item.ImagePath) && File.Exists(item.ImagePath))
            {
                _picPreview.ImageLocation = item.ImagePath;
            }
            else
            {
                _picPreview.Image = null;
            }
        }

        private async void BtnSaveLog_Click(object? sender, EventArgs e)
        {
            if (_cmbStudent.SelectedValue is not int profileId) return;

            var res = await _service.AddQuestionLogAsync(
                profileId,
                _dtLogDate.Value,
                _txtLogSubject.Text,
                _txtLogTopic.Text,
                (int)_numCorrect.Value,
                (int)_numWrong.Value);

            if (!res.Success)
            {
                MessageBox.Show(res.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            await LoadLogsAsync();
        }

        private async void BtnDelLog_Click(object? sender, EventArgs e)
        {
            if (_gridLogs.CurrentRow?.Cells["Id"]?.Value is not int logId) return;
            await _service.DeleteQuestionLogAsync(logId);
            await LoadLogsAsync();
        }

        private void BtnPickImage_Click(object? sender, EventArgs e)
        {
            using var dlg = new OpenFileDialog
            {
                Title = "Soru Görseli Seç",
                Filter = "Resim Dosyaları|*.png;*.jpg;*.jpeg;*.bmp"
            };

            if (dlg.ShowDialog() == DialogResult.OK)
            {
                _selectedImagePath = dlg.FileName;
                _lblSelectedImageName.Text = Path.GetFileName(dlg.FileName);
            }
        }

        private async void BtnSaveMistake_Click(object? sender, EventArgs e)
        {
            if (_cmbStudent.SelectedValue is not int profileId) return;

            var res = await _service.AddMistakeAsync(
                profileId,
                _txtMistakeSubject.Text,
                _txtMistakeTopic.Text,
                _cmbErrorReason.SelectedItem?.ToString() ?? "Konu Eksiği",
                _txtQuestionNote.Text,
                _txtSolutionNote.Text,
                _selectedImagePath);

            if (!res.Success)
            {
                MessageBox.Show(res.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _txtQuestionNote.Text = "";
            _txtSolutionNote.Text = "";
            _selectedImagePath = null;
            _lblSelectedImageName.Text = "Görsel seçilmedi";
            await LoadMistakesAsync();
        }

        private async void BtnToggleResolved_Click(object? sender, EventArgs e)
        {
            if (_gridMistakes.CurrentRow?.Cells["Id"]?.Value is not int id) return;
            await _service.ToggleMistakeResolvedAsync(id);
            await LoadMistakesAsync();
        }

        private async void BtnDelMistake_Click(object? sender, EventArgs e)
        {
            if (_gridMistakes.CurrentRow?.Cells["Id"]?.Value is not int id) return;
            await _service.DeleteMistakeAsync(id);
            await LoadMistakesAsync();
        }
    }
}
