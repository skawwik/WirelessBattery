using System;
using System.Collections.Generic;
using System.Threading;

namespace WirelessCharge
{
    public sealed class ProbeResult
    {
        public bool Answered;
        public int Percent = -1;
        public bool Charging;
        public bool Full;
        public bool Offline;
        public bool HasLevel { get { return Answered && !Offline && Percent >= 0 && Percent <= 100; } }
    }

    /// <summary>Чтение батареи для семейств 2.4 ГГц-протоколов. Каждый метод открывает своё HID-соединение.</summary>
    public static class VendorReaders
    {
        public const string Compx = "Compx";
        public const string Bitmouse = "Bitmouse";
        public const string Semico = "Semico";
        public const string SemicoMouse = "SemicoMouse";
        public const string Telink = "Telink";
        public const string Sinowealth = "Sinowealth";
        public const string Evision = "Evision";
        public const string EvisionMouse = "EvisionMouse";
        public const string Iqunix = "Iqunix";
        public const string NuPhy = "NuPhy";
        public const string Launcher = "Launcher";
        public const string Icarus = "Icarus";
        public const string CBMouse = "CBMouse";
        public const string Blk = "Blk";
        public const string Xiberia = "Xiberia";
        public const string Race = "Race";
        public const string Raigor = "Raigor";
        public const string DriverCore = "DriverCore";
        public const string Nordic = "Nordic";
        public const string Yjx = "Yjx";
        public const string Holtek = "Holtek";
        public const string NearLink = "NearLink";
        public const string Hecate = "Hecate";
        public const string Feature09 = "Feature09";

        /// <summary>Порядок автоопределения (как в проверенной политике: точные раскладки коллекций).</summary>
        public static readonly string[] AutoOrder = new string[]
        {
            Compx, Bitmouse, Semico, Telink, Sinowealth, Evision, NuPhy, Launcher, Icarus, CBMouse,
            Blk, Xiberia, Race, Raigor, DriverCore, Nordic, Yjx, Holtek
        };

        public static string Label(string family)
        {
            switch (family)
            {
                case "Compx": return "Compx";
                case "Bitmouse": return "ATK BitMouse";
                case "Semico": case "SemicoMouse": return "Semico";
                case "Telink": return "Telink";
                case "Sinowealth": return "Sinowealth";
                case "Evision": case "EvisionMouse": return "EVision";
                case "Iqunix": return "IQUNIX";
                case "NuPhy": return "NuPhy";
                case "Launcher": return "Launcher / NRF";
                case "Icarus": return "ICARUS";
                case "CBMouse": return "CBMouse";
                case "Blk": return "BLK";
                case "Xiberia": return "XIBERIA";
                case "Race": return "Airoha RACE";
                case "Raigor": return "Raigor";
                case "DriverCore": return "DriverCore";
                case "Nordic": return "Nordic status";
                case "Yjx": return "YJX";
                case "Holtek": return "ATK Holtek";
                case "NearLink": return "NearLink";
                case "Hecate": return "HECATE";
                case "Feature09": return "Feature 09";
                default: return family;
            }
        }

        public static DeviceKind DefaultKind(string family)
        {
            switch (family)
            {
                case "Semico": case "Evision": case "Iqunix": case "NuPhy": case "Feature09":
                    return DeviceKind.Keyboard;
                case "Blk": case "Xiberia": case "Race": case "Hecate":
                    return DeviceKind.Headset;
                default:
                    return DeviceKind.Mouse;
            }
        }

        public static bool IsKnownFamily(string family)
        {
            switch (family)
            {
                case Compx: case Bitmouse: case Semico: case SemicoMouse: case Telink: case Sinowealth:
                case Evision: case EvisionMouse: case Iqunix: case NuPhy: case Launcher: case Icarus:
                case CBMouse: case Blk: case Xiberia: case Race: case Raigor: case DriverCore:
                case Nordic: case Yjx: case Holtek: case NearLink: case Hecate: case Feature09:
                    return true;
            }
            return false;
        }

