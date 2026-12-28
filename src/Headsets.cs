using System;
using System.Collections.Generic;
using System.Linq;

namespace WirelessBattery
{
    /// <summary>Отправить запрос и получить ответ. first: каким должен быть первый байт ответа, -1 = любой.</summary>
    public delegate byte[] Ask(int first, params byte[] request);

    public sealed class HeadsetModel
    {
        public string Name;
        public int Vid, UsagePage, Usage; // 0 = любой служебный канал
        public string Interface;
        public int[] Pids;
        public Func<Ask, Reading> Read; // null = выключены

        public bool Matches(int page, int usage, string path)
        {
            return (UsagePage == 0 ? page >= 0xFF00 : page == UsagePage && usage == Usage)
                && (Interface == null || path.IndexOf(Interface, StringComparison.OrdinalIgnoreCase) >= 0);
        }
    }

    /// <summary>Игровые наушники с радиоприёмником. Новая модель = новая строка. Коды и форматы: проект HeadsetControl.</summary>
    public static class Headsets
    {
        const int Steel = 0x1038, HyperX = 0x03F0, Corsair = 0x1B1C;

        static Reading Value(int percent, bool charging) { return new Reading { Percent = Math.Min(100, percent), Charging = charging }; }

        // Ответ: offAt == off значит выключены, scale = сколько единиц в 100%
        static Func<Ask, Reading> Status(int offAt, int off, int level, int scale, int chargeAt, params int[] charge)
        {
            return ask =>
            {
                var d = ask(-1, 0x00, 0xB0);
                if (d == null || d.Length < 5 || d[offAt] == off) return null;
                return Value(d[level] * 100 / scale, charge.Contains(d[chargeAt]));
            };
        }

        public static readonly List<HeadsetModel> Models = new List<HeadsetModel>
        {
            new HeadsetModel { Name = "SteelSeries Arctis 1/7X/7P", Vid = Steel, Pids = new[] { 0x12B3, 0x12B6, 0x12D7, 0x12D5 }, UsagePage = 0xFF43, Usage = 0x0202,
                Read = ask => { var d = ask(6, 0x06, 0x12); return d == null || d.Length < 4 || d[2] == 1 ? null : Value(d[3], false); } },
            new HeadsetModel { Name = "SteelSeries Arctis 7/Pro", Vid = Steel, Pids = new[] { 0x1260, 0x12AD, 0x1252, 0x1280 }, UsagePage = 0xFF43, Usage = 0x0202,
                Read = ask => { var d = ask(6, 0x06, 0x18); return d == null || d.Length < 3 || d[2] == 0 ? null : Value(d[2], false); } },
            new HeadsetModel { Name = "SteelSeries Arctis 7+", Vid = Steel, Pids = new[] { 0x220E, 0x2212, 0x2216, 0x2236 }, UsagePage = 0xFFC0, Usage = 1, Read = Status(1, 1, 2, 4, 3, 1) },
            new HeadsetModel { Name = "SteelSeries Arctis Nova 3P/3X", Vid = Steel, Pids = new[] { 0x2269, 0x226D }, UsagePage = 0xFFC0, Usage = 1, Read = Status(1, 2, 3, 100, 4, 1) },
            new HeadsetModel { Name = "SteelSeries Arctis Nova 5", Vid = Steel, Pids = new[] { 0x2232, 0x2253 }, UsagePage = 0xFFC0, Usage = 1, Read = Status(1, 2, 3, 100, 4, 1) },
            new HeadsetModel { Name = "SteelSeries Arctis Nova 7", Vid = Steel, Pids = new[] { 0x2202, 0x2206, 0x223A, 0x227A, 0x22A4 }, UsagePage = 0xFFC0, Usage = 1, Read = Status(3, 0, 2, 4, 3, 1, 2) },
            new HeadsetModel { Name = "SteelSeries Arctis Nova 7", Vid = Steel, Pids = new[] { 0x22A1, 0x227E, 0x2258, 0x229E, 0x22AD, 0x22A9, 0x22A5 }, UsagePage = 0xFFC0, Usage = 1, Read = Status(3, 0, 2, 100, 3, 1, 2) },
            new HeadsetModel { Name = "SteelSeries Arctis Nova Pro", Vid = Steel, Pids = new[] { 0x12E0, 0x12E5 }, Interface = "mi_04",
                Read = ask => { var d = ask(6, 0x06, 0xB0); return d == null || d.Length < 16 || d[15] == 1 ? null : Value(d[6] * 100 / 8, d[15] == 2); } },
            new HeadsetModel { Name = "HyperX Cloud II Wireless", Vid = HyperX, Pids = new[] { 0x0696, 0x018B }, UsagePage = 0xFF90, Usage = 0x0303,
                Read = ask =>
                {
                    var d = ask(6, 0x06, 0xFF, 0xBB, 0x02);
                    if (d == null || d.Length < 8 || d[3] != 2 || d[7] == 0) return null;
                    var c = ask(6, 0x06, 0xFF, 0xBB, 0x03);
                    return Value(d[7], c != null && c.Length > 4 && c[3] == 3 && c[4] == 1);
                } },
            new HeadsetModel { Name = "HyperX Cloud Alpha Wireless", Vid = HyperX, Pids = new[] { 0x098D },
                Read = ask =>
                {
                    var on = ask(0x21, 0x21, 0xBB, 0x03);
                    if (on == null || on[3] == 1) return null;
                    var c = ask(0x21, 0x21, 0xBB, 0x0C);
                    if (c != null && c[3] == 1) return new Reading { Charging = true }; // на зарядке процент не сообщают
                    var d = ask(0x21, 0x21, 0xBB, 0x0B);
                    return d == null ? null : Value(d[3], false);
                } },
            CorsairVoid(0xFFC5), CorsairVoid(0xFF00)
        };

        static HeadsetModel CorsairVoid(int page)
        {
            return new HeadsetModel { Name = "Corsair Void/HS70", Vid = Corsair, UsagePage = page, Usage = 1,
                Pids = new[] { 0x1B27, 0x0A14, 0x0A16, 0x0A17, 0x0A1D, 0x0A1A, 0x1B2A, 0x1B23, 0x1B29, 0x0A55, 0x0A51, 0x0A52, 0x0A38, 0x0A4F, 0x0A2B, 0x0A75, 0x0A56 },
                Read = ask =>
                {
                    var d = ask(0x64, 0xC9, 0x64);
                    if (d == null || d.Length < 5 || d[4] == 0) return null;
                    return Value(d[2] & 0x7F, d[4] == 4 || d[4] == 5); // старший бит = поднят микрофон
                } };
        }
    }
}
