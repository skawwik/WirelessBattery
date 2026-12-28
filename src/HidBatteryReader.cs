using System;

namespace WirelessCharge
{
    public sealed class GenericBatteryResult
    {
        public bool HasValue;
        public int Percent = -1;
        public bool Charging;
        public bool Full;
    }

    /// <summary>
    /// Универсальное чтение батареи из стандартных HID-страниц:
    /// Generic Device Controls (0x06) usage 0x20 и Battery System (0x85) usage 0x65,
    /// плюс признаки зарядки страницы 0x85 (0x44/0x45/0x46/0xD0).
    /// </summary>
    public static class HidBatteryReader
    {
        public static int ScaleHidBattery(ushort vid, uint val, int logicalMin, int logicalMax)
        {
            // Apple (USB 05AC / Bluetooth SIG 004C) объявляет диапазон 0..255, но шлёт проценты 0..100.
            if ((vid == 0x05AC || vid == 0x004C) && val <= 100) return (int)val;
            if (logicalMax > logicalMin)
            {
                long scaled = ((long)val - logicalMin) * 100L / ((long)logicalMax - logicalMin);
                if (scaled < 0) scaled = 0;
                if (scaled > 100) scaled = 100;
                return (int)scaled;
            }
            if (val <= 100) return (int)val;
            return -1;
        }

        /// <summary>0% без признака зарядки — это почти всегда незаполненное поле, а не пустая батарея.</summary>
        public static int GenericLevel(int percent, bool charging)
        {
            if (percent < 0 || percent > 100) return -1;
            if (percent == 0 && !charging) return -1;
            return percent;
        }

        static bool IsBatteryUsage(ushort page, ushort usage)
        {
            return (page == 0x0006 && usage == 0x0020) || (page == 0x0085 && usage == 0x0065);
        }

        public static bool CanRead(HidDeviceInfo info)
        {
            if (info == null) return false;
            if (info.UsagePage == 0x0084 || info.UsagePage == 0x0085) return false;
            return info.InputLen > 0 || info.FeatureLen > 0;
        }

        public static GenericBatteryResult Read(HidDeviceInfo info)
        {
            GenericBatteryResult res = new GenericBatteryResult();
            if (!CanRead(info)) return res;
            using (HidIo d = HidIo.Open(info.Path, true))
            {
                if (d == null) return res;
                int[] types = new int[] { Native.HidP_Feature, Native.HidP_Input };
                for (int ti = 0; ti < types.Length; ti++)
                {
                    int type = types[ti];
                    int len = type == Native.HidP_Feature ? d.FeatureLen : d.InputLen;
                    if (len <= 0) continue;
                    HIDP_VALUE_CAPS[] caps = d.GetValueCaps(type);
                    for (int i = 0; i < caps.Length; i++)
                    {
                        HIDP_VALUE_CAPS v = caps[i];
                        ushort usage;
                        if (!FindBatteryUsageInCap(v, out usage)) continue;
                        byte[] buf;
                        bool got = type == Native.HidP_Feature
                            ? d.GetFeature(v.ReportID, len, out buf)
                            : d.GetInputReport(v.ReportID, len, out buf);
                        if (!got || buf == null) continue;
                        uint val;
                        if (!d.TryGetUsageValue(type, v.UsagePage, v.LinkCollection, usage, buf, out val)) continue;
                        int pct = ScaleHidBattery(info.Vid, val, v.LogicalMin, v.LogicalMax);
                        if (pct < 0) continue;
                        bool charging = false, full = false;
                        // Apple BT-клавиатуры/мыши выставляют Fully Charged (0x46) даже при работе от батареи.
                        if (info.Vid != 0x004C) ReadCharge(type, d, buf, ref charging, ref full);
                        int level = GenericLevel(pct, charging);
                        if (level < 0) continue;
                        res.HasValue = true;
                        res.Percent = level;
                        res.Charging = charging;
                        res.Full = full;
                        return res;
                    }
                }
            }
            return res;
        }

        static bool FindBatteryUsageInCap(HIDP_VALUE_CAPS v, out ushort usage)
        {
            usage = 0;
            if (!IsBatteryPage(v.UsagePage)) return false;
            if (v.IsRange != 0)
            {
                for (int u = v.Union0; u <= v.Union1; u++)
                {
                    if (IsBatteryUsage(v.UsagePage, (ushort)u)) { usage = (ushort)u; return true; }
                }
                return false;
            }
            if (IsBatteryUsage(v.UsagePage, v.Union0)) { usage = v.Union0; return true; }
            return false;
        }

        static bool IsBatteryPage(ushort page)
        {
            return page == 0x0006 || page == 0x0085;
        }

        static bool IsChargeUsage(ushort u)
        {
            return u == 0x0044 || u == 0x0045 || u == 0x0046 || u == 0x00D0;
        }

        static bool CapContainsChargeUsage(HIDP_VALUE_CAPS v, out ushort usage)
        {
            usage = 0;
            if (!IsBatteryPage(v.UsagePage)) return false;
            if (v.IsRange != 0)
            {
                for (int u = v.Union0; u <= v.Union1; u++)
                    if (IsChargeUsage((ushort)u)) { usage = (ushort)u; return true; }
                return false;
            }
            if (IsChargeUsage(v.Union0)) { usage = v.Union0; return true; }
            return false;
        }

        static void ReadCharge(int type, HidIo d, byte[] report, ref bool charging, ref bool full)
        {
            bool ac = false, discharging = false;
            ushort[] usages;
            if (d.TryGetUsages(type, 0x0085, report, out usages) && usages != null)
            {
                for (int i = 0; i < usages.Length; i++)
                {
                    ushort u = usages[i];
                    if (u == 0x0044) charging = true;
                    else if (u == 0x0045) discharging = true;
                    else if (u == 0x0046) full = true;
                    else if (u == 0x00D0) ac = true;
                }
            }
            HIDP_VALUE_CAPS[] caps = d.GetValueCaps(type);
            for (int i = 0; i < caps.Length; i++)
            {
                HIDP_VALUE_CAPS v = caps[i];
                ushort u;
                if (!CapContainsChargeUsage(v, out u)) continue;
                uint val;
                if (!d.TryGetUsageValue(type, v.UsagePage, v.LinkCollection, u, report, out val) || val == 0) continue;
                if (u == 0x0044) charging = true;
                else if (u == 0x0045) discharging = true;
                else if (u == 0x0046) full = true;
                else if (u == 0x00D0) ac = true;
            }
            charging = charging || full || (ac && !discharging);
        }
    }
}
