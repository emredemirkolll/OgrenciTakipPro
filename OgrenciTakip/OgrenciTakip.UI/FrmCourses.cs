using OgrenciTakip.Business.Services;

namespace OgrenciTakip.UI;

public class FrmCourses : Form
{
    private readonly ICatalogService _catalog;
    private readonly UserSession _session;
    private readonly bool _canEdit;

    private readonly DataGridView _gridCourses = new();
    private readonly DataGridView _gridTopics = new();

    private readonly Panel _pnlTopicsSide = new();
    private readonly Label _lblSelectedCourse = new();
    private readonly TextBox _txtCourse = new();
    private readonly TextBox _txtTopic = new();
    private CourseListItem? _activeCourse;

    public FrmCourses(ICatalogService catalog, UserSession session)
    {
        _catalog = catalog;
        _session = session;
        _canEdit = session.IsAdmin || session.IsCoach;

        Text = "Dersler ve Konular";
        BackColor = UiTheme.PageBg;

        // Sol / Ana panel: Ilk acilista sadece Dersler tam genislikte acilir
        var pnlCoursesMain = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.PageBg };

        var pnlLeftTop = new Panel { Dock = DockStyle.Top, Height = _canEdit ? 92 : 44, BackColor = UiTheme.PageBg };

        if (_canEdit)
        {
            _txtCourse.SetBounds(4, 8, 260, 28);
            _txtCourse.PlaceholderText = "Yeni ders adı...";
            UiTheme.StyleInput(_txtCourse, UiTheme.BorderSoft, Color.White);

            var btnAddCourse = new Button { Text = "+ Ders Ekle" };
            btnAddCourse.SetBounds(274, 8, 120, 30);
            btnAddCourse.Cursor = Cursors.Hand;
            UiTheme.StyleFlatButton(btnAddCourse, UiTheme.NavySoft, Color.White, new Font("Segoe UI", 9f, FontStyle.Bold));
            btnAddCourse.Click += (_, _) =>
            {
                var res = _catalog.AddCourse(_session, _txtCourse.Text);
                ShowResult(res);
                if (res.Success) { _txtCourse.Text = string.Empty; LoadCourses(); }
            };

            var btnEditCourse = new Button { Text = "✏️ Adını Düzenle" };
            btnEditCourse.SetBounds(4, 48, 140, 32);
            btnEditCourse.Cursor = Cursors.Hand;
            UiTheme.StyleFlatButton(btnEditCourse, Color.FromArgb(30, 170, 120), Color.White, new Font("Segoe UI", 9f, FontStyle.Bold));
            btnEditCourse.Click += (_, _) => EditSelectedCourse();

            var btnDelCourse = new Button { Text = "🗑️ Dersi Sil" };
            btnDelCourse.SetBounds(154, 48, 115, 32);
            btnDelCourse.Cursor = Cursors.Hand;
            UiTheme.StyleFlatButton(btnDelCourse, UiTheme.LogoutRed, Color.White, new Font("Segoe UI", 9f, FontStyle.Bold));
            btnDelCourse.Click += (_, _) => DeleteSelectedCourse();

            var lblGuide = new Label { AutoSize = true,
                Text = "Konularını görmek istediğiniz dersin üzerine tıklayın.",
                Location = new Point(284, 56)
            };
            lblGuide.ForeColor = UiTheme.TextMuted;

            pnlLeftTop.Controls.AddRange(new Control[] { _txtCourse, btnAddCourse, btnEditCourse, btnDelCourse, lblGuide });
        }
        else
        {
            var lblReadOnly = new Label { AutoSize = true,
                Text = "📚 Kayıtlı dersler listelenir. Konularını görmek için bir derse tıklayın.",
                Location = new Point(6, 14)
            };
            lblReadOnly.ForeColor = UiTheme.TextMuted;
            pnlLeftTop.Controls.Add(lblReadOnly);
        }

