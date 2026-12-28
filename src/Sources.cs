using Microsoft.Win32.SafeHandles;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace WirelessBattery
{
    /// <summary>Всё, что Windows показала в этом проходе.</summary>
    sealed class Devices { public List<PnpNode> Pnp = new List<PnpNode>(); public List<HidDev> Hid = new List<HidDev>(); }

    /// <summary>Один способ чтения заряда. Новый протокол = новый класс и строка в Scanner.Sources.</summary>
    interface IBatterySource
    {
        string Name { get; }
        List<Reading> Read(Devices devices);
    }

    sealed class BluetoothSource : IBatterySource
    {
        public string Name { get { return "Bluetooth"; } }
        public List<Reading> Read(Devices devices) { return Bluetooth.Collect(devices.Pnp); }
    }

    sealed class XboxSource : IBatterySource
    {
        public string Name { get { return "Xbox"; } }
        public List<Reading> Read(Devices devices)
        {
            var res = new List<Reading>();
            for (int i = 0; i < 4; i++)
            {
                Native.XBattery b;
                if (Native.XInputGetBatteryInformation(i, 0, out b) != 0) continue;
                var r = Gamepad.Decode(i, b.Type, b.Level);
                if (r != null) res.Add(r);
            }
            return res;
        }
    }

    sealed class PlayStationSource : IBatterySource
    {
        public string Name { get { return "PlayStation"; } }
        public List<Reading> Read(Devices devices)
        {
            var res = new List<Reading>();
            foreach (var d in devices.Hid.Where(d => d.Vid == 0x054C && d.UsagePage == 1 && d.Usage == 5 && (PlayStation.IsDualSense(d.Pid) || PlayStation.IsDualShock(d.Pid))))
                using (var link = new HidLink(new[] { d }))
                {
                    Reading r = null;
                    for (int i = 0; i < 5 && r == null; i++) r = PlayStation.Decode(d.Pid, d.IsBluetooth, link.Receive(200));
                    if (r == null) continue;
                    r.Hw = d.Hw; r.Key = "ps:" + d.Path;
                    res.Add(r);
                }
            return res;
        }
    }

    sealed class RazerSource : IBatterySource
    {
        readonly Dictionary<string, byte> ids = new Dictionary<string, byte>(); // какой номер запроса подошёл модели
        public string Name { get { return "Razer"; } }

        public List<Reading> Read(Devices devices)
        {
            var res = new List<Reading>();
            foreach (var model in devices.Hid.Where(d => d.Vid == 0x1532 && d.FeatureLen == 91 && !d.IsBluetooth).GroupBy(d => d.Hw))
                foreach (var d in model)
                {
                    var r = ReadOne(d);
                    if (r == null) continue;
                    res.Add(r);
                    break;
                }
            return res;
        }

        Reading ReadOne(HidDev d)
        {
            using (var h = Hid.Open(d.Path, 0, 0))
            {
                if (h.IsInvalid) return null;
                foreach (var id in ids.ContainsKey(d.Hw) ? new[] { ids[d.Hw] } : Razer.Ids)
                {
                    var level = Ask(h, id, Razer.Battery);
                    if (level == null) continue;
                    ids[d.Hw] = id;
                    var r = new Reading { Key = "razer:" + d.Hw, Hw = d.Hw, Name = d.Product.Length > 0 ? d.Product : "Razer", Source = Name };
                    if (level == 0) r.NoData = true; // мышь спит
                    else { r.Percent = Razer.ToPercent(level.Value); r.Charging = Ask(h, id, Razer.Charging) == 1; }
                    return r;
                }
                return null;
            }
        }

        static byte? Ask(SafeFileHandle h, byte id, byte command)
        {
            var q = Razer.Request(id, command);
            if (!Native.HidD_SetFeature(h, q, q.Length)) return null;
            for (int i = 0; i < 4; i++)
            {
                System.Threading.Thread.Sleep(60);
                var a = new byte[91];
                if (!Native.HidD_GetFeature(h, a, a.Length)) return null;
                var v = Razer.Parse(a, id, command);
                if (v != null) return v;
                if (a[1] > 2) return null; // модель ответила отказом
            }
            return null;
        }
    }

    sealed class HeadsetSource : IBatterySource
    {
        public string Name { get { return "Наушники"; } }
        public List<Reading> Read(Devices devices)
        {
            var res = new List<Reading>();
            foreach (var hw in devices.Hid.Where(d => !d.IsBluetooth).GroupBy(d => d.Hw))
            {
                var models = Headsets.Models.Where(m => m.Vid == hw.First().Vid && m.Pids.Contains(hw.First().Pid)).ToList();
                if (models.Count == 0) continue;
                Reading r = null;
                foreach (var m in models)
                    foreach (var d in hw.Where(d => d.OutLen > 0 && m.Matches(d.UsagePage, d.Usage, d.Path)))
                    {
                        if (r != null) break;
                        try { using (var link = new HidLink(new[] { d })) r = m.Read((first, q) => link.Ask(d.OutLen, first, q)); }
                        catch (Exception e) { Scanner.Note(Name, e); }
                    }
                if (r == null || r.Percent > 100) r = new Reading { NoData = true };
                r.Name = models[0].Name; r.Source = "Радиоканал"; r.Hw = hw.Key; r.Key = "headset:" + hw.Key;
                res.Add(r);
            }
            return res;
        }
    }

    /// <summary>Устройства любых марок, которые сами объявляют заряд по стандарту USB HID.</summary>
    sealed class StandardHidSource : IBatterySource
    {
        const int Ok = 0x00110000;
        public string Name { get { return "Стандарт HID"; } }

        public List<Reading> Read(Devices devices)
        {
            var res = new List<Reading>();
            // 0x84/0x85 на верхнем уровне = источник бесперебойного питания, это не наш случай
            foreach (var d in devices.Hid.Where(d => d.UsagePage != 0x84 && d.UsagePage != 0x85 && !d.IsBluetoothLe))
            {
                var p = Percent(d);
                if (p == null || res.Any(r => r.Hw == d.Hw)) continue;
                res.Add(new Reading { Key = "hid:" + d.Hw, Hw = d.Hw, Name = d.Product.Length > 0 ? d.Product : "Устройство " + d.Hw, Source = Name, Percent = p });
            }
            return res;
        }

        static int? Percent(HidDev d)
        {
            using (var h = Hid.Open(d.Path, 0, 0))
            {
                IntPtr p;
                if (h.IsInvalid || !Native.HidD_GetPreparsedData(h, out p)) return null;
                try
                {
                    foreach (int type in new[] { 0, 2 }) // входной отчёт, служебный отчёт
                        foreach (var u in new[] { new ushort[] { 0x06, 0x20 }, new ushort[] { 0x85, 0x65 }, new ushort[] { 0x85, 0x66 } })
                        {
                            var caps = new byte[72]; ushort count = 1;
                            int size = type == 0 ? d.InLen : d.FeatureLen;
                            if (size == 0 || Native.HidP_GetSpecificValueCaps(type, u[0], 0, u[1], caps, ref count, p) != Ok || count == 0) continue;
                            var buf = new byte[size]; buf[0] = caps[2];
                            if (!(type == 0 ? Native.HidD_GetInputReport(h, buf, size) : Native.HidD_GetFeature(h, buf, size))) continue;
                            uint v;
                            if (Native.HidP_GetUsageValue(type, u[0], 0, u[1], out v, p, buf, size) != Ok) continue;
                            int min = BitConverter.ToInt32(caps, 40), max = BitConverter.ToInt32(caps, 44);
                            if (max > min && v > min && v <= max) return (int)((v - min) * 100 / (max - min));
                        }
                }
                finally { Native.HidD_FreePreparsedData(p); }
                return null;
            }
        }
    }

    sealed class LogitechSource : IBatterySource
    {
        public string Name { get { return "Logitech"; } }

        public List<Reading> Read(Devices devices)
        {
            var res = new List<Reading>();
            var groups = devices.Hid.Where(d => d.Vid == 0x046D && d.UsagePage >= 0xFF00 && (d.OutLen == 7 || d.OutLen == 20))
                .Where(d => !d.IsBluetooth) // Bluetooth читает сама Windows
                .GroupBy(d => GroupKey(d.Path));
            foreach (var g in groups)
            {
                try
                {
                    using (var link = new HidLink(g))
                    {
                        if (!link.Ready) continue;
                        var first = g.First();
                        bool receiver = first.Pid >> 8 == 0xC5;
                        foreach (var slot in receiver ? new byte[] { 1, 2, 3, 4, 5, 6 } : new byte[] { 0xFF })
                        {
                            var r = new Hidpp(link, slot).Read(string.IsNullOrEmpty(first.Product) || receiver ? "Logitech " + slot : first.Product);
                            if (r == null) continue;
                            r.Hw = first.Hw;
                            r.Key = "logi:" + g.Key + ":" + slot;
                            res.Add(r);
                        }
                    }
                }
                catch (Exception e) { Scanner.Note(Name, e); }
            }
            return res;
        }

        // Короткий и длинный каналы одного приёмника отличаются только &colNN и последним числом
        internal static string GroupKey(string path)
        {
            var p = path.ToLowerInvariant().Split('#');
            return p.Length < 3 ? path : Regex.Replace(p[1], "&col[0-9a-f]+", "") + "#" + Regex.Replace(p[2], "&[^&]*$", "");
        }
    }
}
