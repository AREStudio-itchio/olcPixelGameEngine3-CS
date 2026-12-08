// olcPixelGameEngine v3.00 C# 5 Complete Port (2D Drawing) | License: OLC-3 (Copyright 2018-2026 OneLoneCoder.com)
using System;

namespace Olc
{
    public unsafe class Draw
    {
        private Image _target;
        private float _m00 = 1f, _m01 = 0f, _m10 = 0f, _m11 = 1f, _m20 = 0f, _m21 = 0f;
        private bool _id = true;
        private PixelMode _mode = PixelMode.Mask;
        private float _blendFactor = 1.0f;

        public void SetTarget(Image target) { _target = target; WorldReset(); }
        public Image GetTarget() { return _target; }

        public void SetPixelMode(PixelMode mode) { _mode = mode; }
        public PixelMode GetPixelMode() { return _mode; }
        public void SetPixelBlend(float blend) { _blendFactor = blend < 0f ? 0f : (blend > 1f ? 1f : blend); }

        public void WorldReset() { _m00 = _m11 = 1f; _m01 = _m10 = _m20 = _m21 = 0f; _id = true; }
        public void WorldScale(Vf2d s) { _m00 *= s.X; _m01 *= s.X; _m10 *= s.Y; _m11 *= s.Y; _id = false; }
        public void WorldOffset(Vf2d o) { _m20 += o.X * _m00 + o.Y * _m10; _m21 += o.X * _m01 + o.Y * _m11; _id = false; }

        public void WorldRotate(float rads, Vf2d o = default(Vf2d))
        {
            if (o.X != 0f || o.Y != 0f) WorldOffset(o);
            float c = (float)Math.Cos(rads), s = (float)Math.Sin(rads);
            float n00 = c * _m00 + s * _m10, n01 = c * _m01 + s * _m11;
            float n10 = -s * _m00 + c * _m10, n11 = -s * _m01 + c * _m11;
            _m00 = n00; _m01 = n01; _m10 = n10; _m11 = n11;
            if (o.X != 0f || o.Y != 0f) WorldOffset(new Vf2d(-o.X, -o.Y));
            _id = false;
        }

        private Vi2d Tx(Vf2d p)
        {
            return _id
                ? new Vi2d((int)(p.X + 0.5f), (int)(p.Y + 0.5f))
                : new Vi2d((int)(p.X * _m00 + p.Y * _m10 + _m20 + 0.5f), (int)(p.X * _m01 + p.Y * _m11 + _m21 + 0.5f));
        }

        private void PlotRaw(int x, int y, uint raw)
        {
            int w = _target.Size.X, h = _target.Size.Y;
            if ((uint)x >= (uint)w || (uint)y >= (uint)h) return;
            uint* dst = _target.Ptr + y * w + x;

            if (_mode == PixelMode.Normal) { *dst = raw; return; }
            uint a = (raw >> 24) & 0xFF;
            if (_mode == PixelMode.Mask) { if (a > 0) *dst = raw; return; }

            // PixelMode.Alpha
            if (a == 0) return;
            uint alpha = (uint)(a * _blendFactor);
            if (alpha >= 255) { *dst = raw; return; }
            uint inv = 255 - alpha;
            uint bg = *dst;
            uint r = (((raw >> 16) & 0xFF) * alpha + ((bg >> 16) & 0xFF) * inv) >> 8;
            uint g = (((raw >> 8) & 0xFF) * alpha + ((bg >> 8) & 0xFF) * inv) >> 8;
            uint b = ((raw & 0xFF) * alpha + (bg & 0xFF) * inv) >> 8;
            *dst = 0xFF000000u | (r << 16) | (g << 8) | b;
        }

        public void Clear(Pixel col) { _target.Clear(col); }
        public void Pixel(Vf2d pos, Pixel col) { Vi2d p = Tx(pos); PlotRaw(p.X, p.Y, col.N); }

        public void Line(Vf2d p1, Vf2d p2, Pixel col)
        {
            Vi2d a = Tx(p1), b = Tx(p2);
            int dx = Math.Abs(b.X - a.X), sx = a.X < b.X ? 1 : -1, dy = -Math.Abs(b.Y - a.Y), sy = a.Y < b.Y ? 1 : -1, err = dx + dy;
            uint c = col.N;
            while (true)
            {
                PlotRaw(a.X, a.Y, c);
                if (a.X == b.X && a.Y == b.Y) break;
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; a.X += sx; }
                if (e2 <= dx) { err += dx; a.Y += sy; }
            }
        }

        public void Rect(Vf2d p, Vf2d s, Pixel col)
        {
            Line(p, new Vf2d(p.X + s.X, p.Y), col); Line(new Vf2d(p.X + s.X, p.Y), p + s, col);
            Line(p + s, new Vf2d(p.X, p.Y + s.Y), col); Line(new Vf2d(p.X, p.Y + s.Y), p, col);
        }

