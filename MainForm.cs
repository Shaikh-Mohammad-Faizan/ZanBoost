namespace ZanBoost;

/// <summary>
/// The whole UI: a percentage label and one slider.
/// </summary>
sealed class MainForm : Form
{
    static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "ZanBoost", "level.txt");

    readonly TrackBar _slider = new();
    readonly Label _label = new();
    BoostEngine? _engine;

    public MainForm(string[] args)
    {
        // ---- Window ----
        Text = "ZanBoost";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(320, 90);
        BackColor = Color.FromArgb(24, 24, 28);
        ForeColor = Color.White;
        TopMost = true;

        // ---- Label (shows the current percentage) ----
        _label.Dock = DockStyle.Top;
        _label.Height = 36;
        _label.TextAlign = ContentAlignment.MiddleCenter;
        _label.Font = new Font("Segoe UI", 14f, FontStyle.Bold);

        // ---- Slider (100% to 500%) ----
        _slider.Minimum = 100;
        _slider.Maximum = 500;
        _slider.TickFrequency = 100;
        _slider.SmallChange = 5;
        _slider.LargeChange = 50;
        _slider.Dock = DockStyle.Fill;
        _slider.Value = LoadLevel();
        _slider.ValueChanged += (_, _) => Apply();

        Controls.Add(_slider);
        Controls.Add(_label);

        // ---- Optional: --out "device name" ----
        string? preferredOutput = null;
        int i = Array.IndexOf(args, "--out");
        if (i >= 0 && i + 1 < args.Length) preferredOutput = args[i + 1];
        preferredOutput ??= "Realtek";

        // ---- Start the audio engine ----
        try
        {
            _engine = new BoostEngine(preferredOutput);
            Text = $"ZanBoost → {_engine.OutputName}";
            Apply();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "ZanBoost", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            Load += (_, _) => Close();
        }
    }

    // Update the label and tell the engine the new gain
    void Apply()
    {
        _label.Text = $"{_slider.Value}%";
        if (_engine != null)
            _engine.Gain = _slider.Value / 100f;
    }

    // Read the last saved level, or fall back to 100%
    static int LoadLevel()
    {
        try
        {
            return Math.Clamp(int.Parse(File.ReadAllText(SettingsPath)), 100, 500);
        }
        catch
        {
            return 100;
        }
    }

    // Save the level and stop the audio when the window closes
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            File.WriteAllText(SettingsPath, _slider.Value.ToString());
        }
        catch { }

        _engine?.Dispose();
        base.OnFormClosing(e);
    }
}