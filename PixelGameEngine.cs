// olcPixelGameEngine v3.00 C# 5 Complete Port (Core + Layers + Editor/Console) | License: OLC-3 (Copyright 2018-2026 OneLoneCoder.com)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Olc
{
    public class PGEConfig
    {
        public Vi2d ScreenSize = new Vi2d(256, 240), PixelSize = new Vi2d(4, 4);
        public string AppName = "PGE3 C#";
        public bool FullScreen = false, RetainAspectRatio = true, Resizeable = true, EnableEditorMode = true;
        public int TargetFPS = 60;
    }

    public abstract unsafe class PixelGameEngine
    {
        private Form _win;
        private readonly List<LayerDesc> _layers = new List<LayerDesc>();
        private int _targetLayer;
        private readonly Draw _draw = new Draw();
        private readonly Keyboard _kb = new Keyboard();
        private readonly Mouse _mouse = new Mouse();
        private PGEConfig _cfg = new PGEConfig();
        private bool _run;
        private Rectangle _view;
        private BITMAPINFO _bmi;
        private IntPtr _hdc, _memDc, _memBmp, _oldBmp;
        private int _memW, _memH;

        private bool _textEntry, _consoleOpen, _editorOverlay;
        private readonly StringBuilder _textBuf = new StringBuilder();
        private readonly List<string> _consoleLog = new List<string>();
        private readonly List<string> _consoleHist = new List<string>();
        private int _histIdx = -1;

        public string AppName { get; set; }
        public Vi2d ScreenSize { get { return _layers[0].DrawTarget.Size; } }
        public int FPS { get; private set; }
        public double TotalTimeElapsed { get; private set; }
        public bool IsConsoleOpen { get { return _consoleOpen; } }

        protected PixelGameEngine() { AppName = "PGE3 C#"; }
        public Draw GetDraw() { return _draw; }
        public Image GetScreen() { return _layers[0].DrawTarget; }
        public Keyboard GetKeyboard() { return _kb; }
        public Mouse GetMouse() { return _mouse; }

        public virtual bool OnUserCreate() { return true; }
        public virtual bool OnUserUpdate(float fElapsedTime) { return true; }
        public virtual bool OnUserDestroy() { return true; }
        public virtual bool OnConsoleCommand(string cmd) { return false; }
        public virtual void OnTextEntryComplete(string text) { }

        public int CreateLayer()
        {
            var layer = new LayerDesc { DrawTarget = new Image(ScreenSize), Show = false };
            layer.DrawTarget.Clear(Colour.Blank);
            _layers.Add(layer);
            return _layers.Count - 1;
        }
        public void EnableLayer(int layer, bool show) { if ((uint)layer < (uint)_layers.Count) _layers[layer].Show = show; }
        public void SetLayerOffset(int layer, Vf2d offset) { if ((uint)layer < (uint)_layers.Count) _layers[layer].Offset = offset; }
        public void SetLayerScale(int layer, Vf2d scale) { if ((uint)layer < (uint)_layers.Count) _layers[layer].Scale = scale; }
        public void SetLayerTint(int layer, Pixel tint) { if ((uint)layer < (uint)_layers.Count) _layers[layer].Tint = tint; }
        public void SetDrawTarget(int layer)
        {
            if ((uint)layer < (uint)_layers.Count) { _targetLayer = layer; _draw.SetTarget(_layers[layer].DrawTarget); }
        }
        public int GetDrawTargetLayer() { return _targetLayer; }

        public void TextEntryEnable(bool enable, string initial = "")
        {
            _textEntry = enable;
            _textBuf.Length = 0;
            if (!string.IsNullOrEmpty(initial)) _textBuf.Append(initial);
        }
        public string TextEntryGetString() { return _textBuf.ToString(); }
        public bool IsTextEntryEnabled() { return _textEntry; }

        public void ConsoleShow(Key suspendKey = Key.F1, bool clearOutput = false)
        {
            _consoleOpen = !_consoleOpen;
            if (clearOutput) _consoleLog.Clear();
            TextEntryEnable(_consoleOpen);
            if (_consoleOpen && _consoleLog.Count == 0)
            {
                ConsoleOut("OLC PGE3 C# EDITOR & CONSOLE");
                ConsoleOut("help|clear|fps|layers|grid|quit");
            }
        }

        // Auto-wraps text so lines never escape the screen width
        public void ConsoleOut(string text)
        {
            int maxChars = Math.Max(8, (ScreenSize.X - 8) / 8);
            string[] lines = text.Split('\n');
            for (int l = 0; l != lines.Length; l++)
            {
                string line = lines[l].TrimEnd('\r');
                if (line.Length == 0) { _consoleLog.Add(""); continue; }
                for (int i = 0; i < line.Length; i += maxChars)
                {
                    int len = Math.Min(maxChars, line.Length - i);
                    _consoleLog.Add(line.Substring(i, len));
                    if (_consoleLog.Count > 64) _consoleLog.RemoveAt(0);
                }
            }
        }

        public bool Construct(int w, int h, int pw, int ph, bool full = false)
        { return Construct(new PGEConfig { ScreenSize = new Vi2d(w, h), PixelSize = new Vi2d(pw, ph), FullScreen = full, AppName = AppName }); }

        public bool Construct(PGEConfig cfg)
        {
            _cfg = cfg; AppName = cfg.AppName;
            _layers.Clear();
            var baseImg = new Image(cfg.ScreenSize);
            _layers.Add(new LayerDesc { DrawTarget = baseImg, Show = true });
            _draw.SetTarget(baseImg);
            _bmi = new BITMAPINFO { biSize = 40, biWidth = cfg.ScreenSize.X, biHeight = -cfg.ScreenSize.Y, biPlanes = 1, biBitCount = 32, biCompression = 0 };
            return true;
        }

        public void Start()
        {
            timeBeginPeriod(1);
            try
            {
                _win = new Form
                {
                    Text = "OneLoneCoder.com - Pixel Game Engine 3 - " + AppName,
                    ClientSize = new Size(_cfg.ScreenSize.X * _cfg.PixelSize.X, _cfg.ScreenSize.Y * _cfg.PixelSize.Y),
                    FormBorderStyle = _cfg.FullScreen ? FormBorderStyle.None : (_cfg.Resizeable ? FormBorderStyle.Sizable : FormBorderStyle.FixedSingle),
                    MaximizeBox = _cfg.Resizeable, StartPosition = FormStartPosition.CenterScreen, BackColor = Color.Black
                };
                if (_cfg.FullScreen) _win.WindowState = FormWindowState.Maximized;

                UpdateViewport();
                BindEvents();
                if (!OnUserCreate()) return;

                _run = true;
                var sw = Stopwatch.StartNew();
                double last = 0, fpsT = 0;
                int frames = 0;

                _win.Show();
                _hdc = GetDC(_win.Handle);
                _memDc = CreateCompatibleDC(_hdc);

                while (_run && !_win.IsDisposed)
                {
                    MSG m;
                    while (PeekMessage(out m, IntPtr.Zero, 0, 0, 1))
                    {
                        if (m.msg == 0x0012) { _run = false; break; }
                        TranslateMessage(ref m); DispatchMessage(ref m);
                    }
                    if (!_run) break;

                    double targetDt = _cfg.TargetFPS > 0 ? 1.0 / _cfg.TargetFPS : 0.0;
                    double now = sw.Elapsed.TotalSeconds, rawDt = now - last;
                    if (targetDt > 0.0 && rawDt < targetDt)
                    {
                        if (targetDt - rawDt > 0.002) System.Threading.Thread.Sleep(1);
                        continue;
                    }

                    last = now; TotalTimeElapsed = now;
                    frames++;
                    if ((fpsT += rawDt) >= 1.0)
                    {
                        FPS = (int)Math.Round(frames / fpsT);
                        _win.Text = "OneLoneCoder.com - Pixel Game Engine 3 - " + AppName + " - FPS: " + FPS;
                        frames = 0; fpsT = 0.0;
                    }

                    _kb.UpdateState(); _mouse.UpdateState();

                    if (_cfg.EnableEditorMode && _kb.GetKey(Key.F1).Pressed)
                        ConsoleShow(Key.F1);

                    if (!_consoleOpen)
                    {
                        if (!OnUserUpdate((float)Math.Min(rawDt, 0.05)) && OnUserDestroy()) { _run = false; break; }
                    }

                    CompositeAndPresent();
                }

                if (_memBmp != IntPtr.Zero) { SelectObject(_memDc, _oldBmp); DeleteObject(_memBmp); }
                if (_memDc != IntPtr.Zero) DeleteDC(_memDc);
                if (_hdc != IntPtr.Zero && !_win.IsDisposed) ReleaseDC(_win.Handle, _hdc);
                for (int i = 0; i != _layers.Count; i++) _layers[i].DrawTarget.Dispose();
                if (!_win.IsDisposed) _win.Dispose();
            }
            finally
            {
                timeEndPeriod(1);
            }
        }

        private void CompositeAndPresent()
        {
            if (_hdc == IntPtr.Zero || _view.Width <= 0 || _view.Height <= 0) return;

            Image prevTarget = _draw.GetTarget();
            PixelMode prevMode = _draw.GetPixelMode();
            _draw.SetTarget(_layers[0].DrawTarget);
            _draw.WorldReset();

            if (_layers.Count > 1)
            {
                _draw.SetPixelMode(PixelMode.Alpha);
                for (int i = 1; i != _layers.Count; i++)
                {
                    LayerDesc l = _layers[i];
                    if (l.Show) _draw.Image(l.DrawTarget, l.Offset, l.Scale, l.Tint);
                }
            }

            if (_editorOverlay) RenderEditorOverlay();
            if (_consoleOpen) RenderConsoleOverlay();

            _draw.SetPixelMode(prevMode);
            _draw.SetTarget(prevTarget);

            if (_memBmp == IntPtr.Zero || _memW != _view.Width || _memH != _view.Height)
            {
                if (_memBmp != IntPtr.Zero) { SelectObject(_memDc, _oldBmp); DeleteObject(_memBmp); }
                _memW = _view.Width; _memH = _view.Height;
                _memBmp = CreateCompatibleBitmap(_hdc, _memW, _memH);
                _oldBmp = SelectObject(_memDc, _memBmp);
                SetStretchBltMode(_memDc, 3);
            }

            StretchDIBits(_memDc, 0, 0, _memW, _memH, 0, 0, ScreenSize.X, ScreenSize.Y, (IntPtr)_layers[0].DrawTarget.Ptr, ref _bmi, 0, 0x00CC0020);
            if (_cfg.TargetFPS == 60) DwmFlush();
            BitBlt(_hdc, _view.X, _view.Y, _memW, _memH, _memDc, 0, 0, 0x00CC0020);
        }

        private void RenderEditorOverlay()
        {
            int w = ScreenSize.X, h = ScreenSize.Y;
            _draw.SetPixelMode(PixelMode.Alpha);
            Pixel gridCol = new Pixel(255, 255, 255, 45);
            for (int x = 0; x != w; x += 16) _draw.Line(new Vf2d(x, 0), new Vf2d(x, h - 1), gridCol);
            for (int y = 0; y != h; y += 16) _draw.Line(new Vf2d(0, y), new Vf2d(w - 1, y), gridCol);

            int mx = (int)_mouse.Position.X, my = (int)_mouse.Position.Y;
            Pixel px = _layers[0].DrawTarget.GetPixel(mx, my);
            _draw.FilledRect(new Vf2d(2, h - 14), new Vf2d(w - 4, 12), new Pixel(0, 0, 0, 190));
            _draw.String(new Vf2d(4, h - 12), "XY:" + mx + "," + my + " RGBA:" + px.R + "," + px.G + "," + px.B + "," + px.A, Colour.Yellow);
        }

        private void RenderConsoleOverlay()
        {
            int w = ScreenSize.X, h = ScreenSize.Y;
            int ch = Math.Max(64, h / 2);
            _draw.SetPixelMode(PixelMode.Alpha);
            _draw.FilledRect(new Vf2d(0, 0), new Vf2d(w, ch), new Pixel(10, 15, 35, 225));
            _draw.Line(new Vf2d(0, ch), new Vf2d(w, ch), Colour.Cyan);

            int maxLines = (ch - 18) / 9;
            int start = Math.Max(0, _consoleLog.Count - maxLines);
            int y = 4;
            for (int i = start; i != _consoleLog.Count; i++)
            {
                _draw.String(new Vf2d(4, y), _consoleLog[i], Colour.White);
                y += 9;
            }

            int maxPromptChars = Math.Max(6, (w - 24) / 8);
            string input = _textBuf.ToString();
            if (input.Length > maxPromptChars) input = input.Substring(input.Length - maxPromptChars);
            string cursor = ((int)(TotalTimeElapsed * 3.0) % 2 == 0) ? "_" : "";
            _draw.String(new Vf2d(4, ch - 11), "> " + input + cursor, Colour.Yellow);
        }

        private void ExecuteBuiltInCommand(string cmd)
        {
            string c = cmd.Trim();
            if (c.Length == 0) return;
            _consoleHist.Add(c);
            _histIdx = _consoleHist.Count;
            ConsoleOut("> " + c);

            if (OnConsoleCommand(c)) return;

            string low = c.ToLowerInvariant();
            if (low == "help") ConsoleOut("help|clear|fps|layers|grid|quit");
            else if (low == "clear") _consoleLog.Clear();
            else if (low == "fps") ConsoleOut("FPS: " + FPS + " | " + ScreenSize.X + "x" + ScreenSize.Y);
            else if (low == "layers") ConsoleOut("Capas activas: " + _layers.Count);
            else if (low == "grid") { _editorOverlay = !_editorOverlay; ConsoleOut("Grid: " + (_editorOverlay ? "ON" : "OFF")); }
            else if (low == "quit" || low == "exit") _run = false;
            else ConsoleOut("Desconocido. Escribe 'help'.");
        }

        private void ToggleFullscreen()
        {
            _cfg.FullScreen = !_cfg.FullScreen;
            _win.WindowState = FormWindowState.Normal;
            if (_cfg.FullScreen)
            {
                _win.FormBorderStyle = FormBorderStyle.None;
                _win.Bounds = Screen.FromControl(_win).Bounds;
            }
            else
            {
                _win.FormBorderStyle = _cfg.Resizeable ? FormBorderStyle.Sizable : FormBorderStyle.FixedSingle;
                _win.ClientSize = new Size(_cfg.ScreenSize.X * _cfg.PixelSize.X, _cfg.ScreenSize.Y * _cfg.PixelSize.Y);
                _win.Location = new Point(
                    Math.Max(0, (Screen.FromControl(_win).WorkingArea.Width - _win.Width) / 2),
                    Math.Max(0, (Screen.FromControl(_win).WorkingArea.Height - _win.Height) / 2));
            }
            UpdateViewport();
        }

        public bool IsFullScreen { get { return _cfg.FullScreen; } }

        private void UpdateViewport()
        {
            if (_win == null || _win.ClientSize.Width <= 0 || _win.ClientSize.Height <= 0) return;
            int ww = _win.ClientSize.Width, wh = _win.ClientSize.Height;
            if (_cfg.RetainAspectRatio)
            {
                float asp = (float)ScreenSize.X / ScreenSize.Y;
                int vw = ww, vh = (int)(vw / asp);
                if (vh > wh) { vh = wh; vw = (int)(vh * asp); }
                _view = new Rectangle((ww - vw) / 2, (wh - vh) / 2, Math.Max(1, vw), Math.Max(1, vh));
            }
            else _view = new Rectangle(0, 0, ww, wh);
            _win.Invalidate();
        }

        private void BindEvents()
        {
            _win.FormClosing += delegate { _run = false; };
            _win.Resize += delegate { UpdateViewport(); };
            _win.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Alt && e.KeyCode == Keys.Enter)
                {
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    ToggleFullscreen();
                    return;
                }
                if (_textEntry)
                {
                    if (e.KeyCode == Keys.Enter)
                    {
                        e.SuppressKeyPress = true;
                        string res = _textBuf.ToString();
                        if (_consoleOpen) { _textBuf.Length = 0; ExecuteBuiltInCommand(res); }
                        else { _textEntry = false; OnTextEntryComplete(res); }
                    }
                    else if (e.KeyCode == Keys.Back && _textBuf.Length > 0) _textBuf.Length--;
                    else if (_consoleOpen && e.KeyCode == Keys.Up && _histIdx > 0) { _textBuf.Length = 0; _textBuf.Append(_consoleHist[--_histIdx]); }
                    else if (_consoleOpen && e.KeyCode == Keys.Down && _histIdx < _consoleHist.Count - 1) { _textBuf.Length = 0; _textBuf.Append(_consoleHist[++_histIdx]); }
                }
                _kb.SetKey(MapKey(e.KeyCode), true);
            };
            _win.KeyUp += delegate(object s, KeyEventArgs e) { _kb.SetKey(MapKey(e.KeyCode), false); };
            _win.KeyPress += delegate(object s, KeyPressEventArgs e)
            {
                if (_textEntry && e.KeyChar >= 32 && e.KeyChar < 127)
                    _textBuf.Append(e.KeyChar);
            };
            _win.MouseMove += delegate(object s, MouseEventArgs e)
            {
                if (_view.Width <= 0 || _view.Height <= 0) return;
                _mouse.SetPosition(new Vf2d(
                    Math.Max(0, Math.Min(ScreenSize.X - 1, ((e.X - _view.X) / (float)_view.Width) * ScreenSize.X)),
                    Math.Max(0, Math.Min(ScreenSize.Y - 1, ((e.Y - _view.Y) / (float)_view.Height) * ScreenSize.Y))));
            };
            _win.MouseDown += delegate(object s, MouseEventArgs e) { _mouse.SetButton(e.Button == MouseButtons.Left ? 0 : e.Button == MouseButtons.Right ? 1 : e.Button == MouseButtons.Middle ? 2 : e.Button == MouseButtons.XButton1 ? 3 : e.Button == MouseButtons.XButton2 ? 4 : -1, true); };
            _win.MouseUp += delegate(object s, MouseEventArgs e) { _mouse.SetButton(e.Button == MouseButtons.Left ? 0 : e.Button == MouseButtons.Right ? 1 : e.Button == MouseButtons.Middle ? 2 : e.Button == MouseButtons.XButton1 ? 3 : e.Button == MouseButtons.XButton2 ? 4 : -1, false); };
            _win.MouseWheel += delegate(object s, MouseEventArgs e) { _mouse.SetWheel(e.Delta); };
        }

        private static Key MapKey(Keys k)
        {
            if (k >= Keys.A && k <= Keys.Z) return Key.A + (k - Keys.A);
            if (k >= Keys.D0 && k <= Keys.D9) return Key.K0 + (k - Keys.D0);
            if (k >= Keys.F1 && k <= Keys.F12) return Key.F1 + (k - Keys.F1);
            switch (k)
            {
                case Keys.Up: return Key.Up; case Keys.Down: return Key.Down; case Keys.Left: return Key.Left; case Keys.Right: return Key.Right;
                case Keys.Space: return Key.Space; case Keys.Tab: return Key.Tab; case Keys.ShiftKey: return Key.Shift; case Keys.ControlKey: return Key.Ctrl;
                case Keys.Menu: return Key.Alt; case Keys.Escape: return Key.Escape; case Keys.Enter: return Key.Enter; case Keys.Back: return Key.Back;
                case Keys.Delete: return Key.Delete; default: return Key.None;
            }
        }

        [StructLayout(LayoutKind.Sequential)] private struct MSG { public IntPtr hwnd; public uint msg; public IntPtr wp, lp; public uint t; public int x, y; }
        [StructLayout(LayoutKind.Sequential)] private struct BITMAPINFO { public int biSize, biWidth, biHeight; public short biPlanes, biBitCount; public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant; }

        [DllImport("dwmapi.dll")] private static extern int DwmFlush();
        [DllImport("user32.dll")] private static extern bool PeekMessage(out MSG m, IntPtr h, uint min, uint max, uint rem);
        [DllImport("user32.dll")] private static extern bool TranslateMessage(ref MSG m);
        [DllImport("user32.dll")] private static extern IntPtr DispatchMessage(ref MSG m);
        [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr hdc);
        [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int cx, int cy);
        [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr hdc, IntPtr h);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr ho);
        [DllImport("gdi32.dll")] private static extern int SetStretchBltMode(IntPtr hdc, int mode);
        [DllImport("gdi32.dll")] private static extern int StretchDIBits(IntPtr hdc, int xDest, int yDest, int DestWidth, int DestHeight, int xSrc, int ySrc, int SrcWidth, int SrcHeight, IntPtr lpBits, ref BITMAPINFO lpbmi, uint iUsage, uint rop);
        [DllImport("gdi32.dll")] private static extern bool BitBlt(IntPtr hdc, int x, int y, int cx, int cy, IntPtr hdcSrc, int x1, int y1, uint rop);
        [DllImport("winmm.dll")] private static extern uint timeBeginPeriod(uint uPeriod);
        [DllImport("winmm.dll")] private static extern uint timeEndPeriod(uint uPeriod);
    }
}
