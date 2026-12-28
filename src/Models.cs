using System;

namespace WirelessCharge
{
    public enum DeviceKind
    {
        Other = 0,
        Mouse = 1,
        Keyboard = 2,
        Headset = 3,
        Gamepad = 4,
        Touchpad = 5
    }

    /// <summary>Одна строка списка устройств (копия, безопасная для передачи в UI-поток).</summary>
    public sealed class DeviceEntry
    {
        public string Key = "";
        public string GroupKey = "";
        public string ContainerId = "";
        public string Name = "";
        public DeviceKind Kind = DeviceKind.Other;
        public int Percent = -1;
        public bool Charging;
        public bool Full;
        public bool Online = true;
        public string Source = "";
        public string Detail = "";
        public string Protocol = "";
        public bool Stale;
        public bool PassiveOwned;

        public bool HasLevel { get { return Percent >= 0 && Percent <= 100; } }

        public DeviceEntry Clone()
        {
            DeviceEntry e = new DeviceEntry();
            e.Key = Key;
            e.GroupKey = GroupKey;
            e.ContainerId = ContainerId;
            e.Name = Name;
            e.Kind = Kind;
            e.Percent = Percent;
            e.Charging = Charging;
            e.Full = Full;
            e.Online = Online;
            e.Source = Source;
            e.Detail = Detail;
            e.Protocol = Protocol;
            e.Stale = Stale;
            e.PassiveOwned = PassiveOwned;
            return e;
        }

        public static string KindLabel(DeviceKind k)
        {
            switch (k)
            {
                case DeviceKind.Mouse: return "Мышь";
                case DeviceKind.Keyboard: return "Клавиатура";
                case DeviceKind.Headset: return "Наушники / гарнитура";
                case DeviceKind.Gamepad: return "Геймпад";
                case DeviceKind.Touchpad: return "Тачпад";
                default: return "Устройство";
            }
        }

        public static string KindGlyph(DeviceKind k)
        {
            switch (k)
            {
                case DeviceKind.Mouse: return "М";
                case DeviceKind.Keyboard: return "К";
                case DeviceKind.Headset: return "Н";
                case DeviceKind.Gamepad: return "Г";
                case DeviceKind.Touchpad: return "Т";
                default: return "У";
            }
        }
    }

    /// <summary>Снимок состояния для UI: список устройств, флаг сканирования и время обновления.</summary>
    public sealed class ServiceSnapshot
    {
        public DeviceEntry[] Devices = new DeviceEntry[0];
        public bool Scanning;
        public DateTime UpdatedAt = DateTime.MinValue;
    }

    public static class TextUtil
    {
        public static string Hex4(int value)
        {
            return ((value & 0xFFFF).ToString("X4"));
        }

        public static string IdLabel(int vid, int pid)
        {
            return Hex4(vid) + ":" + Hex4(pid);
        }

        public static bool ContainsAny(string text, params string[] parts)
        {
            if (string.IsNullOrEmpty(text)) return false;
            string lower = text.ToLowerInvariant();
            for (int i = 0; i < parts.Length; i++)
                if (lower.Contains(parts[i])) return true;
            return false;
        }

        public static DeviceKind GuessKind(string name)
        {
            if (string.IsNullOrEmpty(name)) return DeviceKind.Other;
            string n = name.ToLowerInvariant();
            if (n.Contains("trackpad") || n.Contains("touchpad")) return DeviceKind.Touchpad;
            if (n.Contains("mouse") || n.Contains("мышь") || n.Contains("mice") || n.Contains("trackball")) return DeviceKind.Mouse;
            if (n.Contains("keyboard") || n.Contains("клавиатур") || n.Contains("keys")) return DeviceKind.Keyboard;
            if (n.Contains("controller") || n.Contains("gamepad") || n.Contains("xbox") || n.Contains("dualsense") ||
                n.Contains("dualshock") || n.Contains("joy-con") || n.Contains("геймпад")) return DeviceKind.Gamepad;
            if (n.Contains("head") || n.Contains("buds") || n.Contains("pods") || n.Contains("ear") || n.Contains("wh-") ||
                n.Contains("wf-") || n.Contains("audio") || n.Contains("speaker") || n.Contains("arctis") || n.Contains("cloud") ||
                n.Contains("void") || n.Contains("virtuoso") || n.Contains("наушник") || n.Contains("гарнитур")) return DeviceKind.Headset;
            return DeviceKind.Other;
        }
    }
}
