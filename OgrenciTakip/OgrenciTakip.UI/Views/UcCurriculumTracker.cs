using Krypton.Toolkit;
using OgrenciTakip.Business.Services;
using OgrenciTakip.Data.Entities;
using OgrenciTakip.UI.Theme;
using ReaLTaiizor.Controls;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Panel = System.Windows.Forms.Panel;
using ProgressBar = System.Windows.Forms.ProgressBar;

namespace OgrenciTakip.UI.Views
{
    public class UcCurriculumTracker : UserControl
    {
        private readonly CurriculumService _curriculumService;
        private readonly User _currentUser;

        private KryptonComboBox _cmbStudent = null!;
        private FlowLayoutPanel _pnlSubjectCards = null!;
        private KryptonDataGridView _gridTopics = null!;
        private Label _lblSelectedSubject = null!;

        // Alt Yeni Konu Ekleme Kontrolleri
        private KryptonTextBox _txtNewSubject = null!;
        private KryptonTextBox _txtNewTopic = null!;
        private Label _lblStatus = null!;

        private List<SubjectTopicDto> _allTopics = new();
        private string _activeSubject = "ALL";

        public UcCurriculumTracker(CurriculumService curriculumService, User currentUser)
        {
            _curriculumService = curriculumService;
            _currentUser = currentUser;

            this.Dock = DockStyle.Fill;
            this.BackColor = AppTheme.CanvasBg;
            AppTheme.EnableDoubleBuffer(this);

            BuildLayout();
            _ = LoadStudentsAsync();
        }

        private void BuildLayout()
        {
            // 1. ÜST KONTROL ÇUBUĞU
            var pnlTopCard = new Panel
            {
                Dock = DockStyle.Top,
                Height = 68,
                Padding = new Padding(18, 12, 18, 12)
            };
            AppTheme.ApplyCardStyle(pnlTopCard, radius: 12);

            var lblStudent = new Label
            {
                Text = "Öğrenci:",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                Location = new Point(18, 22),
                AutoSize = true
            };

            _cmbStudent = new KryptonComboBox
            {
                Location = new Point(85, 18),
                Size = new Size(260, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            _cmbStudent.SelectedIndexChanged += async (s, e) => await RefreshTopicsAsync();

            var btnLoadPreset = new HopeButton
            {
                Text = "Hazır YKS Müfredatı Yükle",
                Size = new Size(215, 34),
                PrimaryColor = AppTheme.IndigoAccent,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnLoadPreset.Click += BtnLoadPreset_Click;

            pnlTopCard.Controls.AddRange(new Control[] { lblStudent, _cmbStudent, btnLoadPreset });
            pnlTopCard.Resize += (s, e) =>
            {
                btnLoadPreset.Location = new Point(pnlTopCard.Width - btnLoadPreset.Width - 18, 17);
            };

            // 2. ANA İÇERİK (SOL: DERS KARTLARI, SAĞ: KONU TABLOSU)
            var pnlBody = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.CanvasBg,
                Padding = new Padding(0, 12, 0, 0)
            };

            // Sol Panel: Ders İlerleme Kartları
            var pnlLeftWrap = new Panel
            {
                Dock = DockStyle.Left,
                Width = 300,
                Padding = new Padding(0, 0, 14, 0),
                BackColor = AppTheme.CanvasBg
            };

            var pnlSubjectsCard = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(14)
            };
            AppTheme.ApplyCardStyle(pnlSubjectsCard, radius: 12);

            var lblSubjectsTitle = new Label
            {
                Text = "Dersler ve İlerleme",
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                Dock = DockStyle.Top,
                Height = 32
            };

            _pnlSubjectCards = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Color.Transparent
            };
            AppTheme.EnableDoubleBuffer(_pnlSubjectCards);

            pnlSubjectsCard.Controls.Add(_pnlSubjectCards);
            pnlSubjectsCard.Controls.Add(lblSubjectsTitle);
            pnlLeftWrap.Controls.Add(pnlSubjectsCard);

            // Sağ Panel: Konu Listesi & Alt Ekleme Çubuğu
            var pnlRightCard = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(18)
            };
            AppTheme.ApplyCardStyle(pnlRightCard, radius: 12);

            var pnlTableHeader = new Panel { Dock = DockStyle.Top, Height = 38, BackColor = Color.Transparent };
            _lblSelectedSubject = new Label
            {
                Text = "Tüm Konular (Durumu değiştirmek için çift tıklayın)",
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                Location = new Point(0, 7),
                AutoSize = true
            };

