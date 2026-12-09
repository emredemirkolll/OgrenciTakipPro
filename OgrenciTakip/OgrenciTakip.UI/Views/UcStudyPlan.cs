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
using ProgressBar = System.Windows.Forms.ProgressBar;

namespace OgrenciTakip.UI.Views
{
    public class UcStudyPlan : UserControl
    {
        private readonly StudyPlanService _planService;
        private readonly User _currentUser;

        private KryptonComboBox _cmbStudent = null!;
        private KryptonDataGridView _gridTasks = null!;
        private ProgressBar _progressBar = null!;
        private Label _lblProgressSummary = null!;

        // Koç/Admin görev ekleme alanları
        private KryptonComboBox _cmbDay = null!;
        private KryptonTextBox _txtSubject = null!;
        private KryptonTextBox _txtTopic = null!;
        private KryptonNumericUpDown _numQuestionTarget = null!;
        private KryptonTextBox _txtNotes = null!;
        private Label _lblFormStatus = null!;

        private List<StudyTaskDto> _currentTasks = new();

        public UcStudyPlan(StudyPlanService planService, User currentUser)
        {
            _planService = planService;
            _currentUser = currentUser;
            this.Dock = DockStyle.Fill;
            this.BackColor = Color.FromArgb(241, 245, 249);

            BuildLayout();
            _ = LoadStudentsAsync();
        }

        private void BuildLayout()
        {
            bool canAssign = _currentUser.Role == UserRole.Admin || _currentUser.Role == UserRole.Coach;

            // Sağ Panel (Yalnızca Koç ve Yöneticiye yeni görev ekleme formu görünür)
            if (canAssign)
            {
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
                    Text = "Yeni Çalışma Görevi Ata",
                    Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(30, 41, 59),
                    Location = new Point(20, 18),
                    AutoSize = true
                };
                pnlRightForm.Controls.Add(lblFormTitle);

                int y = 56;
                AddLabel(pnlRightForm, "Gün Seçimi", ref y);
                _cmbDay = new KryptonComboBox
                {
                    Location = new Point(20, y),
                    Size = new Size(300, 28),
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    PaletteMode = PaletteMode.Microsoft365Blue
                };
                _cmbDay.Items.AddRange(new object[]
                {
                    "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi", "Pazar"
                });
                _cmbDay.SelectedIndex = 0;
                pnlRightForm.Controls.Add(_cmbDay);
                y += 38;

                AddLabel(pnlRightForm, "Ders *", ref y);
                _txtSubject = new KryptonTextBox
                {
                    Location = new Point(20, y),
                    Size = new Size(300, 28),
                    Text = "Matematik",
                    PaletteMode = PaletteMode.Microsoft365Blue
                };
                pnlRightForm.Controls.Add(_txtSubject);
                y += 38;

                AddLabel(pnlRightForm, "Konu / Kazanım *", ref y);
                _txtTopic = new KryptonTextBox
                {
                    Location = new Point(20, y),
                    Size = new Size(300, 28),
                    PaletteMode = PaletteMode.Microsoft365Blue
                };
                pnlRightForm.Controls.Add(_txtTopic);
                y += 38;

                AddLabel(pnlRightForm, "Hedef Soru Sayısı", ref y);
                _numQuestionTarget = new KryptonNumericUpDown
                {
                    Location = new Point(20, y),
                    Size = new Size(120, 28),
                    Minimum = 5,
                    Maximum = 500,
                    Increment = 5,
                    Value = 50,
                    PaletteMode = PaletteMode.Microsoft365Blue
                };
                pnlRightForm.Controls.Add(_numQuestionTarget);
                y += 38;

                AddLabel(pnlRightForm, "Koç Notu / Kaynak Önerisi", ref y);
                _txtNotes = new KryptonTextBox
                {
                    Location = new Point(20, y),
                    Size = new Size(300, 28),
                    PaletteMode = PaletteMode.Microsoft365Blue
                };
                pnlRightForm.Controls.Add(_txtNotes);
                y += 44;

                var btnAddTask = new HopeButton
                {
                    Text = "Plana Görev Ekle",
                    Location = new Point(20, y),
                    Size = new Size(300, 40),
                    PrimaryColor = Color.FromArgb(37, 99, 235),
                    Font = new Font("Segoe UI", 10F, FontStyle.Bold)
                };
                btnAddTask.Click += BtnAddTask_Click;
                pnlRightForm.Controls.Add(btnAddTask);
                y += 50;

                _lblFormStatus = new Label
                {
                    Text = "",
                    Font = new Font("Segoe UI", 8.5F),
                    Location = new Point(20, y),
                    Size = new Size(300, 40)
                };
                pnlRightForm.Controls.Add(_lblFormStatus);

                this.Controls.Add(pnlRightForm);
            }

