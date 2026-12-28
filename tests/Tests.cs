using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using WirelessBattery;

static class Tests
{
    static int bad, total;
    static void Is(object a, object b, string what) { total++; if (!Equals(a, b)) { bad++; Console.WriteLine("FAIL " + what + ": " + (a ?? "null") + " != " + (b ?? "null")); } }

    // Имитация устройства Logitech: таблица функций и ответы, плюс чужие сообщения в том же канале
    class Fake : IHidppLink
    {
        public Dictionary<int, byte> F = new Dictionary<int, byte>();
        public Dictionary<int, byte[]> D = new Dictionary<int, byte[]>();
        public string Name = "G Pro Wireless"; public bool Asleep, Mute, Short = true;
        readonly Queue<byte[]> q = new Queue<byte[]>();
        public bool HasShort { get { return Short; } }
        public byte[] Receive(int ms) { return q.Count > 0 ? q.Dequeue() : null; }
        public void Send(byte[] r)
        {
            Is(r.Length, Short ? 7 : 20, "длина запроса");
            if (Mute) return;
            q.Enqueue(new byte[] { 0x11, 2, 0, r[3], 9, 0, 0 });
            q.Enqueue(new byte[] { 0x11, r[1], r[2], (byte)(r[3] & 0xF0 | 1), 9, 0, 0 });
            if (Asleep) { q.Enqueue(new byte[] { 0x10, r[1], 0x8F, r[2], r[3], 8, 0 }); return; }
            var o = new byte[20]; o[0] = 0x11; Array.Copy(r, 1, o, 1, 3);
            int fn = r[3] >> 4; byte f;
            if (r[2] == 0) o[4] = F.TryGetValue(r[4] << 8 | r[5], out f) ? f : (byte)0;
            else if (r[2] == F[5]) { if (fn == 0) o[4] = (byte)Name.Length; else Encoding.ASCII.GetBytes(Name).Skip(r[4]).Take(16).ToArray().CopyTo(o, 4); }
            else D[r[2] << 8 | fn].CopyTo(o, 4);
            q.Enqueue(o);
        }
    }

    static Reading Logi(int feature, int fn, params byte[] d)
    {
        var f = new Fake(); f.F[5] = 3; f.F[feature] = 6; f.D[6 << 8 | fn] = d;
        return new Hidpp(f, 1).Read("x");
    }

    static Reading Headset(int pid, params byte[][] answers)
    {
        var q = new Queue<byte[]>(answers);
        return Headsets.Models.First(m => m.Pids.Contains(pid)).Read((first, r) => q.Count > 0 ? q.Dequeue() : null);
    }

    static byte[] At(int size, params int[] pairs)
    {
        var b = new byte[size];
        for (int i = 0; i < pairs.Length; i += 2) b[pairs[i]] = (byte)pairs[i + 1];
        return b;
    }

    static Reading M(int percent, string key = "a", string hw = null) { return new Reading { Key = key, Name = "M", Percent = percent, Hw = hw }; }

    static int Main()
    {
        Logitech(); BluetoothAndXbox(); Sony(); RazerTests(); HeadsetTests(); TrackerTests(); MergeTests();
        Console.WriteLine((total - bad) + "/" + total + " ok");
        return bad;
    }

    static void Logitech()
    {
        var r = Logi(0x1004, 1, 73, 4, 0, 0); Is(r.Percent, 73, "1004"); Is(r.Charging, false, "1004 разряд"); Is(r.Name, "G Pro Wireless", "имя");
        Is(Logi(0x1004, 1, 73, 4, 1, 1).Charging, true, "1004 зарядка"); Is(Logi(0x1004, 1, 0, 2, 0, 0).Level, "Низкий", "1004 уровень");
        Is(Logi(0x1000, 0, 50, 30, 0).Percent, 50, "1000");
        r = Logi(0x1000, 0, 0, 0, 1); Is(r.Percent, null, "1000 неизвестно"); Is(r.Charging, true, "1000 зарядка"); Is(r.IsLow, false, "неизвестно не значит низкий"); Is(r.ValueText, "Зарядка", "текст зарядки");
        r = Logi(0x1001, 0, 0x0E, 0xE3, 0x80); Is(r.Percent, 50, "1001"); Is(r.Charging, true, "1001 зарядка");
        Is(Logi(0x1F20, 0, 0x0E, 0xE3, 1).Percent, 50, "1F20"); Is(Logi(0x1F20, 0, 0, 0, 0), null, "1F20 выключены");
        Is(new Hidpp(new Fake { Asleep = true }, 1).Read("x"), null, "спит"); Is(new Hidpp(new Fake { Mute = true }, 1, 50).Read("x"), null, "молчит"); Is(new Hidpp(new Fake(), 1).Read("x"), null, "без батареи");
        var f = new Fake { Short = false, Name = "PRO X Wireless Gaming Headset" }; f.F[5] = 3; f.F[0x1004] = 6; f.D[6 << 8 | 1] = new byte[] { 8, 1, 0, 0 };
        r = new Hidpp(f, 0xFF).Read("x"); Is(r.Name, f.Name, "длинное имя"); Is(r.IsLow, true, "низкий");
        Is(Hidpp.FromMillivolts(5000), 100, "мВ максимум"); Is(Hidpp.FromMillivolts(3000), 0, "мВ минимум");
        for (int mv = 3400; mv < 4300; mv++) if (Hidpp.FromMillivolts(mv + 1) < Hidpp.FromMillivolts(mv)) Is(mv, null, "кривая не растёт");
    }

