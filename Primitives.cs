// olcPixelGameEngine v3.00 C# 5 Complete Port (Primitives) | License: OLC-3 (Copyright 2018-2026 OneLoneCoder.com)
using System;
using System.Runtime.InteropServices;

namespace Olc
{
    public enum PixelMode { Normal, Mask, Alpha }

    [StructLayout(LayoutKind.Explicit)]
    public struct Pixel : IEquatable<Pixel>
    {
        [FieldOffset(0)] public uint N;
        [FieldOffset(0)] public byte B;
        [FieldOffset(1)] public byte G;
        [FieldOffset(2)] public byte R;
        [FieldOffset(3)] public byte A;

        public Pixel(byte r, byte g, byte b, byte a = 255) { N = 0; R = r; G = g; B = b; A = a; }
        public Pixel(uint argb) { R = G = B = A = 0; N = argb; }

        public Pixel Blend(Pixel p)
        {
            return new Pixel((byte)((R * p.R) >> 8), (byte)((G * p.G) >> 8), (byte)((B * p.B) >> 8), (byte)((A * p.A) >> 8));
        }

        public Pixel Inv() { return new Pixel((byte)(255 - R), (byte)(255 - G), (byte)(255 - B), A); }

        public static Pixel FromHsv(float h, float s, float v, float a = 1f)
        {
            h = h < 0f ? 0f : (h > 360f ? 360f : h);
            s = s < 0f ? 0f : (s > 1f ? 1f : s);
            v = v < 0f ? 0f : (v > 1f ? 1f : v);
            float c = v * s, x = c * (1f - Math.Abs((h / 60f) % 2f - 1f)), m = v - c, r = 0, g = 0, b = 0;
            if (s == 0) r = g = b = v;
            else if (h < 60) { r = c; g = x; } else if (h < 120) { r = x; g = c; }
            else if (h < 180) { g = c; b = x; } else if (h < 240) { g = x; b = c; }
            else if (h < 300) { r = x; b = c; } else { r = c; b = x; }
            return new Pixel((byte)((r + m) * 255), (byte)((g + m) * 255), (byte)((b + m) * 255), (byte)(a * 255));
        }

        public bool Equals(Pixel o) { return N == o.N; }
        public override bool Equals(object o) { return o is Pixel && Equals((Pixel)o); }
        public override int GetHashCode() { return (int)N; }
        public static bool operator ==(Pixel a, Pixel b) { return a.N == b.N; }
        public static bool operator !=(Pixel a, Pixel b) { return a.N != b.N; }
    }

    public static class Colour
    {
        public static readonly Pixel
            Grey = new Pixel(192, 192, 192), DarkGrey = new Pixel(128, 128, 128), VeryDarkGrey = new Pixel(64, 64, 64),
            Red = new Pixel(255, 0, 0), DarkRed = new Pixel(128, 0, 0), Yellow = new Pixel(255, 255, 0),
            Green = new Pixel(0, 255, 0), DarkGreen = new Pixel(0, 128, 0), Cyan = new Pixel(0, 255, 255),
            Blue = new Pixel(0, 0, 255), DarkBlue = new Pixel(0, 0, 128), VeryDarkBlue = new Pixel(0, 0, 64),
            Magenta = new Pixel(255, 0, 255), White = new Pixel(255, 255, 255), Black = new Pixel(0, 0, 0),
            Blank = new Pixel(0, 0, 0, 0), Tangerine = new Pixel(255, 165, 0);
    }

    public struct Vi2d
    {
        public int X, Y;
        public Vi2d(int x, int y) { X = x; Y = y; }
        public int Area { get { return X * Y; } }
        public float Mag { get { return (float)Math.Sqrt(X * X + Y * Y); } }
        public static Vi2d operator +(Vi2d a, Vi2d b) { return new Vi2d(a.X + b.X, a.Y + b.Y); }
        public static Vi2d operator -(Vi2d a, Vi2d b) { return new Vi2d(a.X - b.X, a.Y - b.Y); }
        public static Vi2d operator *(Vi2d a, int s) { return new Vi2d(a.X * s, a.Y * s); }
        public static Vi2d operator *(Vi2d a, Vi2d b) { return new Vi2d(a.X * b.X, a.Y * b.Y); }
        public static Vi2d operator /(Vi2d a, int s) { return new Vi2d(a.X / s, a.Y / s); }
        public static implicit operator Vf2d(Vi2d v) { return new Vf2d(v.X, v.Y); }
    }

    public struct Vf2d
    {
        public float X, Y;
        public Vf2d(float x, float y) { X = x; Y = y; }
        public float Mag { get { return (float)Math.Sqrt(X * X + Y * Y); } }
        public Vf2d Norm() { float r = 1f / Mag; return new Vf2d(X * r, Y * r); }
        public Vf2d Perp() { return new Vf2d(-Y, X); }
        public float Dot(Vf2d r) { return X * r.X + Y * r.Y; }
        public float Cross(Vf2d r) { return X * r.Y - Y * r.X; }
        public Vf2d Lerp(Vf2d v1, float t) { return this * (1f - t) + v1 * t; }
        public static Vf2d operator +(Vf2d a, Vf2d b) { return new Vf2d(a.X + b.X, a.Y + b.Y); }
        public static Vf2d operator -(Vf2d a, Vf2d b) { return new Vf2d(a.X - b.X, a.Y - b.Y); }
        public static Vf2d operator *(Vf2d a, float s) { return new Vf2d(a.X * s, a.Y * s); }
        public static Vf2d operator *(Vf2d a, Vf2d b) { return new Vf2d(a.X * b.X, a.Y * b.Y); }
        public static Vf2d operator /(Vf2d a, float s) { return new Vf2d(a.X / s, a.Y / s); }
        public static explicit operator Vi2d(Vf2d v) { return new Vi2d((int)v.X, (int)v.Y); }
    }
}
