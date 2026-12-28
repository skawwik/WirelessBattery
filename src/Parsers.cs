using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace WirelessBattery
{
    public sealed class PnpNode { public string Id, Name; public Guid Container; public byte? Battery; public bool? Connected; }

    public static class Bluetooth
    {
        public static string GroupKey(PnpNode n)
        {
            return n.Container == Guid.Empty || n.Container.ToString().EndsWith("-0000-0000-ffff-ffffffffffff") ? n.Id : n.Container.ToString();
        }

        /// <summary>Одно устройство = несколько узлов Windows; собираем по общему контейнеру.</summary>
        public static List<Reading> Collect(IEnumerable<PnpNode> nodes)
        {
            var res = new List<Reading>();
            foreach (var g in nodes.GroupBy(GroupKey))
            {
                var withBattery = g.FirstOrDefault(n => n.Battery.HasValue && n.Battery <= 100);
                if (withBattery == null) continue;
                var states = g.Where(n => n.Connected.HasValue).ToList();
                if (states.Count > 0 && !states.Any(n => n.Connected.Value)) continue;
                var main = g.FirstOrDefault(n => n.Name != null && n.Id.StartsWith("BTH", StringComparison.OrdinalIgnoreCase) && n.Id.IndexOf("\\DEV_", StringComparison.OrdinalIgnoreCase) > 0) ?? withBattery;
                res.Add(new Reading { Key = "bt:" + g.Key, Name = main.Name ?? "Bluetooth-устройство", Source = "Bluetooth", Percent = withBattery.Battery });
            }
            return res;
        }
    }

    public static class Gamepad
    {
        /// <summary>null: пусто, провод или уровень неизвестен.</summary>
        public static Reading Decode(int index, byte type, byte level)
        {
            if (type == 0xFF) return new Reading { Key = "xinput:" + index, Name = "Геймпад Xbox " + (index + 1), Source = "Xbox", NoData = true };
            if (type != 2 && type != 3 || level > 3) return null;
            return new Reading { Key = "xinput:" + index, Name = "Геймпад Xbox " + (index + 1), Source = "Xbox", Level = new[] { "Разряжен", "Низкий", "Средний", "Полный" }[level] };
        }

        /// <summary>Геймпад по Bluetooth виден дважды: оставляем запись с процентами.</summary>
        public static IEnumerable<Reading> WithoutDuplicates(IEnumerable<Reading> pads, IEnumerable<Reading> bluetooth)
        {
            return pads.Skip(bluetooth.Count(b => b.Name.IndexOf("Xbox", StringComparison.OrdinalIgnoreCase) >= 0));
        }
    }

    /// <summary>DualShock 4 и DualSense: заряд лежит в обычном отчёте о кнопках.</summary>
    public static class PlayStation
    {
        public static bool IsDualSense(int pid) { return pid == 0x0CE6 || pid == 0x0DF2; }
        public static bool IsDualShock(int pid) { return pid == 0x05C4 || pid == 0x09CC || pid == 0x0BA0; }

        public static Reading Decode(int pid, bool bluetooth, byte[] d)
        {
            bool ds = IsDualSense(pid);
            // По Bluetooth полный отчёт приходит, только если его включила игра или Steam. Сами режим не меняем.
            int id = bluetooth ? (ds ? 0x31 : 0x11) : 0x01, at = ds ? (bluetooth ? 54 : 53) : (bluetooth ? 32 : 30);
            if (d == null || d.Length < 64 || d[0] != id) return null;
            if (pid == 0x0BA0 && (d[at + 1] & 4) != 0) return null; // адаптер без геймпада
            int level = d[at] & 0x0F, state = d[at] >> 4;
            var r = new Reading { Source = "PlayStation", Name = ds ? (pid == 0x0DF2 ? "DualSense Edge" : "DualSense") : "DualShock 4" };
            if (ds)
            {
                if (state > 2) return null; // ошибка температуры или зарядки
                r.Charging = state != 0;
                r.Percent = state == 2 ? 100 : Math.Min(100, level * 10 + 5);
            }
            else
            {
                r.Charging = (state & 1) != 0;
                if (r.Charging && level > 11) return null;
                r.Percent = Math.Min(100, level * 10 + 5);
            }
            return r;
        }
    }

    /// <summary>Мыши и клавиатуры Razer: запрос через служебный отчёт на 90 байт (плюс номер отчёта).</summary>
    public static class Razer
    {
        public const byte Battery = 0x80, Charging = 0x84;
        public static readonly byte[] Ids = { 0x1F, 0x3F, 0xFF, 0x9F }; // у разных моделей разный номер запроса

        public static byte[] Request(byte id, byte command)
        {
            var r = new byte[91];
            r[2] = id; r[6] = 2; r[7] = 7; r[8] = command;
            for (int i = 3; i < 89; i++) r[89] ^= r[i];
            return r;
        }

        /// <summary>0..255 или null, если это не удачный ответ на наш запрос.</summary>
        public static byte? Parse(byte[] r, byte id, byte command)
        {
            return r != null && r.Length >= 91 && r[1] == 2 && r[2] == id && r[7] == 7 && r[8] == command ? r[10] : (byte?)null;
        }

        public static int ToPercent(byte raw) { return (int)Math.Round(raw * 100 / 255.0); }
    }
}
