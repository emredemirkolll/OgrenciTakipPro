using System.Drawing.Drawing2D;
using System.Media;
using System.Text.Json;
using OgrenciTakip.Business.Services;

namespace OgrenciTakip.UI;

public enum ClockLook { Digital, Ring, Bar }

public enum AmbientSound { Off, White, Brown, Rain, Custom }

// Öğrencinin Pomodoro tercihleri (kullanıcı başına bir dosyada saklanır).
public sealed class PomodoroSettings
{
    public int FocusMinutes { get; set; } = 25;
    public int BreakMinutes { get; set; } = 5;
    public int Look { get; set; } = 1;
    public int Theme { get; set; }
    public int Sound { get; set; }
    public string? CustomSoundPath { get; set; }
}

internal sealed record PomodoroTheme(string Name, Color Page, Color Card, Color Text, Color Accent, Color Track);

// Kodla üretilen arka plan sesleri ve bitiş çanı (WAV).
internal static class SoundBank
{
    private const int Rate = 22050;
    private static readonly Dictionary<AmbientSound, byte[]> Cache = new();
    private static byte[]? _chime;

    public static byte[] Ambient(AmbientSound kind)
    {
        lock (Cache)
        {
            if (!Cache.TryGetValue(kind, out var data))
            {
                data = BuildAmbient(kind);
                Cache[kind] = data;
            }
            return data;
        }
    }

    public static byte[] Chime() => _chime ??= BuildChime();

    private static byte[] BuildAmbient(AmbientSound kind)
    {
        int count = Rate * 6;
        var rnd = new Random(7);
        var samples = new short[count];
        double brown = 0, rain = 0;

        for (int i = 0; i < count; i++)
        {
            double white = rnd.NextDouble() * 2 - 1;
            double v;
            switch (kind)
            {
                case AmbientSound.Brown:
                    brown = (brown + 0.02 * white) / 1.02;
                    v = brown * 3.5;
                    break;
                case AmbientSound.Rain:
                    rain = rain * 0.6 + white * 0.4;
                    double drop = rnd.NextDouble() < 0.0008 ? white * 0.6 : 0.0;
                    v = rain * 0.3 + drop;
                    break;
                default:
                    v = white * 0.18;
                    break;
            }
            samples[i] = (short)(Math.Clamp(v, -1.0, 1.0) * short.MaxValue * 0.6);
        }

        // Döngü başı ve sonunda tıkırtı olmasın diye yumuşak geçiş
        int fade = Rate / 20;
        for (int i = 0; i < fade; i++)
        {
            double k = (double)i / fade;
            samples[i] = (short)(samples[i] * k);
            samples[count - 1 - i] = (short)(samples[count - 1 - i] * k);
        }
        return ToWav(samples);
    }

    private static byte[] BuildChime()
    {
        var list = new List<short>();
        foreach (double freq in new[] { 784.0, 1047.0, 1319.0 })
        {
            int n = (int)(Rate * 0.4);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / Rate;
                double v = Math.Sin(2 * Math.PI * freq * t) * Math.Exp(-6 * t) * 0.55;
                list.Add((short)(v * short.MaxValue));
            }
        }
        return ToWav(list.ToArray());
    }

    private static byte[] ToWav(short[] samples)
    {
        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms);
        int dataLen = samples.Length * 2;
        bw.Write(new[] { 'R', 'I', 'F', 'F' });
        bw.Write(36 + dataLen);
        bw.Write(new[] { 'W', 'A', 'V', 'E' });
        bw.Write(new[] { 'f', 'm', 't', ' ' });
        bw.Write(16);
        bw.Write((short)1);
        bw.Write((short)1);
        bw.Write(Rate);
        bw.Write(Rate * 2);
        bw.Write((short)2);
        bw.Write((short)16);
        bw.Write(new[] { 'd', 'a', 't', 'a' });
        bw.Write(dataLen);
        foreach (short s in samples)
            bw.Write(s);
        bw.Flush();
        return ms.ToArray();
    }
}

// Sayaç görünümü: dijital, halka ya da çizgi.
internal sealed class PomodoroClock : Control
{
    private int _remaining;
    private int _total = 1;
    private string _caption = "ODAK";
    private ClockLook _look = ClockLook.Ring;
    private Color _text = Color.Black;
    private Color _accent = Color.OrangeRed;
    private Color _track = Color.LightGray;