    static void BluetoothAndXbox()
    {
        var c = Guid.NewGuid();
        var bt = Bluetooth.Collect(new[] {
            new PnpNode { Id = @"BTHENUM\{0000111E}\1", Name = "WH Hands-Free AG", Container = c, Battery = 40 }, new PnpNode { Id = @"BTHENUM\DEV_1\1", Name = "WH-1000XM4", Container = c, Connected = true },
            new PnpNode { Id = @"BTHLE\DEV_2\1", Name = "Old", Container = Guid.NewGuid(), Battery = 90, Connected = false }, new PnpNode { Id = @"BTHLE\DEV_3\1", Name = "Broken", Battery = 255, Connected = true } });
        Is(bt.Count, 1, "bt количество"); Is(bt[0].Name, "WH-1000XM4", "bt имя"); Is(bt[0].Percent, 40, "bt процент");
        Is(Gamepad.Decode(0, 1, 3), null, "провод"); Is(Gamepad.Decode(0, 0, 0), null, "нет геймпада"); Is(Gamepad.Decode(1, 3, 1).Level, "Низкий", "xbox"); Is(Gamepad.Decode(0, 0xFF, 0).NoData, true, "xbox неизвестно");
    }

    static void Sony()
    {
        var r = PlayStation.Decode(0x0CE6, false, At(64, 0, 1, 53, 0x07)); Is(r.Percent, 75, "DualSense"); Is(r.Charging, false, "DualSense разряд");
        r = PlayStation.Decode(0x0CE6, false, At(64, 0, 1, 53, 0x13)); Is(r.Percent, 35, "DualSense кабель"); Is(r.Charging, true, "DualSense зарядка");
        Is(PlayStation.Decode(0x0CE6, true, At(78, 0, 0x31, 54, 0x2A)).Percent, 100, "DualSense полный по Bluetooth");
        Is(PlayStation.Decode(0x0CE6, true, At(78, 0, 1, 54, 7)), null, "простой режим Bluetooth"); Is(PlayStation.Decode(0x0CE6, false, At(64, 0, 1, 53, 0xF0)), null, "ошибка зарядки");
        Is(PlayStation.Decode(0x09CC, false, At(64, 0, 1, 30, 0x15)).Percent, 55, "DualShock"); Is(PlayStation.Decode(0x09CC, true, At(78, 0, 0x11, 32, 0x0A)).Percent, 100, "DualShock Bluetooth");
        Is(PlayStation.Decode(0x0BA0, false, At(64, 0, 1, 30, 5, 31, 4)), null, "адаптер пуст"); Is(PlayStation.Decode(0x09CC, false, null), null, "нет отчёта");
    }

    static void RazerTests()
    {
        var q = Razer.Request(0x1F, Razer.Battery);
        Is(q.Length, 91, "razer длина"); Is(q[89], (byte)(2 ^ 7 ^ 0x80), "razer сумма");
        var a = (byte[])q.Clone(); a[1] = 2; a[10] = 128;
        Is(Razer.Parse(a, 0x1F, Razer.Battery), (byte)128, "razer ответ"); Is(Razer.ToPercent(128), 50, "razer процент"); Is(Razer.ToPercent(255), 100, "razer 100");
        Is(Razer.Parse(a, 0x1F, Razer.Charging), null, "razer чужой ответ"); a[1] = 5; Is(Razer.Parse(a, 0x1F, Razer.Battery), null, "razer отказ");
    }

