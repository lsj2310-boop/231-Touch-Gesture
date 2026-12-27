using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TouchGesture231
{
    /// 정밀 터치패드의 손가락 좌표를 Raw Input으로 읽는다. 다른 창을 쓰는 중에도 받는다.
    class TouchpadReader : NativeWindow, IDisposable
    {
        class Slot { public ushort Link; public double XMin, XMax, YMin, YMax; public bool HasConf; }
        class Device
        {
            public IntPtr Pre; public List<Slot> Slots = new List<Slot>();
            public ushort CountLink; public double W, H; // mm
            public FrameAssembler Asm = new FrameAssembler();
        }

        const ushort PAGE_DIGI = 0x0D, PAGE_GEN = 0x01;
        readonly Dictionary<IntPtr, Device> devs = new Dictionary<IntPtr, Device>();
        readonly Stopwatch clock = Stopwatch.StartNew();

        public event Action<List<Contact>, long> Frame;
        public event Action DevicesChanged;
        public double PadW = 105, PadH = 65;
        public long Now { get { return clock.ElapsedMilliseconds; } }
        public bool Registered { get; private set; }

        public TouchpadReader()
        {
            CreateHandle(new CreateParams { Caption = "231TouchGestureInput" });
            var d = new[] { new Native.RAWINPUTDEVICE { UsagePage = PAGE_DIGI, Usage = 5, Flags = 0x100 | 0x2000, Target = Handle } };
            Registered = Native.RegisterRawInputDevices(d, 1, (uint)Marshal.SizeOf(typeof(Native.RAWINPUTDEVICE)));
        }

        /// 정밀 터치패드가 연결되어 있는지
        public static bool HasTouchpad()
        {
            uint n = 0, sz = (uint)Marshal.SizeOf(typeof(Native.RAWINPUTDEVICELIST));
            Native.GetRawInputDeviceList(null, ref n, sz);
            if (n == 0) return false;
            var list = new Native.RAWINPUTDEVICELIST[n];
            uint got = Native.GetRawInputDeviceList(list, ref n, sz);
            if (got == uint.MaxValue) return false;
            IntPtr buf = Marshal.AllocHGlobal(64);
            try
            {
                for (int i = 0; i < got; i++)
                {
                    if (list[i].Type != 2) continue;
                    uint s = 32; Marshal.WriteInt32(buf, 32);
                    if (Native.GetRawInputDeviceInfoW(list[i].Device, 0x2000000b, buf, ref s) == uint.MaxValue) continue;
                    // RID_DEVICE_INFO: size,type, hid{vendor,product,version,usagePage,usage}
                    if ((ushort)Marshal.ReadInt16(buf, 20) == PAGE_DIGI && (ushort)Marshal.ReadInt16(buf, 22) == 5) return true;
                }
            }
            finally { Marshal.FreeHGlobal(buf); }
            return false;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x00FF) { try { OnInput(m.LParam); } catch (Exception e) { Debug.WriteLine(e); } }
            else if (m.Msg == 0x00FE)
            {
                Device d;
                if (devs.TryGetValue(m.LParam, out d)) { if (d != null) Marshal.FreeHGlobal(d.Pre); devs.Remove(m.LParam); }
                if (DevicesChanged != null) DevicesChanged();
            }
            base.WndProc(ref m);
        }

        void OnInput(IntPtr h)
        {
            uint hdr = (uint)(8 + 2 * IntPtr.Size), size = 0;
            Native.GetRawInputData(h, 0x10000003, IntPtr.Zero, ref size, hdr);
            if (size == 0) return;
            IntPtr buf = Marshal.AllocHGlobal((int)size);
            try
            {
                if (Native.GetRawInputData(h, 0x10000003, buf, ref size, hdr) == uint.MaxValue) return;
                if (Marshal.ReadInt32(buf) != 2) return;
                IntPtr dev = Marshal.ReadIntPtr(buf, 8);
                Device d;
                if (!devs.TryGetValue(dev, out d)) devs[dev] = d = Open(dev);
                if (d == null) return;
                int len = Marshal.ReadInt32(buf, (int)hdr), cnt = Marshal.ReadInt32(buf, (int)hdr + 4);
                for (int i = 0; i < cnt; i++)
                {
                    if ((long)hdr + 8 + (long)len * (i + 1) > size) break;
                    var rep = new byte[len];
                    Marshal.Copy(new IntPtr(buf.ToInt64() + hdr + 8 + (long)i * len), rep, 0, len);
                    Report(d, rep);
                }
            }
            finally { Marshal.FreeHGlobal(buf); }
        }

        static ushort U16(byte[] b, int o) { return BitConverter.ToUInt16(b, o); }

        Device Open(IntPtr dev)
        {
            uint size = 0;
            Native.GetRawInputDeviceInfoW(dev, 0x20000005, IntPtr.Zero, ref size);
            if (size == 0) return null;
            var d = new Device { Pre = Marshal.AllocHGlobal((int)size) };
            var caps = new byte[64];
            if (Native.GetRawInputDeviceInfoW(dev, 0x20000005, d.Pre, ref size) == uint.MaxValue ||
                Native.HidP_GetCaps(d.Pre, caps) != Native.HIDP_STATUS_SUCCESS) { Marshal.FreeHGlobal(d.Pre); return null; }

            ushort nv = U16(caps, 48), nb = U16(caps, 46);
            var vb = new byte[Math.Max(1, (int)nv) * 72]; var bb = new byte[Math.Max(1, (int)nb) * 72];
            if (nv > 0) Native.HidP_GetValueCaps(0, vb, ref nv, d.Pre);
            if (nb > 0) Native.HidP_GetButtonCaps(0, bb, ref nb, d.Pre);

            var map = new SortedDictionary<ushort, Slot>(); var ids = new HashSet<ushort>();
            for (int i = 0; i < nv; i++)
            {
                int o = i * 72;
                ushort page = U16(vb, o), link = U16(vb, o + 6), usage = U16(vb, o + 56);
                if (page == PAGE_DIGI && usage == 0x54) d.CountLink = link;
                if (page == PAGE_DIGI && usage == 0x51) ids.Add(link);
                if (page != PAGE_GEN || (usage != 0x30 && usage != 0x31)) continue;
                Slot s; if (!map.TryGetValue(link, out s)) map[link] = s = new Slot { Link = link };
                double lo = BitConverter.ToInt32(vb, o + 40), hi = BitConverter.ToInt32(vb, o + 44);
                double mm = Millimetres(BitConverter.ToInt32(vb, o + 32), BitConverter.ToUInt32(vb, o + 36),
                    BitConverter.ToInt32(vb, o + 48), BitConverter.ToInt32(vb, o + 52));
                if (usage == 0x30) { s.XMin = lo; s.XMax = hi; if (mm > 0) d.W = mm; }
                else { s.YMin = lo; s.YMax = hi; if (mm > 0) d.H = mm; }
            }
            for (int i = 0; i < nb; i++)
            {
                int o = i * 72; if (U16(bb, o) != PAGE_DIGI) continue;
                ushort a = U16(bb, o + 56), z = bb[o + 12] != 0 ? U16(bb, o + 58) : a;
                Slot s; if (a <= 0x47 && z >= 0x47 && map.TryGetValue(U16(bb, o + 6), out s)) s.HasConf = true;
            }
            foreach (var s in map.Values) if (ids.Contains(s.Link) && s.XMax > s.XMin && s.YMax > s.YMin) d.Slots.Add(s);
            if (d.Slots.Count == 0) { Marshal.FreeHGlobal(d.Pre); return null; }
            if (d.W < 30 || d.W > 400 || d.H < 20 || d.H > 300) { d.W = 105; d.H = 65; } // 크기를 알려주지 않는 패드
            PadW = d.W; PadH = d.H;
            return d;
        }

        public static double Millimetres(int exp, uint units, int lo, int hi)
        {
            double unit = units == 0x11 ? 10 : units == 0x13 ? 25.4 : 0;
            if (unit == 0 || hi <= lo) return 0;
            int e = exp & 0xF; if (e > 7) e -= 16;
            return (hi - lo) * Math.Pow(10, e) * unit;
        }

        readonly ushort[] usages = new ushort[32];
        void Report(Device d, byte[] rep)
        {
            uint v, len = (uint)rep.Length;
            if (Native.HidP_GetUsageValue(0, PAGE_DIGI, d.CountLink, 0x54, out v, d.Pre, rep, len) != Native.HIDP_STATUS_SUCCESS) return;
            int count = (int)v;
            var list = new List<Contact>();
            foreach (var s in d.Slots)
            {
                uint id, x, y, n = (uint)usages.Length;
                if (Native.HidP_GetUsageValue(0, PAGE_DIGI, s.Link, 0x51, out id, d.Pre, rep, len) != Native.HIDP_STATUS_SUCCESS) continue;
                if (Native.HidP_GetUsageValue(0, PAGE_GEN, s.Link, 0x30, out x, d.Pre, rep, len) != Native.HIDP_STATUS_SUCCESS) continue;
                if (Native.HidP_GetUsageValue(0, PAGE_GEN, s.Link, 0x31, out y, d.Pre, rep, len) != Native.HIDP_STATUS_SUCCESS) continue;
                bool tip = false, conf = !s.HasConf;
                if (Native.HidP_GetUsages(0, PAGE_DIGI, s.Link, usages, ref n, d.Pre, rep, len) == Native.HIDP_STATUS_SUCCESS)
                    for (int i = 0; i < n; i++) { if (usages[i] == 0x42) tip = true; if (usages[i] == 0x47) conf = true; }
                list.Add(new Contact { Id = (int)id, Tip = tip, Confident = conf,
                    X = (x - s.XMin) / (s.XMax - s.XMin) * d.W, Y = (y - s.YMin) / (s.YMax - s.YMin) * d.H });
            }
            if (list.Count == 0) return;
            var f = d.Asm.Add(count, list);
            if (f != null && Frame != null) Frame(f, Now);
        }

        public void Dispose()
        {
            var d = new[] { new Native.RAWINPUTDEVICE { UsagePage = PAGE_DIGI, Usage = 5, Flags = 1, Target = IntPtr.Zero } };
            Native.RegisterRawInputDevices(d, 1, (uint)Marshal.SizeOf(typeof(Native.RAWINPUTDEVICE)));
            foreach (var x in devs.Values) if (x != null) Marshal.FreeHGlobal(x.Pre);
            devs.Clear();
            DestroyHandle();
        }
    }
}