        public static bool Matches(string family, HidDeviceInfo c)
        {
            if (c == null || !IsKnownFamily(family)) return false;
            switch (family)
            {
                case Compx: return At(c, 0xFF02, 0x0002) && c.InputLen == 17 && c.OutputLen == 17;
                case Bitmouse: return At(c, 0xFF05, 0x0001) && c.InputLen == 64 && c.OutputLen == 64;
                case Semico: case SemicoMouse: return c.InterfaceNumber == 0 && At(c, 0xFF02, 0x0002) && c.InputLen == 65 && c.OutputLen == 65;
                case Telink: return At(c, 0x008C, 0x0001) && c.InputLen == 33 && c.OutputLen == 33 && c.FeatureLen == 1001;
                case Sinowealth: return c.InterfaceNumber == 1 && At(c, 0xFF00, 0x0001) && c.FeatureLen == 8 && c.InputLen == 0 && c.OutputLen == 0;
                case Evision: case EvisionMouse: case Iqunix: return At(c, 0xFF1C, 0x0092) && c.InputLen == 64 && c.OutputLen == 64;
                case NuPhy: return c.Vid == 0x19F5 && c.UsagePage == 0x0001 && c.Usage == 0x0000 && c.InputLen == 65 && c.OutputLen == 65 && c.FeatureLen == 0;
                case Launcher: return At(c, 0xFF0A, 0x0001) && c.InputLen == 65 && c.OutputLen == 65;
                case Icarus: return At(c, 0xFFB2, 0x0001) && c.InputLen == 64 && c.OutputLen == 64;
                case CBMouse: return At(c, 0xFF02, 0x0000) && c.InputLen == 33 && c.OutputLen == 33;
                case Blk: return At(c, 0xFF90, 0x0001) && c.InputLen == c.OutputLen && (c.InputLen == 64 || c.InputLen == 65) && c.FeatureLen == 0;
                case Xiberia: return c.Vid == 0x36F9 && (c.UsagePage == 0xFF90 || c.UsagePage == 0xFF82) && c.Usage == 0x0001 && c.InputLen == 64 && c.OutputLen == 64;
                case Race: return At(c, 0xFF13, 0x0001) && c.InputLen == 62 && c.OutputLen == 62;
                case Raigor: return At(c, 0xFFB5, 0x0001) && c.InputLen == 8 && c.OutputLen == 8;
                case DriverCore: return At(c, 0xFFFF, 0x0000) && c.InputLen == 0 && c.OutputLen == 0 && c.FeatureLen == 65;
                case Nordic: return At(c, 0xFFA0, 0x0001) && c.InputLen == 0 && c.OutputLen == 0 && c.FeatureLen == 74;
                case Yjx: return At(c, 0xFF01, 0x0010) && c.InputLen == 65 && c.OutputLen == 65;
                case Holtek: return At(c, 0xFF10, 0x0001) && c.InputLen == 65 && c.OutputLen == 65 && c.FeatureLen == 9;
                case NearLink: return At(c, 0xFFA0, 0x0002) && c.InputLen == 64 && (c.OutputLen == 64 || c.OutputLen == 256);
                case Hecate: return At(c, 0xFF02, 0x0002) && c.InputLen == 64 && c.OutputLen == 64;
                case Feature09: return c.InterfaceNumber == 1 && At(c, 0xFF02, 0x0002) && c.FeatureLen == 520 && c.InputLen == 8 && c.OutputLen == 0;
            }
            return false;
        }

        static bool At(HidDeviceInfo c, ushort page, ushort usage)
        {
            return c.UsagePage == page && c.Usage == usage;
        }

        static int Now() { return Environment.TickCount; }
        static int Since(int start) { return unchecked(Environment.TickCount - start); }

        static bool PollRead(HidIo d, int totalMs, int perReadMax, Predicate<byte[]> accept, out byte[] reply)
        {
            reply = null;
            int start = Now();
            while (true)
            {
                int left = totalMs - Since(start);
                if (left <= 0) return false;
                int wait = perReadMax > 0 && perReadMax < left ? perReadMax : left;
                byte[] r;
                int n = d.Read(wait, out r);
                if (n < 0) return false;
                if (accept(r)) { reply = r; return true; }
            }
        }

        /// <summary>Основная точка входа: известное семейство (каталог) или автоопределение.</summary>
        public static ProbeResult Read(string family, HidDeviceInfo c)
        {
            return Read(family, c, false);
        }

        public static ProbeResult Read(string family, HidDeviceInfo c, bool knownVendor)
        {
            try
            {
                switch (family)
                {
                    case Compx: return ReadCompx(c);
                    case Bitmouse: return ReadBitmouse(c);
                    case Semico: case SemicoMouse: return ReadSemico(c);
                    case Telink: return ReadTelink(c);
                    case Sinowealth: return ReadSinowealth(c);
                    case Evision: return ReadEvision(c);
                    case EvisionMouse: return ReadEvisionMouse(c);
                    case Iqunix: return ReadIqunix(c);
                    case NuPhy: return ReadNuPhy(c);
                    case Launcher: return ReadLauncher(c);
                    case Icarus: return ReadIcarus(c);
                    case CBMouse: return ReadCBMouse(c);
                    case Blk: return ReadBlk(c, knownVendor);
                    case Xiberia: return ReadXiberia(c);
                    case Race: return ReadRace(c);
                    case Raigor: return ReadRaigor(c);
                    case DriverCore: return ReadDriverCore(c);
                    case Nordic: return ReadNordic(c);
                    case Yjx: return ReadYjx(c);
                    case Holtek: return ReadHoltek(c);
                    case NearLink: return ReadNearLink(c);
                    case Hecate: return ReadHecate(c);
                }
            }
            catch { }
            return new ProbeResult();
        }

        // ---------------- Compx / Kysona: 17-байтовые отчёты 08 ----------------

        static byte CompxChecksum(byte[] b)
        {
            int sum = 0;
            for (int i = 0; i < 16; i++) sum += b[i];
            return unchecked((byte)(0x55 - sum));
        }

