using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace WirelessCharge
{
    public sealed class BtDevice
    {
        public string ContainerId = "";
        public string Name = "";
        public DeviceKind Kind = DeviceKind.Other;
        public int Percent = -1;
        public bool HasBattery;
        public bool Connected;
    }

    /// <summary>
    /// Bluetooth-устройства из PnP: Windows сам хранит уровень заряда (HFP / GATT Battery Service)
    /// в свойстве DEVPKEY_Bluetooth_Battery. Здесь же собираются подключённые BT-девайсы без уровня.
    /// </summary>
    public static class BluetoothScanner
    {
        sealed class Found
        {
            public int Percent;
            public string Name = "";
            public bool Connected = true;
        }

        public static string ContainerKey(Guid g)
        {
            return g.ToString("B").ToLowerInvariant();
        }

        public static List<BtDevice> Scan(List<HidDeviceInfo> hid)
        {
            List<BtDevice> result = new List<BtDevice>();
            IntPtr set = Native.SetupDiGetClassDevsW(IntPtr.Zero, IntPtr.Zero, IntPtr.Zero,
                Native.DIGCF_ALLCLASSES | Native.DIGCF_PRESENT);
            if (set.ToInt64() == -1 || set == IntPtr.Zero) return result;

            Dictionary<string, string> containerName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, uint> containerCod = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, string> containerCat = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, bool> containerConn = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, Found> battery = new Dictionary<string, Found>(StringComparer.OrdinalIgnoreCase);

            try
            {
                int ddSize = Marshal.SizeOf(typeof(SP_DEVINFO_DATA));
                IntPtr instBuf = Marshal.AllocHGlobal(1024);
                try
                {
                    for (uint index = 0; ; index++)
                    {
                        SP_DEVINFO_DATA dd = new SP_DEVINFO_DATA();
                        dd.cbSize = (uint)ddSize;
                        if (!Native.SetupDiEnumDeviceInfo(set, index, ref dd)) break;

                        for (int z = 0; z < 1024; z++) Marshal.WriteByte(instBuf, z, 0);
                        uint need;
                        if (!Native.SetupDiGetDeviceInstanceIdW(set, ref dd, instBuf, 512, out need)) continue;
                        string inst = Marshal.PtrToStringUni(instBuf) ?? "";
                        if (inst.Length == 0) continue;

                        bool isBt = inst.StartsWith("BTHENUM\\", StringComparison.OrdinalIgnoreCase) ||
                                    inst.StartsWith("BTHLE\\", StringComparison.OrdinalIgnoreCase) ||
                                    inst.StartsWith("BTHLEDEVICE\\", StringComparison.OrdinalIgnoreCase);
                        if (!isBt) continue;

                        Guid container;
                        string cid = "";
                        if (Native.GuidProp(set, ref dd, Native.DevContainerId, out container) && container != Guid.Empty)
                            cid = ContainerKey(container);
                        if (cid.Length == 0) cid = inst.ToLowerInvariant();

                        string name = Native.StringProp(set, ref dd, Native.DevFriendlyName);
                        if (string.IsNullOrEmpty(name)) name = Native.StringProp(set, ref dd, Native.DevDeviceDesc);
                        name = Clean(name);

                        bool isMain = inst.StartsWith("BTHENUM\\DEV_", StringComparison.OrdinalIgnoreCase) ||
                                      inst.StartsWith("BTHLE\\DEV_", StringComparison.OrdinalIgnoreCase);
                        if (isMain)
                        {
                            if (name.Length > 0) containerName[cid] = name;
                            uint cod;
                            if (Native.UIntProp(set, ref dd, Native.DevClassOfDevice, out cod)) containerCod[cid] = cod;
                            string cat = FirstCat(Native.StringProp(set, ref dd, Native.DevContainerCategory));
                            if (cat.Length > 0) containerCat[cid] = cat;
                            bool conn;
                            if (Native.BoolProp(set, ref dd, Native.DevIsConnected, out conn))
                            {
                                bool prev = false;
                                containerConn.TryGetValue(cid, out prev);
                                containerConn[cid] = prev || conn;
                            }
                        }

                        byte pct;
                        if (!Native.ByteProp(set, ref dd, Native.DevBtBattery, out pct)) continue;
                        if (pct > 100) continue;
                        uint st, prob;
                        if (Native.CM_Get_DevNode_Status(out st, out prob, dd.DevInst, 0) == Native.CR_SUCCESS &&
                            (st & Native.DN_HAS_PROBLEM) != 0) continue;

                        bool nodeConn = true;
                        bool tmpConn;
                        if (Native.BoolProp(set, ref dd, Native.DevIsConnected, out tmpConn)) nodeConn = tmpConn;

                        Found prevFound;
                        if (battery.TryGetValue(cid, out prevFound) && prevFound.Connected && !nodeConn) continue;
                        Found f = new Found();
                        f.Percent = pct;
                        f.Name = DeviceClassifier.StripServiceSuffix(name);
                        f.Connected = nodeConn;
                        battery[cid] = f;
                    }
                }
                finally { Marshal.FreeHGlobal(instBuf); }
            }
            catch { }
            finally { Native.SetupDiDestroyDeviceInfoList(set); }

            // HID-коллекции на Bluetooth-линке: их VID/PID и страницы уточняют тип (LE-клавиатуры без COD).
            Dictionary<string, ushort> hidVid = new Dictionary<string, ushort>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, ushort> hidPid = new Dictionary<string, ushort>(StringComparer.OrdinalIgnoreCase);
            if (hid != null)
            {
                for (int i = 0; i < hid.Count; i++)
                {
                    HidDeviceInfo h = hid[i];
                    if (string.IsNullOrEmpty(h.ContainerId)) continue;
                    if (!hidVid.ContainsKey(h.ContainerId)) { hidVid[h.ContainerId] = h.Vid; hidPid[h.ContainerId] = h.Pid; }
                }
            }

            HashSet<string> known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, Found> kv in battery)
            {
                Found f = kv.Value;
                BtDevice d = BuildDevice(kv.Key, f.Percent, true, containerName, containerCod, containerCat,
                    containerConn, f.Name, f.Connected, hid, hidVid, hidPid);
                result.Add(d);
                known.Add(kv.Key);
            }

            // Подключённые BT-устройства известного типа, для которых Windows не дала уровень.
            foreach (KeyValuePair<string, bool> kv in containerConn)
            {
                if (known.Contains(kv.Key) || !kv.Value) continue;
                BtDevice d = BuildDevice(kv.Key, -1, false, containerName, containerCod, containerCat,
                    containerConn, "", true, hid, hidVid, hidPid);
                if (d.Kind != DeviceKind.Other && !string.IsNullOrEmpty(d.Name)) result.Add(d);
            }

            return result;
        }

        static BtDevice BuildDevice(string cid, int pct, bool hasBattery,
            Dictionary<string, string> containerName, Dictionary<string, uint> containerCod,
            Dictionary<string, string> containerCat, Dictionary<string, bool> containerConn,
            string batteryName, bool batteryConn,
            List<HidDeviceInfo> hid, Dictionary<string, ushort> hidVid, Dictionary<string, ushort> hidPid)
        {
            BtDevice d = new BtDevice();
            d.ContainerId = cid;
            d.Percent = pct;
            d.HasBattery = hasBattery;

            string name;
            if (!containerName.TryGetValue(cid, out name) || string.IsNullOrEmpty(name)) name = batteryName;
            if (string.IsNullOrEmpty(name)) name = "Bluetooth device";
            name = DeviceClassifier.StripServiceSuffix(name);
            string lower = name.ToLowerInvariant();
            if (lower == "major iv" || lower == "marshall major iv" || lower == "major 4" || lower == "marshall major 4")
                name = "Marshall Major IV";
            d.Name = name;

            bool conn;
            if (containerConn.TryGetValue(cid, out conn)) d.Connected = conn;
            else d.Connected = batteryConn;
            if (hasBattery)
            {
                // Для батарейных устройств главный узел важнее флага сервисного узла (A2DP vs HFP).
                if (containerConn.ContainsKey(cid)) d.Connected = containerConn[cid];
                else d.Connected = batteryConn;
            }

            DeviceKind kind = DeviceKind.Other;
            uint cod;
            if (containerCod.TryGetValue(cid, out cod)) kind = DeviceClassifier.KindFromClassOfDevice(cod);
            if (kind == DeviceKind.Other)
            {
                string cat;
                if (containerCat.TryGetValue(cid, out cat)) kind = DeviceClassifier.KindFromCategory(cat);
            }
            ushort hvid = 0, hpid = 0;
            bool hasHidId = hidVid.TryGetValue(cid, out hvid) && hidPid.TryGetValue(cid, out hpid);
            if (kind == DeviceKind.Other && hasHidId) kind = DeviceClassifier.KindFromBleIds(hvid, hpid);
            if (kind == DeviceKind.Other && hasHidId) kind = DeviceClassifier.KindFromCollections(hid, hvid, hpid);
            if (kind == DeviceKind.Mouse && hasHidId)
            {
                DeviceKind strong = DeviceClassifier.KindFromCollections(hid, hvid, hpid);
                // Если коллекции говорят "клавиатура" (две клавиатурные коллекции), не показываем как мышь.
                if (strong == DeviceKind.Keyboard) kind = strong;
            }
            if (kind == DeviceKind.Other) kind = TextUtil.GuessKind(name);
            else if (kind == DeviceKind.Mouse && TextUtil.GuessKind(name) == DeviceKind.Touchpad) kind = DeviceKind.Touchpad;
            d.Kind = kind;
            return d;
        }

        static string FirstCat(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            int zero = s.IndexOf('\0');
            if (zero >= 0) s = s.Substring(0, zero);
            return s.Trim();
        }

        static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            int zero = s.IndexOf('\0');
            if (zero >= 0) s = s.Substring(0, zero);
            return s.Trim();
        }
    }
}
