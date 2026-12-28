using System;
using System.Collections.Generic;
using System.Text;

namespace WirelessCharge
{
    public sealed class LogitechResult
    {
        public List<DeviceEntry> Devices = new List<DeviceEntry>();
        public HashSet<string> HandledContainers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Logitech HID++: Unifying / Bolt / LIGHTSPEED-ресиверы, проводные, Bluetooth и G-гарнитуры.
    /// HID++ 2.0 (0x1004, 0x1000, 0x1001, 0x1F20) и HID++ 1.0 (регистры 0x0D/0x07).
    /// </summary>
    public static class LogitechHidpp
    {
        const byte SwId = 0x0D;
        static readonly int[] LiIonV = new int[] { 4186, 4067, 3989, 3922, 3859, 3811, 3778, 3751, 3717, 3671, 3646, 3579, 3500 };
        static readonly int[] LiIonP = new int[] { 100, 90, 80, 70, 60, 50, 40, 30, 20, 10, 5, 2, 0 };
        static readonly int[] G533V = new int[] { 4200, 3850, 3790, 3750, 3680, 3330 };
        static readonly int[] G533P = new int[] { 100, 50, 30, 20, 5, 0 };
        static readonly int[] G535V = new int[] { 4175, 3817, 3766, 3730, 3664, 3310 };
        static readonly int[] G535P = new int[] { 100, 50, 30, 20, 5, 0 };
        static readonly int[] G633V = new int[] { 4100, 3950, 3850, 3750, 3650, 3500, 3300, 3150 };
        static readonly int[] G633P = new int[] { 100, 80, 60, 40, 20, 10, 5, 0 };
        static readonly int[] G733V = new int[] { 4175, 4127, 4086, 4054, 4001, 3968, 3944, 3914, 3875, 3840, 3818, 3800, 3783, 3771, 3759, 3744, 3725, 3695, 3675, 3630, 3341 };
        static readonly int[] G733P = new int[] { 100, 95, 90, 85, 80, 75, 70, 65, 60, 55, 50, 45, 40, 35, 30, 25, 20, 15, 10, 5, 0 };
        static readonly int[] GProV = new int[] { 4150, 3830, 3780, 3740, 3670, 3320 };
        static readonly int[] GProP = new int[] { 100, 50, 30, 20, 5, 0 };
        static readonly int[] ProXV = new int[] { 4102, 4046, 3993, 3950, 3915, 3877, 3838, 3809, 3789, 3772, 3758, 3747, 3736, 3722, 3707, 3687, 3661, 3644, 3548, 3426, 3293 };
        static readonly int[] ProXP = new int[] { 100, 95, 90, 85, 80, 75, 70, 65, 60, 55, 50, 45, 40, 35, 30, 25, 20, 15, 10, 5, 0 };
        static readonly int[] DefV = new int[] { 4100, 3850, 3780, 3730, 3650, 3300 };
        static readonly int[] DefP = new int[] { 100, 50, 30, 20, 5, 0 };

        sealed class HidppLink : IDisposable
        {
            HidIo _short, _long;

            public bool Open(HidDeviceInfo shortC, HidDeviceInfo longC)
            {
                if (shortC != null) _short = HidIo.Open(shortC.Path, false);
                if (longC != null) _long = HidIo.Open(longC.Path, false);
                if (_short == null && _long == null) return false;
                return true;
            }

            public void Dispose()
            {
                if (_short != null) { try { _short.Dispose(); } catch { } _short = null; }
                if (_long != null) { try { _long.Dispose(); } catch { } _long = null; }
            }

            static int Elapsed(int start) { return unchecked(Environment.TickCount - start); }

