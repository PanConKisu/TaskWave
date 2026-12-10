using System.Diagnostics;

namespace TaskWave;

sealed class Visualizer : IDisposable
{
    readonly Settings _settings;
    readonly bool _demo;
    readonly AudioCapture _audio = new();
    readonly SpectrumAnalyzer _spectrum = new();
    readonly List<OverlayWindow> _overlays = [];
    readonly System.Windows.Forms.Timer _timer = new();
    readonly Stopwatch _clock = Stopwatch.StartNew();
    float[] _wave = [];
    readonly WaveHistory _history;
    double _scroll;
    long _demoSamples;
    double _lastFrame, _lastSync = -1, _quietSince;
    bool _asleep;

    public bool Paused { get; set; }

    public Visualizer(Settings settings, bool demo)
    {
        _settings = settings;
        _demo = demo;
        _history = demo ? new WaveHistory() : _audio.History;
        _timer.Tick += (_, _) => Frame();
        _timer.Interval = 15;
        _timer.Start();
    }

    public void Refresh()
    {
        _lastSync = -1;
        _asleep = false;
        _quietSince = _clock.Elapsed.TotalSeconds;
    }

    void Frame()
    {
        double now = _clock.Elapsed.TotalSeconds;
        float dt = (float)Math.Min(now - _lastFrame, 0.1);

        bool sync = _lastSync < 0 || now - _lastSync > 0.2;
        if (sync) { _lastSync = now; SyncOverlays(); }

        bool audible = _demo ? FillDemo(_spectrum.Samples, (float)now) : _audio.ReadLatest(_spectrum.Samples);
        if (audible && !Paused) { _quietSince = now; _asleep = false; }

        if (_settings.Priority) _asleep = false;
        Native.SetPriority(_settings.Priority);
        _timer.Interval = _asleep ? 100 : _settings.Fps >= 60 ? 15 : 31;
        if (_asleep) return;
        _lastFrame = now;

        if (Paused) Array.Clear(_spectrum.Samples);
        var levels = _spectrum.Bands(_settings.Bars, _settings.SensitivityDb, _settings.Smoothing / 100f, dt);

        var samples = _spectrum.Samples;
        if (_settings.Style == VisualStyle.Waveform)
        {
            int length = Math.Clamp(_settings.WaveSamples, 512, 16384) + Renderer.TriggerMargin;
            if (_wave.Length != length) _wave = new float[length];
            if (Paused) Array.Clear(_wave);
            else if (_demo) FillDemo(_wave, (float)now);
            else _audio.ReadLatest(_wave);
            samples = _wave;
        }

        if (_settings.Style == VisualStyle.Cinta) AdvanceTape(now, dt);

        int opacity = _settings.Layer == LayerMode.Encima ? _settings.Opacity / 2 : _settings.Opacity;
        foreach (var overlay in _overlays)
            overlay.Render((g, size) => Renderer.Draw(g, size, _settings, levels, samples, _history, _scroll, (float)now),
                opacity);

        double linger = _settings.Style == VisualStyle.Cinta ? _settings.HistorySeconds + 1 : 2.5;
        if (now - _quietSince > linger) _asleep = true;
    }

    void AdvanceTape(double now, float dt)
    {
        long total;
        lock (_history)
        {
            if (_demo)
            {
                long wanted = (long)(now * AudioCapture.SampleRate);
                _demoSamples = Math.Max(_demoSamples, wanted - AudioCapture.SampleRate);
                for (; _demoSamples < wanted; _demoSamples++)
                {
                    float t = (float)_demoSamples / AudioCapture.SampleRate;
                    float beat = MathF.Exp(-6 * (t * 2 % 1));
                    _history.Add((0.05f + 0.3f * beat) * MathF.Sin(2 * MathF.PI * 90 * t));
                }
                _history.MarkRealData();
            }
            else _history.PadSilence();
            total = _history.Blocks;
        }

        double target = total - 0.025 * WaveHistory.BlocksPerSecond;
        _scroll += dt * WaveHistory.BlocksPerSecond;
        if (Math.Abs(target - _scroll) > 0.15 * WaveHistory.BlocksPerSecond) _scroll = target;
        else _scroll += (target - _scroll) * 0.05;
    }

    void SyncOverlays()
    {
        var taskbars = Native.Taskbars(_settings.AllMonitors);
        for (int i = _overlays.Count - 1; i >= 0; i--)
            if (!taskbars.Contains(_overlays[i].Taskbar))
            {
                _overlays[i].Dispose();
                _overlays.RemoveAt(i);
            }

        foreach (var bar in taskbars)
            if (_overlays.All(o => o.Taskbar != bar))
            {
                _overlays.Add(new OverlayWindow(bar));
                _asleep = false;
            }

        foreach (var overlay in _overlays)
        {
            var before = (overlay.Visible, overlay.Bounds);
            overlay.Sync(_settings);
            if (before != (overlay.Visible, overlay.Bounds)) { _asleep = false; _quietSince = _clock.Elapsed.TotalSeconds; }
        }
    }

    static bool FillDemo(float[] s, float t)
    {
        var random = new Random(1);
        for (int i = 0; i < s.Length; i++)
        {
            float x = t + (float)i / AudioCapture.SampleRate;
            float v = 0;
            for (int k = 0; k < 24; k++)
            {
                float hz = 50 * MathF.Pow(1.28f, k);
                float amp = 0.07f * (0.5f + 0.5f * MathF.Sin(t * (1 + k * 0.17f) + k)) / MathF.Sqrt(1 + k * 0.4f);
                v += amp * MathF.Sin(2 * MathF.PI * hz * x + random.NextSingle() * 6);
            }
            s[i] = v;
        }
        return true;
    }

    public void Dispose()
    {
        _timer.Dispose();
        foreach (var o in _overlays) o.Dispose();
        _audio.Dispose();
    }
}
