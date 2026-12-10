using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace TaskWave;

sealed class OverlayWindow : NativeWindow, IDisposable
{
    public IntPtr Taskbar { get; }

    Rectangle _bounds;
    IntPtr _memDc, _dib, _oldBitmap;
    Bitmap? _bitmap;
    bool _visible;

    public OverlayWindow(IntPtr taskbar)
    {
        Taskbar = taskbar;
        CreateHandle(new CreateParams
        {
            Caption = "TaskWave",
            Style = Native.WS_POPUP,
            ExStyle = Native.WS_EX_LAYERED | Native.WS_EX_TRANSPARENT | Native.WS_EX_TOOLWINDOW
                    | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOPMOST,
        });
    }

    public Rectangle Bounds => _bounds;
    public bool Visible => _visible;

    public void Sync(Settings s)
    {
        bool show = false;
        if ((s.Priority || Native.IsWindowVisible(Taskbar)) && Native.GetWindowRect(Taskbar, out var r))
        {
            var bar = r.ToRectangle();
            var screen = Screen.FromHandle(Taskbar);
            var onScreen = Rectangle.Intersect(bar, screen.Bounds);
            if (s.Priority && onScreen.Height <= 8)
                onScreen = Rectangle.FromLTRB(screen.Bounds.Left, screen.Bounds.Bottom - 1, screen.Bounds.Right, screen.Bounds.Bottom);

            if (s.Priority || (onScreen.Height > 8 && !Native.IsFullscreenOn(screen)))
            {
                float scale = Native.GetDpiForWindow(Taskbar) / 96f;
                int h = Math.Clamp((int)(s.Height * scale), 8, screen.Bounds.Height);
                var next = new Rectangle(onScreen.Left, onScreen.Bottom - h, onScreen.Width, h);
                if (next != _bounds) { _bounds = next; CreateSurface(); }
                show = true;
            }
        }

        if (show != _visible)
        {
            _visible = show;
            ShowWindow(Handle, show ? 8 : 0);
        }

        if (show)
        {
            var after = s.Layer == LayerMode.Detras ? Taskbar : Native.HWND_TOPMOST;
            Native.SetWindowPos(Handle, after, 0, 0, 0, 0,
                Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool ShowWindow(IntPtr hwnd, int cmd);

    void CreateSurface()
    {
        FreeSurface();
        var info = new Native.BITMAPINFOHEADER
        {
            Size = 40, Width = _bounds.Width, Height = -_bounds.Height, Planes = 1, BitCount = 32,
        };
        var screenDc = Native.GetDC(IntPtr.Zero);
        _memDc = Native.CreateCompatibleDC(screenDc);
        _dib = Native.CreateDIBSection(screenDc, ref info, 0, out IntPtr bits, IntPtr.Zero, 0);
        Native.ReleaseDC(IntPtr.Zero, screenDc);
        _oldBitmap = Native.SelectObject(_memDc, _dib);
        _bitmap = new Bitmap(_bounds.Width, _bounds.Height, _bounds.Width * 4, PixelFormat.Format32bppPArgb, bits);
    }

    public void Render(Action<Graphics, Size> draw, int opacityPercent)
    {
        if (!_visible || _bitmap == null) return;
        using (var g = Graphics.FromImage(_bitmap))
        {
            g.Clear(Color.Transparent);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            draw(g, _bitmap.Size);
        }

        var pos = new Native.POINT { X = _bounds.X, Y = _bounds.Y };
        var size = new Native.SIZE { W = _bounds.Width, H = _bounds.Height };
        var src = new Native.POINT();
        var blend = new Native.BLENDFUNCTION { Alpha = (byte)(opacityPercent * 255 / 100), Format = 1 };
        Native.UpdateLayeredWindow(Handle, IntPtr.Zero, ref pos, ref size, _memDc, ref src, 0, ref blend, 2);
    }

    void FreeSurface()
    {
        _bitmap?.Dispose();
        _bitmap = null;
        if (_memDc != IntPtr.Zero)
        {
            Native.SelectObject(_memDc, _oldBitmap);
            Native.DeleteObject(_dib);
            Native.DeleteDC(_memDc);
            _memDc = IntPtr.Zero;
        }
    }

    public void Dispose()
    {
        FreeSurface();
        DestroyHandle();
    }
}