            public int Request(byte idx, byte b2, byte b3, byte[] parameters, out byte[] replyParams,
                out byte err, bool forceShort, int timeoutMs, out bool timedOut)
            {
                replyParams = null;
                err = 0;
                timedOut = false;
                bool hasLong = _long != null && _long.IsOpen;
                bool hasShort = _short != null && _short.IsOpen;
                bool useLong = hasLong && !forceShort;
                HidIo tx = useLong ? _long : _short;
                if (tx == null || !tx.IsOpen) return -1;

                byte[] msg = new byte[useLong ? 20 : 7];
                msg[0] = useLong ? (byte)0x11 : (byte)0x10;
                msg[1] = idx;
                msg[2] = b2;
                msg[3] = b3;
                if (parameters != null)
                {
                    for (int i = 0; i < parameters.Length && 4 + i < msg.Length; i++) msg[4 + i] = parameters[i];
                }
                if (_long != null) _long.Flush();
                if (_short != null) _short.Flush();
                if (!tx.Write(msg, 500)) return -1;

                int start = Environment.TickCount;
                while (Elapsed(start) < timeoutMs)
                {
                    for (int li = 0; li < 2; li++)
                    {
                        HidIo d = li == 0 ? _long : _short;
                        if (d == null || !d.IsOpen) continue;
                        while (Elapsed(start) < timeoutMs)
                        {
                            byte[] r;
                            int n = d.Read(15, out r);
                            if (n < 7 || r == null) break;
                            if ((r[0] != 0x10 && r[0] != 0x11) || r[1] != idx) continue;
                            if (r[2] == b2 && r[3] == b3)
                            {
                                replyParams = new byte[r.Length - 4];
                                Array.Copy(r, 4, replyParams, 0, replyParams.Length);
                                return 1;
                            }
                            if ((r[2] == 0xFF || r[2] == 0x8F) && r.Length >= 6 && r[3] == b2 && r[4] == b3)
                            {
                                err = r[5];
                                return 0;
                            }
                        }
                    }
                }
                timedOut = true;
                return -1;
            }

            public bool Call(byte idx, byte feature, byte fn, byte[] parameters, out byte[] p)
            {
                byte err;
                bool timedOut;
                byte b3 = (byte)((fn << 4) | SwId);
                int r = Request(idx, feature, b3, parameters, out p, out err, false, 500, out timedOut);
                return r == 1;
            }

            public byte FeatureIndex(byte idx, ushort featureId)
            {
                byte[] p;
                byte[] prm = new byte[] { (byte)(featureId >> 8), (byte)(featureId & 0xFF) };
                if (Call(idx, 0x00, 0, prm, out p) && p != null && p.Length > 0) return p[0];
                return 0;
            }
        }

        static int Interpolate(int mv, int[] v, int[] p)
        {
            if (mv >= v[0]) return p[0];
            for (int i = 1; i < v.Length; i++)
            {
                if (mv >= v[i])
                {
                    int span = v[i - 1] - v[i];
                    return p[i] + (p[i - 1] - p[i]) * (mv - v[i]) / (span != 0 ? span : 1);
                }
            }
            return p[p.Length - 1];
        }

        static int LiIonPercent(int mv) { return Interpolate(mv, LiIonV, LiIonP); }

        static int HeadsetPercent(ushort pid, int mv)
        {
            switch (pid)
            {
                case 0x0A66: return Interpolate(mv, G533V, G533P);
                case 0x0AC4: return Interpolate(mv, G535V, G535P);
                case 0x0A5C: case 0x0A89: case 0x0A5B: case 0x0A87: case 0x0AFE: return Interpolate(mv, G633V, G633P);
                case 0x0AB5: return Interpolate(mv, G733V, G733P);
                case 0x0AAA: case 0x0ABA: return Interpolate(mv, ProXV, ProXP);
                case 0x0AA7: case 0x0AFB: return Interpolate(mv, GProV, GProP);
                default: return Interpolate(mv, DefV, DefP);
            }
        }

        static DeviceKind KindFromType(byte t)
        {
            switch (t)
            {
                case 0x00: case 0x02: return DeviceKind.Keyboard;
                case 0x03: case 0x04: case 0x05: return DeviceKind.Mouse;
                case 0x08: return DeviceKind.Headset;
                case 0x0B: case 0x0C: return DeviceKind.Gamepad;
                default: return DeviceKind.Other;
            }
        }

        static bool IsPassthroughDongle(ushort pid) { return pid == 0xC54F; }

        static bool HasPassthroughCollections(ushort pid)
        {
            return pid == 0xC54F || pid == 0xC0A9 || pid == 0xC0A4 || pid == 0xC36D;
        }

