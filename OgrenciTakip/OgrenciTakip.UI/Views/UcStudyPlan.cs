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
    public class UcStudyPlan : UserControl
    {
        private readonly StudyPlanService _planService;
        private readonly User _currentUser;

        private KryptonComboBox _cmbStudent = null!;
        private TableLayoutPanel _kanbanBoard = null!;
        private ProgressBar _progressBar = null!;
        private Label _lblProgressSummary = null!;

        private string _activeFilter = "ALL";
        private HopeButton _btnFilterAll = null!;
        private HopeButton _btnFilterPending = null!;
        private HopeButton _btnFilterDone = null!;

        private KryptonComboBox _cmbDay = null!;
        private KryptonTextBox _txtSubject = null!;
        private KryptonTextBox _txtTopic = null!;
        private KryptonNumericUpDown _numQuestionTarget = null!;
        private KryptonTextBox _txtNotes = null!;
        private Label _lblFormStatus = null!;

        private List<StudyTaskDto> _allTasks = new();

        public UcStudyPlan(StudyPlanService planService, User currentUser)
        {
            _planService = planService;
            _currentUser = currentUser;
            this.Dock = DockStyle.Fill;
            this.BackColor = AppTheme.CanvasBg;
            AppTheme.EnableDoubleBuffer(this);

            BuildLayout();
            _ = LoadStudentsAsync();
        }

        private void BuildLayout()
        {
            bool canAssign = _currentUser.Role == UserRole.Admin || _currentUser.Role == UserRole.Coach;

            // Sağ Panel: Koç/Yönetici Yeni Görev Ekleme Kartı
            if (canAssign)
            {
                var pnlRightWrapper = new Panel
                {
                    Dock = DockStyle.Right,
                    Width = 285,
                    Padding = new Padding(12, 0, 0, 0),
                    BackColor = AppTheme.CanvasBg
                };

                var pnlRightCard = new Panel
                {
                    Dock = DockStyle.Fill,
                    Padding = new Padding(16)
                };
                AppTheme.ApplyCardStyle(pnlRightCard, radius: 12);

                var lblFormTitle = new Label
                {
                    Text = "+ Yeni Görev Ata",
                    Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                    ForeColor = AppTheme.TextPrimary,
                    Location = new Point(16, 16),
                    AutoSize = true
                };
                pnlRightCard.Controls.Add(lblFormTitle);

                int y = 50;
                AddLabel(pnlRightCard, "Gün", ref y);
                _cmbDay = new KryptonComboBox
                {
                    Location = new Point(16, y),
                    Size = new Size(238, 28),
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    PaletteMode = PaletteMode.Microsoft365Blue
                };
                _cmbDay.Items.AddRange(StudyPlanService.OrderedDays);
                _cmbDay.SelectedIndex = 0;
                pnlRightCard.Controls.Add(_cmbDay);
                y += 36;

                AddLabel(pnlRightCard, "Ders *", ref y);
                _txtSubject = new KryptonTextBox
                {
                    Location = new Point(16, y),
                    Size = new Size(238, 28),
                    Text = "Paragraf",
                    PaletteMode = PaletteMode.Microsoft365Blue
                };
                pnlRightCard.Controls.Add(_txtSubject);
                y += 36;

                AddLabel(pnlRightCard, "Konu / Görev Başlığı *", ref y);
                _txtTopic = new KryptonTextBox
                {
                    Location = new Point(16, y),
                    Size = new Size(238, 28),
                    PaletteMode = PaletteMode.Microsoft365Blue
                };
                pnlRightCard.Controls.Add(_txtTopic);
                y += 36;

                AddLabel(pnlRightCard, "Soru Hedefi", ref y);
                _numQuestionTarget = new KryptonNumericUpDown
                {
                    Location = new Point(16, y),
                    Size = new Size(120, 28),
                    Minimum = 5,
                    Maximum = 500,
                    Increment = 5,
                    Value = 30,
                    PaletteMode = PaletteMode.Microsoft365Blue
                };
                pnlRightCard.Controls.Add(_numQuestionTarget);
                y += 36;

                AddLabel(pnlRightCard, "Açıklama / Not", ref y);
                _txtNotes = new KryptonTextBox
                {
                    Location = new Point(16, y),
                    Size = new Size(238, 28),
                    PaletteMode = PaletteMode.Microsoft365Blue
                };
                pnlRightCard.Controls.Add(_txtNotes);
                y += 42;

                var btnAddTask = new HopeButton
                {
                    Text = "Programa Ekle",
                    Location = new Point(16, y),
                    Size = new Size(238, 38),
                    PrimaryColor = AppTheme.PrimaryAccent,
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
                };
                btnAddTask.Click += BtnAddTask_Click;
                pnlRightCard.Controls.Add(btnAddTask);
                y += 46;

                _lblFormStatus = new Label
                {
                    Text = "",
                    Font = new Font("Segoe UI", 8.5F),
                    Location = new Point(16, y),
                    Size = new Size(238, 36)
                };
                pnlRightCard.Controls.Add(_lblFormStatus);

                pnlRightWrapper.Controls.Add(pnlRightCard);
                this.Controls.Add(pnlRightWrapper);
            }

            // Ana Sol Kanban Alanı
            var pnlMain = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.CanvasBg
            };

            // Üst Kontrol & Filtre Kartı
            var pnlTopCard = new Panel
            {
                Dock = DockStyle.Top,
                Height = 90,
                Padding = new Padding(16, 12, 16, 12)
            };
            AppTheme.ApplyCardStyle(pnlTopCard, radius: 12);

            var lblStudent = new Label
            {
                Text = "Öğrenci:",
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                Location = new Point(16, 16),
                AutoSize = true
            };

            _cmbStudent = new KryptonComboBox
            {
                Location = new Point(78, 12),
                Size = new Size(235, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                PaletteMode = PaletteMode.Microsoft365Blue
            };
            _cmbStudent.SelectedIndexChanged += async (s, e) => await RefreshTasksAsync();

            _btnFilterAll = CreateFilterPill("Tümü", 330, 11, "ALL", isSelected: true);
            _btnFilterPending = CreateFilterPill("Bekleyenler", 418, 11, "PENDING", isSelected: false);
            _btnFilterDone = CreateFilterPill("Tamamlananlar", 522, 11, "DONE", isSelected: false);

            _lblProgressSummary = new Label
            {
                Text = "Haftalık İlerleme: %0 (0 / 0 Görev)",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = AppTheme.TextSecondary,
                Location = new Point(16, 54),
                AutoSize = true
            };

            _progressBar = new ProgressBar
            {
                Location = new Point(265, 54),
                Size = new Size(370, 15),
                Minimum = 0,
                Maximum = 100,
                Value = 0
            };

            pnlTopCard.Controls.AddRange(new Control[]
            {
                lblStudent, _cmbStudent,
                _btnFilterAll, _btnFilterPending, _btnFilterDone,
                _lblProgressSummary, _progressBar
            });

            // 7 Günlük Kanban Tahtası (Pazartesi - Pazar)
            _kanbanBoard = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 7,
                RowCount = 1,
                BackColor = AppTheme.CanvasBg,
                Padding = new Padding(0, 12, 0, 0)
            };
            AppTheme.EnableDoubleBuffer(_kanbanBoard);

            for (int i = 0; i < 7; i++)
            {
                _kanbanBoard.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.285f));
            }
            _kanbanBoard.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            pnlMain.Controls.Add(_kanbanBoard);
            pnlMain.Controls.Add(pnlTopCard);
            this.Controls.Add(pnlMain);
        }

        private HopeButton CreateFilterPill(string text, int x, int y, string filterKey, bool isSelected)
        {
            var btn = new HopeButton
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(text.Length > 10 ? 112 : (text.Length > 6 ? 98 : 82), 30),
                PrimaryColor = isSelected ? AppTheme.TextPrimary : Color.FromArgb(226, 232, 240),
                TextColor = isSelected ? Color.White : AppTheme.TextPrimary,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold)
            };

            btn.Click += (s, e) =>
            {
                _activeFilter = filterKey;
                UpdateFilterPillStyles();
                RenderKanbanBoard();
            };

            return btn;
        }

        private void UpdateFilterPillStyles()
        {
            ApplyPillStyle(_btnFilterAll, _activeFilter == "ALL");
            ApplyPillStyle(_btnFilterPending, _activeFilter == "PENDING");
            ApplyPillStyle(_btnFilterDone, _activeFilter == "DONE");
        }

        private static void ApplyPillStyle(HopeButton btn, bool active)
        {
            btn.PrimaryColor = active ? AppTheme.TextPrimary : Color.FromArgb(226, 232, 240);
            btn.TextColor = active ? Color.White : AppTheme.TextPrimary;
        }

        private static void AddLabel(Control parent, string text, ref int y)
        {
            parent.Controls.Add(new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = AppTheme.TextSecondary,
                Location = new Point(16, y),
                AutoSize = true
            });
            y += 19;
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
                _allTasks.Clear();
                RenderKanbanBoard();
                return;
            }

            _allTasks = await _planService.GetTasksForStudentAsync(profileId);

            int total = _allTasks.Count;
            int done = _allTasks.Count(t => t.IsCompleted);
            int percent = total == 0 ? 0 : (int)Math.Round((double)done / total * 100);

            _progressBar.Value = Math.Clamp(percent, 0, 100);
            _lblProgressSummary.Text = $"Haftalık İlerleme: %{percent} ({done} / {total} Görev Tamamlandı)";

            RenderKanbanBoard();
        }

        private void RenderKanbanBoard()
        {
            _kanbanBoard.SuspendLayout();
            _kanbanBoard.Controls.Clear();

            var filteredTasks = _activeFilter switch
            {
                "PENDING" => _allTasks.Where(t => !t.IsCompleted).ToList(),
                "DONE" => _allTasks.Where(t => t.IsCompleted).ToList(),
                _ => _allTasks
            };

            bool canDelete = _currentUser.Role == UserRole.Admin || _currentUser.Role == UserRole.Coach;

            for (int i = 0; i < StudyPlanService.OrderedDays.Length; i++)
            {
                string dayName = StudyPlanService.OrderedDays[i];
                var dayTasks = filteredTasks
                    .Where(t => string.Equals(t.DayOfWeekName, dayName, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                var dayColumn = new Panel
                {
                    Dock = DockStyle.Fill,
                    Margin = new Padding(i == 0 ? 0 : 3, 0, i == 6 ? 0 : 3, 0),
                    Padding = new Padding(6)
                };
                AppTheme.ApplyCardStyle(dayColumn, radius: 10);

                // Gün Başlığı
                var pnlDayHeader = new Panel
                {
                    Dock = DockStyle.Top,
                    Height = 32,
                    BackColor = Color.Transparent
                };

                var lblDay = new Label
                {
                    Text = dayName.ToUpperInvariant(),
                    Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                    ForeColor = AppTheme.TextPrimary,
                    Location = new Point(2, 7),
                    AutoSize = true
                };

                var lblCount = new Label
                {
                    Text = dayTasks.Count.ToString(),
                    Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                    ForeColor = AppTheme.PrimaryAccent,
                    BackColor = Color.FromArgb(255, 247, 237),
                    Padding = new Padding(5, 2, 5, 2),
                    Anchor = AnchorStyles.Top | AnchorStyles.Right,
                    AutoSize = true
                };
                pnlDayHeader.Resize += (s, e) =>
                {
                    lblCount.Location = new Point(Math.Max(60, pnlDayHeader.Width - lblCount.Width - 2), 5);
                };

                pnlDayHeader.Controls.Add(lblDay);
                pnlDayHeader.Controls.Add(lblCount);

                // Dinamik Genişlikli Görev Kartları Listesi
                var pnlTaskList = new FlowLayoutPanel
                {
                    Dock = DockStyle.Fill,
                    FlowDirection = FlowDirection.TopDown,
                    WrapContents = false,
                    AutoScroll = true,
                    BackColor = Color.Transparent,
                    Padding = new Padding(0, 6, 0, 0)
                };
                AppTheme.EnableDoubleBuffer(pnlTaskList);

                if (dayTasks.Count == 0)
                {
                    pnlTaskList.Controls.Add(new Label
                    {
                        Text = "Görev yok",
                        Font = new Font("Segoe UI", 8F, FontStyle.Italic),
                        ForeColor = Color.FromArgb(148, 163, 184),
                        Margin = new Padding(4, 14, 4, 0),
                        AutoSize = true
                    });
                }
                else
                {
                    foreach (var task in dayTasks)
                    {
                        pnlTaskList.Controls.Add(CreateTaskCard(task, canDelete, pnlTaskList));
                    }
                }

                // Sütun boyutu değiştiğinde kartları otomatik yeniden boyutlandır (Taşmayı Önler)
                pnlTaskList.Resize += (s, e) =>
                {
                    int targetWidth = Math.Max(96, pnlTaskList.ClientSize.Width - 4);
                    foreach (Control c in pnlTaskList.Controls)
                    {
                        if (c is Panel card)
                        {
                            card.Width = targetWidth;
                            card.Invalidate();
                        }
                    }
                };

                dayColumn.Controls.Add(pnlTaskList);
                dayColumn.Controls.Add(pnlDayHeader);
                _kanbanBoard.Controls.Add(dayColumn, i, 0);
            }

            _kanbanBoard.ResumeLayout(true);
        }

        private Panel CreateTaskCard(StudyTaskDto task, bool canDelete, FlowLayoutPanel ownerList)
        {
            Color badgeColor = GetSubjectColor(task.Subject);
            int initialWidth = Math.Max(108, ownerList.ClientSize.Width - 6);

            var card = new Panel
            {
                Width = initialWidth,
                Height = canDelete ? 148 : 122,
                Margin = new Padding(0, 0, 0, 8),
                Padding = new Padding(7)
            };
            AppTheme.ApplyCardStyle(card, radius: 8, customBorder: task.IsCompleted ? AppTheme.SuccessAccent : AppTheme.CardBorder);
            card.BackColor = task.IsCompleted ? Color.FromArgb(240, 253, 244) : Color.White;

            var lblSubjectBadge = new Label
            {
                Text = task.Subject,
                Font = new Font("Segoe UI", 7F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = badgeColor,
                Padding = new Padding(4, 1, 4, 1),
                Location = new Point(7, 7),
                AutoSize = true
            };

            var lblTopic = new Label
            {
                Text = task.Topic,
                Font = new Font("Segoe UI", 8F, task.IsCompleted ? FontStyle.Strikeout : FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                Location = new Point(7, 29),
                Size = new Size(initialWidth - 14, 34),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            var lblTarget = new Label
            {
                Text = $"{task.TargetQuestionCount} Soru",
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                ForeColor = AppTheme.TextSecondary,
                Location = new Point(7, 66),
                AutoSize = true
            };

            // Aksiyon Butonları (Tamamla + Ertele) — Kart genişliğine göre orantılı
            int btnRowWidth = initialWidth - 14;
            int doneW = (int)(btnRowWidth * 0.56);
            int postW = btnRowWidth - doneW - 4;

            var btnDone = new HopeButton
            {
                Text = task.IsCompleted ? "Geri" : "Tamamla",
                Location = new Point(7, 87),
                Size = new Size(Math.Max(42, doneW), 26),
                PrimaryColor = task.IsCompleted ? Color.FromArgb(100, 116, 139) : AppTheme.SuccessAccent,
                Font = new Font("Segoe UI", 7F, FontStyle.Bold)
            };
            btnDone.Click += async (s, e) =>
            {
                await _planService.ToggleTaskCompletionAsync(task.Id);
                await RefreshTasksAsync();
            };

            var btnPostpone = new HopeButton
            {
                Text = "Ertele",
                Location = new Point(7 + btnDone.Width + 4, 87),
                Size = new Size(Math.Max(36, postW), 26),
                PrimaryColor = AppTheme.WarningAccent,
                Font = new Font("Segoe UI", 7F, FontStyle.Bold)
            };
            btnPostpone.Click += async (s, e) =>
            {
                await _planService.PostponeTaskToNextDayAsync(task.Id);
                await RefreshTasksAsync();
            };

            card.Controls.AddRange(new Control[] { lblSubjectBadge, lblTopic, lblTarget, btnDone, btnPostpone });

            HopeButton? btnDel = null;
            if (canDelete)
            {
                btnDel = new HopeButton
                {
                    Text = "Sil",
                    Location = new Point(7, 118),
                    Size = new Size(Math.Max(80, btnRowWidth), 22),
                    PrimaryColor = AppTheme.DangerAccent,
                    Font = new Font("Segoe UI", 7F, FontStyle.Bold)
                };
                btnDel.Click += async (s, e) =>
                {
                    await _planService.DeleteTaskAsync(task.Id);
                    await RefreshTasksAsync();
                };
                card.Controls.Add(btnDel);
            }

            // Kart genişlediğinde veya daraldığında butonları yeniden orantıla
            card.Resize += (s, e) =>
            {
                int innerW = Math.Max(78, card.Width - 14);
                int w1 = (int)(innerW * 0.56);
                int w2 = innerW - w1 - 4;
                lblTopic.Width = innerW;
                btnDone.Width = Math.Max(40, w1);
                btnPostpone.Location = new Point(7 + btnDone.Width + 4, 87);
                btnPostpone.Width = Math.Max(34, w2);
                if (btnDel != null)
                    btnDel.Width = innerW;
            };

            return card;
        }

        private static Color GetSubjectColor(string subject)
        {
            string s = subject.ToLowerInvariant();
            if (s.Contains("paragraf") || s.Contains("türkçe") || s.Contains("edebiyat"))
                return AppTheme.PurpleAccent;
            if (s.Contains("matematik") || s.Contains("geometri"))
                return AppTheme.PrimaryAccent;
            if (s.Contains("fizik") || s.Contains("kimya") || s.Contains("biyoloji") || s.Contains("fen"))
                return AppTheme.SuccessAccent;
            return AppTheme.IndigoAccent;
        }

        private async void BtnAddTask_Click(object? sender, EventArgs e)
        {
            if (_cmbStudent.SelectedValue is not int profileId)
            {
                _lblFormStatus.ForeColor = AppTheme.DangerAccent;
                _lblFormStatus.Text = "Önce sol üstten öğrenci seçin.";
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

            _lblFormStatus.ForeColor = result.Success ? AppTheme.SuccessAccent : AppTheme.DangerAccent;
            _lblFormStatus.Text = result.Message;

            if (result.Success)
            {
                _txtTopic.Text = "";
                _txtNotes.Text = "";
                await RefreshTasksAsync();
            }
        }
    }
}