    public PomodoroClock()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                 | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
    }

    public void Set(int remaining, int total, string caption)
    {
        _remaining = remaining;
        _total = Math.Max(1, total);
        _caption = caption;
        Invalidate();
    }

    public void SetLook(ClockLook look)
    {
        _look = look;
        Invalidate();
    }

    public void SetColors(Color back, Color text, Color accent, Color track)
    {
        BackColor = back;
        _text = text;
        _accent = accent;
        _track = track;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        string time = $"{_remaining / 60:D2}:{_remaining % 60:D2}";
        double progress = Math.Clamp(1.0 - (double)_remaining / _total, 0.0, 1.0);

        using var textBrush = new SolidBrush(_text);
        using var accentBrush = new SolidBrush(_accent);
        using var centered = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        switch (_look)
        {
            case ClockLook.Ring:
            {
                int size = Math.Min(Width, Height) - 20;
                if (size < 60) return;
                float pw = Math.Max(10f, size * 0.07f);
                var ring = new RectangleF((Width - size) / 2f + pw / 2, (Height - size) / 2f + pw / 2, size - pw, size - pw);
                using var track = new Pen(_track, pw);
                using var arc = new Pen(_accent, pw) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                g.DrawEllipse(track, ring);
                if (progress > 0.002)
                    g.DrawArc(arc, ring, -90f, (float)(360.0 * progress));
                using var big = new Font("Segoe UI", Math.Max(10f, size * 0.2f), FontStyle.Bold, GraphicsUnit.Pixel);
                using var small = new Font("Segoe UI", Math.Max(8f, size * 0.065f), FontStyle.Bold, GraphicsUnit.Pixel);
                g.DrawString(time, big, textBrush, new RectangleF(ring.X, ring.Y + ring.Height * 0.28f, ring.Width, ring.Height * 0.3f), centered);
                g.DrawString(_caption, small, accentBrush, new RectangleF(ring.X, ring.Y + ring.Height * 0.62f, ring.Width, ring.Height * 0.12f), centered);
                break;
            }
            case ClockLook.Bar:
            {
                using var big = new Font("Segoe UI", Math.Max(10f, Math.Min(Height * 0.42f, Width * 0.2f)), FontStyle.Bold, GraphicsUnit.Pixel);
                using var small = new Font("Segoe UI", Math.Max(8f, Height * 0.06f), FontStyle.Bold, GraphicsUnit.Pixel);
                g.DrawString(time, big, textBrush, new RectangleF(0, Height * 0.08f, Width, Height * 0.5f), centered);
                float barH = Math.Max(14f, Height * 0.06f);
                var barRect = new RectangleF(Width * 0.08f, Height * 0.68f, Width * 0.84f, barH);
                using var trackBrush = new SolidBrush(_track);
                g.FillRectangle(trackBrush, barRect);
                g.FillRectangle(accentBrush, barRect.X, barRect.Y, (float)(barRect.Width * progress), barRect.Height);
                g.DrawString(_caption, small, accentBrush, new RectangleF(0, Height * 0.8f, Width, Height * 0.12f), centered);
                break;
            }
            default:
            {
                using var big = new Font("Segoe UI", Math.Max(10f, Math.Min(Height * 0.55f, Width * 0.26f)), FontStyle.Bold, GraphicsUnit.Pixel);
                using var small = new Font("Segoe UI", Math.Max(8f, Height * 0.07f), FontStyle.Bold, GraphicsUnit.Pixel);
                g.DrawString(_caption, small, accentBrush, new RectangleF(0, Height * 0.12f, Width, Height * 0.12f), centered);
                g.DrawString(time, big, textBrush, new RectangleF(0, Height * 0.25f, Width, Height * 0.6f), centered);
                break;
            }
        }
    }
}

