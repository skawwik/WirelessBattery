using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace WirelessBattery
{
    public sealed class PnpNode { public string Id, Name; public Guid Container; public bool? Connected; }

    /// <summary>К прочитанному добавляет устройства, которые Windows видит, а заряд неизвестен.</summary>
    public static class Merge
    {
        static readonly Regex wireless = new Regex(@"wireless|receiver|dongle|lightspeed|hyperspeed|2\.4 ?g", RegexOptions.IgnoreCase);

        static bool Has(string text, string part) { return text != null && text.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0; }

        /// <summary>Одно устройство = несколько узлов Windows; собираем по общему контейнеру.</summary>
        static string GroupKey(PnpNode n)
        {
            return n.Container == Guid.Empty || n.Container.ToString().EndsWith("-0000-0000-ffff-ffffffffffff") ? n.Id : n.Container.ToString();
        }

        public static List<Reading> All(List<Reading> read, IEnumerable<PnpNode> nodes, IEnumerable<KeyValuePair<string, string>> usb)
        {
            var res = read.ToList();
            var pad = read.Any(r => Has(r.Name, "Xbox") || Has(r.Name, "Controller") || Has(r.Name, "DualS"));
            foreach (var n in nodes.Where(n => n.Connected == true && Has(n.Id, "\\DEV_")).GroupBy(GroupKey))
            {
                var name = n.First().Name;
                if (string.IsNullOrEmpty(name) || read.Any(r => Has(r.Name, name) || Has(name, r.Name)) || pad && Has(name, "Controller")) continue;
                res.Add(new Reading { Key = "bt:" + n.Key, Name = name, Source = "Bluetooth", NoData = true });
            }
            foreach (var u in usb.Where(u => u.Value != null && wireless.IsMatch(u.Value)).GroupBy(u => u.Key))
                if (!read.Any(r => r.Hw == u.Key) && !(pad && Has(u.First().Value, "Xbox")))
                    res.Add(new Reading { Key = "usb:" + u.Key, Hw = u.Key, Name = u.First().Value, Source = "USB", NoData = true });
            return res;
        }
    }
}
