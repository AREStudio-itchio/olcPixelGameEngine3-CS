// olcPixelGameEngine v3.00 C# 5 Complete Port (Graphics & Layers) | License: OLC-3 (Copyright 2018-2026 OneLoneCoder.com)
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Olc
{
    public unsafe class Image : IDisposable
    {
        public Vi2d Size { get; private set; }
        public Pixel[] Pixels { get; private set; }
        internal uint* Ptr { get; private set; }
        private GCHandle _pin;

        public Image(int w, int h) { Create(new Vi2d(w, h)); }
        public Image(Vi2d size) { Create(size); }

        public void Create(Vi2d size)
        {
            if (_pin.IsAllocated) _pin.Free();
            Size = size;
            int w = Math.Max(1, size.X), h = Math.Max(1, size.Y);
            Pixels = new Pixel[w * h];
            _pin = GCHandle.Alloc(Pixels, GCHandleType.Pinned);
            Ptr = (uint*)_pin.AddrOfPinnedObject();
            Clear(Colour.Black);
        }

        public void Clear(Pixel col)
        {
            uint c = col.N;
            ulong c64 = ((ulong)c << 32) | c;
            int len = Pixels.Length, pairs = len >> 1;
            ulong* p64 = (ulong*)Ptr;
            for (int i = 0; i != pairs; i++) p64[i] = c64;
            if ((len & 1) != 0) Ptr[len - 1] = c;
        }

        public static Image FromFile(string path)
        {
            using (var bmp = new Bitmap(path)) return FromBitmap(bmp);
        }

        public static Image FromResource(string resourceName, Assembly asm = null)
        {
            if (asm == null) asm = Assembly.GetExecutingAssembly();
            using (var stream = asm.GetManifestResourceStream(resourceName))
            {
                if (stream == null) throw new Exception("Recurso no encontrado: " + resourceName);
                using (var bmp = new Bitmap(stream)) return FromBitmap(bmp);
            }
        }

        private static Image FromBitmap(Bitmap bmp)
        {
            var img = new Image(bmp.Width, bmp.Height);
            var data = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            uint* src = (uint*)data.Scan0;
            int total = bmp.Width * bmp.Height;
            for (int i = 0; i != total; i++) img.Ptr[i] = src[i];
            bmp.UnlockBits(data);
            return img;
        }

        public Pixel GetPixel(int x, int y)
        {
            if ((uint)x >= (uint)Size.X || (uint)y >= (uint)Size.Y) return Colour.Blank;
            return new Pixel(Ptr[y * Size.X + x]);
        }

        public void SetPixel(int x, int y, Pixel col)
        {
            if ((uint)x < (uint)Size.X && (uint)y < (uint)Size.Y) Ptr[y * Size.X + x] = col.N;
        }

        public ImageRegion All() { return new ImageRegion(this, new Vf2d(0, 0), new Vf2d(Size.X, Size.Y)); }
        public ImageRegion Region(Vf2d pos, Vf2d size) { return new ImageRegion(this, pos, size); }

        public void Dispose() { if (_pin.IsAllocated) _pin.Free(); Ptr = null; GC.SuppressFinalize(this); }
        ~Image() { if (_pin.IsAllocated) _pin.Free(); }
    }

    public class LayerDesc
    {
        public Vf2d Offset = new Vf2d(0, 0);
        public Vf2d Scale = new Vf2d(1, 1);
        public bool Show = false;
        public Image DrawTarget;
        public Pixel Tint = Colour.White;
    }

    public struct ImageRegion
    {
        public Image Source;
        public Vf2d Pos, RegionSize;
        public bool FlipH, FlipV;

        public ImageRegion(Image src, Vf2d pos, Vf2d size) { Source = src; Pos = pos; RegionSize = size; FlipH = FlipV = false; }
        public ImageRegion FlippedH() { var r = this; r.FlipH = !r.FlipH; return r; }
        public ImageRegion FlippedV() { var r = this; r.FlipV = !r.FlipV; return r; }
        public static implicit operator ImageRegion(Image img) { return img.All(); }
    }

    public static class ClassicFont
    {
        public static Image FontSheet { get; private set; }

        public static void Initialize()
        {
            if (FontSheet != null) return;
            const string data =
                "?Q`0001oOch0o01o@F40o0<AGD4090LAGD<090@A7ch0?00O7Q`0600>00000000O000000nOT0063Qo4d8>?7a14Gno94AA4gno94AaOT0>o3`oO400o7QN00000400" +
                "Of80001oOg<7O7moBGT7O7lABET024@aBEd714AiOdl717a_=TH013Q>00000000720D000V?V5oB3Q_HdUoE7a9@DdDE4A9@DmoE4A;Hg]oM4Aj8S4D84@`00000000" +
                "OaPT1000Oa`^13P1@AI[?g`1@A=[OdAoHgljA4Ao?WlBA7l1710007l100000000ObM6000oOfMV?3QoBDD`O7a0BDDH@5A0BDD<@5A0BGeVO5ao@CQR?5Po00000000" +
                "Oc``000?Ogij70PO2D]??0Ph2DUM@7i`2DTg@7lh2GUj?0TO0C1870T?0000000070<4001o?P<7?1QoHg43O;`h@GT0@:@LB@d0>:@hN@L0@?aoN@<0O7ao0000?000" +
                "OcH0001SOglLA7mg24TnK7ln24US>0PL24U140PnOgl0>7QgOcH0K71S0000A00000H00000@Dm1S007@DUSg00?OdTnH7YhOfTL<7Yh@Cl0700?@Ah0300700000000" +
                "<008001QL00ZA41a@6HnI<1i@FHLM81M@@0LG81?O`0nC?Y7?`0ZA7Y300080000O`082000Oh0827mo6>Hn?Wmo?6HnMb11MP08@C11H`08@FP0@@0004@000000000" +
                "00P00001Oab00003OcKP0006@6=PMgl<@440MglH@000000`@000001P00000000Ob@8@@00Ob@8@Ga13R@8Mga172@8?PAo3R@827QoOb@820@0O`0007`0000007P0" +
                "O`000P08Od400g`<3V=P0G`673IP0`@3>1`00P@6O`P00g`<O`000GP800000000?P9PL020O`<`N3R0@E4HC7b0@ET<ATB0@@l6C4B0O`H3N7b0?P01L3R000000020";

            FontSheet = new Image(128, 48);
            int px = 0, py = 0;
            for (int b = 0; b != 1024; b += 4)
            {
                uint r = ((uint)data[b] - 48) << 18 | ((uint)data[b + 1] - 48) << 12 | ((uint)data[b + 2] - 48) << 6 | ((uint)data[b + 3] - 48);
                for (int i = 0; i != 24; i++)
                {
                    byte k = (r & (1 << i)) != 0 ? (byte)255 : (byte)0;
                    FontSheet.SetPixel(px, py, new Pixel(k, k, k, k));
                    if (++py == 48) { px++; py = 0; }
                }
            }
        }
    }
}