        public void FilledRect(Vf2d p, Vf2d s, Pixel col)
        {
            if (_id && _mode != PixelMode.Alpha)
            {
                if (_mode == PixelMode.Mask && col.A == 0) return;
                int w = _target.Size.X, h = _target.Size.Y;
                int x0 = Math.Max(0, (int)(p.X + 0.5f)), x1 = Math.Min(w, (int)(p.X + s.X + 0.5f));
                int y0 = Math.Max(0, (int)(p.Y + 0.5f)), y1 = Math.Min(h, (int)(p.Y + s.Y + 0.5f));
                int span = x1 - x0;
                if (span <= 0 || y1 <= y0) return;

                uint* ptr = _target.Ptr;
                uint c = col.N;
                ulong c64 = ((ulong)c << 32) | c;
                int pairs = span >> 1;
                bool odd = (span & 1) != 0;

                for (int y = y0; y != y1; y++)
                {
                    uint* row = ptr + y * w + x0;
                    ulong* r64 = (ulong*)row;
                    for (int i = 0; i != pairs; i++) r64[i] = c64;
                    if (odd) row[span - 1] = c;
                }
                return;
            }

            Vf2d p1 = new Vf2d(p.X + s.X, p.Y), p2 = new Vf2d(p.X + s.X, p.Y + s.Y), p3 = new Vf2d(p.X, p.Y + s.Y);
            FilledTriangle(p, p1, p2, col);
            FilledTriangle(p, p2, p3, col);
        }

        public void Circle(Vf2d center, float radius, Pixel col)
        {
            Vi2d c = Tx(center);
            float scale = (float)Math.Sqrt(_m00 * _m00 + _m01 * _m01);
            int r = (int)(radius * scale + 0.5f);
            uint raw = col.N;
            if (r <= 0) { PlotRaw(c.X, c.Y, raw); return; }

            int x = 0, y = r, d = 3 - 2 * r;
            while (y >= x)
            {
                PlotRaw(c.X + x, c.Y + y, raw); PlotRaw(c.X - x, c.Y + y, raw);
                PlotRaw(c.X + x, c.Y - y, raw); PlotRaw(c.X - x, c.Y - y, raw);
                PlotRaw(c.X + y, c.Y + x, raw); PlotRaw(c.X - y, c.Y + x, raw);
                PlotRaw(c.X + y, c.Y - x, raw); PlotRaw(c.X - y, c.Y - x, raw);
                x++;
                if (d > 0) { y--; d += 4 * (x - y) + 10; }
                else d += 4 * x + 6;
            }
        }

        public void FilledCircle(Vf2d center, float radius, Pixel col)
        {
            Vi2d c = Tx(center);
            float scale = (float)Math.Sqrt(_m00 * _m00 + _m01 * _m01);
            int r = (int)(radius * scale + 0.5f);
            if (r <= 0) { PlotRaw(c.X, c.Y, col.N); return; }

            int x = 0, y = r, d = 3 - 2 * r;
            while (y >= x)
            {
                HLine(c.X - x, c.X + x, c.Y - y, col); HLine(c.X - x, c.X + x, c.Y + y, col);
                HLine(c.X - y, c.X + y, c.Y - x, col); HLine(c.X - y, c.X + y, c.Y + x, col);
                x++;
                if (d > 0) { y--; d += 4 * (x - y) + 10; }
                else d += 4 * x + 6;
            }
        }

        private void HLine(int x0, int x1, int y, Pixel col)
        {
            int w = _target.Size.X, h = _target.Size.Y;
            if ((uint)y >= (uint)h) return;
            if (x0 < 0) x0 = 0;
            if (x1 >= w) x1 = w - 1;
            if (_mode == PixelMode.Alpha)
            {
                for (int x = x0; x <= x1; x++) PlotRaw(x, y, col.N);
                return;
            }
            if (_mode == PixelMode.Mask && col.A == 0) return;
            uint* row = _target.Ptr + y * w;
            uint c = col.N;
            for (int x = x0; x <= x1; x++) row[x] = c;
        }

        public void Triangle(Vf2d p1, Vf2d p2, Vf2d p3, Pixel col)
        {
            Line(p1, p2, col); Line(p2, p3, col); Line(p3, p1, col);
        }

        public void FilledTriangle(Vf2d p1, Vf2d p2, Vf2d p3, Pixel col)
        {
            Vi2d a = Tx(p1), b = Tx(p2), c = Tx(p3);
            if (a.Y > b.Y) { Vi2d t = a; a = b; b = t; }
            if (a.Y > c.Y) { Vi2d t = a; a = c; c = t; }
            if (b.Y > c.Y) { Vi2d t = b; b = c; c = t; }

            int totalH = c.Y - a.Y;
            if (totalH == 0) return;

            for (int y = a.Y; y <= c.Y; y++)
            {
                bool secondHalf = y > b.Y || b.Y == a.Y;
                int segH = secondHalf ? (c.Y - b.Y) : (b.Y - a.Y);
                float alpha = (float)(y - a.Y) / totalH;
                float beta = (float)(y - (secondHalf ? b.Y : a.Y)) / segH;
                int xA = a.X + (int)((c.X - a.X) * alpha);
                int xB = secondHalf ? (b.X + (int)((c.X - b.X) * beta)) : (a.X + (int)((b.X - a.X) * beta));
                if (xA > xB) { int t = xA; xA = xB; xB = t; }
                HLine(xA, xB, y, col);
            }
        }