        static bool QueryCompx(HidIo d, byte cmd, out byte[] reply)
        {
            reply = null;
            byte[] req = new byte[17];
            req[0] = 0x08; req[1] = cmd; req[16] = CompxChecksum(req);
            d.Flush();
            if (!d.Write(req)) return false;
            return PollRead(d, 500, 0, delegate(byte[] r)
            {
                return r.Length >= 17 && r[0] == 0x08 && r[1] == cmd && r[16] == CompxChecksum(r);
            }, out reply);
        }

        static ProbeResult ReadCompx(HidDeviceInfo c)
        {
            ProbeResult res = new ProbeResult();
            using (HidIo d = HidIo.Open(c.Path, false))
            {
                if (d == null) return res;
                byte[] r;
                bool answered = false, online = false;
                if (QueryCompx(d, 0x03, out r))
                {
                    answered = true;
                    online = r[6] != 0;
                }
                if ((!answered || online) && QueryCompx(d, 0x04, out r))
                {
                    answered = true;
                    online = true;
                    res.Answered = true;
                    if (r[6] <= 100) res.Percent = r[6];
                    res.Charging = r[7] != 0;
                    return res;
                }
                if (answered)
                {
                    res.Answered = true;
                    res.Offline = !online;
                }
            }
            return res;
        }

        // ---------------- ATK BitMouse: FF05:0001, 64/64 ----------------

        static int BitmouseQuery(HidIo d, byte cmd)
        {
            byte[] req = new byte[64];
            req[0] = 0x08; req[2] = 0x72; req[3] = 0x02; req[5] = 0x01; req[6] = cmd; req[7] = 0x01;
            int sum = 0;
            for (int i = 2; i < req.Length; i++) sum += req[i];
            req[1] = (byte)(sum & 0xFF);
            d.Flush();
            if (!d.Write(req)) return -1;
            byte[] reply;
            bool ok = PollRead(d, 700, 0, delegate(byte[] r)
            {
                return r.Length >= 8 && r[0] == 0x08 && r[1] == 0x72 && r[5] == cmd && r[2] != 0xFF;
            }, out reply);
            return ok ? reply[7] : -1;
        }

        static ProbeResult ReadBitmouse(HidDeviceInfo c)
        {
            ProbeResult res = new ProbeResult();
            using (HidIo d = HidIo.Open(c.Path, false))
            {
                if (d == null) return res;
                int level = BitmouseQuery(d, 0x07);
                if (level < 1 || level > 100) return res;
                res.Answered = true;
                res.Percent = level;
                res.Charging = BitmouseQuery(d, 0x0F) == 1;
            }
            return res;
        }

        // ---------------- Semico: FF02:0002, 65/65, iface 0 ----------------

        static ProbeResult ReadSemico(HidDeviceInfo c)
        {
            ProbeResult res = new ProbeResult();
            using (HidIo d = HidIo.Open(c.Path, false))
            {
                if (d == null) return res;
                byte[] req = new byte[65];
                req[0] = 0x00; req[1] = 0xAA; req[2] = 0x55; req[3] = 0xCC; req[4] = 0x33; req[5] = 0x0E;
                d.Flush();
                if (!d.Write(req)) return res;
                int start = Now();
                byte[] r;
                while (true)
                {
                    int left = 600 - Since(start);
                    if (left <= 0) return res;
                    int n = d.Read(left, out r);
                    if (n < 0) return res;
                    if (r.Length < 7 || r[0] != 0xAA || r[1] != 0x55 || r[2] != 0xCC || r[3] != 0x33 || r[4] != 0x0E) continue;
                    res.Answered = true;
                    if (r[5] > 100 || r[6] > 3) return res; // повреждённый кадр
                    if (r[6] == 0) { res.Offline = true; return res; }
                    res.Percent = r[5];
                    return res;
                }
            }
        }

        // ---------------- Telink: 008C:0001, 33/33, feature 1001 ----------------

        static ProbeResult ReadTelink(HidDeviceInfo c)
        {
            ProbeResult res = new ProbeResult();
            using (HidIo d = HidIo.Open(c.Path, true))
            {
                if (d == null) return res;
                byte[] req = new byte[21];
                req[0] = 0x51; req[1] = 0x06;
                if (!d.SetFeature(req, 21)) return res;
                int start = Now();
                for (int attempt = 0; attempt < 12 || Since(start) < 200; attempt++)
                {
                    if (Since(start) > 260) break;
                    Thread.Sleep(10);
                    byte[] r;
                    if (!d.GetFeature(0x51, 21, out r) || r.Length < 13) continue;
                    if (r[0] != 0x51 || r[1] != 0x06 || r[2] != 0x01) continue;
                    if ((ushort)(r[4] | (r[5] << 8)) != c.Vid) continue;
                    int mode = r[10] & 7;
                    if (mode > 1) continue;
                    bool connected = mode == 0 || (r[10] & 8) != 0;
                    if (connected && (r[11] > 100 || r[12] > 1)) continue;
                    res.Answered = true;
                    if (!connected) { res.Offline = true; return res; }
                    res.Percent = r[11];
                    res.Charging = r[12] == 1;
                    return res;
                }
            }
            return res;
        }

