using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace WirelessCharge
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct DEVPROPKEY
    {
        public Guid fmtid;
        public uint pid;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct SP_DEVINFO_DATA
    {
        public uint cbSize;
        public Guid ClassGuid;
        public uint DevInst;
        public IntPtr Reserved;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct SP_DEVICE_INTERFACE_DATA
    {
        public uint cbSize;
        public Guid InterfaceClassGuid;
        public uint Flags;
        public IntPtr Reserved;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct HIDD_ATTRIBUTES
    {
        public uint Size;
        public ushort VendorID;
        public ushort ProductID;
        public ushort VersionNumber;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct HIDP_CAPS
    {
        public ushort Usage;
        public ushort UsagePage;
        public ushort InputReportByteLength;
        public ushort OutputReportByteLength;
        public ushort FeatureReportByteLength;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)]
        public ushort[] Reserved;
        public ushort NumberLinkCollectionNodes;
        public ushort NumberInputButtonCaps;
        public ushort NumberInputValueCaps;
        public ushort NumberInputDataIndices;
        public ushort NumberOutputButtonCaps;
        public ushort NumberOutputValueCaps;
        public ushort NumberOutputDataIndices;
        public ushort NumberFeatureButtonCaps;
        public ushort NumberFeatureValueCaps;
        public ushort NumberFeatureDataIndices;
    }

    // 72-byte native HIDP_VALUE_CAPS; the trailing union is stored as eight 16-bit fields
    // (NotRange.Usage is the first one, Range.UsageMin is the first one).
    [StructLayout(LayoutKind.Sequential)]
    internal struct HIDP_VALUE_CAPS
    {
        public ushort UsagePage;
        public byte ReportID;
        public byte IsAlias;
        public ushort BitField;
        public ushort LinkCollection;
        public ushort LinkUsage;
        public ushort LinkUsagePage;
        public byte IsRange;
        public byte IsStringRange;
        public byte IsDesignatorRange;
        public byte IsAbsolute;
        public byte HasNull;
        public byte Reserved;
        public ushort BitSize;
        public ushort ReportCount;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 5)]
        public ushort[] Reserved2;
        public uint UnitsExp;
        public uint Units;
        public int LogicalMin;
        public int LogicalMax;
        public int PhysicalMin;
        public int PhysicalMax;
        public ushort Union0;
        public ushort Union1;
        public ushort Union2;
        public ushort Union3;
        public ushort Union4;
        public ushort Union5;
        public ushort Union6;
        public ushort Union7;
    }

    internal static class Native
    {
        public const int INVALID_HANDLE_VALUE = -1;
        public const uint GENERIC_READ = 0x80000000;
        public const uint GENERIC_WRITE = 0x40000000;
        public const uint FILE_SHARE_READ = 1;
        public const uint FILE_SHARE_WRITE = 2;
        public const uint OPEN_EXISTING = 3;
        public const uint FILE_FLAG_OVERLAPPED = 0x40000000;
        public const uint DIGCF_PRESENT = 0x2;
        public const uint DIGCF_DEVICEINTERFACE = 0x10;
        public const uint DIGCF_ALLCLASSES = 0x4;
        public const int ERROR_IO_PENDING = 997;
        public const int ERROR_NO_MORE_ITEMS = 259;
        public const int ERROR_INSUFFICIENT_BUFFER = 122;
        public const uint WAIT_OBJECT_0 = 0;
        public const uint HIDP_STATUS_SUCCESS = 0x00110000;
        public const uint HIDP_STATUS_BUFFER_TOO_SMALL = 0xC0110005;
        public const uint DN_HAS_PROBLEM = 0x00000400;
        public const int CR_SUCCESS = 0;
        public const uint DEVPROP_TYPE_STRING = 0x00000012;
        public const uint DEVPROP_TYPE_STRING_LIST = 0x00002012;
        public const uint DEVPROP_TYPE_BYTE = 0x00000003;
        public const uint DEVPROP_TYPE_BOOLEAN = 0x00000011;
        public const uint DEVPROP_TYPE_UINT32 = 0x00000007;
        public const uint DEVPROP_TYPE_GUID = 0x0000000D;

        public const int HidP_Input = 0;
        public const int HidP_Output = 1;
        public const int HidP_Feature = 2;

        public static readonly Guid GuidDevInterfaceHid = new Guid("4d1e55b2-f16f-11cf-88cb-001111000030");

        public static readonly DEVPROPKEY DevFriendlyName = Key("a45c254e-df1c-4efd-8020-67d146a850e0", 14);
        public static readonly DEVPROPKEY DevDeviceDesc = Key("a45c254e-df1c-4efd-8020-67d146a850e0", 2);
        public static readonly DEVPROPKEY DevContainerId = Key("8c7ed206-3f8a-4827-b3ab-ae9e1faefc6c", 2);
        public static readonly DEVPROPKEY DevBusReportedDesc = Key("540b947e-8b40-45bc-a8a2-6a0b894cbda2", 4);
        public static readonly DEVPROPKEY DevBtBattery = Key("104ea319-6ee2-4701-bd47-8ddbf425bbe5", 2);
        public static readonly DEVPROPKEY DevIsConnected = Key("83da6326-97a6-4088-9453-a1923f573b29", 15);
        public static readonly DEVPROPKEY DevClassOfDevice = Key("2bd67d8b-8beb-48d5-87e0-6cda3428040a", 10);
        public static readonly DEVPROPKEY DevContainerCategory = Key("78c34fc8-104a-4aca-9ea4-524d52996e57", 90);

        static DEVPROPKEY Key(string guid, uint pid)
        {
            DEVPROPKEY k = new DEVPROPKEY();
            k.fmtid = new Guid(guid);
            k.pid = pid;
            return k;
        }

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr SetupDiGetClassDevsW(ref Guid ClassGuid, IntPtr Enumerator, IntPtr hwndParent, uint Flags);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr SetupDiGetClassDevsW(IntPtr ClassGuid, IntPtr Enumerator, IntPtr hwndParent, uint Flags);

        [DllImport("setupapi.dll", SetLastError = true)]
        public static extern bool SetupDiDestroyDeviceInfoList(IntPtr DeviceInfoSet);

        [DllImport("setupapi.dll", SetLastError = true)]
        public static extern bool SetupDiEnumDeviceInterfaces(IntPtr DeviceInfoSet, IntPtr DeviceInfoData,
            ref Guid InterfaceClassGuid, uint MemberIndex, ref SP_DEVICE_INTERFACE_DATA DeviceInterfaceData);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool SetupDiGetDeviceInterfaceDetailW(IntPtr DeviceInfoSet, ref SP_DEVICE_INTERFACE_DATA DeviceInterfaceData,
            IntPtr DeviceInterfaceDetailData, uint DeviceInterfaceDetailDataSize, out uint RequiredSize, ref SP_DEVINFO_DATA DeviceInfoData);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool SetupDiGetDeviceInterfaceDetailW(IntPtr DeviceInfoSet, ref SP_DEVICE_INTERFACE_DATA DeviceInterfaceData,
            IntPtr DeviceInterfaceDetailData, uint DeviceInterfaceDetailDataSize, out uint RequiredSize, IntPtr DeviceInfoData);

        [DllImport("setupapi.dll", SetLastError = true)]
        public static extern bool SetupDiEnumDeviceInfo(IntPtr DeviceInfoSet, uint MemberIndex, ref SP_DEVINFO_DATA DeviceInfoData);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool SetupDiGetDeviceInstanceIdW(IntPtr DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData,
            IntPtr DeviceInstanceId, uint DeviceInstanceIdSize, out uint RequiredSize);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool SetupDiGetDevicePropertyW(IntPtr DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData,
            ref DEVPROPKEY PropertyKey, out uint PropertyType, IntPtr PropertyBuffer, uint PropertyBufferSize,
            out uint RequiredSize, uint Flags);

        [DllImport("cfgmgr32.dll")]
        public static extern int CM_Get_DevNode_Status(out uint Status, out uint ProblemNumber, uint DevInst, uint Flags);

        [DllImport("hid.dll")]
        public static extern void HidD_GetHidGuid(out Guid HidGuid);

        [DllImport("hid.dll", SetLastError = true)]
        public static extern bool HidD_GetAttributes(IntPtr HidDeviceObject, ref HIDD_ATTRIBUTES Attributes);

        [DllImport("hid.dll", SetLastError = true)]
        public static extern bool HidD_GetPreparsedData(IntPtr HidDeviceObject, out IntPtr PreparsedData);

        [DllImport("hid.dll", SetLastError = true)]
        public static extern bool HidD_FreePreparsedData(IntPtr PreparsedData);

        [DllImport("hid.dll")]
        public static extern uint HidP_GetCaps(IntPtr PreparsedData, ref HIDP_CAPS Capabilities);

        [DllImport("hid.dll")]
        public static extern uint HidP_GetValueCaps(int ReportType, IntPtr ValueCaps, ref ushort ValueCapsLength, IntPtr PreparsedData);

        [DllImport("hid.dll")]
        public static extern uint HidP_GetUsages(int ReportType, ushort UsagePage, ushort LinkCollection, ushort[] UsageList,
            ref uint UsageLength, IntPtr PreparsedData, byte[] Report, uint ReportLength);

        [DllImport("hid.dll")]
        public static extern uint HidP_GetUsageValue(int ReportType, ushort UsagePage, ushort LinkCollection, ushort Usage,
            out uint UsageValue, IntPtr PreparsedData, byte[] Report, uint ReportLength);

        [DllImport("hid.dll")]
        public static extern uint HidP_MaxUsageListLength(int ReportType, ushort UsagePage, IntPtr PreparsedData);

        [DllImport("hid.dll")]
        public static extern uint HidP_InitializeReportForID(int ReportType, byte ReportID, IntPtr PreparsedData, IntPtr Report, uint ReportLength);

        [DllImport("hid.dll", SetLastError = true)]
        public static extern bool HidD_GetFeature(IntPtr HidDeviceObject, IntPtr ReportBuffer, uint ReportBufferLength);

        [DllImport("hid.dll", SetLastError = true)]
        public static extern bool HidD_SetFeature(IntPtr HidDeviceObject, byte[] ReportBuffer, uint ReportBufferLength);

        [DllImport("hid.dll", SetLastError = true)]
        public static extern bool HidD_GetInputReport(IntPtr HidDeviceObject, IntPtr ReportBuffer, uint ReportBufferLength);

        [DllImport("hid.dll", SetLastError = true)]
        public static extern bool HidD_SetOutputReport(IntPtr HidDeviceObject, byte[] ReportBuffer, uint ReportBufferLength);

        [DllImport("hid.dll", SetLastError = true)]
        public static extern bool HidD_FlushQueue(IntPtr HidDeviceObject);

        [DllImport("hid.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool HidD_GetProductString(IntPtr HidDeviceObject, IntPtr Buffer, uint BufferLength);

        [DllImport("hid.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool HidD_GetManufacturerString(IntPtr HidDeviceObject, IntPtr Buffer, uint BufferLength);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr CreateFileW(string FileName, uint DesiredAccess, uint ShareMode, IntPtr SecurityAttributes,
            uint CreationDisposition, uint FlagsAndAttributes, IntPtr TemplateFile);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool CloseHandle(IntPtr hObject);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool ReadFile(IntPtr hFile, IntPtr lpBuffer, uint nNumberOfBytesToRead, IntPtr lpNumberOfBytesRead, IntPtr lpOverlapped);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool WriteFile(IntPtr hFile, IntPtr lpBuffer, uint nNumberOfBytesToWrite, IntPtr lpNumberOfBytesWritten, IntPtr lpOverlapped);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool GetOverlappedResult(IntPtr hFile, IntPtr lpOverlapped, out uint lpNumberOfBytesTransferred, bool bWait);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool CancelIoEx(IntPtr hFile, IntPtr lpOverlapped);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern uint WaitForSingleObject(IntPtr hHandle, uint dwMilliseconds);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr CreateEventW(IntPtr lpEventAttributes, bool bManualReset, bool bInitialState, string lpName);

        [DllImport("kernel32.dll")]
        public static extern uint GetTickCount();

        [DllImport("user32.dll")]
        public static extern bool DestroyIcon(IntPtr hIcon);

        public static string StringProp(IntPtr set, ref SP_DEVINFO_DATA dd, DEVPROPKEY key)
        {
            IntPtr buf = Marshal.AllocHGlobal(1024);
            try
            {
                uint type, need;
                if (SetupDiGetDevicePropertyW(set, ref dd, ref key, out type, buf, 1024, out need, 0) &&
                    (type == DEVPROP_TYPE_STRING || type == DEVPROP_TYPE_STRING_LIST))
                    return Marshal.PtrToStringUni(buf) ?? "";
            }
            catch { }
            finally { Marshal.FreeHGlobal(buf); }
            return "";
        }

        public static bool ByteProp(IntPtr set, ref SP_DEVINFO_DATA dd, DEVPROPKEY key, out byte value)
        {
            value = 0;
            IntPtr buf = Marshal.AllocHGlobal(8);
            try
            {
                uint type, need;
                if (SetupDiGetDevicePropertyW(set, ref dd, ref key, out type, buf, 8, out need, 0) &&
                    type == DEVPROP_TYPE_BYTE)
                {
                    value = Marshal.ReadByte(buf);
                    return true;
                }
            }
            catch { }
            finally { Marshal.FreeHGlobal(buf); }
            return false;
        }

        public static bool BoolProp(IntPtr set, ref SP_DEVINFO_DATA dd, DEVPROPKEY key, out bool value)
        {
            value = false;
            IntPtr buf = Marshal.AllocHGlobal(8);
            try
            {
                uint type, need;
                if (SetupDiGetDevicePropertyW(set, ref dd, ref key, out type, buf, 8, out need, 0) &&
                    type == DEVPROP_TYPE_BOOLEAN)
                {
                    value = Marshal.ReadByte(buf) != 0;
                    return true;
                }
            }
            catch { }
            finally { Marshal.FreeHGlobal(buf); }
            return false;
        }

        public static bool UIntProp(IntPtr set, ref SP_DEVINFO_DATA dd, DEVPROPKEY key, out uint value)
        {
            value = 0;
            IntPtr buf = Marshal.AllocHGlobal(8);
            try
            {
                uint type, need;
                if (SetupDiGetDevicePropertyW(set, ref dd, ref key, out type, buf, 8, out need, 0) &&
                    type == DEVPROP_TYPE_UINT32)
                {
                    value = (uint)Marshal.ReadInt32(buf);
                    return true;
                }
            }
            catch { }
            finally { Marshal.FreeHGlobal(buf); }
            return false;
        }

        public static bool GuidProp(IntPtr set, ref SP_DEVINFO_DATA dd, DEVPROPKEY key, out Guid value)
        {
            value = Guid.Empty;
            IntPtr buf = Marshal.AllocHGlobal(16);
            try
            {
                uint type, need;
                if (SetupDiGetDevicePropertyW(set, ref dd, ref key, out type, buf, 16, out need, 0) &&
                    type == DEVPROP_TYPE_GUID)
                {
                    byte[] bytes = new byte[16];
                    Marshal.Copy(buf, bytes, 0, 16);
                    value = new Guid(bytes);
                    return true;
                }
            }
            catch { }
            finally { Marshal.FreeHGlobal(buf); }
            return false;
        }
    }

    /// <summary>Синхронная/асинхронная обёртка над HID-коллекцией (аналог hidapi + HidD_* API).</summary>
    internal sealed class HidIo : IDisposable
    {
        IntPtr _h = new IntPtr(Native.INVALID_HANDLE_VALUE);
        bool _overlapped;
        IntPtr _pp;
        public int InputLen, OutputLen, FeatureLen;
        public HIDP_CAPS Caps;
        public IntPtr RawHandle { get { return _h; } }
        public bool IsOverlapped { get { return _overlapped; } }
        public bool IsOpen { get { return _h.ToInt64() != Native.INVALID_HANDLE_VALUE; } }

        public static HidIo Open(string path, bool featureOnly)
        {
            uint access = featureOnly ? 0u : (Native.GENERIC_READ | Native.GENERIC_WRITE);
            uint flags = featureOnly ? 0u : Native.FILE_FLAG_OVERLAPPED;
            IntPtr h = Native.CreateFileW(path, access, Native.FILE_SHARE_READ | Native.FILE_SHARE_WRITE,
                IntPtr.Zero, Native.OPEN_EXISTING, flags, IntPtr.Zero);
            bool ov = !featureOnly;
            if (h.ToInt64() == Native.INVALID_HANDLE_VALUE && !featureOnly)
            {
                // Некоторые устройства не дают открыть себя на запись — пробуем только чтение.
                h = Native.CreateFileW(path, Native.GENERIC_READ, Native.FILE_SHARE_READ | Native.FILE_SHARE_WRITE,
                    IntPtr.Zero, Native.OPEN_EXISTING, Native.FILE_FLAG_OVERLAPPED, IntPtr.Zero);
                if (h.ToInt64() != Native.INVALID_HANDLE_VALUE) { ov = true; }
            }
            if (h.ToInt64() == Native.INVALID_HANDLE_VALUE && !featureOnly)
            {
                h = Native.CreateFileW(path, 0, Native.FILE_SHARE_READ | Native.FILE_SHARE_WRITE,
                    IntPtr.Zero, Native.OPEN_EXISTING, 0, IntPtr.Zero);
                if (h.ToInt64() != Native.INVALID_HANDLE_VALUE) { ov = false; }
            }
            if (h.ToInt64() == Native.INVALID_HANDLE_VALUE) return null;

            HidIo io = new HidIo();
            io._h = h;
            io._overlapped = ov;
            if (!Native.HidD_GetPreparsedData(h, out io._pp))
            {
                io.Dispose();
                return null;
            }
            HIDP_CAPS caps = new HIDP_CAPS();
            caps.Reserved = new ushort[17];
            if (Native.HidP_GetCaps(io._pp, ref caps) != Native.HIDP_STATUS_SUCCESS)
            {
                io.Dispose();
                return null;
            }
            io.Caps = caps;
            io.InputLen = caps.InputReportByteLength;
            io.OutputLen = caps.OutputReportByteLength;
            io.FeatureLen = caps.FeatureReportByteLength;
            return io;
        }

        /// <summary>Список HIDP_VALUE_CAPS для входных или feature-отчётов (тип 0 = Input, 2 = Feature).</summary>
        public HIDP_VALUE_CAPS[] GetValueCaps(int reportType)
        {
            if (_pp == IntPtr.Zero) return new HIDP_VALUE_CAPS[0];
            ushort n = 0;
            uint res = Native.HidP_GetValueCaps(reportType, IntPtr.Zero, ref n, _pp);
            if (n == 0) return new HIDP_VALUE_CAPS[0];
            int size = Marshal.SizeOf(typeof(HIDP_VALUE_CAPS));
            IntPtr buf = Marshal.AllocHGlobal(size * n);
            try
            {
                ushort got = n;
                res = Native.HidP_GetValueCaps(reportType, buf, ref got, _pp);
                if (res != Native.HIDP_STATUS_SUCCESS) return new HIDP_VALUE_CAPS[0];
                HIDP_VALUE_CAPS[] result = new HIDP_VALUE_CAPS[got];
                for (int i = 0; i < got; i++)
                    result[i] = (HIDP_VALUE_CAPS)Marshal.PtrToStructure(new IntPtr(buf.ToInt64() + (long)i * size), typeof(HIDP_VALUE_CAPS));
                return result;
            }
            finally { Marshal.FreeHGlobal(buf); }
        }

        public bool TryGetUsageValue(int reportType, ushort usagePage, ushort linkCollection, ushort usage, byte[] report, out uint value)
        {
            value = 0;
            if (_pp == IntPtr.Zero || report == null) return false;
            return Native.HidP_GetUsageValue(reportType, usagePage, linkCollection, usage, out value, _pp, report, (uint)report.Length) == Native.HIDP_STATUS_SUCCESS;
        }

        public bool TryGetUsages(int reportType, ushort usagePage, byte[] report, out ushort[] usages)
        {
            usages = null;
            if (_pp == IntPtr.Zero || report == null) return false;
            uint max = Native.HidP_MaxUsageListLength(reportType, usagePage, _pp);
            if (max == 0) return false;
            ushort[] list = new ushort[max];
            uint count = max;
            if (Native.HidP_GetUsages(reportType, usagePage, 0, list, ref count, _pp, report, (uint)report.Length) != Native.HIDP_STATUS_SUCCESS)
                return false;
            usages = new ushort[count];
            Array.Copy(list, usages, (int)count);
            return true;
        }

        public void Dispose()
        {
            if (_pp != IntPtr.Zero) { Native.HidD_FreePreparsedData(_pp); _pp = IntPtr.Zero; }
            if (_h.ToInt64() != Native.INVALID_HANDLE_VALUE) { Native.CloseHandle(_h); _h = new IntPtr(Native.INVALID_HANDLE_VALUE); }
        }

        static IntPtr AllocOverlapped(IntPtr ev)
        {
            int size = IntPtr.Size == 8 ? 32 : 20;
            IntPtr ov = Marshal.AllocHGlobal(size);
            for (int i = 0; i < size; i++) Marshal.WriteByte(ov, i, 0);
            Marshal.WriteIntPtr(ov, IntPtr.Size == 8 ? 24 : 16, ev);
            return ov;
        }

        public void Flush()
        {
            if (IsOpen) Native.HidD_FlushQueue(_h);
        }

        /// <summary>Запись выходного отчёта (data[0] — report id), дополняется до OutputReportByteLength.</summary>
        public bool Write(byte[] data, int timeoutMs)
        {
            if (!IsOpen || !_overlapped || OutputLen <= 0 || data == null || data.Length == 0) return false;
            int len = OutputLen;
            IntPtr buf = Marshal.AllocHGlobal(len);
            IntPtr ev = Native.CreateEventW(IntPtr.Zero, true, false, null);
            IntPtr ov = IntPtr.Zero;
            bool done = false;
            try
            {
                for (int i = 0; i < len; i++) Marshal.WriteByte(buf, i, 0);
                int copy = Math.Min(len, data.Length);
                Marshal.Copy(data, 0, buf, copy);
                ov = AllocOverlapped(ev);
                bool ok = Native.WriteFile(_h, buf, (uint)len, IntPtr.Zero, ov);
                if (!ok)
                {
                    int err = Marshal.GetLastWin32Error();
                    if (err != Native.ERROR_IO_PENDING) return false;
                }
                if (Native.WaitForSingleObject(ev, (uint)Math.Max(1, timeoutMs)) == Native.WAIT_OBJECT_0)
                {
                    uint n;
                    done = Native.GetOverlappedResult(_h, ov, out n, false);
                }
                else
                {
                    Native.CancelIoEx(_h, ov);
                    uint n;
                    Native.GetOverlappedResult(_h, ov, out n, true);
                    done = false;
                }
            }
            finally
            {
                if (ov != IntPtr.Zero) Marshal.FreeHGlobal(ov);
                if (ev != IntPtr.Zero) Native.CloseHandle(ev);
                Marshal.FreeHGlobal(buf);
            }
            return done;
        }

        public bool Write(byte[] data) { return Write(data, 500); }

        /// <summary>Чтение входного отчёта. Возвращает длину или -1; ведущий нулевой report id отбрасывается.</summary>
        public int Read(int timeoutMs, out byte[] data)
        {
            data = null;
            if (!IsOpen || !_overlapped || InputLen <= 0) return -1;
            int len = InputLen;
            IntPtr buf = Marshal.AllocHGlobal(len);
            IntPtr ev = Native.CreateEventW(IntPtr.Zero, true, false, null);
            IntPtr ov = IntPtr.Zero;
            try
            {
                ov = AllocOverlapped(ev);
                bool ok = Native.ReadFile(_h, buf, (uint)len, IntPtr.Zero, ov);
                if (!ok)
                {
                    int err = Marshal.GetLastWin32Error();
                    if (err != Native.ERROR_IO_PENDING) return -1;
                }
                uint got = 0;
                bool complete = false;
                if (Native.WaitForSingleObject(ev, (uint)Math.Max(0, timeoutMs)) == Native.WAIT_OBJECT_0)
                {
                    complete = Native.GetOverlappedResult(_h, ov, out got, false);
                }
                else
                {
                    Native.CancelIoEx(_h, ov);
                    complete = Native.GetOverlappedResult(_h, ov, out got, true);
                }
                if (!complete || got == 0) return -1;
                byte[] tmp = new byte[got];
                Marshal.Copy(buf, tmp, 0, (int)got);
                int off = (tmp[0] == 0 && tmp.Length > 1) ? 1 : 0;
                data = new byte[tmp.Length - off];
                Array.Copy(tmp, off, data, 0, data.Length);
                return data.Length;
            }
            finally
            {
                if (ov != IntPtr.Zero) Marshal.FreeHGlobal(ov);
                if (ev != IntPtr.Zero) Native.CloseHandle(ev);
                Marshal.FreeHGlobal(buf);
            }
        }

        /// <summary>HidD_SetOutputReport + уже поставленное на чтение ожидание (нужно некоторым протоколам).</summary>
        public int SetOutputAndRead(byte[] data, out byte[] reply, int timeoutMs)
        {
            reply = null;
            if (!IsOpen || !_overlapped || InputLen <= 0 || OutputLen <= 0 || data == null || data.Length == 0) return -1;
            byte[] outBuf = new byte[OutputLen];
            Array.Copy(data, outBuf, Math.Min(OutputLen, data.Length));
            int len = InputLen;
            IntPtr buf = Marshal.AllocHGlobal(len);
            IntPtr ev = Native.CreateEventW(IntPtr.Zero, true, false, null);
            IntPtr ov = IntPtr.Zero;
            try
            {
                ov = AllocOverlapped(ev);
                bool started = Native.ReadFile(_h, buf, (uint)len, IntPtr.Zero, ov);
                if (!started && Marshal.GetLastWin32Error() != Native.ERROR_IO_PENDING) return -1;
                bool sent = Native.HidD_SetOutputReport(_h, outBuf, (uint)OutputLen);
                uint got = 0;
                bool complete = false;
                if (sent && Native.WaitForSingleObject(ev, (uint)Math.Max(0, timeoutMs)) == Native.WAIT_OBJECT_0)
                {
                    complete = Native.GetOverlappedResult(_h, ov, out got, false);
                }
                else
                {
                    Native.CancelIoEx(_h, ov);
                    complete = Native.GetOverlappedResult(_h, ov, out got, true);
                }
                if (!sent || !complete || got == 0) return -1;
                byte[] tmp = new byte[got];
                Marshal.Copy(buf, tmp, 0, (int)got);
                int off = (tmp[0] == 0 && tmp.Length > 1) ? 1 : 0;
                reply = new byte[tmp.Length - off];
                Array.Copy(tmp, off, reply, 0, reply.Length);
                return reply.Length;
            }
            finally
            {
                if (ov != IntPtr.Zero) Marshal.FreeHGlobal(ov);
                if (ev != IntPtr.Zero) Native.CloseHandle(ev);
                Marshal.FreeHGlobal(buf);
            }
        }

        public bool SetFeature(byte[] data, int lengthOverride)
        {
            if (!IsOpen || data == null) return false;
            int len = lengthOverride > 0 ? lengthOverride : Math.Max(FeatureLen, data.Length);
            if (len <= 0) return false;
            byte[] buf = new byte[len];
            Array.Copy(data, buf, Math.Min(len, data.Length));
            return Native.HidD_SetFeature(_h, buf, (uint)len);
        }

        public bool SetFeature(byte[] data) { return SetFeature(data, 0); }

        public bool GetFeature(byte reportId, int lengthOverride, out byte[] data)
        {
            data = null;
            if (!IsOpen) return false;
            int len = lengthOverride > 0 ? lengthOverride : FeatureLen;
            if (len <= 0) return false;
            IntPtr buf = Marshal.AllocHGlobal(len);
            try
            {
                for (int i = 0; i < len; i++) Marshal.WriteByte(buf, i, 0);
                Marshal.WriteByte(buf, 0, reportId);
                if (!Native.HidD_GetFeature(_h, buf, (uint)len)) return false;
                data = new byte[len];
                Marshal.Copy(buf, data, 0, len);
                return true;
            }
            finally { Marshal.FreeHGlobal(buf); }
        }

        public bool GetFeature(byte reportId, out byte[] data) { return GetFeature(reportId, 0, out data); }

        public bool GetInputReport(byte reportId, int lengthOverride, out byte[] data)
        {
            data = null;
            if (!IsOpen) return false;
            int len = lengthOverride > 0 ? lengthOverride : InputLen;
            if (len <= 0) return false;
            IntPtr buf = Marshal.AllocHGlobal(len);
            try
            {
                for (int i = 0; i < len; i++) Marshal.WriteByte(buf, i, 0);
                Marshal.WriteByte(buf, 0, reportId);
                if (!Native.HidD_GetInputReport(_h, buf, (uint)len)) return false;
                data = new byte[len];
                Marshal.Copy(buf, data, 0, len);
                return true;
            }
            finally { Marshal.FreeHGlobal(buf); }
        }

        public bool GetInputReport(byte reportId, out byte[] data) { return GetInputReport(reportId, 0, out data); }

        public bool HasInputOutputReport(byte reportId)
        {
            if (!IsOpen || _pp == IntPtr.Zero || InputLen <= 0 || OutputLen <= 0) return false;
            int len = Math.Max(InputLen, OutputLen);
            IntPtr buf = Marshal.AllocHGlobal(len);
            try
            {
                for (int i = 0; i < len; i++) Marshal.WriteByte(buf, i, 0);
                uint a = Native.HidP_InitializeReportForID(Native.HidP_Input, reportId, _pp, buf, (uint)InputLen);
                uint b = Native.HidP_InitializeReportForID(Native.HidP_Output, reportId, _pp, buf, (uint)OutputLen);
                return a == Native.HIDP_STATUS_SUCCESS && b == Native.HIDP_STATUS_SUCCESS;
            }
            finally { Marshal.FreeHGlobal(buf); }
        }
    }
}