public class FrmPomodoro : Form
{
    private static readonly PomodoroTheme[] Themes =
    {
        new("Lavanta Sabahı", Color.FromArgb(238, 241, 255), Color.White, Color.FromArgb(40, 48, 100), Color.FromArgb(79, 91, 213), Color.FromArgb(222, 228, 252)),
        new("Gece Mavisi", Color.FromArgb(24, 30, 58), Color.FromArgb(36, 44, 84), Color.FromArgb(235, 238, 255), Color.FromArgb(255, 160, 110), Color.FromArgb(58, 68, 118)),
        new("Orman", Color.FromArgb(226, 242, 232), Color.FromArgb(244, 251, 246), Color.FromArgb(30, 80, 58), Color.FromArgb(34, 160, 110), Color.FromArgb(200, 226, 210)),
        new("Gün Batımı", Color.FromArgb(255, 236, 224), Color.FromArgb(255, 248, 243), Color.FromArgb(110, 50, 40), Color.FromArgb(240, 98, 70), Color.FromArgb(250, 214, 196)),
        new("Okyanus", Color.FromArgb(222, 240, 250), Color.FromArgb(242, 249, 254), Color.FromArgb(20, 70, 100), Color.FromArgb(30, 140, 200), Color.FromArgb(194, 222, 240)),
        new("Sade Gri", Color.FromArgb(240, 240, 243), Color.White, Color.FromArgb(50, 50, 60), Color.FromArgb(90, 90, 110), Color.FromArgb(220, 220, 228))
    };

    private readonly ICatalogService _catalog;
    private readonly IStudyService _study;
    private readonly UserSession _session;
    private readonly string _settingsPath;
    private readonly PomodoroSettings _settings;

