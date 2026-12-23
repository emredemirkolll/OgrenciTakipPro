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
}