        // ---------------- Sinowealth: FF00:0001 iface 1, feature 8 ----------------

        static bool SinowealthQuery(HidIo d, byte cmd, out byte[] reply)
        {
            reply = null;
            byte[] req = new byte[8];
            req[0] = 0x05; req[1] = cmd;
            if (!d.SetFeature(req, 8)) return false;
            Thread.Sleep(100);
            if (!d.GetFeature(0x05, 8, out reply) || reply.Length != 8 || reply[0] != 0x05 || reply[1] != cmd) return false;
            return true;
        }

        static ProbeResult ReadSinowealth(HidDeviceInfo c)
        {
            ProbeResult res = new ProbeResult();
            using (HidIo d = HidIo.Open(c.Path, true))
            {
                if (d == null) return res;
                byte[] link, battery;
                if (!SinowealthQuery(d, 0x80, out link) || link[2] != 1) return res;
                res.Answered = true;
                if (!SinowealthQuery(d, 0x90, out battery) || battery[2] != 0x11 || battery[3] > 100)
                {
                    res.Offline = true;
                    return res;
                }
                res.Percent = battery[3];
            }
            return res;
        }

        // ---------------- EVision / EVisionMouse / IQUNIX: FF1C:0092, 64/64 ----------------

        static int _evisionId = 0;

        static int NextEvisionId()
        {
            int v = Interlocked.Increment(ref _evisionId);
            int id = v & 0xFFFF;
            if (id == 0) id = 1;
            return id;
        }

        static ProbeResult EvisionCore(HidDeviceInfo c, byte kindByte, bool requireKind, bool iqunix, bool chargingFlag)
        {
            ProbeResult res = new ProbeResult();
            using (HidIo d = HidIo.Open(c.Path, false))
            {
                if (d == null) return res;
                int attempts = iqunix ? 1 : 2;
                for (int attempt = 0; attempt < attempts; attempt++)
                {
                    int id = iqunix ? 0 : NextEvisionId();
                    byte lo = (byte)(id & 0xFF), hi = (byte)((id >> 8) & 0xFF);
                    byte[] req = new byte[64];
                    req[0] = 0x04; req[1] = lo; req[2] = hi; req[3] = 0x1A; req[4] = kindByte;
                    d.Flush();
                    if (!d.Write(req)) continue;
                    int start = Now();
                    int total = iqunix ? 1000 : 500;
                    while (true)
                    {
                        int left = total - Since(start);
                        if (left <= 0) break;
                        byte[] r;
                        int n = d.Read(left, out r);
                        if (n < 0) break;
                        if (r.Length < 10 || r[0] != 0x04 || r[3] != 0x1A) continue;
                        if (r[8] > 100) continue;
                        if (iqunix)
                        {
                            if (r[5] != 0 || r[6] != 0 || r[7] != 1) continue;
                            res.Answered = true; res.Percent = r[8];
                            return res;
                        }
                        if (r[1] != lo || r[2] != hi) continue;
                        if (requireKind)
                        {
                            if (r[4] != 0 || r[5] != 0 || r[6] != 0 || r[7] != 0) continue;
                        }
                        else
                        {
                            if (r[5] != 0 || r[6] != 0) continue;
                        }
                        if (chargingFlag && r[9] > 2) continue;
                        if (!chargingFlag && r[4] != 0 && r[5] != 0 && r[6] != 0 && r[7] != 0) { }
                        res.Answered = true;
                        res.Percent = r[8];
                        res.Charging = chargingFlag && r[9] != 0;
                        return res;
                    }
                }
            }
            return res;
        }

        static ProbeResult ReadEvision(HidDeviceInfo c)
        {
            // Клавиатуры: запрос 04 <id> 1A, ответ 04 <id> 1A 00 00 00 00 <pct> <charge>.
            return EvisionCore(c, 0x00, true, false, true);
        }

        static ProbeResult ReadEvisionMouse(HidDeviceInfo c)
        {
            // Мыши на EVision-ресиверах: байт 4 = 02, уровень и флаг зарядки в bytes 8/9.
            return EvisionCore(c, 0x02, false, false, true);
        }

        static ProbeResult ReadIqunix(HidDeviceInfo c)
        {
            // IQUNIX: запрос без id; в ответе байт 7 = 01, уровень в байте 8.
            return EvisionCore(c, 0x00, false, true, false);
        }

        // ---------------- NuPhy: 19F5, 0001:0000, 65/65 ----------------