    private readonly Panel _stage = new();
    private readonly Panel _card = new();
    private readonly ComboBox _cmbTopic = new();
    private readonly PomodoroClock _clock = new();
    private readonly Label _lblStatus = new();
    private readonly Button _btnStart = new();
    private readonly Button _btnReset = new();
    private readonly Button _btnSave = new();
    private readonly Button _btnPickSound = new();
    private readonly NumericUpDown _spnFocus = new();
    private readonly NumericUpDown _spnBreak = new();
    private readonly ComboBox _cmbLook = new();
    private readonly ComboBox _cmbTheme = new();
    private readonly ComboBox _cmbSound = new();
    private readonly List<Label> _labels = new();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 250 };

    private SoundPlayer? _background;
    private SoundPlayer? _chime;
    private bool _focusPhase = true;
    private bool _running;
    private bool _loading = true;
    private int _totalSeconds;
    private int _remainingSeconds;
    private DateTime _endAt;
    private int _sessionsToday;

    public FrmPomodoro(ICatalogService catalog, IStudyService study, UserSession session)
    {
        _catalog = catalog;
        _study = study;
        _session = session;
        _settingsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "OgrenciTakip", $"pomodoro-{session.Id}.json");
        _settings = LoadSettings();

        Text = "Pomodoro";
        BuildUi();

        _loading = true;
        _spnFocus.Value = _settings.FocusMinutes;
        _spnBreak.Value = _settings.BreakMinutes;
        _cmbLook.SelectedIndex = _settings.Look;
        _cmbTheme.SelectedIndex = _settings.Theme;
        _cmbSound.SelectedIndex = _settings.Sound;
        _loading = false;

        _clock.SetLook((ClockLook)_settings.Look);
        ApplyTheme();
        ResetPhase(true);
        UpdateStatus();

        _timer.Tick += (s, e) => OnTick();
        _stage.Resize += (s, e) => CenterCard();
        Load += (s, e) => CenterCard();
    }

    private void BuildUi()
    {
        _stage.Dock = DockStyle.Fill;
        _card.Size = new Size(780, 490);
        _stage.Controls.Add(_card);
        Controls.Add(_stage);

        _cmbTopic.SetBounds(24, 24, 396, 26);
        _cmbTopic.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbTopic.Items.AddRange(_catalog.GetTopics().ToArray());
        if (_cmbTopic.Items.Count > 0)
            _cmbTopic.SelectedIndex = 0;

        _clock.SetBounds(24, 66, 396, 290);

        _lblStatus.SetBounds(24, 366, 396, 20);
        _labels.Add(_lblStatus);

        _btnStart.SetBounds(24, 398, 170, 50);
        _btnStart.Click += (s, e) => ToggleTimer();

        _btnReset.Text = "Sıfırla";
        _btnReset.SetBounds(202, 398, 92, 50);
        _btnReset.Click += (s, e) => ResetPhase(_focusPhase);

        _btnSave.Text = "Süreyi Kaydet";
        _btnSave.SetBounds(302, 398, 118, 50);
        _btnSave.Click += (s, e) => SaveElapsed();

        _card.Controls.AddRange(new Control[] { _cmbTopic, _clock, _lblStatus, _btnStart, _btnReset, _btnSave });

        AddLabel("Ayarlar", 452, 24, 13f);
        AddLabel("Odak süresi (dk)", 452, 66);
        AddLabel("Mola süresi (dk)", 614, 66);
        AddLabel("Saat görünümü", 452, 130);
        AddLabel("Tema / arka plan", 452, 194);
        AddLabel("Arka plan sesi", 452, 258);
        AddLabel("Ses yalnızca odak sayacı çalışırken çalar.", 452, 362);
        AddLabel("Ses seviyesini Windows'tan ayarlayabilirsin.", 452, 382);

        foreach (var spin in new[] { _spnFocus, _spnBreak })
        {
            spin.DecimalPlaces = 0;
            spin.Minimum = 1;
        }
        _spnFocus.Maximum = 180;
        _spnBreak.Maximum = 60;
        _spnFocus.SetBounds(452, 88, 142, 26);
        _spnBreak.SetBounds(614, 88, 142, 26);

        _cmbLook.Items.AddRange(new object[] { "Dijital saat", "Halka (ilerleme çemberi)", "Çizgi (ilerleme çubuğu)" });
        _cmbLook.SetBounds(452, 152, 304, 26);

        _cmbTheme.Items.AddRange(Themes.Select(t => t.Name).ToArray());
        _cmbTheme.SetBounds(452, 216, 304, 26);

        _cmbSound.Items.AddRange(new object[]
            { "Kapalı", "Beyaz gürültü", "Kahverengi gürültü (derin)", "Hafif yağmur", "Kendi sesim (.wav)" });
        _cmbSound.SetBounds(452, 280, 304, 26);

        foreach (var combo in new[] { _cmbLook, _cmbTheme, _cmbSound })
            combo.DropDownStyle = ComboBoxStyle.DropDownList;

        _btnPickSound.Text = "Kendi WAV dosyamı seç…";
        _btnPickSound.SetBounds(452, 316, 304, 32);
        _btnPickSound.Click += (s, e) =>
        {
            if (!PickCustomSound()) return;
            _loading = true;
            _cmbSound.SelectedIndex = (int)AmbientSound.Custom;
            _loading = false;
            _settings.Sound = (int)AmbientSound.Custom;
            SaveSettings();
            if (_running && _focusPhase)
                StartBackgroundSound();
        };

        _card.Controls.AddRange(new Control[] { _spnFocus, _spnBreak, _cmbLook, _cmbTheme, _cmbSound, _btnPickSound });

        _spnFocus.ValueChanged += (s, e) => OnSettingsChanged();
        _spnBreak.ValueChanged += (s, e) => OnSettingsChanged();
        _cmbLook.SelectedIndexChanged += (s, e) => OnSettingsChanged();
        _cmbTheme.SelectedIndexChanged += (s, e) => OnSettingsChanged();
        _cmbSound.SelectedIndexChanged += (s, e) => OnSettingsChanged();
    }

    private void AddLabel(string text, int x, int y, float size = 9f)
    {
        var label = new Label { AutoSize = true, Text = text, Location = new Point(x, y) };
        label.Font = new Font("Segoe UI", size, size > 10 ? FontStyle.Bold : FontStyle.Regular);
        _labels.Add(label);
        _card.Controls.Add(label);
    }

    private void CenterCard()
    {
        _card.Location = new Point(
            Math.Max(8, (_stage.ClientSize.Width - _card.Width) / 2),
            Math.Max(8, (_stage.ClientSize.Height - _card.Height) / 2));
    }

    private void ApplyTheme()
    {
        var t = Themes[Math.Clamp(_settings.Theme, 0, Themes.Length - 1)];
        _stage.BackColor = t.Page;
        _card.BackColor = t.Card;
        foreach (var label in _labels)
        {
            label.ForeColor = t.Text;
        }
        _clock.SetColors(t.Card, t.Text, t.Accent, t.Track);
        UiTheme.StyleFlatButton(_btnStart, t.Accent, Color.White, new Font("Segoe UI", 10.5f, FontStyle.Bold));
        UiTheme.StyleFlatButton(_btnReset, t.Track, t.Text, new Font("Segoe UI", 9.5f, FontStyle.Bold));
        UiTheme.StyleFlatButton(_btnSave, t.Track, t.Text, new Font("Segoe UI", 9f, FontStyle.Bold));
        UiTheme.StyleFlatButton(_btnPickSound, t.Track, t.Text, new Font("Segoe UI", 9f, FontStyle.Bold));
    }

    private void OnSettingsChanged()
    {
        if (_loading) return;

        int oldFocus = _settings.FocusMinutes;
        int oldBreak = _settings.BreakMinutes;

        _settings.FocusMinutes = (int)_spnFocus.Value;
        _settings.BreakMinutes = (int)_spnBreak.Value;
        _settings.Look = Math.Max(0, _cmbLook.SelectedIndex);
        _settings.Theme = Math.Max(0, _cmbTheme.SelectedIndex);
        _settings.Sound = Math.Max(0, _cmbSound.SelectedIndex);

        if ((AmbientSound)_settings.Sound == AmbientSound.Custom
            && string.IsNullOrEmpty(_settings.CustomSoundPath) && !PickCustomSound())
        {
            _loading = true;
            _cmbSound.SelectedIndex = 0;
            _loading = false;
            _settings.Sound = 0;
        }

        SaveSettings();
        _clock.SetLook((ClockLook)_settings.Look);
        ApplyTheme();

        bool durationChanged = oldFocus != _settings.FocusMinutes || oldBreak != _settings.BreakMinutes;
        if (!_running && durationChanged)
            ResetPhase(_focusPhase);
        else if (_running && _focusPhase)
            StartBackgroundSound();
    }

    private bool PickCustomSound()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Arka plan sesi seç",
            Filter = "WAV ses dosyası (*.wav)|*.wav"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return false;

        _settings.CustomSoundPath = dialog.FileName;
        return true;
    }

    private void ResetPhase(bool focus)
    {
        _timer.Stop();
        _running = false;
        StopBackgroundSound();
        _focusPhase = focus;
        _totalSeconds = (focus ? _settings.FocusMinutes : _settings.BreakMinutes) * 60;
        _remainingSeconds = _totalSeconds;
        UpdateClock();
        UpdateButtons();
    }

    private void UpdateClock()
    {
        _clock.Set(_remainingSeconds, _totalSeconds, _focusPhase ? "ODAK" : "MOLA");
    }

    private void UpdateButtons()
    {
        if (_running)
            _btnStart.Text = "Duraklat";
        else if (_remainingSeconds < _totalSeconds)
            _btnStart.Text = "Devam Et";
        else
            _btnStart.Text = _focusPhase ? "Odağı Başlat" : "Molayı Başlat";

        _btnSave.Enabled = _focusPhase;
    }

    private void UpdateStatus()
    {
        _lblStatus.Text = $"Bugün tamamlanan odak oturumu: {_sessionsToday}";
    }

    private void ToggleTimer()
    {
        if (_running)
        {
            _running = false;
            _timer.Stop();
            StopBackgroundSound();
        }
        else
        {
            if (_focusPhase && _cmbTopic.SelectedItem is null)
            {
                MessageBox.Show("Önce çalışacağın konuyu seç. (Henüz ders/konu yoksa yönetici ya da koç eklemeli.)");
                return;
            }

            _endAt = DateTime.UtcNow.AddSeconds(_remainingSeconds);
            _running = true;
            _timer.Start();
            if (_focusPhase)
                StartBackgroundSound();
        }
        UpdateButtons();
    }

    private void OnTick()
    {
        if (!_running) return;

        int left = (int)Math.Ceiling((_endAt - DateTime.UtcNow).TotalSeconds);
        _remainingSeconds = Math.Max(0, left);
        UpdateClock();

        if (_remainingSeconds > 0) return;
        CompletePhase();
    }

    private void CompletePhase()
    {
        _timer.Stop();
        _running = false;
        StopBackgroundSound();
        PlayChime();

        if (_focusPhase)
        {
            string saved = SaveLog(_settings.FocusMinutes);
            _sessionsToday++;
            UpdateStatus();
            ResetPhase(false);
            MessageBox.Show(
                $"Odak oturumu bitti! {saved}\nŞimdi {_settings.BreakMinutes} dakikalık mola zamanı.",
                "Pomodoro", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        else
        {
            ResetPhase(true);
            MessageBox.Show("Mola bitti. Hazır olduğunda yeni bir odak oturumu başlat.",
                "Pomodoro", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private string SaveLog(int minutes)
    {
        if (_cmbTopic.SelectedItem is not TopicListItem topic)
            return "Konu seçilmediği için çalışma kaydedilemedi.";

        var result = _study.AddLog(_session.Id, topic.Id, DateTime.Today, minutes, 0, "Pomodoro odak oturumu");
        return result.Success ? $"{minutes} dakika çalışmalarına kaydedildi." : result.Message;
    }

    private void SaveElapsed()
    {
        int elapsed = (_totalSeconds - _remainingSeconds) / 60;
        if (elapsed < 1)
        {
            MessageBox.Show("Kaydetmek için en az 1 dakika odaklanmış olmalısın.");
            return;
        }

        string message = SaveLog(elapsed);
        ResetPhase(true);
        MessageBox.Show(message, "Pomodoro", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void StartBackgroundSound()
    {
        StopBackgroundSound();
        var kind = (AmbientSound)_settings.Sound;
        if (kind == AmbientSound.Off) return;

        try
        {
            if (kind == AmbientSound.Custom)
            {
                if (string.IsNullOrEmpty(_settings.CustomSoundPath) || !File.Exists(_settings.CustomSoundPath))
                    throw new FileNotFoundException("Seçtiğin ses dosyası bulunamadı.");
                _background = new SoundPlayer(_settings.CustomSoundPath);
            }
            else
            {
                _background = new SoundPlayer(new MemoryStream(SoundBank.Ambient(kind)));
            }
            _background.PlayLooping();
        }
        catch (Exception ex)
        {
            _background = null;
            MessageBox.Show("Arka plan sesi çalınamadı: " + ex.Message, "Pomodoro",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void StopBackgroundSound()
    {
        try
        {
            _background?.Stop();
        }
        catch (Exception)
        {
            // Ses durdurulamasa da sayaç çalışmaya devam etsin.
        }
        _background?.Dispose();
        _background = null;
    }

    private void PlayChime()
    {
        try
        {
            _chime?.Dispose();
            _chime = new SoundPlayer(new MemoryStream(SoundBank.Chime()));
            _chime.Play();
        }
        catch (Exception)
        {
            SystemSounds.Asterisk.Play();
        }
    }

    private PomodoroSettings LoadSettings()
    {
        try
        {
            if (File.Exists(_settingsPath))
            {
                var loaded = JsonSerializer.Deserialize<PomodoroSettings>(File.ReadAllText(_settingsPath));
                if (loaded is not null)
                {
                    loaded.FocusMinutes = Math.Clamp(loaded.FocusMinutes, 1, 180);
                    loaded.BreakMinutes = Math.Clamp(loaded.BreakMinutes, 1, 60);
                    loaded.Look = Math.Clamp(loaded.Look, 0, 2);
                    loaded.Theme = Math.Clamp(loaded.Theme, 0, Themes.Length - 1);
                    loaded.Sound = Math.Clamp(loaded.Sound, 0, 4);
                    return loaded;
                }
            }
        }
        catch (Exception)
        {
            // Bozuk ayar dosyası varsayılan ayarlarla değiştirilir.
        }
        return new PomodoroSettings();
    }

    private void SaveSettings()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_settingsPath)!);
            File.WriteAllText(_settingsPath, JsonSerializer.Serialize(_settings));
        }
        catch (Exception)
        {
            // Ayar kaydedilemese de uygulama çalışmaya devam eder.
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Stop();
            StopBackgroundSound();
            _chime?.Dispose();
            _timer.Dispose();
        }
        base.Dispose(disposing);
    }
}
