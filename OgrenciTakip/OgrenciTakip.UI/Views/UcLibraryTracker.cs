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

namespace OgrenciTakip.UI.Views
{
    public class UcLibraryTracker : UserControl
    {
        private readonly LibraryService _libraryService;
        private readonly User _currentUser;

        private KryptonComboBox _cmbStudent = null!;
        private string _statusFilter = "ALL";
        private HopeButton _btnAll = null!, _btnReading = null!, _btnToRead = null!, _btnDone = null!;

        private Label _lblTotalBooks = null!, _lblCompletedBooks = null!, _lblReadingBooks = null!, _lblTotalPages = null!;
        private KryptonDataGridView _gridBooks = null!;
        private KryptonNumericUpDown _numUpdatePages = null!;
        private Label _lblSelectedBookInfo = null!;

        // Yeni kitap ekleme kontrolleri
        private KryptonTextBox _txtTitle = null!;
        private KryptonTextBox _txtAuthor = null!;
        private KryptonComboBox _cmbCategory = null!;
        private KryptonNumericUpDown _numTotalPages = null!;
        private KryptonCheckBox _chkCoachRec = null!;
        private KryptonTextBox _txtNotes = null!;

        private List<BookItemDto> _currentBooks = new();

        public UcLibraryTracker(LibraryService libraryService, User currentUser)
        {
            _libraryService = libraryService;
            _currentUser = currentUser;

            this.Dock = DockStyle.Fill;
            this.BackColor = AppTheme.CanvasBg;

            BuildLayout();
            _ = LoadStudentsAsync();
        }

        private void BuildLayout()
        {
            // Üst Kontrol & Raf Filtresi Kartı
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
                Size = new Size(250, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            _cmbStudent.SelectedIndexChanged += async (s, e) => await RefreshLibraryAsync();

            _btnAll = CreateFilterBtn("Tümü", 360, 18, "ALL", true);
            _btnReading = CreateFilterBtn("Okunuyor", 445, 18, "Okunuyor", false);
            _btnToRead = CreateFilterBtn("Okunacak", 545, 18, "Okunacak", false);
            _btnDone = CreateFilterBtn("Tamamlandı", 645, 18, "Tamamlandı", false);

            pnlTopCard.Controls.AddRange(new Control[]
            {
                lblStudent, _cmbStudent,
                _btnAll, _btnReading, _btnToRead, _btnDone
            });

            // 4 Özet İstatistik Kartı
            var pnlStats = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 92,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 12, 0, 10)
            };

            _lblTotalBooks = CreateStatCard(pnlStats, "Kütüphanedeki Kitap", "0", AppTheme.IndigoAccent);
            _lblReadingBooks = CreateStatCard(pnlStats, "Şu An Okunan", "0", AppTheme.PrimaryAccent);
            _lblCompletedBooks = CreateStatCard(pnlStats, "Bitirilen Kitap", "0", AppTheme.SuccessAccent);
            _lblTotalPages = CreateStatCard(pnlStats, "Toplam Okunan Sayfa", "0 sf", AppTheme.PurpleAccent);

            // Ana İçerik Alanı
            var pnlBody = new Panel { Dock = DockStyle.Fill, BackColor = AppTheme.CanvasBg };

            // Sağ: Yeni Kitap / Koç Önerisi Ekleme Kartı
            var pnlRightWrap = new Panel
            {
                Dock = DockStyle.Right,
                Width = 315,
                Padding = new Padding(14, 0, 0, 0),
                BackColor = AppTheme.CanvasBg
            };