        public void Image(ImageRegion reg, Vf2d pos, Vf2d scale = default(Vf2d), Pixel? tint = null)
        {
            if (scale.X == 0 && scale.Y == 0) scale = new Vf2d(1, 1);
            Pixel t = tint ?? Colour.White;
            bool hasTint = t.N != 0xFFFFFFFF;
            int w = (int)(reg.RegionSize.X * scale.X), h = (int)(reg.RegionSize.Y * scale.Y);
            int srcW = reg.Source.Size.X, srcH = reg.Source.Size.Y;
            uint* srcPtr = reg.Source.Ptr;
            float invSx = 1f / scale.X, invSy = 1f / scale.Y;

            for (int y = 0; y != h; y++)
            {
                int ry = reg.FlipV ? (h - 1 - y) : y;
                int srcY = (int)(reg.Pos.Y + ry * invSy);
                if ((uint)srcY >= (uint)srcH) continue;
                uint* srcRow = srcPtr + srcY * srcW;

                for (int x = 0; x != w; x++)
                {
                    int rx = reg.FlipH ? (w - 1 - x) : x;
                    int srcX = (int)(reg.Pos.X + rx * invSx);
                    if ((uint)srcX >= (uint)srcW) continue;

                    uint raw = srcRow[srcX];
                    if (hasTint) raw = new Pixel(raw).Blend(t).N;
                    Vi2d d = Tx(new Vf2d(pos.X + x, pos.Y + y));
                    PlotRaw(d.X, d.Y, raw);
                }
            }
        }

        public void RotatedImage(ImageRegion reg, Vf2d pos, float angle, Vf2d center = default(Vf2d), Vf2d scale = default(Vf2d), Pixel? tint = null)
        {
            if (scale.X == 0 && scale.Y == 0) scale = new Vf2d(1, 1);
            Pixel t = tint ?? Colour.White;
            bool hasTint = t.N != 0xFFFFFFFF;
            float cos = (float)Math.Cos(angle), sin = (float)Math.Sin(angle);
            float invSx = 1f / scale.X, invSy = 1f / scale.Y;

            float w = reg.RegionSize.X * scale.X, h = reg.RegionSize.Y * scale.Y;
            float cx = center.X * scale.X, cy = center.Y * scale.Y;
            float diag = (float)Math.Sqrt(w * w + h * h);
            int minX = (int)(pos.X - diag), maxX = (int)(pos.X + diag);
            int minY = (int)(pos.Y - diag), maxY = (int)(pos.Y + diag);

            int srcW = reg.Source.Size.X, srcH = reg.Source.Size.Y;
            uint* srcPtr = reg.Source.Ptr;

            for (int y = minY; y <= maxY; y++)
            {
                float dy = y - pos.Y;
                for (int x = minX; x <= maxX; x++)
                {
                    float dx = x - pos.X;
                    float rx = (dx * cos + dy * sin + cx) * invSx;
                    float ry = (-dx * sin + dy * cos + cy) * invSy;
                    if (rx < 0 || ry < 0 || rx >= reg.RegionSize.X || ry >= reg.RegionSize.Y) continue;

                    int sx = (int)(reg.Pos.X + (reg.FlipH ? (reg.RegionSize.X - 1 - rx) : rx));
                    int sy = (int)(reg.Pos.Y + (reg.FlipV ? (reg.RegionSize.Y - 1 - ry) : ry));
                    if ((uint)sx >= (uint)srcW || (uint)sy >= (uint)srcH) continue;

                    uint raw = srcPtr[sy * srcW + sx];
                    if (hasTint) raw = new Pixel(raw).Blend(t).N;
                    PlotRaw(x, y, raw);
                }
            }
        }

        public void String(Vf2d pos, string text, Pixel col, int scale = 1)
        {
            ClassicFont.Initialize();
            int sx = 0, sy = 0;
            foreach (char c in text)
            {
                if (c == '\n') { sx = 0; sy += 8 * scale; continue; }
                if (c < 32 || c >= 128) continue;
                int idx = c - 32;
                Image(ClassicFont.FontSheet.Region(new Vf2d((idx % 16) * 8, (idx / 16) * 8), new Vf2d(8, 8)),
                      new Vf2d(pos.X + sx, pos.Y + sy), new Vf2d(scale, scale), col);
                sx += 8 * scale;
            }
        }
    }
}
