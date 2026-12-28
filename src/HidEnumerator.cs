using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace WirelessCharge
{
    public sealed class HidDeviceInfo
    {
        public string Path = "";
        public string Product = "";
        public string Manufacturer = "";
        public string FriendlyName = "";
        public string ContainerId = "";
        public string GroupKey = "";
        public string InstanceId = "";
        public ushort Vid;
        public ushort Pid;
        public ushort Version;
        public ushort UsagePage;
        public ushort Usage;
        public int InputLen;
        public int OutputLen;
        public int FeatureLen;
        public int NumInputValueCaps;
        public int NumFeatureValueCaps;
        public int InterfaceNumber;
        public bool BluetoothHid;

        public bool IsVendorPage { get { return UsagePage >= 0xFF00; } }
        public string IdLabel { get { return TextUtil.IdLabel(Vid, Pid); } }
    }

    public static class HidEnumerator
    {
        public static bool IsBluetoothHidPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            string p = path.ToLowerInvariant();
            return p.Contains("{00001124-0000-1000-8000-00805f9b34fb}") || p.Contains("{00001812-0000-1000-8000-00805f9b34fb}");
        }

        public static string MakeBluetoothKey(string path)
        {
            return "";
        }

        public static List<HidDeviceInfo> Enumerate()
        {
            List<HidDeviceInfo> list = new List<HidDeviceInfo>();
            Guid hidGuid;
            Native.HidD_GetHidGuid(out hidGuid);
            IntPtr set = Native.SetupDiGetClassDevsW(ref hidGuid, IntPtr.Zero, IntPtr.Zero,
                Native.DIGCF_PRESENT | Native.DIGCF_DEVICEINTERFACE);
            if (set.ToInt64() == -1 || set == IntPtr.Zero) return list;
            try
            {
                int ifaceSize = Marshal.SizeOf(typeof(SP_DEVICE_INTERFACE_DATA));
                int devInfoSize = Marshal.SizeOf(typeof(SP_DEVINFO_DATA));
                for (uint index = 0; ; index++)
                {
                    SP_DEVICE_INTERFACE_DATA ifd = new SP_DEVICE_INTERFACE_DATA();
                    ifd.cbSize = (uint)ifaceSize;
                    if (!Native.SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref hidGuid, index, ref ifd))
                        break;

                    SP_DEVINFO_DATA dd = new SP_DEVINFO_DATA();
                    dd.cbSize = (uint)devInfoSize;
                    uint need = 0;
                    Native.SetupDiGetDeviceInterfaceDetailW(set, ref ifd, IntPtr.Zero, 0, out need, ref dd);
                    if (need < 8 || need > 65536) continue;
                    IntPtr detail = Marshal.AllocHGlobal((int)need);
                    try
                    {
                        for (int i = 0; i < (int)need; i++) Marshal.WriteByte(detail, i, 0);
                        Marshal.WriteInt32(detail, IntPtr.Size == 8 ? 8 : 6);
                        dd.cbSize = (uint)devInfoSize;
                        uint got;
                        if (!Native.SetupDiGetDeviceInterfaceDetailW(set, ref ifd, detail, need, out got, ref dd))
                            continue;
                        // Путь начинается сразу после 4-байтового cbSize (структура упакована без выравнивания и на x64).
                        string path = Marshal.PtrToStringUni(new IntPtr(detail.ToInt64() + 4));
                        if (string.IsNullOrEmpty(path)) continue;

                        HidDeviceInfo info = ReadInterface(path, set, dd);
                        if (info != null) list.Add(info);
                    }
                    finally { Marshal.FreeHGlobal(detail); }
                }
            }
            finally { Native.SetupDiDestroyDeviceInfoList(set); }
            return list;
        }

        static HidDeviceInfo ReadInterface(string path, IntPtr set, SP_DEVINFO_DATA dd)
        {
            HidDeviceInfo info = new HidDeviceInfo();
            info.Path = path;
            info.BluetoothHid = IsBluetoothHidPath(path);
            info.InterfaceNumber = ParseInterfaceNumber(path);

            // Идентификатор контейнера — надёжный способ собрать все HID-коллекции одного физического устройства.
            Guid container;
            if (Native.GuidProp(set, ref dd, Native.DevContainerId, out container) && container != Guid.Empty)
            {
                info.ContainerId = container.ToString("B").ToLowerInvariant();
                info.GroupKey = info.ContainerId;
            }

            info.InstanceId = InstanceId(set, ref dd);
            info.FriendlyName = CleanString(Native.StringProp(set, ref dd, Native.DevFriendlyName));
            string desc = CleanString(Native.StringProp(set, ref dd, Native.DevDeviceDesc));
            string busDesc = CleanString(Native.StringProp(set, ref dd, Native.DevBusReportedDesc));

            HidIo io = HidIo.Open(path, true);
            if (io == null) io = HidIo.Open(path, false);
            if (io == null)
            {
                // Некоторые интерфейсы недоступны даже для чтения — в таком случае устройство пропускаем:
                // без caps невозможно понять, что это за коллекция.
                return null;
            }
            try
            {
                ushort vid, pid;
                if (ParseVidPid(path, out vid, out pid))
                {
                    info.Vid = vid;
                    info.Pid = pid;
                }
                info.UsagePage = io.Caps.UsagePage;
                info.Usage = io.Caps.Usage;
                info.InputLen = io.InputLen;
                info.OutputLen = io.OutputLen;
                info.FeatureLen = io.FeatureLen;
                info.NumInputValueCaps = io.Caps.NumberInputValueCaps;
                info.NumFeatureValueCaps = io.Caps.NumberFeatureValueCaps;

                HIDD_ATTRIBUTES attr = new HIDD_ATTRIBUTES();
                attr.Size = (uint)Marshal.SizeOf(typeof(HIDD_ATTRIBUTES));
                IntPtr h = io.RawHandle;
                if (h != IntPtr.Zero && h.ToInt64() != -1)
                {
                    if (Native.HidD_GetAttributes(h, ref attr))
                    {
                        info.Vid = attr.VendorID;
                        info.Pid = attr.ProductID;
                        info.Version = attr.VersionNumber;
                    }
                    string product = ReadUsbString(h, true);
                    if (product.Length > 0) info.Product = product;
                    string manuf = ReadUsbString(h, false);
                    if (manuf.Length > 0) info.Manufacturer = manuf;
                }
            }
            finally { io.Dispose(); }

            if (string.IsNullOrEmpty(info.Product)) info.Product = info.FriendlyName;
            if (string.IsNullOrEmpty(info.Product)) info.Product = busDesc;
            if (string.IsNullOrEmpty(info.Product)) info.Product = desc;

            if (string.IsNullOrEmpty(info.GroupKey))
                info.GroupKey = "fallback:" + TextUtil.IdLabel(info.Vid, info.Pid);
            return info;
        }

        static string ReadUsbString(IntPtr handle, bool product)
        {
            IntPtr buf = Marshal.AllocHGlobal(512);
            try
            {
                for (int i = 0; i < 512; i++) Marshal.WriteByte(buf, i, 0);
                bool ok = product ? Native.HidD_GetProductString(handle, buf, 512)
                                  : Native.HidD_GetManufacturerString(handle, buf, 512);
                if (!ok) return "";
                string s = Marshal.PtrToStringUni(buf);
                return CleanString(s);
            }
            finally { Marshal.FreeHGlobal(buf); }
        }

        static string InstanceId(IntPtr set, ref SP_DEVINFO_DATA dd)
        {
            IntPtr buf = Marshal.AllocHGlobal(1024);
            try
            {
                uint need;
                if (Native.SetupDiGetDeviceInstanceIdW(set, ref dd, buf, 512, out need))
                    return CleanString(Marshal.PtrToStringUni(buf));
            }
            catch { }
            finally { Marshal.FreeHGlobal(buf); }
            return "";
        }

        static string CleanString(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            int zero = s.IndexOf('\0');
            if (zero >= 0) s = s.Substring(0, zero);
            return s.Trim();
        }

        static int ParseInterfaceNumber(string path)
        {
            string p = path.ToLowerInvariant();
            int i = p.IndexOf("&mi_");
            if (i < 0) return 0;
            if (i + 7 > p.Length) return 0;
            int value;
            if (int.TryParse(p.Substring(i + 4, 2), System.Globalization.NumberStyles.HexNumber,
                System.Globalization.CultureInfo.InvariantCulture, out value)) return value;
            return 0;
        }

        static bool ParseVidPid(string path, out ushort vid, out ushort pid)
        {
            vid = 0; pid = 0;
            string p = path.ToLowerInvariant();
            int v = p.IndexOf("vid_");
            int d = p.IndexOf("pid_", v < 0 ? 0 : v);
            if (v < 0 || d < 0 || v + 8 > p.Length || d + 8 > p.Length) return false;
            return ushort.TryParse(p.Substring(v + 4, 4), System.Globalization.NumberStyles.HexNumber,
                       System.Globalization.CultureInfo.InvariantCulture, out vid) &&
                   ushort.TryParse(p.Substring(d + 4, 4), System.Globalization.NumberStyles.HexNumber,
                       System.Globalization.CultureInfo.InvariantCulture, out pid);
        }
    }
}