            var btnToggle = new HopeButton
            {
                Text = "Durumu Değiştir",
                Size = new Size(135, 30),
                PrimaryColor = AppTheme.SuccessAccent,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnToggle.Click += async (s, e) => await ToggleSelectedTopicAsync();

            var btnDelete = new HopeButton
            {
                Text = "Sil",
                Size = new Size(65, 30),
                PrimaryColor = AppTheme.DangerAccent,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnDelete.Click += async (s, e) => await DeleteSelectedTopicAsync();

            pnlTableHeader.Controls.AddRange(new Control[] { _lblSelectedSubject, btnToggle, btnDelete });
            pnlTableHeader.Resize += (s, e) =>
            {
                btnDelete.Location = new Point(pnlTableHeader.Width - btnDelete.Width, 3);
                btnToggle.Location = new Point(btnDelete.Left - btnToggle.Width - 8, 3);
            };

            // Responsive Alt Yeni Konu Ekleme Çubuğu (Taşma Yapmaz)
            var pnlBottomWrap = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 68,
                BackColor = AppTheme.CanvasBg,
                Padding = new Padding(10)
            };

            var tblAdd = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = Color.Transparent
            };
            tblAdd.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32f));
            tblAdd.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46f));
            tblAdd.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130f));

            _txtNewSubject = new KryptonTextBox
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 8, 8, 8),
                Text = "TYT Matematik",
                PaletteMode = PaletteMode.Microsoft365Blue
            };

            _txtNewTopic = new KryptonTextBox
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 8, 8, 8),
                Text = "",
                PaletteMode = PaletteMode.Microsoft365Blue
            };

            var btnAddTopic = new HopeButton
            {
                Text = "+ Konu Ekle",
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 6, 0, 6),
                PrimaryColor = AppTheme.PrimaryAccent,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold)
            };
            btnAddTopic.Click += BtnAddTopic_Click;

            tblAdd.Controls.Add(_txtNewSubject, 0, 0);
            tblAdd.Controls.Add(_txtNewTopic, 1, 0);
            tblAdd.Controls.Add(btnAddTopic, 2, 0);
            pnlBottomWrap.Controls.Add(tblAdd);

            _lblStatus = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 20,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = AppTheme.SuccessAccent,
                Text = ""
            };

            _gridTopics = new KryptonDataGridView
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
            AppTheme.StyleDataGrid(_gridTopics);
            _gridTopics.CellFormatting += GridTopics_CellFormatting;
            _gridTopics.CellDoubleClick += async (s, e) =>
            {
                if (e.RowIndex >= 0) await ToggleSelectedTopicAsync();
            };

            pnlRightCard.Controls.Add(_gridTopics);
            pnlRightCard.Controls.Add(_lblStatus);
            pnlRightCard.Controls.Add(pnlBottomWrap);
            pnlRightCard.Controls.Add(pnlTableHeader);

            pnlBody.Controls.Add(pnlRightCard);
            pnlBody.Controls.Add(pnlLeftWrap);

            this.Controls.Add(pnlBody);
            this.Controls.Add(pnlTopCard);
        }

        private void GridTopics_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || _gridTopics.Columns[e.ColumnIndex].Name != "Durum") return;
            string val = e.Value?.ToString() ?? "";

            if (val.Contains("Tamamlandı"))
            {
                e.CellStyle.ForeColor = AppTheme.SuccessAccent;
                e.CellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            }
            else
            {
                e.CellStyle.ForeColor = AppTheme.WarningAccent;
                e.CellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            }
        }

        private async Task LoadStudentsAsync()
        {
            var students = await _curriculumService.GetSelectableStudentsAsync(_currentUser);
            _cmbStudent.DisplayMember = "DisplayName";
            _cmbStudent.ValueMember = "StudentProfileId";
            _cmbStudent.DataSource = students;

            if (_currentUser.Role == UserRole.Student)
                _cmbStudent.Enabled = false;

            await RefreshTopicsAsync();
        }

        private async Task RefreshTopicsAsync()
        {
            if (_cmbStudent.SelectedValue is not int profileId)
            {
                _allTopics.Clear();
                RenderSubjectCards();
                RenderTopicsGrid();
                return;
            }

            _allTopics = await _curriculumService.GetTopicsForStudentAsync(profileId);
            RenderSubjectCards();
            RenderTopicsGrid();
        }

        private void RenderSubjectCards()
        {
            _pnlSubjectCards.SuspendLayout();
            _pnlSubjectCards.Controls.Clear();

            int cardWidth = Math.Max(220, _pnlSubjectCards.ClientSize.Width - 8);

            // Tümü kartı
            int totalAll = _allTopics.Count;
            int doneAll = _allTopics.Count(t => t.IsCompleted);
            _pnlSubjectCards.Controls.Add(CreateSubjectCard("TÜM DERSLER", "ALL", doneAll, totalAll, cardWidth));

            // Ders bazlı kartlar
            var groups = _allTopics
                .GroupBy(t => t.Subject)
                .OrderBy(g => g.Key);

            foreach (var g in groups)
            {
                _pnlSubjectCards.Controls.Add(CreateSubjectCard(g.Key, g.Key, g.Count(x => x.IsCompleted), g.Count(), cardWidth));
            }

            _pnlSubjectCards.ResumeLayout(true);
        }

        private Panel CreateSubjectCard(string title, string filterKey, int done, int total, int width)
        {
            bool isActive = _activeSubject == filterKey;
            int pct = total == 0 ? 0 : (int)Math.Round((double)done / total * 100);

            var card = new Panel
            {
                Width = width,
                Height = 64,
                Margin = new Padding(0, 0, 0, 8),
                Cursor = Cursors.Hand
            };
            AppTheme.ApplyCardStyle(card, radius: 10, customBorder: isActive ? AppTheme.PrimaryAccent : AppTheme.CardBorder);
            card.BackColor = isActive ? Color.FromArgb(255, 247, 237) : Color.White;

            var lblName = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = isActive ? AppTheme.PrimaryAccent : AppTheme.TextPrimary,
                Location = new Point(12, 10),
                Size = new Size(width - 70, 20),
                Cursor = Cursors.Hand
            };

            var lblPct = new Label
            {
                Text = $"%{pct}",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = pct == 100 ? AppTheme.SuccessAccent : AppTheme.TextSecondary,
                Location = new Point(width - 52, 10),
                Size = new Size(42, 20),
                TextAlign = ContentAlignment.MiddleRight,
                Cursor = Cursors.Hand
            };

            var pb = new ProgressBar
            {
                Location = new Point(12, 34),
                Size = new Size(width - 24, 10),
                Minimum = 0,
                Maximum = 100,
                Value = Math.Clamp(pct, 0, 100)
            };

            var lblSub = new Label
            {
                Text = $"{done} / {total} konu tamamlandı",
                Font = new Font("Segoe UI", 7.5F),
                ForeColor = AppTheme.TextSecondary,
                Location = new Point(12, 46),
                AutoSize = true,
                Cursor = Cursors.Hand
            };

            void SelectSubject(object? s, EventArgs e)
            {
                _activeSubject = filterKey;
                _lblSelectedSubject.Text = filterKey == "ALL"
                    ? "Tüm Konular (Durumu değiştirmek için çift tıklayın)"
                    : $"{title} Konuları (Çift tıklayarak tamamlayın)";
                RenderSubjectCards();
                RenderTopicsGrid();
            }

            card.Click += SelectSubject;
            lblName.Click += SelectSubject;
            lblPct.Click += SelectSubject;
            lblSub.Click += SelectSubject;

            card.Controls.AddRange(new Control[] { lblName, lblPct, pb, lblSub });
            return card;
        }

        private void RenderTopicsGrid()
        {
            var list = _activeSubject == "ALL"
                ? _allTopics
                : _allTopics.Where(t => t.Subject == _activeSubject).ToList();

            _gridTopics.DataSource = list.Select(t => new
            {
                t.Id,
                Ders = t.Subject,
                Konu = t.TopicName,
                Durum = t.IsCompleted ? "● Tamamlandı" : "○ Devam Ediyor"
            }).ToList();

            if (_gridTopics.Columns["Id"] != null)
                _gridTopics.Columns["Id"]!.Visible = false;
        }

        private async Task ToggleSelectedTopicAsync()
        {
            if (_gridTopics.CurrentRow?.Cells["Id"]?.Value is not int id) return;
            await _curriculumService.ToggleTopicCompletionAsync(id);
            await RefreshTopicsAsync();
        }

        private async Task DeleteSelectedTopicAsync()
        {
            if (_gridTopics.CurrentRow?.Cells["Id"]?.Value is not int id) return;
            await _curriculumService.DeleteTopicAsync(id);
            await RefreshTopicsAsync();
        }

        private async void BtnAddTopic_Click(object? sender, EventArgs e)
        {
            if (_cmbStudent.SelectedValue is not int profileId) return;
            string subject = _txtNewSubject.Text.Trim();
            string topic = _txtNewTopic.Text.Trim();

            if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(topic))
            {
                _lblStatus.ForeColor = AppTheme.DangerAccent;
                _lblStatus.Text = "Ders ve konu alanları zorunludur.";
                return;
            }

            await _curriculumService.AddTopicAsync(profileId, subject, topic);
            _txtNewTopic.Text = "";
            _lblStatus.ForeColor = AppTheme.SuccessAccent;
            _lblStatus.Text = $"'{topic}' konusu eklendi.";
            await RefreshTopicsAsync();
        }

        private async void BtnLoadPreset_Click(object? sender, EventArgs e)
        {
            if (_cmbStudent.SelectedValue is not int profileId) return;
            int added = await _curriculumService.LoadDefaultYksCurriculumAsync(profileId);
            _lblStatus.ForeColor = AppTheme.SuccessAccent;
            _lblStatus.Text = added > 0
                ? $"{added} adet hazır YKS konusu eklendi."
                : "Hazır müfredat konuları zaten mevcut.";
            await RefreshTopicsAsync();
        }
    }
}