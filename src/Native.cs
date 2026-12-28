using Microsoft.Win32.SafeHandles;
using System;
using System.Runtime.InteropServices;
using System.Text;

namespace WirelessBattery
{
    static class Native
    {
        [StructLayout(LayoutKind.Sequential)] public struct DevInfo { public int Size; public Guid Class; public int Inst; public IntPtr Reserved; }
        [StructLayout(LayoutKind.Sequential)] public struct IfaceData { public int Size; public Guid Class; public int Flags; public IntPtr Reserved; }
        [StructLayout(LayoutKind.Sequential)] public struct PropKey { public Guid Fmt; public int Pid; public PropKey(string g, int p) { Fmt = new Guid(g); Pid = p; } }
        [StructLayout(LayoutKind.Sequential)] public struct HidAttr { public int Size; public ushort Vid, Pid, Ver; }
        [StructLayout(LayoutKind.Sequential)] public struct HidCaps
        {
            public ushort Usage, UsagePage, InLen, OutLen, FeatureLen;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 27)] public ushort[] Rest;
        }
        [StructLayout(LayoutKind.Sequential)] public struct XBattery { public byte Type, Level; }

        const string S = "setupapi.dll", H = "hid.dll";
        [DllImport(S, CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "SetupDiGetClassDevsW")] public static extern IntPtr GetClassDevs(IntPtr cls, string enumerator, IntPtr hwnd, int flags);
        [DllImport(S, CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "SetupDiGetClassDevsW")] public static extern IntPtr GetClassDevs(ref Guid cls, string enumerator, IntPtr hwnd, int flags);
        [DllImport(S, EntryPoint = "SetupDiEnumDeviceInfo")] public static extern bool EnumDeviceInfo(IntPtr set, int i, ref DevInfo d);
        [DllImport(S, EntryPoint = "SetupDiEnumDeviceInterfaces")] public static extern bool EnumInterfaces(IntPtr set, IntPtr dev, ref Guid cls, int i, ref IfaceData d);
        [DllImport(S, CharSet = CharSet.Unicode, EntryPoint = "SetupDiGetDeviceInterfaceDetailW")] public static extern bool InterfaceDetail(IntPtr set, ref IfaceData d, IntPtr buf, int size, out int need, IntPtr dev);
        [DllImport(S, CharSet = CharSet.Unicode, EntryPoint = "SetupDiGetDeviceInstanceIdW")] public static extern bool InstanceId(IntPtr set, ref DevInfo d, StringBuilder id, int size, out int need);
        [DllImport(S, EntryPoint = "SetupDiGetDevicePropertyW")] public static extern bool GetProperty(IntPtr set, ref DevInfo d, ref PropKey key, out int type, byte[] buf, int size, out int need, int flags);
        [DllImport(S, EntryPoint = "SetupDiDestroyDeviceInfoList")] public static extern bool Destroy(IntPtr set);
        [DllImport(H)] public static extern void HidD_GetHidGuid(out Guid g);
        [DllImport(H)] public static extern bool HidD_GetAttributes(SafeFileHandle h, ref HidAttr a);
        [DllImport(H)] public static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr p);
        [DllImport(H)] public static extern bool HidD_FreePreparsedData(IntPtr p);
        [DllImport(H)] public static extern bool HidD_GetProductString(SafeFileHandle h, byte[] buf, int size);
        [DllImport(H)] public static extern bool HidD_SetFeature(SafeFileHandle h, byte[] buf, int size);
        [DllImport(H)] public static extern bool HidD_GetFeature(SafeFileHandle h, byte[] buf, int size);
        [DllImport(H)] public static extern bool HidD_GetInputReport(SafeFileHandle h, byte[] buf, int size);
        [DllImport(H)] public static extern int HidP_GetSpecificValueCaps(int type, ushort page, ushort link, ushort usage, byte[] caps, ref ushort count, IntPtr p);
        [DllImport(H)] public static extern int HidP_GetUsageValue(int type, ushort page, ushort link, ushort usage, out uint value, IntPtr p, byte[] report, int size);
        [DllImport(H)] public static extern int HidP_GetCaps(IntPtr p, out HidCaps c);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "CreateFileW")] public static extern SafeFileHandle CreateFile(string path, uint access, int share, IntPtr sec, int mode, int flags, IntPtr t);
        [DllImport("xinput1_4.dll")] public static extern int XInputGetBatteryInformation(int user, byte devType, out XBattery b);
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
    }
}