        static bool IsShort(HidDeviceInfo c, bool passthrough)
        {
            if (c.OutputLen != 7) return false;
            if (c.UsagePage == 0xFF00 && c.Usage == 0x0001) return true;
            return passthrough && c.UsagePage == 0xFF43 && c.Usage == 0x0301;
        }

        static bool IsLong(HidDeviceInfo c, bool passthrough)
        {
            if (c.OutputLen != 20) return false;
            if (c.UsagePage == 0xFF00 && c.Usage == 0x0002) return true;
            if (c.UsagePage != 0xFF43) return false;
            return c.Usage == 0x0202 || (passthrough && c.Usage == 0x0302);
        }

        static bool ReadNameAndType(HidppLink h, byte idx, ref string name, ref DeviceKind kind)
        {
            byte f = h.FeatureIndex(idx, 0x0005);
            if (f == 0) return false;
            byte[] p;
            if (h.Call(idx, f, 0, null, out p) && p != null && p.Length > 0)
            {
                int len = p[0];
                List<byte> bytes = new List<byte>();
                int guard = 0;
                while (bytes.Count < len && len <= 128 && guard++ < 32)
                {
                    byte[] q;
                    byte[] prm = new byte[] { (byte)bytes.Count };
                    if (!h.Call(idx, f, 1, prm, out q) || q == null || q.Length == 0) break;
                    int before = bytes.Count;
                    for (int i = 0; i < q.Length; i++)
                    {
                        if (bytes.Count >= len || q[i] == 0) break;
                        bytes.Add(q[i]);
                    }
                    if (bytes.Count == before) break;
                }
                if (bytes.Count > 0)
                {
                    string s = Encoding.UTF8.GetString(bytes.ToArray()).Trim();
                    if (s.Length > 0)
                    {
                        if (s.StartsWith("Logitech", StringComparison.Ordinal) || s.StartsWith("G ", StringComparison.Ordinal) ||
                            s.StartsWith("MX", StringComparison.Ordinal)) name = s;
                        else name = "Logitech " + s;
                    }
                }
            }
            if (h.Call(idx, f, 2, null, out p) && p != null && p.Length > 0)
            {
                DeviceKind k = KindFromType(p[0]);
                if (k != DeviceKind.Other) kind = k;
            }
            return true;
        }

        static bool ReadBattery20(HidppLink h, byte idx, ushort pid, out int percent, out bool charging, out bool full)
        {
            percent = -1;
            charging = false;
            full = false;
            byte[] p;

            byte f = h.FeatureIndex(idx, 0x1004);
            if (f != 0 && h.Call(idx, f, 1, null, out p) && p != null && p.Length >= 3)
            {
                int soc = p[0], level = p[1], st = p[2];
                if (soc > 0 && soc <= 100) percent = soc;
                else if (level != 0)
                {
                    if ((level & 8) != 0) percent = 100;
                    else if ((level & 4) != 0) percent = 60;
                    else if ((level & 2) != 0) percent = 20;
                    else percent = 5;
                }
                charging = st == 1 || st == 2 || st == 3;
                full = st == 3;
                return true;
            }

            f = h.FeatureIndex(idx, 0x1000);
            if (f != 0 && h.Call(idx, f, 0, null, out p) && p != null && p.Length >= 3)
            {
                int st = p[2];
                charging = st >= 1 && st <= 4;
                full = st == 3;
                percent = p[0] <= 100 ? p[0] : -1;
                if (percent == 0 && st == 3) percent = 100;
                return true;
            }

            f = h.FeatureIndex(idx, 0x1001);
            if (f != 0 && h.Call(idx, f, 0, null, out p) && p != null && p.Length >= 3)
            {
                int mv = (p[0] << 8) | p[1];
                charging = (p[2] & 0x80) != 0;
                if (mv > 0) percent = LiIonPercent(mv);
                return true;
            }

            f = h.FeatureIndex(idx, 0x1F20);
            if (f != 0 && h.Call(idx, f, 0, null, out p) && p != null && p.Length >= 3)
            {
                int mv = (p[0] << 8) | p[1];
                charging = p[2] == 0x03;
                if (mv > 0) percent = HeadsetPercent(pid, mv);
                return true;
            }
            return false;
        }

