using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace WirelessBattery
{
    public sealed class Reading
    {
        public string Key, Name, Source, Hw, Detail;
        public string Level; // слово вместо точных процентов: устройство сообщает только ступени
        public int? Percent;
        public bool Charging, Online = true;
        public bool NoData; // устройство видно, но заряд прочитать не удалось
        public string State; // «спит», «выключено», «ждёт первых данных»; null = на связи
        public DateTime At;

        public bool IsLow { get { return !Charging && (Percent.HasValue ? Percent <= 20 : Level == "Низкий" || Level == "Почти пустой"); } }
        public string ValueText { get { return Level ?? (Percent.HasValue ? Percent + "%" : Charging ? "Зарядка" : "нет данных"); } }
    }

    /// <summary>Помнит последние показания: уснувшая мышь не пропадает из списка.</summary>
    public sealed class Tracker
    {
        readonly Dictionary<string, Reading> last = new Dictionary<string, Reading>();
        readonly HashSet<string> warned = new HashSet<string>();

        public List<Reading> Update(IEnumerable<Reading> fresh, DateTime now)
        {
            foreach (var r in last.Values) r.Online = false;
            foreach (var k in last.Where(p => p.Value.NoData).Select(p => p.Key).ToList()) last.Remove(k);
            // Мышь уснула: вместо «нет данных» остаётся её последнее показание
            var known = new HashSet<string>(last.Values.Where(r => r.Hw != null).Select(r => r.Hw));
            foreach (var r in fresh.Where(r => !r.NoData || r.Hw == null || !known.Contains(r.Hw)))
            { r.At = now; r.Online = true; last[r.Key] = r;
            }
            var online = new HashSet<string>(last.Values.Where(r => r.Online && !r.NoData).Select(r => r.Name));
            foreach (var k in last.Where(p => !p.Value.Online && (online.Contains(p.Value.Name) || now - p.Value.At > TimeSpan.FromHours(12)))
                                  .Select(p => p.Key).ToList()) last.Remove(k);
            return last.Values.OrderByDescending(r => r.Online).ThenBy(r => r.NoData).ThenBy(r => r.Percent ?? 101).ThenBy(r => r.Name).ToList();
        }

        /// <summary>Устройства, о которых пора предупредить. Один раз за разряд.</summary>
        public List<Reading> TakeWarnings()
        {
            var res = new List<Reading>();
            foreach (var r in last.Values.Where(r => r.Online && r.State == null))
            {
                if (r.IsLow) { if (warned.Add(r.Name)) res.Add(r); }
                else if (r.Charging || !(r.Percent <= 25)) warned.Remove(r.Name);
            }
            return res;
        }
    }
}
