using Microsoft.Win32.SafeHandles;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace WirelessBattery
{
    /// <summary>Что видит сама Windows: нужно для отчёта и строк «нет данных». Заряд читает engine.</summary>
    static class Pnp
    {
        static Native.PropKey connected = new Native.PropKey("83DA6326-97A6-4088-9453-A1923F573B29", 15);
        static Native.PropKey container = new Native.PropKey("8C7ED206-3F8A-4827-B3AB-AE9E1FAEFC6C", 2);
        static Native.PropKey friendly = new Native.PropKey("A45C254E-DF1C-4EFD-8020-67D146A850E0", 14);

        static byte[] Prop(IntPtr set, ref Native.DevInfo d, ref Native.PropKey k)
        {
            var buf = new byte[1024]; int type, need;
            return Native.GetProperty(set, ref d, ref k, out type, buf, buf.Length, out need, 0) && need > 0 ? buf.Take(need).ToArray() : null;
        }

        public static List<PnpNode> Nodes()
        {
            var res = new List<PnpNode>();
            var set = Native.GetClassDevs(IntPtr.Zero, null, IntPtr.Zero, 0x2 | 0x4); // подключённые, все классы
            if (set == new IntPtr(-1)) throw new IOException("SetupAPI: " + Marshal.GetLastWin32Error());
            try
            {
                var d = new Native.DevInfo { Size = Marshal.SizeOf(typeof(Native.DevInfo)) };
                for (int i = 0; Native.EnumDeviceInfo(set, i, ref d); i++)
                {
                    var id = new StringBuilder(512); int need;
                    if (!Native.InstanceId(set, ref d, id, id.Capacity, out need)) continue;
                    if (!id.ToString().StartsWith("BTH", StringComparison.OrdinalIgnoreCase)) continue;
                    var c = Prop(set, ref d, ref connected); var g = Prop(set, ref d, ref container); var n = Prop(set, ref d, ref friendly);
                    res.Add(new PnpNode
                    {
                        Id = id.ToString(),
                        Connected = c == null ? (bool?)null : c[0] != 0,
                        Container = g != null && g.Length == 16 ? new Guid(g) : Guid.Empty,
                        Name = n == null ? null : Encoding.Unicode.GetString(n).TrimEnd('\0')
                    });
                }
            }
            finally { Native.Destroy(set); }
            return res;
        }
    }

    sealed class HidDev { public string Path, Product; public int Vid, Pid, UsagePage, Usage, OutLen, InLen, FeatureLen;
        public string Hw { get { return Vid.ToString("X4") + ":" + Pid.ToString("X4"); } }
        public bool IsBluetooth { get { return Path.IndexOf("{0000", StringComparison.OrdinalIgnoreCase) >= 0; } }
    }

    static class Hid
    {
        public static SafeFileHandle Open(string path, uint access, int flags) { return Native.CreateFile(path, access, 3, IntPtr.Zero, 3, flags, IntPtr.Zero); }

        public static List<HidDev> All()
        {
            var res = new List<HidDev>();
            Guid g; Native.HidD_GetHidGuid(out g);
            var set = Native.GetClassDevs(ref g, null, IntPtr.Zero, 0x2 | 0x10);
            if (set == new IntPtr(-1)) throw new IOException("HID: " + Marshal.GetLastWin32Error());
            try
            {
                var d = new Native.IfaceData { Size = Marshal.SizeOf(typeof(Native.IfaceData)) };
                for (int i = 0; Native.EnumInterfaces(set, IntPtr.Zero, ref g, i, ref d); i++)
                {
                    int need; Native.InterfaceDetail(set, ref d, IntPtr.Zero, 0, out need, IntPtr.Zero);
                    if (need <= 0) continue;
                    var buf = Marshal.AllocHGlobal(need); string path;
                    try
                    {
                        Marshal.WriteInt32(buf, IntPtr.Size == 8 ? 8 : 6);
                        if (!Native.InterfaceDetail(set, ref d, buf, need, out need, IntPtr.Zero)) continue;
                        path = Marshal.PtrToStringUni(buf + 4);
                    }
                    finally { Marshal.FreeHGlobal(buf); }
                    var dev = Describe(path);
                    if (dev != null) res.Add(dev);
                }
            }
            finally { Native.Destroy(set); }
            return res;
        }

        static HidDev Describe(string path)
        {
            using (var h = Open(path, 0, 0))
            {
                if (h.IsInvalid) return null;
                var a = new Native.HidAttr { Size = Marshal.SizeOf(typeof(Native.HidAttr)) };
                IntPtr p;
                if (!Native.HidD_GetAttributes(h, ref a) || !Native.HidD_GetPreparsedData(h, out p)) return null;
                Native.HidCaps c; Native.HidP_GetCaps(p, out c); Native.HidD_FreePreparsedData(p);
                var name = new byte[254];
                var ok = Native.HidD_GetProductString(h, name, name.Length);
                return new HidDev { Path = path, Vid = a.Vid, Pid = a.Pid, UsagePage = c.UsagePage, Usage = c.Usage, OutLen = c.OutLen, InLen = c.InLen, FeatureLen = c.FeatureLen,
                    Product = ok ? Encoding.Unicode.GetString(name).Split('\0')[0].Trim() : "" };
            }
        }
    }
}