        static ProbeResult ReadNuPhy(HidDeviceInfo c)
        {
            ProbeResult res = new ProbeResult();
            using (HidIo d = HidIo.Open(c.Path, false))
            {
                if (d == null) return res;
                d.Flush();
                byte[] req = new byte[] { 0x00, 0x55, 0x05, 0x00, 0x21, 0x01, 0x20, 0x00, 0x00 };
                if (!d.Write(req, 400)) return res;
                byte[] reply;
                bool ok = PollRead(d, 400, 0, delegate(byte[] r)
                {
                    if (r.Length != 64 || r[0] != 0xAA || r[1] != 0x05 || r[2] != 0 || r[4] != 0x01 || r[5] != 0x20 || r[6] != 0 || r[7] != 0)
                        return false;
                    int sum = 0;
                    for (int i = 4; i < r.Length; i++) sum += r[i];
                    return (sum & 0xFF) == r[3] && (r[8] & 0x7F) <= 100;
                }, out reply);
                if (ok)
                {
                    res.Answered = true;
                    res.Percent = reply[8] & 0x7F;
                    res.Charging = (reply[8] & 0x80) != 0;
                }
            }
            return res;
        }

        // ---------------- Launcher / Darmoshark NRF: FF0A:0001, 65/65 ----------------

        static byte NrfChecksum(byte[] frame, int length)
        {
            int sum = 0;
            for (int i = 0; i < length - 1; i++) sum += frame[i];
            return unchecked((byte)((0xA1 - sum) & 0xFF));
        }

        static bool LauncherQuery(HidIo d, byte command, out byte[] reply)
        {
            reply = null;
            byte[] payload = new byte[64];
            payload[0] = command; payload[2] = 0x81; payload[3] = 0x01;
            payload[63] = NrfChecksum(payload, 64);
            byte[] request = new byte[65];
            request[0] = 0x00;
            Array.Copy(payload, 0, request, 1, 64);
            d.Flush();
            if (!d.Write(request)) return false;
            byte[] raw;
            bool got = PollRead(d, 600, 0, delegate(byte[] r)
            {
                if (r.Length < 13) return false;
                int offset = (r.Length == 65 && r[0] == 0x00) ? 1 : 0;
                if (r.Length - offset < 13) return false;
                return r[offset] == command && r[offset + 3] == 0x01;
            }, out raw);
            if (!got) return false;
            int off = (raw.Length == 65 && raw[0] == 0x00) ? 1 : 0;
            int len = Math.Min(64, raw.Length - off);
            reply = new byte[len];
            Array.Copy(raw, off, reply, 0, len);
            return true;
        }

        static ProbeResult ReadLauncher(HidDeviceInfo c)
        {
            ProbeResult res = new ProbeResult();
            using (HidIo d = HidIo.Open(c.Path, false))
            {
                if (d == null) return res;
                byte[] reply;
                // 1) Darmoshark / WAIZOWL: 41 00 81 01 -> 41 00 8C/8E 01, сумма всего кадра 0xA1, уровень в байте 6.
                if (LauncherQuery(d, 0x41, out reply) && reply.Length >= 64)
                {
                    if (reply[2] == 0x8C && reply[3] == 0x01 && reply[63] == NrfChecksum(reply, 64) && reply[6] <= 100)
                    {
                        res.Answered = true; res.Percent = reply[6]; res.Charging = false;
                        return res;
                    }
                }
                // 2) Keychron 4K: пробный запрос 01, затем 41.
                if (!LauncherQuery(d, 0x01, out reply) || reply.Length < 8) return res;
                int tag = reply[6] | (reply[7] << 8);
                if (tag == 0x3434 || tag == 0x362D) return res; // 8K-раскладка, не декодируем
                if (!LauncherQuery(d, 0x41, out reply) || reply.Length < 7) return res;
                if (reply[6] < 1 || reply[6] > 100) return res;
                res.Answered = true;
                res.Percent = reply[6];
                res.Charging = reply[5] != 0;
            }
            return res;
        }

        // ---------------- ICARUS: FFB2:0001, 64/64 ----------------

        static ProbeResult ReadIcarus(HidDeviceInfo c)
        {
            ProbeResult res = new ProbeResult();
            using (HidIo d = HidIo.Open(c.Path, false))
            {
                if (d == null) return res;
                d.Flush();
                byte[] req = new byte[64];
                req[0] = 0x06; req[1] = 0x05;
                byte[] reply;
                int n = d.SetOutputAndRead(req, out reply, 500);
                if (n < 14 || reply == null || reply.Length < 14) return res;
                if (reply[0] != 0x06 || reply[1] != 0x05 || reply[2] != 0x26 || reply[13] > 100) return res;
                res.Answered = true;
                res.Percent = reply[13];
            }
            return res;
        }

        // ---------------- CBMouse: FF02:0000, 33/33 ----------------

        static int SumRange(byte[] b, int from, int toExclusive)
        {
            int s = 0;
            for (int i = from; i < toExclusive; i++) s += b[i];
            return s & 0xFF;
        }

