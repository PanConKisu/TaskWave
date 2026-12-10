namespace TaskWave;

sealed class ColorPicker : Form
{
    Color _rgb;
    readonly TrackBar _alpha = new() { Minimum = 0, Maximum = 100, TickStyle = TickStyle.None, Width = 200, AutoSize = false, Height = 28 };
    readonly Label _value = new() { AutoSize = false, Width = 48, Anchor = AnchorStyles.Left };
    readonly Panel _preview = new() { Width = 260, Height = 40, Margin = new Padding(0, 0, 0, 8) };

    public Color Color => Color.FromArgb((int)Math.Round(_alpha.Value * 2.55), _rgb);

    public ColorPicker(Color initial)
    {
        _rgb = Color.FromArgb(255, initial);
        Text = "Color";
        Font = new Font("Segoe UI", 9f);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        _preview.Paint += (_, e) => PaintSwatch(e.Graphics, _preview.ClientRectangle, Color);
        _alpha.Value = (int)Math.Round(initial.A / 2.55);
        _value.Text = $"{_alpha.Value}%";
        _alpha.ValueChanged += (_, _) => { _value.Text = $"{_alpha.Value}%"; _preview.Invalidate(); };
        _alpha.MouseUp += (_, e) => { if (e.Button == MouseButtons.Right) _alpha.Value = 100; };

        var choose = new Button { Text = "Choose color…", AutoSize = true };
        choose.Click += (_, _) =>
        {
            using var dialog = new ColorDialog { Color = _rgb, FullOpen = true };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            _rgb = Color.FromArgb(255, dialog.Color);
            _preview.Invalidate();
        };

        var alphaRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
        alphaRow.Controls.Add(new Label { Text = "Opacity", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 4, 0) });
        alphaRow.Controls.Add(_alpha);
        alphaRow.Controls.Add(_value);

        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };
        AcceptButton = ok;
        CancelButton = cancel;
        var buttons = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill, Margin = Padding.Empty };
        buttons.Controls.AddRange([cancel, ok]);

        var layout = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(12) };
        layout.Controls.AddRange([_preview, choose, alphaRow, buttons]);
        Controls.Add(layout);
    }

    public static void PaintSwatch(Graphics g, Rectangle bounds, Color color)
    {
        const int Cell = 6;
        using var light = new SolidBrush(Color.White);
        using var dark = new SolidBrush(Color.FromArgb(204, 204, 204));
        for (int y = bounds.Top; y < bounds.Bottom; y += Cell)
            for (int x = bounds.Left; x < bounds.Right; x += Cell)
                g.FillRectangle(((x - bounds.Left) / Cell + (y - bounds.Top) / Cell) % 2 == 0 ? light : dark,
                    x, y, Math.Min(Cell, bounds.Right - x), Math.Min(Cell, bounds.Bottom - y));
        using var fill = new SolidBrush(color);
        g.FillRectangle(fill, bounds);
        using var border = new Pen(Color.FromArgb(120, 0, 0, 0));
        g.DrawRectangle(border, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
    }
}