    static void HeadsetTests()
    {
        Is(Headset(0x12B3, At(8, 0, 6, 3, 64)).Percent, 64, "Arctis 1"); Is(Headset(0x12B3, At(8, 0, 6, 2, 1, 3, 64)), null, "Arctis 1 выключены");
        Is(Headset(0x12AD, At(8, 0, 6, 2, 55)).Percent, 55, "Arctis 7");
        var r = Headset(0x220E, At(64, 1, 3, 2, 3, 3, 1)); Is(r.Percent, 75, "Arctis 7+"); Is(r.Charging, true, "Arctis 7+ зарядка"); Is(Headset(0x220E, At(64, 1, 1, 2, 3)), null, "Arctis 7+ выключены");
        Is(Headset(0x2232, At(64, 1, 3, 3, 88)).Percent, 88, "Nova 5"); Is(Headset(0x2202, At(64, 2, 2, 3, 3)).Percent, 50, "Nova 7 деления"); Is(Headset(0x227E, At(64, 2, 42, 3, 3)).Percent, 42, "Nova 7 проценты");
        Is(Headset(0x2202, At(64, 2, 2)), null, "Nova 7 выключены"); Is(Headset(0x12E0, At(64, 0, 6, 6, 4, 15, 8)).Percent, 50, "Nova Pro");
        r = Headset(0x0696, At(20, 3, 2, 7, 61), At(20, 3, 3, 4, 1)); Is(r.Percent, 61, "Cloud II"); Is(r.Charging, true, "Cloud II зарядка");
        Is(Headset(0x098D, At(31), At(31), At(31, 3, 70)).Percent, 70, "Cloud Alpha"); Is(Headset(0x098D, At(31, 3, 1)), null, "Cloud Alpha выключены"); Is(Headset(0x098D, At(31), At(31, 3, 1)).Charging, true, "Cloud Alpha зарядка");
        r = Headset(0x0A14, At(5, 0, 0x64, 2, 0x80 | 47, 4, 1)); Is(r.Percent, 47, "Void с поднятым микрофоном"); Is(Headset(0x0A14, At(5, 0, 0x64)), null, "Void выключены");
        foreach (var m in Headsets.Models) Is(m.Read((first, q) => null), null, "нет ответа: " + m.Name);
    }

    static void TrackerTests()
    {
        var t = new Tracker(); var now = new DateTime(2026, 12, 28, 12, 0, 0); var none = new Reading[0];
        t.Update(new[] { M(18) }, now); Is(t.TakeWarnings().Count, 1, "предупреждение"); t.Update(new[] { M(17) }, now); Is(t.TakeWarnings().Count, 0, "не повторять");
        var l = t.Update(none, now.AddMinutes(5)); Is(l.Count, 1, "спящая видна"); Is(l[0].Online, false, "спящая не в сети"); Is(l[0].At, now, "время данных");
        l = t.Update(new[] { M(30, "b") }, now); Is(l.Count, 1, "провод вместо приёмника"); t.TakeWarnings();
        t.Update(new[] { M(19, "b") }, now); Is(t.TakeWarnings().Count, 1, "новый разряд"); Is(t.Update(none, now.AddHours(13)).Count, 0, "старое убрано");
        t.Update(new[] { M(50, "c", "1:1") }, now);
        l = t.Update(new[] { new Reading { Key = "usb", Name = "Receiver", Hw = "1:1", NoData = true } }, now); Is(l.Count, 1, "уснула: одна строка"); Is(l[0].Percent, 50, "уснула: последний заряд");
        t.Update(new[] { new Reading { Key = "z", Name = "Z", NoData = true } }, now); Is(t.TakeWarnings().Count, 0, "нет данных: не пугать"); Is(t.Update(none, now).Any(r => r.NoData), false, "отключённое без данных убрано");
    }

    static void MergeTests()
    {
        var no = new List<Reading>(); var usb = new Dictionary<string, string> { { "1:1", "2.4G Receiver" }, { "2:2", "USB Keyboard" }, { "3:3", "Wireless Mouse" } };
        var nodes = new[] { new PnpNode { Id = @"BTHENUM\DEV_A\1", Name = "Колонка", Container = Guid.NewGuid(), Connected = true }, new PnpNode { Id = @"BTHENUM\DEV_B\1", Name = "Старые", Container = Guid.NewGuid(), Connected = false } };
        var l = Merge.All(no, no, new List<Reading> { new Reading { Key = "m", Hw = "3:3", Name = "Wireless Mouse", Source = "Razer", Percent = 5 }, new Reading { Key = "h", Hw = "3:3", Name = "Wireless Mouse", Source = "Стандарт HID", Percent = 9 } }, nodes, usb);
        Is(string.Join(",", l.Select(r => r.Key.Split(':')[0] + r.NoData)), "mFalse,btTrue,usbTrue", "сводный список");
        var xb = new List<Reading> { new Reading { Key = "bt:x", Name = "Xbox Wireless Controller", Percent = 80 } };
        Is(Merge.All(xb, new List<Reading> { Gamepad.Decode(0, 2, 3) }, no, new PnpNode[0], new Dictionary<string, string>()).Count, 1, "Xbox не дважды");
        var ps = Merge.All(no, no, new List<Reading> { new Reading { Key = "ps", Source = "PlayStation", Percent = 5 } }, new[] { new PnpNode { Id = @"BTHENUM\DEV_C\1", Name = "Wireless Controller", Connected = true } }, new Dictionary<string, string>());
        Is(ps.Count, 1, "DualShock не дважды");
    }
}
