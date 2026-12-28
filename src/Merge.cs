using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace WirelessBattery
{
    /// <summary>Собирает показания всех способов в один список без повторов и честно добавляет то, что прочитать не удалось.</summary>
    public static class Merge
    {
        static readonly Regex wireless = new Regex(@"wireless|receiver|dongle|lightspeed|hyperspeed|2\.4 ?g", RegexOptions.IgnoreCase);

        static bool Has(string text, string part) { return text != null && text.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0; }

        public static List<Reading> All(List<Reading> bluetooth, List<Reading> pads, List<Reading> other, IEnumerable<PnpNode> nodes, IEnumerable<KeyValuePair<string, string>> usb)
        {
            var res = bluetooth.Concat(Gamepad.WithoutDuplicates(pads, bluetooth)).ToList();
            // Свой протокол точнее общего стандарта: он идёт раньше, повтор той же модели отбрасываем
            foreach (var g in other.GroupBy(r => r.Source == "Стандарт HID"))
                foreach (var r in g.ToList())
                    if (!g.Key || !other.Any(o => o.Source != r.Source && o.Hw == r.Hw && !o.NoData) && !bluetooth.Any(b => b.Name == r.Name)) res.Add(r);
            foreach (var r in res.Where(r => r.NoData && r.Hw != null && res.Any(o => !o.NoData && o.Hw == r.Hw)).ToList()) res.Remove(r);

            var read = new HashSet<string>(bluetooth.Select(b => b.Key));
            foreach (var n in nodes.Where(n => n.Connected == true && Has(n.Id, "\\DEV_")).GroupBy(Bluetooth.GroupKey))
            {
                var name = n.First().Name;
                if (string.IsNullOrEmpty(name) || read.Contains("bt:" + n.Key)) continue;
                if (Has(name, "Xbox") ? pads.Count > 0 : Has(name, "Wireless Controller") && other.Any(o => o.Source == "PlayStation")) continue;
                res.Add(new Reading { Key = "bt:" + n.Key, Name = name, Source = "Bluetooth", NoData = true });
            }
            foreach (var u in usb.Where(u => u.Value != null && wireless.IsMatch(u.Value)).GroupBy(u => u.Key))
                if (!res.Any(r => r.Hw == u.Key) && !(Has(u.First().Value, "Xbox") && pads.Count > 0))
                    res.Add(new Reading { Key = "usb:" + u.Key, Hw = u.Key, Name = u.First().Value, Source = "USB", NoData = true });
            return res;
        }
    }
}
