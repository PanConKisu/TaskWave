namespace TaskWave;

sealed class SettingsForm : Form
{
    readonly Settings _s;
    readonly Action _changed;
    readonly TableLayoutPanel _table = new()
    {
        ColumnCount = 3, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(12),
    };
    readonly List<Action> _reload = [];
    bool _loading;
    readonly System.Windows.Forms.Timer _saveTimer = new() { Interval = 600 };

    readonly List<(Control[] Controls, Func<bool> Applies)> _conditional = [];

    static readonly (string Name, ColorMode Mode, string C1, string C2, string C3)[] Presets =
    [
        ("Neon", ColorMode.GradienteHorizontal, "#FF3CAC", "#784BA0", "#2BD2FF"),
        ("Sunset", ColorMode.GradienteVertical, "#FF512F", "#F09819", "#FFE259"),
        ("Ocean", ColorMode.GradienteVertical, "#0052D4", "#4364F7", "#6FFFE9"),
        ("Forest", ColorMode.GradienteHorizontal, "#11998E", "#38EF7D", "#C6FF6B"),
        ("Rainbow", ColorMode.Arcoiris, "#FF0000", "#00FF00", "#0000FF"),
        ("White", ColorMode.Solido, "#FFFFFF", "#FFFFFF", "#FFFFFF"),
    ];

    public SettingsForm(Settings settings, Action changed)
    {
        _s = settings;
        _changed = changed;

        Text = "TaskWave";
        Font = new Font("Segoe UI", 9f);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        bool Style(params VisualStyle[] styles) => styles.Contains(_s.Style);
        bool ByLevel() => _s.Colors == ColorMode.PorNivel;

        Choice("Style", ["Bars", "Mountain", "Wave", "Waveform", "Scrolling waveform"],
            () => (int)_s.Style, v => _s.Style = (VisualStyle)v);
        Choice("Color mode", ["Horizontal gradient", "Vertical gradient", "Animated rainbow", "Solid", "By audio level"],
            () => (int)_s.Colors, v => _s.Colors = (ColorMode)v);

        When(() => !ByLevel(), PresetRow());
        ColorRow();
        When(ByLevel, LevelRow("Low level", () => _s.LowColor, v => _s.LowColor = v, s => s.LowLevel, v => _s.LowLevel = v));
        When(ByLevel, LevelRow("Mid level", () => _s.MidColor, v => _s.MidColor = v, s => s.MidLevel, v => _s.MidLevel = v));
        When(ByLevel, LevelRow("High level", () => _s.HighColor, v => _s.HighColor = v, s => s.HighLevel, v => _s.HighLevel = v));

        Slider("Sensitivity", -20, 40, s => s.SensitivityDb, v => _s.SensitivityDb = v, v => $"{v:+0;-0;0} dB");
        When(() => Style(VisualStyle.Barras, VisualStyle.Montaña),
            Slider("Smoothing", 0, 100, s => s.Smoothing, v => _s.Smoothing = v, v => $"{v}%"));

        var density = Slider("Bar count", 16, 256, s => s.Bars, v => _s.Bars = v, v => $"{v}");
        When(() => Style(VisualStyle.Barras, VisualStyle.Montaña, VisualStyle.Onda), density);
        _reload.Add(() => density[0].Text = _s.Style == VisualStyle.Barras ? "Bar count" : "Detail");

        When(() => Style(VisualStyle.Barras),
            Slider("Bar gap", 0, 12, s => s.Gap, v => _s.Gap = v, v => $"{v} px"));
        When(() => Style(VisualStyle.Waveform),
            Slider("Samples", 512, 16384, s => s.WaveSamples, v => _s.WaveSamples = v, v => $"{v}"));
        When(() => Style(VisualStyle.Cinta),
            Slider("History", 2, WaveHistory.MaxSeconds, s => s.HistorySeconds, v => _s.HistorySeconds = v, v => $"{v} s"));

        Slider("Height", 8, 300, s => s.Height, v => _s.Height = v, v => $"{v} px");
        Slider("Opacity", 10, 100, s => s.Opacity, v => _s.Opacity = v, v => $"{v}%");
        Choice("Position", ["Behind the taskbar", "On top (translucent)"], () => (int)_s.Layer, v => _s.Layer = (LayerMode)v);
        Choice("Frame rate", ["30 FPS", "60 FPS"], () => _s.Fps >= 60 ? 1 : 0, v => _s.Fps = v == 1 ? 60 : 30);

        When(() => Style(VisualStyle.Barras, VisualStyle.Montaña),
            Check("Mirror", () => _s.Mirror, v => _s.Mirror = v));
        When(() => Style(VisualStyle.Barras, VisualStyle.Montaña) && _s.Mirror,
            Slider("Bass position", 0, 100, s => s.MirrorPosition, v => _s.MirrorPosition = v,
                v => v == 100 ? "Center" : v == 0 ? "Sides" : $"{v}%"));
        Choice("Tray icon", ["Colorful", "White", "Black"], () => (int)_s.TrayIcon, v => _s.TrayIcon = (TrayIconStyle)v);
        Check("Priority mode (never pause or hide)", () => _s.Priority, v => _s.Priority = v);
        Check("Show on all monitors", () => _s.AllMonitors, v => _s.AllMonitors = v);
        Check("Start with Windows", () => Settings.StartWithWindows, v => Settings.StartWithWindows = v);

        Controls.Add(_table);
        Reload();
        _saveTimer.Tick += (_, _) => { _saveTimer.Stop(); _s.Save(); };
        FormClosed += (_, _) => { _saveTimer.Dispose(); _s.Save(); };
    }

