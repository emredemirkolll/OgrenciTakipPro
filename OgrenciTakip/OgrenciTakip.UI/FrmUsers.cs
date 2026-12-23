using OgrenciTakip.Business.Services;

namespace OgrenciTakip.UI;

public class FrmUsers : Form
{
    private readonly IUserService _users;
    private readonly IAuthService _auth;
    private readonly UserSession _session;
    private readonly DataGridView _grid = new();

    public FrmUsers(IUserService users, IAuthService auth, UserSession session)
    {
        _users = users;
        _auth = auth;
        _session = session;

        Text = "Kullanıcı Yönetimi";
        BackColor = UiTheme.PageBg;

        var topBar = new Panel { Dock = DockStyle.Top, Height = 52, BackColor = UiTheme.PageBg };

        var btnNew = new Button { Text = "+ Yeni Kullanıcı" };
        btnNew.SetBounds(4, 8, 138, 34);
        btnNew.Cursor = Cursors.Hand;
        UiTheme.StyleFlatButton(btnNew, UiTheme.OrangeAccent, Color.White, new Font("Segoe UI", 9f, FontStyle.Bold));
        btnNew.Click += (_, _) => AddUser();

        var btnEditUserName = new Button { Text = "✏️ Adını Düzenle" };
        btnEditUserName.SetBounds(152, 8, 144, 34);
        btnEditUserName.Cursor = Cursors.Hand;
        UiTheme.StyleFlatButton(btnEditUserName, Color.FromArgb(30, 170, 120), Color.White, new Font("Segoe UI", 9f, FontStyle.Bold));
        btnEditUserName.Click += (_, _) => EditSelectedUserName();

        var btnDeleteUser = new Button { Text = "🗑️ Sil" };
        btnDeleteUser.SetBounds(306, 8, 88, 34);
        btnDeleteUser.Cursor = Cursors.Hand;
        UiTheme.StyleFlatButton(btnDeleteUser, UiTheme.LogoutRed, Color.White, new Font("Segoe UI", 9f, FontStyle.Bold));
        btnDeleteUser.Click += (_, _) => DeleteSelectedUser();

        var lblHint = new Label { AutoSize = true,
            Text = "Satır sonundaki (i) simgesine tıklayarak kullanıcı detayını görüntüleyebilirsiniz.",
            Location = new Point(408, 16)
        };
        lblHint.ForeColor = UiTheme.TextMuted;

        var btnRefresh = new CircularRefreshButton
        {
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(topBar.Width - 40, 9)
        };
        btnRefresh.Click += (_, _) => LoadData();

        topBar.Controls.AddRange(new Control[] { btnNew, btnEditUserName, btnDeleteUser, lblHint, btnRefresh });

        var gridHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(4), BackColor = UiTheme.PageBg };
        _grid.Dock = DockStyle.Fill;
        UiTheme.StyleGrid(_grid);
        UiTheme.AddColumn(_grid, nameof(UserListItem.FullName), "Ad Soyad");
        UiTheme.AddColumn(_grid, nameof(UserListItem.Email), "E-posta");
        UiTheme.AddColumn(_grid, nameof(UserListItem.Role), "Rol");
        UiTheme.AddColumn(_grid, nameof(UserListItem.StudentNumber), "Öğrenci No");
        var colActive = UiTheme.AddCheckColumn(_grid, nameof(UserListItem.IsActive), "Aktif");
        UiTheme.AddColumn(_grid, nameof(UserListItem.CreatedAt), "Kayıt Tarihi", "dd.MM.yyyy HH:mm");

        // Yalnızca "Aktif" kutusu değiştirilebilir.
        _grid.ReadOnly = false;
        foreach (DataGridViewColumn column in _grid.Columns)
            column.ReadOnly = column != colActive;
        _grid.CurrentCellDirtyStateChanged += (_, _) =>
        {
            if (_grid.IsCurrentCellDirty) _grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
        };
        _grid.CellValueChanged += OnCellValueChanged;
        UiTheme.AddInfoColumn(_grid, OpenUserDetail);

        gridHost.Controls.Add(_grid);
        Controls.Add(gridHost);
        Controls.Add(topBar);
        Load += (_, _) => LoadData();
    }

    private void LoadData() => _grid.DataSource = _users.GetAll().ToList();

    private void OpenUserDetail()
    {
        if (_grid.CurrentRow?.DataBoundItem is not UserListItem selected) return;
        using var dialog = FrmUserDetail.ForUserAccount(selected);
        dialog.ShowDialog(this);
    }

    private void AddUser()
    {
        using var form = new FrmUserEdit(_auth);
        if (form.ShowDialog(this) == DialogResult.OK)
            LoadData();
    }

    private void EditSelectedUserName()
    {
        if (_grid.CurrentRow?.DataBoundItem is not UserListItem selected)
        {
            MessageBox.Show("Önce listeden bir kullanıcı seçin.");
            return;
        }
        string? newName = Ask("Kullanıcı Adını Düzenle", "Yeni Ad Soyad bilgisini girin:", selected.FullName);
        if (string.IsNullOrWhiteSpace(newName) || newName.Trim() == selected.FullName) return;

        var res = _users.UpdateUser(_session, selected.Id, newName);
        if (!res.Success)
            MessageBox.Show(res.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        else
            LoadData();
    }

    private void DeleteSelectedUser()
    {
        if (_grid.CurrentRow?.DataBoundItem is not UserListItem selected)
        {
            MessageBox.Show("Önce listeden bir kullanıcı seçin.");
            return;
        }
        if (MessageBox.Show($"'{selected.FullName}' kullanıcısını silmek istediğinize emin misiniz?", "Silme Onayı",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        var res = _users.DeleteUser(_session, selected.Id);
        if (!res.Success)
            MessageBox.Show(res.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        else
            LoadData();
    }

    private string? Ask(string title, string prompt, string current)
    {
        using var dialog = new FrmInput(title, prompt, current);
        return dialog.ShowDialog(this) == DialogResult.OK ? dialog.Value : null;
    }

    private void OnCellValueChanged(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || _grid.Rows[e.RowIndex].DataBoundItem is not UserListItem item) return;

        var result = _users.SetActive(item.Id, item.IsActive, _session.Id);
        if (!result.Success)
            MessageBox.Show(result.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);

        BeginInvoke(new Action(LoadData));
    }
}
