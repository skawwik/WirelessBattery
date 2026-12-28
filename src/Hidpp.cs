using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace WirelessBattery
{
    public interface IHidppLink
    {
        void Send(byte[] report);
        byte[] Receive(int timeoutMs); // null = время вышло
        bool HasShort { get; }
    }

    /// <summary>Чтение заряда по протоколу Logitech HID++ 2.0. Только запросы чтения.</summary>
    public sealed class Hidpp
    {
        const byte Sw = 0x0A;
        readonly IHidppLink link;
        readonly byte slot;
        readonly int timeout;
        public Hidpp(IHidppLink link, byte slot, int timeoutMs = 700) { this.link = link; this.slot = slot; timeout = timeoutMs; }

        byte[] Call(byte feature, int fn, params byte[] args)
        {
            var req = new byte[link.HasShort ? 7 : 20];
            req[0] = (byte)(link.HasShort ? 0x10 : 0x11); req[1] = slot; req[2] = feature; req[3] = (byte)(fn << 4 | Sw);
            Array.Copy(args, 0, req, 4, args.Length);
            link.Send(req);
            var start = Environment.TickCount;
            while (true)
            {
                int left = timeout - unchecked(Environment.TickCount - start);
                if (left <= 0) return null;
                var r = link.Receive(left);
                if (r == null) return null;
                if (r.Length < 7 || r[1] != slot) continue;
                if ((r[2] == 0x8F || r[2] == 0xFF) && r[3] == feature && r[4] == req[3]) return null; // спит или не умеет
                if (r[2] == feature && r[3] == req[3]) return r.Skip(4).ToArray();
            }
        }

        // -1: устройство не ответило, 0: функции нет
        int Feature(int id)
        {
            var r = Call(0, 0, (byte)(id >> 8), (byte)id);
            return r == null ? -1 : r[0];
        }

        public Reading Read(string fallbackName)
        {
            int f = Feature(0x1004);
            if (f < 0) return null;
            Reading res = null;
            byte[] d;
            if (f > 0) { if ((d = Call((byte)f, 1)) != null) res = Unified(d); }
            else if ((f = Feature(0x1000)) > 0) { if ((d = Call((byte)f, 0)) != null) res = Status(d); }
            else if ((f = Feature(0x1001)) > 0) { if ((d = Call((byte)f, 0)) != null) res = new Reading { Percent = FromMillivolts(d[0] << 8 | d[1]), Charging = (d[2] & 0x80) != 0 }; }
            else if ((f = Feature(0x1F20)) > 0) { if ((d = Call((byte)f, 0)) != null && (d[2] & 1) != 0) res = new Reading { Percent = FromMillivolts(d[0] << 8 | d[1]), Charging = (d[2] & 2) != 0 }; }
            if (res == null) return null;
            res.Name = Name() ?? fallbackName;
            res.Source = "Logitech";
            return res;
        }

        static Reading Unified(byte[] d)
        {
            var r = new Reading { Charging = d[2] >= 1 && d[2] <= 3 };
            if (d[0] > 0) r.Percent = Math.Min(100, (int)d[0]);
            else r.Level = d[1] >= 8 ? "Полный" : d[1] >= 4 ? "Средний" : d[1] >= 2 ? "Низкий" : "Разряжен";
            return r;
        }

        static Reading Status(byte[] d)
        {
            var r = new Reading { Charging = d[2] >= 1 && d[2] <= 4 };
            if (d[0] > 0) r.Percent = Math.Min(100, (int)d[0]); // 0 = мышь сама не знает, обычно на зарядке
            return r;
        }

        string Name()
        {
            int f = Feature(0x0005);
            if (f <= 0) return null;
            var c = Call((byte)f, 0);
            if (c == null) return null;
            var sb = new StringBuilder();
            while (sb.Length < c[0])
            {
                var p = Call((byte)f, 1, (byte)sb.Length);
                if (p == null) return null;
                var s = Encoding.ASCII.GetString(p, 0, Math.Min(p.Length, c[0] - sb.Length));
                if (s.Length == 0 || s[0] == '\0') break;
                sb.Append(s);
            }
            var name = sb.ToString().Trim('\0', ' ');
            return name.Length == 0 ? null : name;
        }

        // Кривая разряда из открытого проекта Solaar
        static readonly int[,] Curve = { {4186,100},{4067,90},{3989,80},{3922,70},{3859,60},{3811,50},{3778,40},{3751,30},{3717,20},{3671,10},{3646,5},{3579,2},{3500,0} };
        public static int FromMillivolts(int mv)
        {
            if (mv >= Curve[0, 0]) return 100;
            for (int i = 1; i < Curve.GetLength(0); i++)
                if (mv >= Curve[i, 0])
                    return Curve[i, 1] + (int)Math.Round((double)(mv - Curve[i, 0]) * (Curve[i - 1, 1] - Curve[i, 1]) / (Curve[i - 1, 0] - Curve[i, 0]));
            return 0;
        }
    }
}
