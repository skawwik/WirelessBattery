using Microsoft.Win32.SafeHandles;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace WirelessBattery
{
    static class Scanner
    {
        static readonly ConcurrentDictionary<string, string> errors = new ConcurrentDictionary<string, string>();
        public static void Note(string where, Exception e) { errors[where] = (e.InnerException ?? e).Message; }

        /// <summary>Сюда добавляются новые способы чтения.</summary>
        static readonly IBatterySource[] Sources = { new BluetoothSource(), new XboxSource(), new LogitechSource(), new RazerSource(), new PlayStationSource(), new HeadsetSource(), new StandardHidSource() };
        static readonly Dictionary<string, Task<List<Reading>>> running = new Dictionary<string, Task<List<Reading>>>();

        static T Try<T>(string where, Func<T> f) where T : new()
        {
            try { return f(); } catch (Exception e) { Note(where, e); return new T(); }
        }

        static Devices Look() { return new Devices { Pnp = Try("Bluetooth", Pnp.Nodes), Hid = Try("HID", Hid.All) }; }

        public static List<Reading> Scan() { return Scan(Look()); }

        static readonly object gate = new object();
        static List<Reading> Scan(Devices devices)
        {
            lock (gate)
            {
                errors.Clear();
                // Каждый способ отдельно: зависшее устройство не мешает остальным
                foreach (var s in Sources) if (!running.ContainsKey(s.Name)) { var one = s; running[s.Name] = Task.Run(() => Try(one.Name, () => one.Read(devices))); }
                Task.WaitAll(running.Values.ToArray(), 20000);
                var got = new Dictionary<string, List<Reading>>();
                foreach (var s in Sources)
                {
                    if (running[s.Name].IsCompleted) { got[s.Name] = running[s.Name].Result; running.Remove(s.Name); }
                    else { got[s.Name] = new List<Reading>(); Note(s.Name, new TimeoutException("устройство не ответило за 20 секунд")); }
                }
                return Merge.All(got["Bluetooth"], got["Xbox"], got.Where(p => p.Key != "Bluetooth" && p.Key != "Xbox").SelectMany(p => p.Value).ToList(),
                    devices.Pnp, devices.Hid.Where(d => !d.IsBluetooth).Select(d => new KeyValuePair<string, string>(d.Hw, d.Product)));
            }
        }

        /// <summary>Для подбора способа чтения: названия и коды моделей, без адресов и серийных номеров.</summary>
        public static string Report()
        {
            var sb = new StringBuilder("WirelessBattery " + typeof(Scanner).Assembly.GetName().Version.ToString(3) + ", " + Environment.OSVersion + "\r\n\r\nУстройства:\r\n");
            var devices = Look();
            foreach (var r in Scan(devices)) sb.AppendLine("  " + r.Name + " | " + r.Source + " | " + r.ValueText + (r.Charging ? " | заряжается" : ""));
            sb.AppendLine("\r\nBluetooth:");
            foreach (var s in devices.Pnp.Where(n => n.Id.IndexOf("\\DEV_", StringComparison.OrdinalIgnoreCase) > 0)
                .Select(n => "  " + n.Name + " | подключено: " + (n.Connected.HasValue ? n.Connected.Value ? "да" : "нет" : "?")).Distinct()) sb.AppendLine(s);
            sb.AppendLine("\r\nHID:");
            foreach (var s in devices.Hid.Select(d => string.Format("  {0:X4}:{1:X4} {2} | {3:X4}/{4:X4} in{5} out{6} feature{7}", d.Vid, d.Pid, d.Product, d.UsagePage, d.Usage, d.InLen, d.OutLen, d.FeatureLen)).Distinct().OrderBy(s => s)) sb.AppendLine(s);
            foreach (var e in errors) sb.AppendLine("\r\nОшибка " + e.Key + ": " + e.Value);
            return sb.ToString();
        }
    }
}