            var pnlFormCard = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18) };
            AppTheme.ApplyCardStyle(pnlFormCard, radius: 12);

            bool isCoachOrAdmin = _currentUser.Role == UserRole.Admin || _currentUser.Role == UserRole.Coach;

            var lblFormHeader = new Label
            {
                Text = isCoachOrAdmin ? "+ Kitap Ekle / Öner" : "+ Kitaplığıma Ekle",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                Location = new Point(18, 16),
                AutoSize = true
            };
            pnlFormCard.Controls.Add(lblFormHeader);

            int y = 52;
            AddLabel(pnlFormCard, "Kitap Adı *", ref y);
            _txtTitle = new KryptonTextBox
            {
                Location = new Point(18, y),
                Size = new Size(260, 28),
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            pnlFormCard.Controls.Add(_txtTitle);
            y += 36;

            AddLabel(pnlFormCard, "Yazar *", ref y);
            _txtAuthor = new KryptonTextBox
            {
                Location = new Point(18, y),
                Size = new Size(260, 28),
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            pnlFormCard.Controls.Add(_txtAuthor);
            y += 36;

            AddLabel(pnlFormCard, "Kategori", ref y);
            _cmbCategory = new KryptonComboBox
            {
                Location = new Point(18, y),
                Size = new Size(260, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            _cmbCategory.Items.AddRange(new object[]
            {
                "Roman / Edebiyat", "Kişisel Gelişim & Motivasyon", "Bilim & Popüler Kültür", "Tarih & Felsefe", "Deneme / Biyografi"
            });
            _cmbCategory.SelectedIndex = 0;
            pnlFormCard.Controls.Add(_cmbCategory);
            y += 36;

            AddLabel(pnlFormCard, "Toplam Sayfa Sayısı", ref y);
            _numTotalPages = new KryptonNumericUpDown
            {
                Location = new Point(18, y),
                Size = new Size(130, 28),
                Minimum = 10,
                Maximum = 3000,
                Increment = 10,
                Value = 220,
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            pnlFormCard.Controls.Add(_numTotalPages);
            y += 36;

            _chkCoachRec = new KryptonCheckBox
            {
                Text = "Koç Önerisi Olarak İşaretle",
                Location = new Point(18, y),
                Checked = isCoachOrAdmin,
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            pnlFormCard.Controls.Add(_chkCoachRec);
            y += 30;

            AddLabel(pnlFormCard, "Okuma Notu / Öneri Sebebi", ref y);
            _txtNotes = new KryptonTextBox
            {
                Location = new Point(18, y),
                Size = new Size(260, 28),
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            pnlFormCard.Controls.Add(_txtNotes);
            y += 42;

            var btnAddBook = new HopeButton
            {
                Text = "Kütüphaneye Kaydet",
                Location = new Point(18, y),
                Size = new Size(260, 38),
                PrimaryColor = AppTheme.PrimaryAccent,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
            };
            btnAddBook.Click += BtnAddBook_Click;
            pnlFormCard.Controls.Add(btnAddBook);

            pnlRightWrap.Controls.Add(pnlFormCard);

            // Sol: Kitap Listesi Tablosu + Alt Sayfa İlerleme Çubuğu
            var pnlLeftCard = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18) };
            AppTheme.ApplyCardStyle(pnlLeftCard, radius: 12);

            var lblTableHeader = new Label
            {
                Text = "📚  Okuma Listesi & Sayfa Takibi",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                Dock = DockStyle.Top,
                Height = 34
            };

            // Alt Sayfa Güncelleme & Bitirme Çubuğu
            var pnlBottomActions = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 64,
                BackColor = AppTheme.CanvasBg,
                Padding = new Padding(12)
            };

            _lblSelectedBookInfo = new Label
            {
                Text = "Sayfa güncellemek için tablodan bir kitap seçin:",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                Location = new Point(12, 8),
                Size = new Size(560, 18)
            };

            var lblPagePrefix = new Label
            {
                Text = "Okunan Sayfa:",
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = AppTheme.TextSecondary,
                Location = new Point(12, 33),
                AutoSize = true
            };

            _numUpdatePages = new KryptonNumericUpDown
            {
                Location = new Point(98, 29),
                Size = new Size(90, 26),
                Minimum = 0,
                Maximum = 3000,
                Increment = 5,
                PaletteMode = PaletteMode.Microsoft365Blue
            };

            var btnSavePage = new HopeButton
            {
                Text = "Sayfayı Güncelle",
                Location = new Point(196, 28),
                Size = new Size(135, 28),
                PrimaryColor = AppTheme.IndigoAccent,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold)
            };
            btnSavePage.Click += BtnSavePage_Click;

            var btnFinishBook = new HopeButton
            {
                Text = "✓ Kitabı Bitir",
                Location = new Point(338, 28),
                Size = new Size(115, 28),
                PrimaryColor = AppTheme.SuccessAccent,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold)
            };
            btnFinishBook.Click += BtnFinishBook_Click;

            var btnDeleteBook = new HopeButton
            {
                Text = "Sil",
                Location = new Point(460, 28),
                Size = new Size(65, 28),
                PrimaryColor = AppTheme.DangerAccent,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold)
            };
            btnDeleteBook.Click += BtnDeleteBook_Click;

            pnlBottomActions.Controls.AddRange(new Control[]
            {
                _lblSelectedBookInfo, lblPagePrefix, _numUpdatePages,
                btnSavePage, btnFinishBook, btnDeleteBook
            });

            _gridBooks = new KryptonDataGridView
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
            AppTheme.StyleDataGrid(_gridBooks);
            _gridBooks.SelectionChanged += GridBooks_SelectionChanged;

            pnlLeftCard.Controls.Add(_gridBooks);
            pnlLeftCard.Controls.Add(pnlBottomActions);
            pnlLeftCard.Controls.Add(lblTableHeader);

            pnlBody.Controls.Add(pnlLeftCard);
            pnlBody.Controls.Add(pnlRightWrap);

            this.Controls.Add(pnlBody);
            this.Controls.Add(pnlStats);
            this.Controls.Add(pnlTopCard);
        }

        private HopeButton CreateFilterBtn(string text, int x, int y, string key, bool active)
        {
            var btn = new HopeButton
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(text.Length > 8 ? 105 : 88, 32),
                PrimaryColor = active ? AppTheme.TextPrimary : Color.FromArgb(226, 232, 240),
                TextColor = active ? Color.White : AppTheme.TextPrimary,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold)
            };
            btn.Click += async (s, e) =>
            {
                _statusFilter = key;
                UpdateFilterStyles();
                await RefreshLibraryAsync();
            };
            return btn;
        }

        private void UpdateFilterStyles()
        {
            SetFilterStyle(_btnAll, _statusFilter == "ALL");
            SetFilterStyle(_btnReading, _statusFilter == "Okunuyor");
            SetFilterStyle(_btnToRead, _statusFilter == "Okunacak");
            SetFilterStyle(_btnDone, _statusFilter == "Tamamlandı");
        }

        private static void SetFilterStyle(HopeButton btn, bool active)
        {
            btn.PrimaryColor = active ? AppTheme.TextPrimary : Color.FromArgb(226, 232, 240);
            btn.TextColor = active ? Color.White : AppTheme.TextPrimary;
        }

        private static Label CreateStatCard(Control parent, string title, string val, Color accent)
        {
            var card = new Panel
            {
                Width = 225,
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
                Size = new Size(195, 26)
            };

            card.Controls.AddRange(new Control[] { lblT, lblV });
            parent.Controls.Add(card);
            return lblV;
        }

        private static void AddLabel(Control parent, string text, ref int y)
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

        private async Task LoadStudentsAsync()
        {
            var students = await _libraryService.GetSelectableStudentsAsync(_currentUser);
            _cmbStudent.DisplayMember = "DisplayName";
            _cmbStudent.ValueMember = "StudentProfileId";
            _cmbStudent.DataSource = students;

            if (_currentUser.Role == UserRole.Student)
                _cmbStudent.Enabled = false;

            await RefreshLibraryAsync();
        }

        private async Task RefreshLibraryAsync()
        {
            if (_cmbStudent.SelectedValue is not int profileId) return;

            var summary = await _libraryService.GetLibraryAsync(profileId, _statusFilter);

            _lblTotalBooks.Text = summary.TotalBooks.ToString();
            _lblReadingBooks.Text = summary.ReadingBooks.ToString();
            _lblCompletedBooks.Text = summary.CompletedBooks.ToString();
            _lblTotalPages.Text = $"{summary.TotalPagesRead} sf";

            _currentBooks = summary.Books;

            _gridBooks.DataSource = _currentBooks.Select(b => new
            {
                b.Id,
                Durum = b.Status,
                KitapAdi = b.Title,
                Yazar = b.Author,
                Kategori = b.Category,
                Ilerleme = b.ProgressText,
                Kaynak = b.SourceBadge
            }).ToList();

            if (_gridBooks.Columns["Id"] != null)
                _gridBooks.Columns["Id"]!.Visible = false;
        }

        private void GridBooks_SelectionChanged(object? sender, EventArgs e)
        {
            if (_gridBooks.CurrentRow?.Cells["Id"]?.Value is not int id) return;
            var book = _currentBooks.FirstOrDefault(b => b.Id == id);
            if (book == null) return;

            _lblSelectedBookInfo.Text = $"Seçili Kitap: {book.Title} ({book.Author}) — {book.ProgressText}";
            _numUpdatePages.Maximum = Math.Max(book.TotalPages, 1);
            _numUpdatePages.Value = Math.Min(book.PagesRead, book.TotalPages);
        }

        private async void BtnAddBook_Click(object? sender, EventArgs e)
        {
            if (_cmbStudent.SelectedValue is not int profileId) return;

            var res = await _libraryService.AddBookAsync(
                profileId,
                _txtTitle.Text,
                _txtAuthor.Text,
                _cmbCategory.SelectedItem?.ToString() ?? "Roman / Edebiyat",
                (int)_numTotalPages.Value,
                _chkCoachRec.Checked,
                _txtNotes.Text);

            if (!res.Success)
            {
                MessageBox.Show(res.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _txtTitle.Text = "";
            _txtAuthor.Text = "";
            _txtNotes.Text = "";
            await RefreshLibraryAsync();
        }

        private async void BtnSavePage_Click(object? sender, EventArgs e)
        {
            if (_gridBooks.CurrentRow?.Cells["Id"]?.Value is not int bookId) return;
            await _libraryService.UpdateReadingProgressAsync(bookId, (int)_numUpdatePages.Value);
            await RefreshLibraryAsync();
        }

        private async void BtnFinishBook_Click(object? sender, EventArgs e)
        {
            if (_gridBooks.CurrentRow?.Cells["Id"]?.Value is not int bookId) return;
            await _libraryService.MarkBookFinishedAsync(bookId);
            await RefreshLibraryAsync();
        }

        private async void BtnDeleteBook_Click(object? sender, EventArgs e)
        {
            if (_gridBooks.CurrentRow?.Cells["Id"]?.Value is not int bookId) return;
            await _libraryService.DeleteBookAsync(bookId);
            await RefreshLibraryAsync();
        }
    }
}