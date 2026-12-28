using System;
using System.Collections.Generic;

namespace WirelessCharge
{
    /// <summary>Определение типа устройства по коллекциям HID, классу Bluetooth и имени.</summary>
    public static class DeviceClassifier
    {
        public static DeviceKind KindFromClassOfDevice(uint cod)
        {
            uint major = (cod >> 8) & 0x1F;
            uint minor = (cod >> 2) & 0x3F;
            if (major == 0x02) return DeviceKind.Other; // телефон: не наша категория
            if (major == 0x04) return DeviceKind.Headset;
            if (major == 0x05)
            {
                if ((minor & 0x0F) == 0x01 || (minor & 0x0F) == 0x02) return DeviceKind.Gamepad;
                if ((minor >> 4) == 1) return DeviceKind.Keyboard;
                if ((minor >> 4) == 2) return DeviceKind.Mouse;
            }
            return DeviceKind.Other;
        }

        public static DeviceKind KindFromCategory(string c)
        {
            if (string.IsNullOrEmpty(c)) return DeviceKind.Other;
            if (c == "Communication.Phone" || c.StartsWith("Communication.Phone.", StringComparison.Ordinal)) return DeviceKind.Other;
            if (c == "Input.Keyboard") return DeviceKind.Keyboard;
            if (c == "Input.Touchpad" || c.StartsWith("Input.Digitizer.Touchpad", StringComparison.Ordinal)) return DeviceKind.Touchpad;
            if (c == "Input.Mouse") return DeviceKind.Mouse;
            if (c == "Input.Gaming") return DeviceKind.Gamepad;
            if (c.StartsWith("Communication.Headset", StringComparison.Ordinal) || c == "Audio.Headphones") return DeviceKind.Headset;
            return DeviceKind.Other;
        }

        public static DeviceKind KindFromBleIds(ushort vid, ushort pid)
        {
            if (vid == 0x3151 && pid == 0x4013) return DeviceKind.Keyboard;
            if (vid == 0x19F5 && pid == 0x324A) return DeviceKind.Keyboard;
            if (vid == 0x0C45 && pid == 0xFEFE) return DeviceKind.Keyboard;
            return DeviceKind.Other;
        }

        public static DeviceKind KindFromCollections(List<HidDeviceInfo> colls, ushort vid, ushort pid)
        {
            if (colls == null) return DeviceKind.Other;
            bool touchpad = false, mouse = false, gamepad = false;
            int keyboards = 0;
            for (int i = 0; i < colls.Count; i++)
            {
                HidDeviceInfo c = colls[i];
                if (c.Vid != vid || c.Pid != pid) continue;
                if (c.UsagePage == 0x000D && c.Usage == 0x0005) touchpad = true;
                if (c.UsagePage == 0x0001)
                {
                    if (c.Usage == 0x0002) mouse = true;
                    else if (c.Usage == 0x0004 || c.Usage == 0x0005) gamepad = true;
                    else if (c.Usage == 0x0006) keyboards++;
                }
            }
            if (touchpad) return DeviceKind.Touchpad;
            // Клавиатура с колесом/макросами может иметь мышиную коллекцию: две клавиатурные коллекции важнее.
            if (keyboards >= 2) return DeviceKind.Keyboard;
            if (mouse) return DeviceKind.Mouse;
            if (gamepad) return DeviceKind.Gamepad;
            if (keyboards == 1) return DeviceKind.Keyboard;
            return DeviceKind.Other;
        }

        public static DeviceKind ResolveKind(DeviceKind fromProtocol, List<HidDeviceInfo> colls, ushort vid, ushort pid, string name)
        {
            DeviceKind k = KindFromCollections(colls, vid, pid);
            if (k == DeviceKind.Other && vid != 0 && pid != 0) k = KindFromBleIds(vid, pid);
            if (k == DeviceKind.Other) k = TextUtil.GuessKind(name);
            else if (k == DeviceKind.Mouse && TextUtil.GuessKind(name) == DeviceKind.Touchpad) k = DeviceKind.Touchpad;
            if (k == DeviceKind.Other) k = fromProtocol;
            return k;
        }

        public static string StripServiceSuffix(string n)
        {
            if (string.IsNullOrEmpty(n)) return "";
            string[] suffixes = new string[] { " Hands-Free AG", " Hands-Free", " Avrcp Transport", " Stereo", " Audio Gateway" };
            for (int i = 0; i < suffixes.Length; i++)
            {
                string suf = suffixes[i];
                if (n.Length > suf.Length && n.EndsWith(suf, StringComparison.OrdinalIgnoreCase))
                    return n.Substring(0, n.Length - suf.Length).Trim();
            }
            return n.Trim();
        }

        public static bool IsGenericHidName(string name)
        {
            if (string.IsNullOrEmpty(name)) return true;
            string n = name.Trim().ToLowerInvariant();
            if (n.Length == 0) return true;
            if (n == "usb input device" || n == "usb composite device" || n == "hid-compliant mouse" ||
                n == "hid-compliant keyboard" || n == "hid-compliant system controller" ||
                n == "hid-compliant consumer control device" || n == "hid-compliant vendor-defined device" ||
                n == "hid keyboard device" || n == "hid mouse device" || n == "usb hid device" ||
                n == "usb receiver" || n == "wireless receiver" || n == "2.4g receiver" || n == "bluetooth hid device")
                return true;
            return false;
        }

        public static string BestProductName(HidDeviceInfo info)
        {
            if (info == null) return "";
            if (!string.IsNullOrEmpty(info.Product)) return info.Product.Trim();
            if (!string.IsNullOrEmpty(info.FriendlyName) && !IsGenericHidName(info.FriendlyName)) return info.FriendlyName.Trim();
            if (!string.IsNullOrEmpty(info.Manufacturer)) return info.Manufacturer.Trim();
            return "";
        }

        public static string MakeDisplayName(List<HidDeviceInfo> group, CatalogEntry cat, string btName, DeviceKind kind, ushort vid, ushort pid)
        {
            if (cat != null && !string.IsNullOrEmpty(cat.Name)) return cat.Name;
            string hidName = "";
            if (group != null)
            {
                for (int i = 0; i < group.Count; i++)
                {
                    string n = BestProductName(group[i]);
                    if (n.Length == 0 || IsGenericHidName(n)) continue;
                    if (hidName.Length == 0 || n.Length > hidName.Length) hidName = n;
                }
            }
            if (hidName.Length > 0) return hidName;
            if (!string.IsNullOrEmpty(btName) && !IsGenericHidName(btName)) return btName;
            if (hidName.Length > 0) return hidName;
            string label = kind == DeviceKind.Other ? "Устройство" : DeviceEntry.KindLabel(kind);
            return label + " " + TextUtil.IdLabel(vid, pid);
        }
    }
}
