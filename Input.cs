// olcPixelGameEngine v3.00 C# 5 Complete Port (Input) | License: OLC-3 (Copyright 2018-2026 OneLoneCoder.com)
namespace Olc
{
    public struct Button { public bool Pressed, Released, Held; }

    public enum Key
    {
        None, A, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z,
        K0, K1, K2, K3, K4, K5, K6, K7, K8, K9, F1, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12,
        Up, Down, Left, Right, Space, Tab, Shift, Ctrl, Alt, Escape, Enter, Back, Delete
    }

    public class Keyboard
    {
        private readonly Button[] _keys = new Button[256];
        private readonly bool[] _new = new bool[256], _old = new bool[256];

        public Button GetKey(Key k) { return _keys[(int)k]; }
        internal void SetKey(Key k, bool pressed) { _new[(int)k] = pressed; }

        internal void UpdateState()
        {
            for (int i = 0; i != 256; i++)
            {
                _keys[i].Pressed = _keys[i].Released = false;
                if (_new[i] != _old[i])
                {
                    if (_new[i]) { _keys[i].Pressed = !_keys[i].Held; _keys[i].Held = true; }
                    else { _keys[i].Released = true; _keys[i].Held = false; }
                    _old[i] = _new[i];
                }
            }
        }
    }

    public class Mouse
    {
        private readonly Button[] _btns = new Button[5];
        private readonly bool[] _new = new bool[5], _old = new bool[5];
        private Vf2d _posIn;
        private int _wheelIn;

        public Vf2d Position { get; private set; }
        public int Wheel { get; private set; }
        public Button GetButton(int b) { return _btns[b]; }

        internal void SetPosition(Vf2d p) { _posIn = p; }
        internal void SetButton(int b, bool s) { if ((uint)b < 5) _new[b] = s; }
        internal void SetWheel(int d) { _wheelIn += d; }

        internal void UpdateState()
        {
            for (int i = 0; i != 5; i++)
            {
                _btns[i].Pressed = _btns[i].Released = false;
                if (_new[i] != _old[i])
                {
                    if (_new[i]) { _btns[i].Pressed = !_btns[i].Held; _btns[i].Held = true; }
                    else { _btns[i].Released = true; _btns[i].Held = false; }
                    _old[i] = _new[i];
                }
            }
            Position = _posIn; Wheel = _wheelIn; _wheelIn = 0;
        }
    }
}