    void Reload()
    {
        _loading = true;
        foreach (var load in _reload) load();
        _loading = false;
        UpdateVisibility();
    }

    void Apply()
    {
        if (_loading) return;
        Reload();
        _changed();
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    void When(Func<bool> applies, params Control[] controls) => _conditional.Add((controls, applies));

    void UpdateVisibility()
    {
        _table.SuspendLayout();
        foreach (var (controls, applies) in _conditional)
        {
            bool visible = applies();
            foreach (var control in controls) control.Visible = visible;
        }
        _table.ResumeLayout();
    }

    Control[] Row(string label, Control control, Control? extra = null)
    {
        int row = _table.RowCount++;
        var title = new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left };
        _table.Controls.Add(title, 0, row);
        control.Anchor = AnchorStyles.Left;
        _table.Controls.Add(control, 1, row);
        if (extra == null)
        {
            _table.SetColumnSpan(control, 2);
            return [title, control];
        }
        _table.Controls.Add(extra, 2, row);
        return [title, control, extra];
    }

    void Choice(string label, string[] items, Func<int> get, Action<int> set)
    {
        var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
        box.Items.AddRange(items);
        box.SelectedIndexChanged += (_, _) => { if (!_loading) { set(box.SelectedIndex); Apply(); } };
        _reload.Add(() => box.SelectedIndex = get());
        Row(label, box);
    }

    TrackBar CreateBar(int min, int max, int width, Func<Settings, int> get, Action<int> set, Func<int, string> format, Label value)
    {
        var bar = new TrackBar { Minimum = min, Maximum = max, TickStyle = TickStyle.None, Width = width, AutoSize = false, Height = 28 };
        bar.ValueChanged += (_, _) =>
        {
            value.Text = format(bar.Value);
            if (!_loading) { set(bar.Value); Apply(); }
        };
        _reload.Add(() => { bar.Value = Math.Clamp(get(_s), min, max); value.Text = format(bar.Value); });
        bar.MouseUp += (_, e) => { if (e.Button == MouseButtons.Right) bar.Value = get(new Settings()); };
        return bar;
    }

    static Label ValueLabel() => new() { AutoSize = false, Width = 60, Anchor = AnchorStyles.Left };

    Control[] Slider(string label, int min, int max, Func<Settings, int> get, Action<int> set, Func<int, string> format)
    {
        var value = ValueLabel();
        return Row(label, CreateBar(min, max, 220, get, set, format, value), value);
    }

    Control[] LevelRow(string label, Func<string> getColor, Action<string> setColor, Func<Settings, int> get, Action<int> set)
    {
        var panel = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
        panel.Controls.Add(Swatch(getColor, setColor, 34));
        var value = ValueLabel();
        panel.Controls.Add(CreateBar(0, 100, 180, get, set, v => $"{v}%", value));
        return Row(label, panel, value);
    }

    CheckBox Check(string label, Func<bool> get, Action<bool> set)
    {
        var box = new CheckBox { Text = label, AutoSize = true };
        box.CheckedChanged += (_, _) => { if (!_loading) { set(box.Checked); Apply(); } };
        _reload.Add(() => box.Checked = get());
        _table.Controls.Add(box, 0, _table.RowCount++);
        _table.SetColumnSpan(box, 3);
        return box;
    }

    Control[] PresetRow()
    {
        var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
        box.Items.AddRange([.. Presets.Select(p => p.Name)]);
        box.SelectedIndexChanged += (_, _) =>
        {
            if (_loading || box.SelectedIndex < 0) return;
            var p = Presets[box.SelectedIndex];
            (_s.Colors, _s.Color1, _s.Color2, _s.Color3) = (p.Mode, p.C1, p.C2, p.C3);
            Apply();
        };
        _reload.Add(() => box.SelectedIndex = Array.FindIndex(Presets,
            p => (p.Mode, p.C1, p.C2, p.C3) == (_s.Colors, _s.Color1, _s.Color2, _s.Color3)));
        return Row("Theme", box);
    }

    void ColorRow()
    {
        var panel = new FlowLayoutPanel { AutoSize = true, Margin = Padding.Empty };
        var first = Swatch(() => _s.Color1, v => _s.Color1 = v);
        var second = Swatch(() => _s.Color2, v => _s.Color2 = v);
        var third = Swatch(() => _s.Color3, v => _s.Color3 = v);
        panel.Controls.AddRange([first, second, third]);

        bool Gradient() => _s.Colors is ColorMode.GradienteHorizontal or ColorMode.GradienteVertical;
        When(() => Gradient() || _s.Colors == ColorMode.Solido, Row("Colors", panel));
        When(Gradient, second, third);
    }

    Button Swatch(Func<string> get, Action<string> set, int width = 68)
    {
        var button = new Button { Width = width, Height = 26, FlatStyle = FlatStyle.Flat };
        button.Paint += (_, e) => ColorPicker.PaintSwatch(e.Graphics, button.ClientRectangle, Settings.Parse(get()));
        button.Click += (_, _) =>
        {
            using var picker = new ColorPicker(Settings.Parse(get()));
            if (picker.ShowDialog(this) != DialogResult.OK) return;
            set(Settings.ToHex(picker.Color));
            Apply();
        };
        _reload.Add(button.Invalidate);
        return button;
    }
}
