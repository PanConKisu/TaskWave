namespace TaskWave;

sealed class SpectrumAnalyzer
{
    const int Size = 2048;
    const float MinHz = 40, MaxHz = 16000;

    readonly float[] _samples = new float[Size];
    readonly float[] _re = new float[Size];
    readonly float[] _im = new float[Size];
    readonly float[] _mag = new float[Size / 2];
    readonly float[] _window = new float[Size];
    float[] _levels = [];

    public SpectrumAnalyzer()
    {
        for (int i = 0; i < Size; i++)
            _window[i] = 0.5f - 0.5f * MathF.Cos(2 * MathF.PI * i / (Size - 1));
    }

    public float[] Samples => _samples;

    public float[] Bands(int count, float gainDb, float smoothing, float dt)
    {
        if (_levels.Length != count) _levels = new float[count];

        for (int i = 0; i < Size; i++) { _re[i] = _samples[i] * _window[i]; _im[i] = 0; }
        Fft(_re, _im);
        for (int i = 0; i < _mag.Length; i++)
            _mag[i] = MathF.Sqrt(_re[i] * _re[i] + _im[i] * _im[i]) * 4f / Size;

        float attack = 1 - MathF.Exp(-dt / 0.012f);
        float release = 1 - MathF.Exp(-dt / (0.02f + smoothing * 0.45f));
        float hzPerBin = (float)AudioCapture.SampleRate / Size;

        for (int b = 0; b < count; b++)
        {
            float lo = MinHz * MathF.Pow(MaxHz / MinHz, (float)b / count);
            float hi = MinHz * MathF.Pow(MaxHz / MinHz, (float)(b + 1) / count);
            float from = lo / hzPerBin, to = hi / hzPerBin;

            float peak = 0;
            if (to - from < 1)
            {
                float pos = (from + to) * 0.5f;
                int i = (int)pos;
                peak = _mag[i] + (_mag[i + 1] - _mag[i]) * (pos - i);
            }
            else
            {
                for (int i = (int)from; i < Math.Min((int)MathF.Ceiling(to), _mag.Length); i++)
                    peak = MathF.Max(peak, _mag[i]);
            }

            float tilt = 3f * MathF.Log2(MathF.Sqrt(lo * hi) / 1000f);
            float db = 20 * MathF.Log10(peak + 1e-9f) + tilt + gainDb;
            float target = Math.Clamp((db + 60) / 55f, 0, 1);

            _levels[b] += (target - _levels[b]) * (target > _levels[b] ? attack : release);
        }
        return _levels;
    }

    static void Fft(float[] re, float[] im)
    {
        int n = re.Length;
        for (int i = 1, j = 0; i < n; i++)
        {
            int bit = n >> 1;
            for (; (j & bit) != 0; bit >>= 1) j ^= bit;
            j ^= bit;
            if (i < j) { (re[i], re[j]) = (re[j], re[i]); (im[i], im[j]) = (im[j], im[i]); }
        }
        for (int len = 2; len <= n; len <<= 1)
        {
            float angle = -2 * MathF.PI / len;
            float wr = MathF.Cos(angle), wi = MathF.Sin(angle);
            for (int i = 0; i < n; i += len)
            {
                float cr = 1, ci = 0;
                for (int k = 0; k < len / 2; k++)
                {
                    int a = i + k, b = a + len / 2;
                    float tr = re[b] * cr - im[b] * ci;
                    float ti = re[b] * ci + im[b] * cr;
                    re[b] = re[a] - tr; im[b] = im[a] - ti;
                    re[a] += tr; im[a] += ti;
                    (cr, ci) = (cr * wr - ci * wi, cr * wi + ci * wr);
                }
            }
        }
    }
}