        static bool CbmousePayload(byte command, byte[] r, ProbeResult res)
        {
            if (r.Length < 32) return false;
            bool nonZero = false;
            for (int i = 4; i <= 30; i++) if (r[i] != 0) { nonZero = true; break; }
            if (!nonZero) return false;
            if (r[14] == 0) { res.Answered = true; res.Offline = true; return true; } // data[10] = признак связи
            if (r[13] > 100) return false;                                           // data[9] = уровень
            res.Answered = true;
            if (command == 0x30)
            {
                bool charging = r[12] == 1; // data[8] = состояние заряда
                res.Charging = charging;
                res.Percent = charging ? -1 : r[13];
            }
            else
            {
                res.Charging = r[12] != 0;
                res.Percent = r[13];
            }
            return true;
        }

        static ProbeResult ReadCBMouse(HidDeviceInfo c)
        {
            ProbeResult res = new ProbeResult();
            using (HidIo d = HidIo.Open(c.Path, false))
            {
                if (d == null) return res;
                byte[] req = new byte[33];
                req[0] = 0x00; req[1] = 0x30; req[3] = 0x01;
                d.Flush();
                if (!d.Write(req)) return res;
                int start = Now();
                bool sc580Answered = false;
                while (true)
                {
                    int left = 1000 - Since(start);
                    if (left <= 0) break;
                    byte[] r;
                    int n = d.Read(left, out r);
                    if (n < 0) break;
                    if (r.Length < 32) continue;
                    if (r[0] == 0xD1 || r[0] == 0xD2) continue;
                    if (r[0] != 0x30) continue;
                    if (r[1] == 2) { sc580Answered = true; res.Answered = true; res.Offline = true; break; }
                    if (r[1] == 0)
                    {
                        if (r[31] != SumRange(r, 4, 31)) continue;
                        sc580Answered = true;
                        CbmousePayload(0x30, r, res);
                        break;
                    }
                    if (r[1] == 1 || r[1] == 3) { sc580Answered = true; break; }
                }
                if (sc580Answered) return res;

                // AJAZZ AJ179: команда 10.
                req = new byte[33];
                req[0] = 0x00; req[1] = 0x10;
                d.Flush();
                if (!d.Write(req)) return res;
                start = Now();
                while (true)
                {
                    int left = 1500 - Since(start);
                    if (left <= 0) break;
                    byte[] r;
                    int n = d.Read(left, out r);
                    if (n < 0) break;
                    if (r.Length < 32 || r[0] != 0x10 || r[1] != 0) continue;
                    if (r[31] != SumRange(r, 4, 31)) continue;
                    if (CbmousePayload(0x10, r, res)) return res;
                }
            }
            return res;
        }

        // ---------------- BLK / XIBERIA headset: FF90:0001, 64/64 ----------------

        static ProbeResult ReadBlk(HidDeviceInfo c, bool acceptUnset)
        {
            ProbeResult res = new ProbeResult();
            using (HidIo d = HidIo.Open(c.Path, false))
            {
                if (d == null) return res;
                for (int attempt = 0; attempt < 2; attempt++)
                {
                    d.Flush();
                    if (!d.Write(new byte[] { 0x55, 0x65, 0x01 })) return res;
                    int start = Now();
                    while (true)
                    {
                        int left = 1000 - Since(start);
                        if (left <= 0) break;
                        byte[] r;
                        int n = d.Read(left, out r);
                        if (n < 0) break;
                        if (r.Length >= 2 && r[0] == 0x55 && r[1] == 0x0A)
                        {
                            res.Answered = true; res.Offline = true; return res;
                        }
                        if (r.Length < 4 || r[0] != 0x55 || r[1] != 0x65) continue;
                        int state = r[3];
                        if (state == 0x1A) { res.Answered = true; res.Offline = true; return res; }
                        bool unset = acceptUnset && state == 0 && r[2] >= 1;
                        if (!unset && state != 2 && state != 3 && state != 4) continue;
                        if (r[2] > 100) continue;
                        res.Answered = true;
                        res.Percent = r[2];
                        res.Charging = state == 3;
                        res.Full = state == 4;
                        return res;
                    }
                }
            }
            return res;
        }

        static ProbeResult ReadXiberia(HidDeviceInfo c)
        {
            ProbeResult res = new ProbeResult();
            using (HidIo d = HidIo.Open(c.Path, false))
            {
                if (d == null) return res;
                byte[] req = new byte[64];
                req[0] = 0x55; req[1] = 0x65; req[2] = 0x01;
                d.Flush();
                if (!d.Write(req)) return res;
                int start = Now();
                while (true)
                {
                    int left = 1000 - Since(start);
                    if (left <= 0) break;
                    byte[] r;
                    int n = d.Read(left, out r);
                    if (n < 0) break;
                    if (r.Length < 4 || r[0] != 0x55 || r[1] != 0x65 || r[2] > 100) continue;
                    if (r[3] == 2)
                    {
                        res.Answered = true; res.Percent = r[2]; res.Charging = false; return res;
                    }
                    if (r[3] == 0 && r[2] > 1)
                    {
                        // Зарядка по кабелю: уровень в этом состоянии не подтверждён.
                        res.Answered = true; res.Percent = -1; res.Charging = true; return res;
                    }
                }
            }
            return res;
        }