        static string ReadUnitId20(HidppLink h, byte idx)
        {
            byte f = h.FeatureIndex(idx, 0x0003);
            if (f == 0) return "";
            byte[] p;
            if (!h.Call(idx, f, 0, null, out p) || p == null || p.Length < 5) return "";
            if (p[1] == 0 && p[2] == 0 && p[3] == 0 && p[4] == 0) return "";
            return TextUtil.Hex4((p[1] << 8) | p[2]) + TextUtil.Hex4((p[3] << 8) | p[4]);
        }

        static bool ReadBattery10(HidppLink h, byte idx, out int percent, out bool charging, out bool full)
        {
            percent = -1;
            charging = false;
            full = false;
            byte[] p;
            byte err;
            bool timedOut;
            if (h.Request(idx, 0x81, 0x0D, null, out p, out err, true, 500, out timedOut) == 1 &&
                p != null && p.Length >= 3 && p[0] >= 1 && p[0] <= 100)
            {
                percent = p[0];
                charging = p[2] >= 0x21 && p[2] <= 0x26;
                full = percent == 100;
                return true;
            }
            if (h.Request(idx, 0x81, 0x07, null, out p, out err, true, 500, out timedOut) == 1 &&
                p != null && p.Length >= 2 && p[0] >= 1)
            {
                int[] table = new int[] { 0, 5, 10, 20, 35, 50, 75, 100 };
                int i = p[0] > 7 ? 7 : p[0];
                percent = table[i];
                charging = p[1] >= 0x21 && p[1] <= 0x26;
                full = percent == 100;
                return true;
            }
            return false;
        }

        public static LogitechResult Read(List<HidDeviceInfo> all)
        {
            LogitechResult result = new LogitechResult();
            if (all == null) return result;
            Dictionary<string, List<HidDeviceInfo>> groups = new Dictionary<string, List<HidDeviceInfo>>(StringComparer.OrdinalIgnoreCase);
            List<string> order = new List<string>();
            foreach (HidDeviceInfo c in all)
            {
                if (c.Vid != 0x046D) continue;
                bool passthrough = HasPassthroughCollections(c.Pid);
                if (!IsShort(c, passthrough) && !IsLong(c, passthrough)) continue;
                string gk = c.GroupKey;
                if (string.IsNullOrEmpty(gk)) gk = "fallback:" + c.IdLabel;
                List<HidDeviceInfo> list;
                if (!groups.TryGetValue(gk, out list)) { list = new List<HidDeviceInfo>(); groups[gk] = list; order.Add(gk); }
                list.Add(c);
            }

            Dictionary<string, DeviceEntry> byKey = new Dictionary<string, DeviceEntry>(StringComparer.OrdinalIgnoreCase);
            List<string> keyOrder = new List<string>();
            foreach (string gk in order)
            {
                List<HidDeviceInfo> cols = groups[gk];
                HidDeviceInfo shortC = null, longC = null;
                ushort pid = cols[0].Pid;
                foreach (HidDeviceInfo c in cols)
                {
                    bool pt = HasPassthroughCollections(c.Pid);
                    if (shortC == null && IsShort(c, pt)) shortC = c;
                    if (longC == null && IsLong(c, pt)) longC = c;
                }
                if (shortC == null && longC == null) continue;
                result.HandledContainers.Add(gk);
                PollDevice(result, byKey, keyOrder, gk, pid, shortC, longC);
            }
            foreach (string k in keyOrder) result.Devices.Add(byKey[k]);
            return result;
        }

