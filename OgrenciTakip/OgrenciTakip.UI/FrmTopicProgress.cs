using OgrenciTakip.Business.Services;

namespace OgrenciTakip.UI;

// Videodaki "Konu İlerlemesi" Kartları Ekranı
public class FrmTopicProgress : Form
{
    private readonly IPlannerService _planner;
    private readonly UserSession _session;
    private readonly FlowLayoutPanel _flowCards = new();
    private readonly DataGridView _grid = new();
    private int? _selectedCourseId;

    public FrmTopicProgress(IPlannerService planner, UserSession session)
    {
        _planner = planner;
        _session = session;

        Text = "Konu İlerlemesi";
        ClientSize = new Size(1000, 640);
        BackColor = Color.FromArgb(238, 241, 255);

        _flowCards.Dock = DockStyle.Top;
        _flowCards.Height = 165;
        _flowCards.AutoScroll = true;
        _flowCards.Padding = new Padding(16, 14, 16, 8);
        _flowCards.BackColor = Color.Transparent;

        _grid.Dock = DockStyle.Fill;
        UiTheme.StyleGrid(_grid);
        var colDone = UiTheme.AddCheckColumn(_grid, nameof(TopicProgressItem.IsCompleted), "Tamamlandı");
        UiTheme.AddColumn(_grid, nameof(TopicProgressItem.CourseName), "Ders");
        UiTheme.AddColumn(_grid, nameof(TopicProgressItem.TopicName), "Konu");

        // Yalnızca "Tamamlandı" kutusu değiştirilebilir.
        _grid.ReadOnly = false;
        foreach (DataGridViewColumn col in _grid.Columns)
            col.ReadOnly = col != colDone;
        _grid.CurrentCellDirtyStateChanged += (_, _) =>
        {
            if (_grid.IsCurrentCellDirty) _grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
        };
        _grid.CellValueChanged += (_, e) =>
        {
            if (e.RowIndex < 0 || _grid.Rows[e.RowIndex].DataBoundItem is not TopicProgressItem item) return;
            _planner.SetTopicCompleted(_session.Id, item.TopicId, item.IsCompleted);
            BeginInvoke(new Action(RefreshAll));
        };

        Controls.Add(_grid);
        Controls.Add(_flowCards);
        Load += (s, e) => RefreshAll();
    }

    private void RefreshAll()
    {
        _flowCards.Controls.Clear();
        var cards = _planner.GetCourseCards(_session.Id);

        foreach (var c in cards)
        {
            var course = c;
            var card = new Panel
            {
                Size = new Size(215, 134),
                Margin = new Padding(0, 0, 14, 10),
                BackColor = Color.White,
                Cursor = Cursors.Hand
            };

            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 68,
                BackColor = Color.FromArgb(62, 70, 160)
            };

            var lblPct = new Label
            {
                Text = $"%{course.Percentage}",
                Location = new Point(12, 14),
                Size = new Size(58, 38),
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.FromArgb(250, 150, 105),
                Font = new Font("Segoe UI", 13, FontStyle.Bold)
            };

            var lblName = new Label
            {
                Text = $"{course.CourseName}\n{course.CompletedTopics}/{course.TotalTopics} konu",
                Location = new Point(74, 14),
                Size = new Size(130, 42),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };

            header.Controls.AddRange(new Control[] { lblPct, lblName });

            var btnFilter = new Button
            {
                Text = _selectedCourseId == course.CourseId ? "Tüm Dersleri Göster" : "Konuları Filtrele",
                Dock = DockStyle.Bottom,
                Height = 32
            };
            UiTheme.Flat(btnFilter);
            btnFilter.BackColor = Color.FromArgb(242, 105, 70);
            btnFilter.ForeColor = Color.White;
            btnFilter.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            btnFilter.Click += (s, e) =>
            {
                _selectedCourseId = _selectedCourseId == course.CourseId ? null : course.CourseId;
                RefreshAll();
            };

            card.Controls.Add(btnFilter);
            card.Controls.Add(header);
            _flowCards.Controls.Add(card);
        }

        _grid.DataSource = _planner.GetTopicChecklist(_session.Id, _selectedCourseId).ToList();
    }
}
