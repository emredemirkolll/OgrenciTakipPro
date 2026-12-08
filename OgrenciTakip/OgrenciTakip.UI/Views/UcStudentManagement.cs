using Krypton.Toolkit;
using OgrenciTakip.Business.Services;
using OgrenciTakip.Data.Entities;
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
    public class UcStudentManagement : UserControl
    {
        private readonly StudentManagementService _studentService;
        private readonly User _currentUser;

        private KryptonDataGridView _gridStudents = null!;
        private MaterialTextBoxEdit _txtSearch = null!;
        private MaterialTextBoxEdit _txtFullName = null!;
        private MaterialTextBoxEdit _txtEmail = null!;
        private MaterialTextBoxEdit _txtPassword = null!;
        private ComboBox _cmbExamType = null!;
        private ComboBox _cmbGradeLevel = null!;
        private MaterialTextBoxEdit _txtPhone = null!;
        private MaterialTextBoxEdit _txtGoal = null!;
        private ComboBox _cmbCoach = null!;
        private Label _lblFormStatus = null!;

        private List<StudentListItemDto> _allStudents = new();

        public UcStudentManagement(StudentManagementService studentService, User currentUser)
        {
            _studentService = studentService;
            _currentUser = currentUser;
            this.Dock = DockStyle.Fill;
            this.BackColor = Color.FromArgb(241, 245, 249);

            BuildLayout();
            _ = LoadInitialDataAsync();
        }

        private void BuildLayout()
        {
            // Sağ Panel: Yeni Öğrenci Ekleme Formu
            var pnlRightForm = new KryptonPanel
            {
                Dock = DockStyle.Right,
                Width = 340,
                PaletteMode = PaletteMode.Microsoft365Blue,
                Padding = new Padding(16)
            };

            var lblFormTitle = new Label
            {
                Text = "Yeni Öğrenci Kaydı",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                Location = new Point(16, 16),
                AutoSize = true
            };

            int y = 52;
            _txtFullName = AddInput(pnlRightForm, "Ad Soyad *", ref y);
            _txtEmail = AddInput(pnlRightForm, "E-posta Adresi *", ref y);
            _txtPassword = AddInput(pnlRightForm, "Başlangıç Parolası *", ref y, "123456");

            // Sınav Türü & Sınıf Seçimi
            var lblExam = new Label { Text = "Sınav Türü / Sınıf:", Font = new Font("Segoe UI", 8.5F), Location = new Point(16, y), AutoSize = true };
            pnlRightForm.Controls.Add(lblExam);
            y += 20;

            _cmbExamType = new ComboBox
            {
                Location = new Point(16, y),
                Size = new Size(145, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9.5F)
            };
            _cmbExamType.Items.AddRange(new object[] { "YKS", "LGS", "KPSS", "DGS", "ALES" });
            _cmbExamType.SelectedIndex = 0;

            _cmbGradeLevel = new ComboBox
            {
                Location = new Point(172, y),
                Size = new Size(150, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9.5F)
            };
            _cmbGradeLevel.Items.AddRange(new object[] { "12. Sınıf", "Mezun", "11. Sınıf", "10. Sınıf", "8. Sınıf" });
            _cmbGradeLevel.SelectedIndex = 0;

            pnlRightForm.Controls.Add(_cmbExamType);
            pnlRightForm.Controls.Add(_cmbGradeLevel);
            y += 38;

            _txtPhone = AddInput(pnlRightForm, "Telefon (Opsiyonel)", ref y);
            _txtGoal = AddInput(pnlRightForm, "Hedef (ör. Sayısal İlk 5.000)", ref y);

            // Sorumlu Koç Seçimi
            var lblCoach = new Label { Text = "Sorumlu Koç:", Font = new Font("Segoe UI", 8.5F), Location = new Point(16, y), AutoSize = true };
            pnlRightForm.Controls.Add(lblCoach);
            y += 20;

            _cmbCoach = new ComboBox
            {
                Location = new Point(16, y),
                Size = new Size(306, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9.5F)
            };
            pnlRightForm.Controls.Add(_cmbCoach);
            y += 40;

            var btnSave = new HopeButton
            {
                Text = "Öğrenciyi Kaydet",
                Location = new Point(16, y),
                Size = new Size(306, 40),
                PrimaryColor = Color.FromArgb(37, 99, 235),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            };
            btnSave.Click += BtnSave_Click;
            pnlRightForm.Controls.Add(btnSave);
            y += 48;

            _lblFormStatus = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 8.5F),
                Location = new Point(16, y),
                Size = new Size(306, 45)
            };
            pnlRightForm.Controls.Add(_lblFormStatus);
            pnlRightForm.Controls.Add(lblFormTitle);

            // Sol / Ana Alan: Öğrenci Tablosu ve Arama
            var pnlLeftList = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 0, 16, 0)
            };

            var pnlToolbar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 56
            };

            _txtSearch = new MaterialTextBoxEdit
            {
                Location = new Point(0, 4),
                Size = new Size(340, 44),
                Hint = "İsim, e-posta veya sınava göre ara..."
            };
            _txtSearch.TextChanged += (s, e) => ApplyFilter();

            var btnToggleActive = new HopeButton
            {
                Text = "Aktif / Pasif Yap",
                Location = new Point(356, 8),
                Size = new Size(150, 38),
                PrimaryColor = Color.FromArgb(71, 85, 105),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };
            btnToggleActive.Click += BtnToggleActive_Click;

            pnlToolbar.Controls.Add(_txtSearch);
            pnlToolbar.Controls.Add(btnToggleActive);

            _gridStudents = new KryptonDataGridView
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

            pnlLeftList.Controls.Add(_gridStudents);
            pnlLeftList.Controls.Add(pnlToolbar);

            this.Controls.Add(pnlLeftList);
            this.Controls.Add(pnlRightForm);
        }

        private MaterialTextBoxEdit AddInput(Control parent, string hint, ref int y, string defaultText = "")
        {
            var txt = new MaterialTextBoxEdit
            {
                Location = new Point(16, y),
                Size = new Size(306, 44),
                Hint = hint,
                Text = defaultText
            };
            parent.Controls.Add(txt);
            y += 50;
            return txt;
        }

        private async Task LoadInitialDataAsync()
        {
            var coaches = await _studentService.GetActiveCoachesAsync();
            _cmbCoach.DisplayMember = "FullName";
            _cmbCoach.ValueMember = "Id";
            _cmbCoach.DataSource = coaches;

            // Giriş yapan kişi Koç ise kendi adını otomatik seç ve kilitle
            if (_currentUser.Role == UserRole.Coach)
            {
                _cmbCoach.SelectedValue = _currentUser.Id;
                _cmbCoach.Enabled = false;
            }

            await RefreshGridAsync();
        }

        private async Task RefreshGridAsync()
        {
            _allStudents = await _studentService.GetStudentsAsync(_currentUser);
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            string q = _txtSearch.Text.Trim().ToLowerInvariant();
            var filtered = string.IsNullOrEmpty(q)
                ? _allStudents
                : _allStudents.Where(s =>
                    s.FullName.ToLowerInvariant().Contains(q) ||
                    s.Email.ToLowerInvariant().Contains(q) ||
                    s.ExamType.ToLowerInvariant().Contains(q)).ToList();

            _gridStudents.DataSource = filtered.Select(s => new
            {
                s.UserId,
                AdSoyad = s.FullName,
                Eposta = s.Email,
                Sinav = s.ExamType,
                Sinif = s.GradeLevel,
                Hedef = s.GoalDescription,
                Koc = s.AssignedCoachName,
                Durum = s.IsActive ? "Aktif" : "Pasif"
            }).ToList();

            if (_gridStudents.Columns["UserId"] != null)
                _gridStudents.Columns["UserId"]!.Visible = false;
        }

        private async void BtnSave_Click(object? sender, EventArgs e)
        {
            int? selectedCoachId = _cmbCoach.SelectedValue is int id ? id : null;

            var result = await _studentService.CreateStudentAsync(new CreateStudentRequest
            {
                FullName = _txtFullName.Text,
                Email = _txtEmail.Text,
                Password = _txtPassword.Text,
                ExamType = _cmbExamType.SelectedItem?.ToString() ?? "YKS",
                GradeLevel = _cmbGradeLevel.SelectedItem?.ToString() ?? "12. Sınıf",
                PhoneNumber = _txtPhone.Text,
                GoalDescription = _txtGoal.Text,
                CoachUserId = selectedCoachId
            });

            _lblFormStatus.ForeColor = result.Success ? Color.FromArgb(22, 163, 74) : Color.Crimson;
            _lblFormStatus.Text = result.Message;

            if (result.Success)
            {
                _txtFullName.Text = "";
                _txtEmail.Text = "";
                _txtPhone.Text = "";
                _txtGoal.Text = "";
                await RefreshGridAsync();
            }
        }

        private async void BtnToggleActive_Click(object? sender, EventArgs e)
        {
            if (_gridStudents.CurrentRow?.Cells["UserId"]?.Value is int userId)
            {
                await _studentService.ToggleStudentStatusAsync(userId);
                await RefreshGridAsync();
            }
        }
    }
}