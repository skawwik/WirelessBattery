using System;
using System.Collections.Generic;
using System.Linq;
using WirelessBattery;

static class Tests
{
    static int bad, total;
    static void Is(object a, object b, string what) { total++; if (!Equals(a, b)) { bad++; Console.WriteLine("FAIL " + what + ": " + (a ?? "null") + " != " + (b ?? "null")); } }

    static Reading M(int percent, string key = "a", string hw = null) { return new Reading { Key = key, Name = "M", Percent = percent, Hw = hw }; }

    static int Main(string[] args)
    {
        EngineTests(); TrackerTests(); MergeTests();
        if (args.Length > 0) RealEngine(args[0]);
        Console.WriteLine((total - bad) + "/" + total + " ok");
        return bad;
    }

    static Reading One(int percent, string level = "", bool charging = false, bool asleep = false, bool connected = true)
    {
        return Engine.Parse("[{\"key\":\"k\",\"name\":\"\\u041c\\u044b\\u0448\\u044c \\\"A\\\"\",\"via\":\"USB\",\"hw\":\"046D:C547\",\"percent\":" + percent + ",\"level\":\"" + level + "\",\"detail\":\"\",\"charging\":"
            + (charging ? "true" : "false") + ",\"asleep\":" + (asleep ? "true" : "false") + ",\"connected\":" + (connected ? "true" : "false") + "}]").Single();
    }

    static void EngineTests()
    {
        Is(Engine.Parse("[]").Count, 0, "пусто");
        var r = One(73); Is(r.Name, "Мышь \"A\"", "имя"); Is(r.ValueText, "73%", "процент"); Is(r.Hw, "046D:C547", "код"); Is(r.State, null, "на связи"); Is(r.NoData, false, "данные есть");
        Is(One(0).ValueText, "0%", "ноль процентов"); Is(One(0).IsLow, true, "ноль низкий"); Is(One(15, "", true).IsLow, false, "на зарядке не пугать");
        r = One(20, "Low"); Is(r.ValueText, "Низкий", "ступень словом"); Is(r.IsLow, true, "ступень низкая"); Is(One(-1, "Critical").IsLow, true, "почти пустой"); Is(One(-1, "Medium").NoData, false, "ступень без процента");
        r = One(-1, "Charging"); Is(r.ValueText, "Зарядка", "зарядка без процента"); Is(r.NoData, false, "зарядка это данные");
        r = One(-1); Is(r.NoData, true, "неизвестно"); Is(r.ValueText, "нет данных", "неизвестно словами"); Is(r.State, "жду данных от устройства", "ожидание");
        Is(One(40, "", false, true).State, "спит", "спит"); Is(One(40, "", false, true).NoData, false, "спит с последним зарядом"); Is(One(-1, "", false, true, false).State, "выключено", "выключено");
        try { new Engine("нет.exe").Read(); Is(0, 1, "без engine"); } catch (Exception e) { Is(e.Message.Contains("Распакуй zip"), true, "без engine понятно"); }
    }

    // Настоящий процесс: отвечает дважды подряд и закрывается сам, когда закрыт ввод
    static void RealEngine(string exe)
    {
        using (var e = new Engine(exe))
        {
            foreach (var r in e.Read()) Console.WriteLine("  " + r.Name + " | " + r.Source + " | " + r.ValueText);
            Is(e.Read() != null, true, "второй запрос");
        }
        var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe) { UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true });
        p.StandardInput.WriteLine(); p.StandardInput.Close();
        Is(p.WaitForExit(5000), true, "engine закрывается вместе с программой");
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
        var asleep = M(10, "s"); asleep.Name = "S"; asleep.State = "спит"; t.Update(new[] { asleep }, now); Is(t.TakeWarnings().Count, 0, "спящую не напоминать");
    }

    static void MergeTests()
    {
        var no = new List<Reading>(); var none = new PnpNode[0];
        var usb = new Dictionary<string, string> { { "1:1", "2.4G Receiver" }, { "2:2", "USB Keyboard" }, { "3:3", "Wireless Mouse" } };
        var nodes = new[] { new PnpNode { Id = @"BTHENUM\DEV_A\1", Name = "Колонка", Container = Guid.NewGuid(), Connected = true }, new PnpNode { Id = @"BTHENUM\DEV_B\1", Name = "Старые", Container = Guid.NewGuid(), Connected = false }, new PnpNode { Id = @"BTHENUM\DEV_C\1", Name = "WH-1000XM4", Connected = true } };
        var l = Merge.All(new List<Reading> { new Reading { Key = "m", Hw = "3:3", Name = "G Pro", Percent = 5 }, new Reading { Key = "s", Name = "Sony WH-1000XM4", Percent = 9 } }, nodes, usb);
        Is(string.Join(",", l.Select(r => r.Key.Split(':')[0] + r.NoData)), "mFalse,sFalse,btTrue,usbTrue", "сводный список"); Is(l[2].Name, "Колонка", "прочитанные по Bluetooth не дважды");
        var pad = new List<Reading> { new Reading { Key = "x", Name = "Xbox Controller", Percent = 80 } };
        Is(Merge.All(pad, new[] { new PnpNode { Id = @"BTHLE\DEV_D\1", Name = "Xbox Wireless Controller", Connected = true } }, new Dictionary<string, string> { { "4:4", "Xbox Wireless Adapter" } }).Count, 1, "Xbox не дважды");
        Is(Merge.All(no, none, new Dictionary<string, string> { { "4:4", null } }).Count, 0, "без названия");
    }
}
