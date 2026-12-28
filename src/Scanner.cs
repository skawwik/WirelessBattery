using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace WirelessBattery
{
    static class Scanner
    {
        static readonly Engine engine = new Engine(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "engine", "batteryhub-engine.exe"));
        static readonly object gate = new object();
        static readonly Dictionary<string, string> errors = new Dictionary<string, string>();

        /// <summary>Что не удалось в последнем проходе; null = всё прочитано.</summary>
        public static string Problem { get { lock (gate) return errors.Count == 0 ? null : errors.Values.First(); } }
        public static void Stop() { engine.Dispose(); }

        static T Try<T>(string where, Func<T> f) where T : new()
        {
            try { return f(); } catch (Exception e) { errors[where] = (e.InnerException ?? e).Message; return new T(); }
        }

        public static List<Reading> Scan() { List<PnpNode> pnp; List<HidDev> hid; return Scan(out pnp, out hid); }

        static List<Reading> Scan(out List<PnpNode> pnp, out List<HidDev> hid)
        {
            lock (gate)
            {
                errors.Clear();
                var read = Try("чтения заряда", engine.Read);
                pnp = Try("Bluetooth", Pnp.Nodes); hid = Try("HID", Hid.All);
                return Merge.All(read, pnp, hid.Where(d => !d.IsBluetooth).Select(d => new KeyValuePair<string, string>(d.Hw, d.Product)));
            }
        }

        /// <summary>Для подбора способа чтения: названия и коды моделей, без адресов и серийных номеров.</summary>
        public static string Report()
        {
            var sb = new StringBuilder("WirelessBattery " + typeof(Scanner).Assembly.GetName().Version.ToString(3) + ", " + Environment.OSVersion + "\r\n\r\nУстройства:\r\n");
            List<PnpNode> pnp; List<HidDev> hid;
            foreach (var r in Scan(out pnp, out hid)) sb.AppendLine("  " + r.Name + " | " + r.Source + " | " + r.Hw + " | " + r.ValueText + (r.Charging ? " | заряжается" : "") + (r.State == null ? "" : " | " + r.State));
            sb.AppendLine("\r\nBluetooth:");
            foreach (var s in pnp.Where(n => n.Id.IndexOf("\\DEV_", StringComparison.OrdinalIgnoreCase) > 0)
                .Select(n => "  " + n.Name + " | подключено: " + (n.Connected.HasValue ? n.Connected.Value ? "да" : "нет" : "?")).Distinct()) sb.AppendLine(s);
            sb.AppendLine("\r\nHID:");
            foreach (var s in hid.Select(d => string.Format("  {0:X4}:{1:X4} {2} | {3:X4}/{4:X4} in{5} out{6} feature{7}", d.Vid, d.Pid, d.Product, d.UsagePage, d.Usage, d.InLen, d.OutLen, d.FeatureLen)).Distinct().OrderBy(s => s)) sb.AppendLine(s);
            foreach (var e in errors) sb.AppendLine("\r\nОшибка " + e.Key + ": " + e.Value);
            return sb.ToString();
        }
    }
}