        // ---------------- Airoha RACE: FF13:0001, 62/62 ----------------

        static int RaceLevel(byte[] r)
        {
            if (r == null || r.Length < 9 || r[0] != 0x07) return -1;
            int i = 3;
            while (i + 6 <= r.Length)
            {
                if (r[i] != 0x05) { i++; continue; }
                int len = r[i + 2] | (r[i + 3] << 8);
                if (len < 2 || i + 4 + len > r.Length) break;
                int op = r[i + 4] | (r[i + 5] << 8);
                if (r[i + 1] == 0x5D && op == 0x0CD6 && len >= 5 && r[i + 6] == 0 && r[i + 8] <= 100)
                    return r[i + 8];
                i += 4 + len;
            }
            return -1;
        }

        static ProbeResult ReadRace(HidDeviceInfo c)
        {
            ProbeResult res = new ProbeResult();
            using (HidIo d = HidIo.Open(c.Path, false))
            {
                if (d == null) return res;
                byte[] before;
                bool hadBefore = d.GetInputReport(0x07, 62, out before);
                byte[] req = new byte[62];
                byte[] ask = new byte[] { 0x06, 0x07, 0x80, 0x05, 0x5A, 0x03, 0x00, 0xD6, 0x0C, 0x00 };
                Array.Copy(ask, req, ask.Length);
                if (!d.Write(req)) return res;
                for (int i = 0; i < 12; i++)
                {
                    Thread.Sleep(60);
                    byte[] r;
                    if (!d.GetInputReport(0x07, 62, out r)) continue;
                    if (hadBefore && BytesEqual(r, before) && i + 1 < 12) continue;
                    int level = RaceLevel(r);
                    if (level >= 0) { res.Answered = true; res.Percent = level; return res; }
                }
            }
            return res;
        }

