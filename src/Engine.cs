using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace WirelessBattery
{
    /// <summary>Читает заряд через engine\batteryhub-engine.exe: он знает протоколы устройств и отвечает строкой JSON на каждую строку ввода.</summary>
    public sealed class Engine : IDisposable
    {
        const int Timeout = 60000;
        readonly string exe;
        Process process;

        public Engine(string exe) { this.exe = exe; }

        /// <summary>Процесс живёт всё время: он помнит, какие устройства нельзя спрашивать часто.</summary>
        public List<Reading> Read()
        {
            if (!File.Exists(exe)) throw new FileNotFoundException("Нет папки engine. Распакуй zip целиком и запусти снова");
            if (process == null || process.HasExited)
            {
                Dispose();
                process = Process.Start(new ProcessStartInfo(exe) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true });
            }
            try
            {
                process.StandardInput.WriteLine();
                process.StandardInput.Flush();
                var line = process.StandardOutput.ReadLineAsync();
                if (!line.Wait(Timeout)) throw new TimeoutException("устройства не ответили за минуту");
                if (line.Result == null) throw new IOException("чтение прервалось, повторю через минуту");
                return Parse(line.Result);
            }
            catch (Exception) { Dispose(); throw; } // следующий проход начнёт с чистого процесса
        }

        public void Dispose()
        {
            if (process == null) return;
            try { if (!process.HasExited) process.Kill(); } catch (Exception) { } // уже закрылся сам
            process.Dispose(); process = null;
        }

        static readonly Dictionary<string, string> levels = new Dictionary<string, string> {
            { "Full", "Полный" }, { "High", "Высокий" }, { "Good", "Хороший" }, { "Medium", "Средний" }, { "Low", "Низкий" }, { "Critical", "Почти пустой" }, { "Empty", "Почти пустой" } };

        public static List<Reading> Parse(string json)
        {
            var res = new List<Reading>();
            foreach (var o in new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Deserialize<List<Dictionary<string, object>>>(json))
            {
                int percent = Convert.ToInt32(o["percent"]);
                string level = (string)o["level"], word, hw = (string)o["hw"];
                var r = new Reading
                {
                    Key = (string)o["key"], Name = (string)o["name"], Source = (string)o["via"], Detail = (string)o["detail"], Hw = hw == "" ? null : hw,
                    Percent = percent >= 0 && percent <= 100 ? percent : (int?)null,
                    Level = levels.TryGetValue(level, out word) ? word : null,
                    Charging = (bool)o["charging"] || level == "Charging",
                    State = !(bool)o["connected"] ? "выключено" : (bool)o["asleep"] ? "спит" : null
                };
                r.NoData = !r.Percent.HasValue && r.Level == null && !r.Charging;
                if (r.NoData && r.State == null) r.State = "жду данных от устройства";
                res.Add(r);
            }
            return res;
        }
    }
}