        static void PollDevice(LogitechResult result, Dictionary<string, DeviceEntry> byKey, List<string> keyOrder,
            string groupKey, ushort pid, HidDeviceInfo shortC, HidDeviceInfo longC)
        {
            HidppLink h = new HidppLink();
            if (!h.Open(shortC, longC)) { h.Dispose(); return; }
            try
            {
                HidDeviceInfo main = longC != null ? longC : shortC;
                string product = DeviceClassifier.BestProductName(main);
                if (DeviceClassifier.IsGenericHidName(product)) product = "";
                string prodLower = product.ToLowerInvariant();
                bool isReceiver = prodLower.Contains("receiver");
                bool passthrough = IsPassthroughDongle(pid);
                bool bluetooth = HidEnumerator.IsBluetoothHidPath(main.Path);

                List<byte> indices = new List<byte>();
                byte[] p; byte err; bool timedOut;
                if (passthrough)
                {
                    indices.Add(1);
                }
                else
                {
                    bool direct = bluetooth;
                    if (!direct && !isReceiver)
                    {
                        int r = h.Request(0xFF, 0x00, 0x1D, new byte[] { 0, 0, 0x5A }, out p, out err, false, 400, out timedOut);
                        if (r == 1 && p != null && p.Length >= 3 && p[0] >= 2) direct = true;
                    }
                    if (direct) indices.Add(0xFF);
                    else { indices.Add(1); indices.Add(2); indices.Add(3); indices.Add(4); indices.Add(5); indices.Add(6); }
                }

                bool wakeRetryAvailable = pid == 0xC534;
                bool any = false;
                for (int ii = 0; ii < indices.Count; ii++)
                {
                    byte idx = indices[ii];
                    string name = (idx == 0xFF && product.Length > 0) ? product : "Logitech wireless device";
                    DeviceKind kind = passthrough ? DeviceKind.Mouse : TextUtil.GuessKind(name);
                    int pingTimeout = idx == 0xFF ? 400 : 1000;
                    int r = h.Request(idx, 0x00, 0x1D, new byte[] { 0, 0, 0x5A }, out p, out err, false, pingTimeout, out timedOut);
                    if (idx != 0xFF && wakeRetryAvailable && r == -1 && timedOut)
                    {
                        wakeRetryAvailable = false;
                        r = h.Request(idx, 0x00, 0x1D, new byte[] { 0, 0, 0x5A }, out p, out err, false, pingTimeout, out timedOut);
                    }

                    bool found = false;
                    int percent = -1;
                    bool charging = false, full = false;
                    string unit = "";
                    if (r == 1 && p != null && p.Length >= 3 && p[0] >= 2)
                    {
                        ReadNameAndType(h, idx, ref name, ref kind);
                        found = ReadBattery20(h, idx, pid, out percent, out charging, out full);
                        if (found) unit = ReadUnitId20(h, idx);
                    }
                    else if (r == 0 && err == 0x01)
                    {
                        found = ReadBattery10(h, idx, out percent, out charging, out full);
                    }

                    if (!found) continue;
                    if (kind == DeviceKind.Other && longC != null && longC.UsagePage == 0xFF43) kind = DeviceKind.Headset;
                    if (kind == DeviceKind.Other) kind = TextUtil.GuessKind(name);
                    if (string.IsNullOrEmpty(name)) name = "Logitech device";

                    DeviceEntry e = new DeviceEntry();
                    e.Key = unit.Length > 0 ? "logi:unit:" + unit : "logi:" + groupKey + ":" + idx.ToString();
                    e.GroupKey = groupKey;
                    e.ContainerId = idx == 0xFF ? groupKey : "";
                    e.Name = name;
                    e.Kind = kind;
                    e.Percent = percent;
                    e.Charging = charging;
                    e.Full = full;
                    e.Online = true;
                    e.Protocol = "Logitech HID++";
                    if (idx == 0xFF)
                        e.Source = bluetooth ? "Logitech HID++ · Bluetooth" : "Logitech HID++ · USB";
                    else
                        e.Source = "Logitech HID++ · ресивер, слот " + idx.ToString();
                    e.Detail = idx == 0xFF ? "HID++ 2.0 / 1.0" : "HID++ · слот " + idx.ToString() + (unit.Length > 0 ? " · unit " + unit : "");

                    DeviceEntry old;
                    if (byKey.TryGetValue(e.Key, out old))
                    {
                        if ((e.HasLevel && !old.HasLevel) || (e.HasLevel == old.HasLevel && e.Charging && !old.Charging))
                            byKey[e.Key] = e;
                    }
                    else
                    {
                        byKey[e.Key] = e;
                        keyOrder.Add(e.Key);
                    }
                    any = true;
                }
                if (any) result.HandledContainers.Add(groupKey);
            }
            catch { }
            finally { h.Dispose(); }
        }
    }
}