        _gridCourses.Dock = DockStyle.Fill;
        UiTheme.StyleGrid(_gridCourses);
        UiTheme.AddColumn(_gridCourses, nameof(CourseListItem.Name), "Ders Adı");
        UiTheme.AddColumn(_gridCourses, nameof(CourseListItem.TopicCount), "Konu Sayısı");

        // Derse tiklandiginda o dersin konular panelini ac
        _gridCourses.CellClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && _gridCourses.Rows[e.RowIndex].DataBoundItem is CourseListItem course)
                OpenTopicsForCourse(course);
        };

        pnlCoursesMain.Controls.Add(_gridCourses);
        pnlCoursesMain.Controls.Add(pnlLeftTop);

        // Sag panel: Baslangicta gizli, derse tiklaninca acilir
        _pnlTopicsSide.Dock = DockStyle.Right;
        _pnlTopicsSide.Width = 490;
        _pnlTopicsSide.Padding = new Padding(14, 0, 0, 0);
        _pnlTopicsSide.BackColor = UiTheme.PageBg;
        _pnlTopicsSide.Visible = false;

        var pnlRightTop = new Panel { Dock = DockStyle.Top, Height = _canEdit ? 124 : 46, BackColor = UiTheme.PageBg };

        _lblSelectedCourse.AutoSize = true;
        _lblSelectedCourse.Text = "Seçili Ders Konuları";
        _lblSelectedCourse.Location = new Point(4, 10);
        _lblSelectedCourse.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
        _lblSelectedCourse.ForeColor = UiTheme.NavyDark;

        pnlRightTop.Width = _pnlTopicsSide.Width - 14;
        var btnCloseTopics = new Button { Text = "✕ Kapat" };
        btnCloseTopics.SetBounds(_pnlTopicsSide.Width - 102, 6, 84, 28);
        btnCloseTopics.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnCloseTopics.Cursor = Cursors.Hand;
        UiTheme.StyleFlatButton(btnCloseTopics, UiTheme.NavySoft, Color.White, new Font("Segoe UI", 8.5f, FontStyle.Bold));
        btnCloseTopics.Click += (_, _) =>
        {
            _activeCourse = null;
            _pnlTopicsSide.Visible = false;
        };

        pnlRightTop.Controls.AddRange(new Control[] { _lblSelectedCourse, btnCloseTopics });

        if (_canEdit)
        {
            _txtTopic.SetBounds(4, 42, 320, 28);
            _txtTopic.PlaceholderText = "Bu derse yeni konu adı...";
            UiTheme.StyleInput(_txtTopic, UiTheme.BorderSoft, Color.White);

            var btnAddTopic = new Button { Text = "+ Konu Ekle" };
            btnAddTopic.SetBounds(332, 42, 138, 30);
            btnAddTopic.Cursor = Cursors.Hand;
            UiTheme.StyleFlatButton(btnAddTopic, UiTheme.OrangeAccent, Color.White, new Font("Segoe UI", 9f, FontStyle.Bold));
            btnAddTopic.Click += (_, _) =>
            {
                if (_activeCourse is null) return;
                var res = _catalog.AddTopic(_session, _activeCourse.Id, _txtTopic.Text);
                ShowResult(res);
                if (res.Success) { _txtTopic.Text = string.Empty; LoadCourses(); }
            };

            var btnEditTopic = new Button { Text = "✏️ Konuyu Düzenle" };
            btnEditTopic.SetBounds(4, 82, 148, 32);
            btnEditTopic.Cursor = Cursors.Hand;
            UiTheme.StyleFlatButton(btnEditTopic, Color.FromArgb(30, 170, 120), Color.White, new Font("Segoe UI", 9f, FontStyle.Bold));
            btnEditTopic.Click += (_, _) => EditSelectedTopic();

            var btnDelTopic = new Button { Text = "🗑️ Konuyu Sil" };
            btnDelTopic.SetBounds(162, 82, 120, 32);
            btnDelTopic.Cursor = Cursors.Hand;
            UiTheme.StyleFlatButton(btnDelTopic, UiTheme.LogoutRed, Color.White, new Font("Segoe UI", 9f, FontStyle.Bold));
            btnDelTopic.Click += (_, _) => DeleteSelectedTopic();

            pnlRightTop.Controls.AddRange(new Control[] { _txtTopic, btnAddTopic, btnEditTopic, btnDelTopic });
        }

        _gridTopics.Dock = DockStyle.Fill;
        UiTheme.StyleGrid(_gridTopics);
        UiTheme.AddColumn(_gridTopics, nameof(TopicListItem.Name), "Konu Adı");

        _pnlTopicsSide.Controls.Add(_gridTopics);
        _pnlTopicsSide.Controls.Add(pnlRightTop);

        Controls.Add(pnlCoursesMain);
        Controls.Add(_pnlTopicsSide);
        Load += (_, _) => LoadCourses();
    }

    private void LoadCourses()
    {
        var list = _catalog.GetCourses().ToList();
        _gridCourses.DataSource = list;

        if (_activeCourse is not null)
        {
            var refreshed = list.FirstOrDefault(x => x.Id == _activeCourse.Id);
            if (refreshed is not null)
                OpenTopicsForCourse(refreshed);
            else
            {
                _activeCourse = null;
                _pnlTopicsSide.Visible = false;
            }
        }
    }

    private void OpenTopicsForCourse(CourseListItem course)
    {
        _activeCourse = course;
        _lblSelectedCourse.Text = $"📘 {course.Name} — Konular ({course.TopicCount})";
        _gridTopics.DataSource = _catalog.GetTopics(course.Id).ToList();
        _pnlTopicsSide.Visible = true;
    }

    private void EditSelectedCourse()
    {
        if (!_canEdit || _gridCourses.CurrentRow?.DataBoundItem is not CourseListItem course) return;
        string? input = Ask("Ders Düzenle", "Yeni ders adını girin:", course.Name);
        if (string.IsNullOrWhiteSpace(input) || input.Trim() == course.Name) return;
        var res = _catalog.UpdateCourse(_session, course.Id, input);
        ShowResult(res);
        if (res.Success) LoadCourses();
    }

    private void DeleteSelectedCourse()
    {
        if (!_canEdit || _gridCourses.CurrentRow?.DataBoundItem is not CourseListItem course) return;
        if (MessageBox.Show($"'{course.Name}' dersini silmek istediğinize emin misiniz?", "Onay",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        var res = _catalog.DeleteCourse(_session, course.Id);
        ShowResult(res);
        if (res.Success) LoadCourses();
    }

    private void EditSelectedTopic()
    {
        if (!_canEdit || _gridTopics.CurrentRow?.DataBoundItem is not TopicListItem topic) return;
        string? input = Ask("Konu Düzenle", "Yeni konu adını girin:", topic.Name);
        if (string.IsNullOrWhiteSpace(input) || input.Trim() == topic.Name) return;
        var res = _catalog.UpdateTopic(_session, topic.Id, input);
        ShowResult(res);
        if (res.Success) LoadCourses();
    }

    private void DeleteSelectedTopic()
    {
        if (!_canEdit || _gridTopics.CurrentRow?.DataBoundItem is not TopicListItem topic) return;
        if (MessageBox.Show($"'{topic.Name}' konusunu silmek istediğinize emin misiniz?", "Onay",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        var res = _catalog.DeleteTopic(_session, topic.Id);
        ShowResult(res);
        if (res.Success) LoadCourses();
    }

    private string? Ask(string title, string prompt, string current)
    {
        using var dialog = new FrmInput(title, prompt, current);
        return dialog.ShowDialog(this) == DialogResult.OK ? dialog.Value : null;
    }

    private static void ShowResult(OperationResult res)
    {
        if (!res.Success)
            MessageBox.Show(res.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}