        static bool BytesEqual(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        // ---------------- Raigor: FFB5:0001, 8/8 ----------------

        static ProbeResult ReadRaigor(HidDeviceInfo c)
        {
            ProbeResult res = new ProbeResult();
            using (HidIo d = HidIo.Open(c.Path, false))
            {
                if (d == null) return res;
                d.Flush();
                if (!d.Write(new byte[] { 0xB5, 0x05, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 })) return res;
                int start = Now();
                while (true)
                {
                    int left = 1200 - Since(start);
                    if (left <= 0) break;
                    byte[] r;
                    int n = d.Read(Math.Min(left, 200), out r);
                    if (n < 0) break;
                    if (r.Length != 8 || r[0] != 0xB5) continue;
                    if (r[1] == 0x05 && r[2] == 0x94 && r[3] == 0x04)
                    {
                        if (r[6] <= 100) { res.Answered = true; res.Percent = r[6]; return res; }
                    }
                    if (r[1] == 0x67 && r[7] <= 100)
                    {
                        res.Answered = true; res.Percent = r[7]; return res;
                    }
                }
            }
            return res;
        }

        // ---------------- DriverCore: FFFF:0000, feature 65 ----------------

        static ProbeResult ReadDriverCore(HidDeviceInfo c)
        {
            ProbeResult res = new ProbeResult();
            using (HidIo d = HidIo.Open(c.Path, true))
            {
                if (d == null) return res;
                byte[] req = new byte[65];
                req[3] = 0x02; req[4] = 0x02; req[6] = 0x83;
                if (!d.SetFeature(req, 65)) return res;
                Thread.Sleep(100);
                byte[] r;
                if (!d.GetFeature(0x00, 65, out r) || r.Length < 10) return res;
                int chg, pct;
                if (r[1] == 0xA1 && r[4] == 0x02 && r[6] == 0x83) { chg = r[7]; pct = r[8]; }
                else if (r[0] == 0xA1 && r[3] == 0x02 && r[5] == 0x83) { chg = r[6]; pct = r[7]; }
                else return res;
                if (pct > 100) return res;
                res.Answered = true;
                res.Charging = chg == 1;
                if (pct == 0)
                {
                    // 0 у ресивера означает, что мышь не привязана/спит; не показываем ложный ноль.
                    res.Percent = -1;
                    res.Offline = !res.Charging;
                }
                else res.Percent = pct;
            }
            return res;
        }

        // ---------------- Nordic status (Sprime / Ninjutso): FFA0:0001, feature 74 ----------------

        static ProbeResult ReadNordic(HidDeviceInfo c)
        {
            ProbeResult res = new ProbeResult();
            using (HidIo d = HidIo.Open(c.Path, true))
            {
                if (d == null) return res;
                byte[] req = new byte[32];
                req[0] = 0x05; req[1] = 0x15; req[4] = 0x01;
                bool cable = c.Pid == 0xAC11 || c.Pid == 0xAC12 || c.Pid == 0xAC13;
                for (int attempt = 0; attempt < 4; attempt++)
                {
                    if (attempt > 0) Thread.Sleep(90);
                    if (!d.SetFeature(req)) break;
                    Thread.Sleep(15);
                    byte[] r;
                    if (!d.GetFeature(0x05, out r) || r.Length < 13) continue;
                    if (r[0] != 0x05 || r[1] != 0x15 || r[9] > 100) continue;
                    res.Answered = true;
                    bool full = r[11] != 0;
                    bool connected = cable || r[12] != 0;
                    res.Offline = !connected;
                    res.Percent = !connected ? -1 : (full ? 100 : r[9]);
                    res.Charging = connected && r[10] != 0 && !full;
                    res.Full = connected && full;
                    if (connected) break;
                }
            }
            return res;
        }

        // ---------------- YJX (MCHOSE G3 / AJAZZ AJ139 / VGN): FF01:0010, 65/65 ----------------

        static ProbeResult ReadYjx(HidDeviceInfo c)
        {
            ProbeResult res = new ProbeResult();
            using (HidIo d = HidIo.Open(c.Path, false))
            {
                if (d == null) return res;
                d.Flush();
                if (!d.Write(new byte[] { 0x00, 0x55, 0x30, 0xA5, 0x0B, 0x2E, 0x01, 0x01, 0x01, 0x00, 0x00 })) return res;
                byte[] reply;
                bool ok = PollRead(d, 1000, 0, delegate(byte[] r)
                {
                    return r.Length >= 10 && r[0] == 0xAA && r[1] == 0x30 && r[8] >= 1 && r[8] <= 100;
                }, out reply);
                if (ok)
                {
                    res.Answered = true;
                    res.Percent = reply[8];
                    res.Charging = reply[9] == 1;
                }
            }
            return res;
        }

        // ---------------- ATK Holtek 8K: FF10:0001, 65/65, feature 9 ----------------

        static ProbeResult ReadHoltek(HidDeviceInfo c)
        {
            ProbeResult res = new ProbeResult();
            using (HidIo d = HidIo.Open(c.Path, false))
            {
                if (d == null) return res;
                d.Flush();
                if (!d.SetFeature(new byte[] { 0x00, 0x82 }, 9)) return res;
                byte[] reply;
                bool ok = PollRead(d, 700, 0, delegate(byte[] r) { return r.Length >= 10 && r[0] == 0x82; }, out reply);
                if (!ok) return res;
                res.Answered = true;
                if (reply[9] == 0) { res.Offline = true; return res; }
                int level = reply[8] & 0x7F;
                if (level < 1 || level > 100) { res.Answered = false; return res; }
                res.Percent = level;
                res.Charging = (reply[8] & 0x80) != 0;
            }
            return res;
        }

        // ---------------- NearLink: FFA0:0002, 64/64 (или выход 256) ----------------

        static ProbeResult ReadNearLink(HidDeviceInfo c)
        {
            ProbeResult res = new ProbeResult();
            using (HidIo d = HidIo.Open(c.Path, false))
            {
                if (d == null) return res;
                d.Flush();
                int outLen = c.OutputLen > 0 ? c.OutputLen : 64;
                byte[] req = new byte[outLen];
                req[0] = 0xA0; req[1] = 0x02;
                if (!d.Write(req)) return res;
                byte[] reply;
                bool ok = PollRead(d, 1000, 0, delegate(byte[] r)
                {
                    return r.Length >= 23 && r[0] == 0xA1 && r[1] == 0x02 && r[20] == 0x02 && r[21] == 0x25 &&
                           r[22] >= 1 && r[22] <= 100;
                }, out reply);
                if (ok)
                {
                    res.Answered = true;
                    res.Percent = reply[22];
                }
            }
            return res;
        }

        // ---------------- HECATE (Edifier) G5 Max: FF02:0002, 64/64 ----------------

        static ProbeResult ReadHecate(HidDeviceInfo c)
        {
            ProbeResult res = new ProbeResult();
            using (HidIo d = HidIo.Open(c.Path, false))
            {
                if (d == null) return res;
                byte[] reports = new byte[] { 0xD0, 0xE0 };
                byte[] kinds = new byte[] { 0x0A, 0x07 };
                for (int i = 0; i < reports.Length; i++)
                {
                    byte report = reports[i], kind = kinds[i];
                    if (!d.HasInputOutputReport(report)) continue;
                    d.Flush();
                    if (!d.Write(new byte[] { report, 0x35, 0xBB, 0x01 })) continue;
                    int start = Now();
                    while (true)
                    {
                        int left = 600 - Since(start);
                        if (left <= 0) break;
                        byte[] r;
                        int n = d.Read(left, out r);
                        if (n < 0) break;
                        if (r.Length < 8 || r[0] != report || r[1] != 0x35 || r[2] != 0xBB || r[3] != kind ||
                            r[4] != 0x00 || r[5] != 0x01 || r[6] < 1 || r[6] > 100) continue;
                        res.Answered = true;
                        res.Percent = r[6];
                        res.Charging = r[7] != 0;
                        return res;
                    }
                }
            }
            return res;
        }
    }
}
