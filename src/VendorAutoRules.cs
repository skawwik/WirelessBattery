using System;
using System.Collections.Generic;

namespace WirelessCharge
{
    /// <summary>Правила безопасного автоопределения протоколов (по раскладке коллекций и VID/PID).</summary>
    public static class VendorAutoRules
    {
        static bool IsOneOf(ushort v, params ushort[] list)
        {
            for (int i = 0; i < list.Length; i++) if (list[i] == v) return true;
            return false;
        }

        public static bool NeverProbe(ushort vid, ushort pid)
        {
            // PlayStation / Xbox / Nintendo: их HID-коллекции нельзя опрашивать vendor-командами.
            if (vid == 0x054C || vid == 0x045E || vid == 0x057E) return true;
            if (vid == 0x0ECB && pid == 0x20D9) return true;
            if (vid == 0x03F0 && pid == 0x0D93) return true;
            if (vid == 0x3554 && (pid == 0xFA09 || pid == 0xFB40)) return true;
            if (vid == 0x1915 && pid == 0xAC0B) return true;
            return false;
        }

        public static bool IsBootloaderName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            string n = name.ToLowerInvariant();
            if (n.Contains("bootloader") || n.Contains("boot loader") || n.Contains(" dfu") || n.Contains("dfu ") ||
                n.Contains("firmware") || n.Contains("upgrade") || n.Contains("updater")) return true;
            if (n.Contains("boot")) return true;
            if (HasWord(n, "dfu") || HasWord(n, "isp") || HasWord(n, "ota")) return true;
            return false;
        }

        static bool HasWord(string lower, string word)
        {
            int pos = 0;
            while (true)
            {
                int i = lower.IndexOf(word, pos, StringComparison.Ordinal);
                if (i < 0) return false;
                bool leftOk = i == 0 || !IsWordChar(lower[i - 1]);
                int end = i + word.Length;
                bool rightOk = end >= lower.Length || !IsWordChar(lower[end]);
                if (leftOk && rightOk) return true;
                pos = i + 1;
            }
        }

        static bool IsWordChar(char c)
        {
            return char.IsLetterOrDigit(c);
        }

        public static bool BlkSkipsOther(ushort vid, ushort pid)
        {
            if (vid == 0x36F9) return true;
            if (vid == 0x10D6 && (pid == 0x4801 || pid == 0x4802 || pid == 0x0016 || pid == 0xB011)) return true;
            return false;
        }

        public static bool EvisionSkipsOther(ushort vid, ushort pid)
        {
            if (vid == 0x046A || vid == 0x38EE) return true;
            if (vid == 0x320F && (pid == 0x22A0 || pid == 0x22BA)) return true;
            return false;
        }

        public static bool RaceSkipsVendor(ushort vid)
        {
            return vid == 0x413C || vid == 0x03F0 || vid == 0x0951;
        }

        /// <summary>Разрешено ли семейству автоматически пробовать устройство данного производителя.</summary>
        public static bool AllowsAuto(string family, ushort vid, ushort pid)
        {
            if (NeverProbe(vid, pid)) return false;
            switch (family)
            {
                case VendorReaders.Compx:
                case VendorReaders.Semico:
                case VendorReaders.SemicoMouse:
                    return !NotCompx.Contains(vid, pid);
                case VendorReaders.Evision:
                case VendorReaders.EvisionMouse:
                    return !EvisionSkipsOther(vid, pid);
                case VendorReaders.Blk:
                    return !BlkSkipsOther(vid, pid);
                case VendorReaders.Race:
                    return !RaceSkipsVendor(vid);
                default:
                    return true;
            }
        }

        /// <summary>
        /// Семейства, которые имеет смысл пробовать для группы: раскладка должна совпадать
        /// и производитель не должен быть исключён. Возвращает в порядке приоритета.
        /// </summary>
        public static List<string> CandidateFamilies(List<HidDeviceInfo> cols, ushort vid, ushort pid)
        {
            List<string> list = new List<string>();
            if (NeverProbe(vid, pid)) return list;
            for (int i = 0; i < VendorReaders.AutoOrder.Length; i++)
            {
                string fam = VendorReaders.AutoOrder[i];
                if (!AllowsAuto(fam, vid, pid)) continue;
                for (int c = 0; c < cols.Count; c++)
                {
                    if (VendorReaders.Matches(fam, cols[c])) { list.Add(fam); break; }
                }
            }
            return list;
        }

        public static HidDeviceInfo FindCollection(string family, List<HidDeviceInfo> cols)
        {
            for (int i = 0; i < cols.Count; i++)
                if (VendorReaders.Matches(family, cols[i])) return cols[i];
            return null;
        }
    }
}
