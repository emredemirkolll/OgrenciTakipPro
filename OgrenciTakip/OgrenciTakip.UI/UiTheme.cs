using System.Drawing.Drawing2D;

namespace OgrenciTakip.UI;

public static class UiTheme
{
    public static readonly Color Sidebar = Color.FromArgb(62, 70, 160);
    public static readonly Color SidebarDark = Color.FromArgb(48, 55, 135);
    public static readonly Color MenuText = Color.FromArgb(222, 227, 255);
    public static readonly Color LogoutRed = Color.FromArgb(225, 72, 90);
    public static readonly Color NavyDark = Color.FromArgb(40, 48, 100);
    public static readonly Color NavySoft = Color.FromArgb(82, 92, 190);
    public static readonly Color OrangeAccent = Color.FromArgb(242, 105, 70);
    public static readonly Color PageBg = Color.FromArgb(238, 241, 255);
    public static readonly Color BorderSoft = Color.FromArgb(212, 219, 245);
    public static readonly Color TextMain = Color.FromArgb(40, 48, 100);
    public static readonly Color TextMuted = Color.FromArgb(96, 106, 150);

    public static void ApplyRoundCorners(Control control, int radius = 16) { }

    public static void Flat(Button btn)
    {
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.BorderSize = 0;
    }

    public static void StyleFlatButton(Button btn, Color backColor, Color foreColor, Font font)
    {
        Flat(btn);
        btn.BackColor = backColor;
        btn.ForeColor = foreColor;
        btn.Font = font;
    }

    public static void StyleInput(TextBox box, Color borderColor, Color backColor)
    {
        box.BorderStyle = BorderStyle.FixedSingle;
        box.BackColor = backColor;
        box.ForeColor = TextMain;
        box.Font = new Font("Segoe UI", 10.5f);
    }

    public static void StyleGrid(DataGridView grid)
    {
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AllowUserToResizeRows = false;
        grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.BackgroundColor = Color.FromArgb(248, 249, 255);
        grid.GridColor = Color.FromArgb(226, 231, 250);
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        grid.ColumnHeadersHeight = 38;
        grid.RowTemplate.Height = 36;
        var header = grid.ColumnHeadersDefaultCellStyle;
        header.BackColor = header.SelectionBackColor = Color.FromArgb(224, 230, 255);
        header.ForeColor = header.SelectionForeColor = NavyDark;
        header.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        grid.DefaultCellStyle.BackColor = Color.White;
        grid.DefaultCellStyle.ForeColor = TextMain;
        grid.DefaultCellStyle.Font = new Font("Segoe UI", 9.5f);
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(212, 222, 255);
        grid.DefaultCellStyle.SelectionForeColor = NavyDark;
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(244, 246, 255);
    }

    public static void AddColumn(DataGridView grid, string property, string header, string? format = null)
    {
        grid.AutoGenerateColumns = false;
        var column = new DataGridViewTextBoxColumn { DataPropertyName = property, HeaderText = header };
        if (format is not null) column.DefaultCellStyle.Format = format;
        grid.Columns.Add(column);
    }

    public static DataGridViewCheckBoxColumn AddCheckColumn(DataGridView grid, string property, string header)
    {
        grid.AutoGenerateColumns = false;
        var column = new DataGridViewCheckBoxColumn { DataPropertyName = property, HeaderText = header, FillWeight = 45 };
        grid.Columns.Add(column);
        return column;
    }

    public static void AddInfoColumn(DataGridView grid, Action onClick)
    {
        var info = new DataGridViewTextBoxColumn
        {
            HeaderText = "",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
            Width = 42
        };
        info.DefaultCellStyle.NullValue = "ⓘ";
        info.DefaultCellStyle.Font = new Font("Segoe UI Symbol", 12f);
        info.DefaultCellStyle.ForeColor = NavySoft;
        info.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        grid.Columns.Add(info);

        grid.CellClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex == info.Index) onClick();
        };
        grid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex != info.Index) onClick();
        };
    }

    public static void AddIconColumn(DataGridView grid, string glyph, Color color, Action onClick)
    {
        var icon = new DataGridViewTextBoxColumn
        {
            HeaderText = "",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
            Width = 42
        };
        icon.DefaultCellStyle.NullValue = glyph;
        icon.DefaultCellStyle.ForeColor = color;
        icon.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        grid.Columns.Add(icon);

        grid.CellClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex == icon.Index) onClick();
        };
    }

    public static GraphicsPath CreateRoundPath(Rectangle rect, int radius)
    {
        int d = Math.Max(2, radius * 2);
        var path = new GraphicsPath();
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}

public sealed class CircularRefreshButton : Control
{
    private readonly System.Windows.Forms.Timer _animTimer = new() { Interval = 16 };
    private float _angle;
    private bool _hovered;

    public CircularRefreshButton()
    {
        Size = new Size(34, 34);
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                 | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;

        var tip = new ToolTip();
        tip.SetToolTip(this, "Listeyi Yenile");

        _animTimer.Tick += (_, _) =>
        {
            _angle += 24f;
            if (_angle >= 360f)
            {
                _angle = 0f;
                _animTimer.Stop();
            }
            Invalidate();
        };
    }

    protected override void OnMouseEnter(EventArgs e) { _hovered = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hovered = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnClick(EventArgs e)
    {
        _angle = 12f;
        _animTimer.Start();
        base.OnClick(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var rect = new RectangleF(1.5f, 1.5f, Width - 3f, Height - 3f);
        using (var bg = new SolidBrush(_hovered ? UiTheme.OrangeAccent : UiTheme.NavySoft))
            g.FillEllipse(bg, rect);

        g.TranslateTransform(Width / 2f, Height / 2f);
        g.RotateTransform(_angle);

        float r = Width * 0.25f;
        using var pen = new Pen(Color.White, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawArc(pen, -r, -r, r * 2, r * 2, 35f, 285f);

        double rad = 320.0 * Math.PI / 180.0;
        float tipX = (float)(r * Math.Cos(rad));
        float tipY = (float)(r * Math.Sin(rad));
        using var arrow = new SolidBrush(Color.White);
        g.FillPolygon(arrow, new[]
        {
            new PointF(tipX + 3.5f, tipY + 1.5f),
            new PointF(tipX - 3.5f, tipY + 2.5f),
            new PointF(tipX - 0.5f, tipY - 4.0f)
        });

        g.ResetTransform();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _animTimer.Dispose();
        base.Dispose(disposing);
    }
}