            // Ana Liste Alanı
            var pnlMain = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 0, canAssign ? 16 : 0, 0)
            };

            // Üst Seçim & İlerleme Barı
            var pnlTopBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 96,
                BackColor = Color.White,
                Padding = new Padding(16)
            };

            var lblStudent = new Label
            {
                Text = "Öğrenci:",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                Location = new Point(16, 18),
                AutoSize = true
            };

            _cmbStudent = new KryptonComboBox
            {
                Location = new Point(85, 14),
                Size = new Size(280, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            _cmbStudent.SelectedIndexChanged += async (s, e) => await RefreshTasksAsync();

            var btnToggleDone = new HopeButton
            {
                Text = "Tamamlandı / Bekliyor",
                Location = new Point(380, 11),
                Size = new Size(185, 34),
                PrimaryColor = Color.FromArgb(22, 163, 74),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };
            btnToggleDone.Click += BtnToggleDone_Click;

            pnlTopBar.Controls.Add(lblStudent);
            pnlTopBar.Controls.Add(_cmbStudent);
            pnlTopBar.Controls.Add(btnToggleDone);

            if (canAssign)
            {
                var btnDelete = new HopeButton
                {
                    Text = "Görevi Sil",
                    Location = new Point(575, 11),
                    Size = new Size(110, 34),
                    PrimaryColor = Color.FromArgb(220, 38, 38),
                    Font = new Font("Segoe UI", 9F, FontStyle.Bold)
                };
                btnDelete.Click += BtnDelete_Click;
                pnlTopBar.Controls.Add(btnDelete);
            }

            _lblProgressSummary = new Label
            {
                Text = "Haftalık İlerleme: %0 (0 / 0 Görev)",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105),
                Location = new Point(16, 56),
                AutoSize = true
            };

            _progressBar = new ProgressBar
            {
                Location = new Point(260, 56),
                Size = new Size(425, 18),
                Minimum = 0,
                Maximum = 100,
                Value = 0
            };

            pnlTopBar.Controls.Add(_lblProgressSummary);
            pnlTopBar.Controls.Add(_progressBar);

            // Görev Tablosu
            _gridTasks = new KryptonDataGridView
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

            var spacer = new Panel { Dock = DockStyle.Top, Height = 12 };

            pnlMain.Controls.Add(_gridTasks);
            pnlMain.Controls.Add(spacer);
            pnlMain.Controls.Add(pnlTopBar);

            this.Controls.Add(pnlMain);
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
            y += 20;
        }

        private async Task LoadStudentsAsync()
        {
            var students = await _planService.GetSelectableStudentsAsync(_currentUser);
            _cmbStudent.DisplayMember = "DisplayName";
            _cmbStudent.ValueMember = "StudentProfileId";
            _cmbStudent.DataSource = students;

            if (_currentUser.Role == UserRole.Student)
                _cmbStudent.Enabled = false;

            await RefreshTasksAsync();
        }

        private async Task RefreshTasksAsync()
        {
            if (_cmbStudent.SelectedValue is not int profileId)
            {
                _gridTasks.DataSource = null;
                return;
            }

            _currentTasks = await _planService.GetTasksForStudentAsync(profileId);

            _gridTasks.DataSource = _currentTasks.Select(t => new
            {
                t.Id,
                Gun = t.DayOfWeekName,
                Ders = t.Subject,
                Konu = t.Topic,
                HedefSoru = t.TargetQuestionCount,
                Not = t.Notes,
                Durum = t.StatusText
            }).ToList();

            if (_gridTasks.Columns["Id"] != null)
                _gridTasks.Columns["Id"]!.Visible = false;

            int total = _currentTasks.Count;
            int done = _currentTasks.Count(t => t.IsCompleted);
            int percent = total == 0 ? 0 : (int)Math.Round((double)done / total * 100);

            _progressBar.Value = percent;
            _lblProgressSummary.Text = $"Haftalık İlerleme: %{percent} ({done} / {total} Görev Tamamlandı)";
        }

        private async void BtnAddTask_Click(object? sender, EventArgs e)
        {
            if (_cmbStudent.SelectedValue is not int profileId)
            {
                _lblFormStatus.ForeColor = Color.Crimson;
                _lblFormStatus.Text = "Önce sol üstten bir öğrenci seçin.";
                return;
            }

            var result = await _planService.AddTaskAsync(new CreateStudyTaskRequest
            {
                StudentProfileId = profileId,
                AssignedByUserId = _currentUser.Id,
                DayOfWeekName = _cmbDay.SelectedItem?.ToString() ?? "Pazartesi",
                Subject = _txtSubject.Text,
                Topic = _txtTopic.Text,
                TargetQuestionCount = (int)_numQuestionTarget.Value,
                Notes = _txtNotes.Text
            });

            _lblFormStatus.ForeColor = result.Success ? Color.FromArgb(22, 163, 74) : Color.Crimson;
            _lblFormStatus.Text = result.Message;

            if (result.Success)
            {
                _txtTopic.Text = "";
                _txtNotes.Text = "";
                await RefreshTasksAsync();
            }
        }

        private async void BtnToggleDone_Click(object? sender, EventArgs e)
        {
            if (_gridTasks.CurrentRow?.Cells["Id"]?.Value is int taskId)
            {
                await _planService.ToggleTaskCompletionAsync(taskId);
                await RefreshTasksAsync();
            }
        }

        private async void BtnDelete_Click(object? sender, EventArgs e)
        {
            if (_gridTasks.CurrentRow?.Cells["Id"]?.Value is int taskId)
            {
                await _planService.DeleteTaskAsync(taskId);
                await RefreshTasksAsync();
            }
        }
    }
}