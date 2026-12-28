using System;
using System.Collections.Generic;
using System.Threading;

namespace WirelessCharge
{
    public enum PassiveKind
    {
        None = 0,
        Xenta = 1,
        Rapoo = 2
    }

    public enum RapooProfile
    {
        None = 0,
        Nordic = 1,
        Legacy = 2
    }

    public static class PassiveLayouts
    {
        public static PassiveKind KindOf(HidDeviceInfo info)
        {
            if (info == null) return PassiveKind.None;
            // Xenta: страница 000A (input >= 5) либо FA65:FF00:0001 с 5-байтовым входом без выхода.
            if (info.UsagePage == 0x000A && info.InputLen >= 5) return PassiveKind.Xenta;
            if (info.Pid == 0xFA65 && info.UsagePage == 0xFF00 && info.Usage == 0x0001 && info.InputLen == 5 && info.OutputLen == 0)
                return PassiveKind.Xenta;
            if (info.Vid == 0x24AE && info.UsagePage == 0xFF00 && info.Usage == 0x0002)
            {
                if (info.InputLen == 16 || info.InputLen == 19) return PassiveKind.Rapoo;
                if (info.InputLen == 13 && (info.Pid == 0x1417 || info.Pid == 0x1214 || info.Pid == 0x1423 || info.Pid == 0x4616))
                    return PassiveKind.Rapoo;
                if (info.InputLen == 7 && IsLegacyRapooPid(info.Pid)) return PassiveKind.Rapoo;
            }
            return PassiveKind.None;
        }

        static bool IsLegacyRapooPid(ushort pid)
        {
            switch (pid)
            {
                case 0x1215: case 0x4415: case 0x1233: case 0x4433: case 0x1244:
                case 0x185A: case 0x1200: case 0x1205: case 0x1211: case 0x1214:
                case 0x1227: case 0x1230: case 0x1231: case 0x1235: case 0x1213:
                case 0x1845: case 0x184B: case 0x1861: case 0x1601: case 0x1844:
                case 0x1846: case 0x1847: case 0x1849: case 0x1851: case 0x1870:
                case 0x1871:
                    return true;
            }
            return false;
        }

        public static RapooProfile RapooProfileOf(HidDeviceInfo info)
        {
            if (info == null || KindOf(info) != PassiveKind.Rapoo) return RapooProfile.None;
            return info.InputLen == 7 ? RapooProfile.Legacy : RapooProfile.Nordic;
        }
    }

    public sealed class PassiveReading
    {
        public string GroupKey = "";
        public string Kind = "";
        public string Source = "";
        public string Product = "";
        public string ProductSource = "";
        public int Vid;
        public int Pid;
        public int Percent = -1;
        public bool Charging;
        public bool Full;
        public bool Online = true;
        public bool Stale;
        public int UpdatedTick;
        public bool Harness;

        public PassiveReading Clone()
        {
            PassiveReading r = new PassiveReading();
            r.GroupKey = GroupKey;
            r.Kind = Kind;
            r.Source = Source;
            r.Product = Product;
            r.Vid = Vid;
            r.Pid = Pid;
            r.Percent = Percent;
            r.Charging = Charging;
            r.Full = Full;
            r.Online = Online;
            r.Stale = Stale;
            r.UpdatedTick = UpdatedTick;
            return r;
        }
    }

    /// <summary>Последние пассивные показания (Xenta, Rapoo), общие для фонового монитора и сервиса.</summary>
    public sealed class PassiveStore
    {
        readonly object _sync = new object();
        readonly Dictionary<string, PassiveReading> _map = new Dictionary<string, PassiveReading>();

        public event Action Changed;

        public void Update(PassiveReading reading)
        {
            if (reading == null || string.IsNullOrEmpty(reading.GroupKey)) return;
            int now = Environment.TickCount;
            bool changed = false;
            lock (_sync)
            {
                PassiveReading old;
                if (!_map.TryGetValue(reading.GroupKey, out old))
                {
                    changed = true;
                }
                else if (old.Kind != reading.Kind || old.Percent != reading.Percent || old.Charging != reading.Charging ||
                         old.Full != reading.Full || old.Online != reading.Online || old.Source != reading.Source ||
                         old.Product != reading.Product)
                {
                    changed = true;
                }
                PassiveReading copy = reading.Clone();
                copy.UpdatedTick = now;
                _map[reading.GroupKey] = copy;
            }
            if (changed)
            {
                Action handler = Changed;
                if (handler != null) handler();
            }
        }

        public void Remove(string groupKey)
        {
            bool changed = false;
            lock (_sync)
            {
                changed = _map.Remove(groupKey);
            }
            if (changed)
            {
                Action handler = Changed;
                if (handler != null) handler();
            }
        }

        public PassiveReading Get(string groupKey)
        {
            if (string.IsNullOrEmpty(groupKey)) return null;
            int now = Environment.TickCount;
            lock (_sync)
            {
                PassiveReading r;
                if (!_map.TryGetValue(groupKey, out r)) return null;
                int age = unchecked(now - r.UpdatedTick);
                int ttl = 1800000;
                if (age < 0) age = 0;
                if (age > ttl) return null;
                PassiveReading c = r.Clone();
                c.Stale = age > (r.Kind == "Xenta" ? 75000 : 90000);
                return c;
            }
        }

        public List<PassiveReading> Snapshot()
        {
            List<PassiveReading> list = new List<PassiveReading>();
            int now = Environment.TickCount;
            lock (_sync)
            {
                foreach (KeyValuePair<string, PassiveReading> kv in _map)
                {
                    PassiveReading r = kv.Value;
                    int age = unchecked(now - r.UpdatedTick);
                    int ttl = 1800000;
                    if (age < 0) age = 0;
                    if (age > ttl) continue;
                    PassiveReading c = r.Clone();
                    c.Stale = age > (r.Kind == "Xenta" ? 75000 : 90000);
                    list.Add(c);
                }
            }
            return list;
        }
    }

    /// <summary>Фоновое чтение пассивных отчётов Xenta и Rapoo с постоянными перекрытыми (overlapped) дескрипторами.</summary>
    public sealed class PassiveMonitor : IDisposable
    {
        sealed class Slot
        {
            public string Path = "";
            public string GroupKey = "";
            public PassiveKind Kind;
            public RapooProfile Profile;
            public HidIo Io;
            public string Product = "";
            public string ProductSource = "";
            public int Vid, Pid;
            public int LastDataTick;
            public int NextOpenTryTick;
            public int OutputLen;
        }

        readonly PassiveStore _store;
        readonly Dictionary<string, Slot> _slots = new Dictionary<string, Slot>(StringComparer.OrdinalIgnoreCase);
        Thread _thread;
        volatile bool _stop;
        readonly object _slotSync = new object();

        public PassiveMonitor(PassiveStore store)
        {
            _store = store;
        }

        public void Start()
        {
            _thread = new Thread(Loop);
            _thread.IsBackground = true;
            _thread.Name = "WirelessCharge.PassiveMonitor";
            _thread.Priority = ThreadPriority.BelowNormal;
            _thread.Start();
        }

        public void Dispose()
        {
            _stop = true;
            Thread t = _thread;
            if (t != null && t.IsAlive) { try { t.Join(1200); } catch { } }
            lock (_slotSync)
            {
                foreach (Slot s in _slots.Values) CloseSlot(s);
                _slots.Clear();
            }
        }

        void Loop()
        {
            int lastEnum = 0;
            while (!_stop)
            {
                int now = Environment.TickCount;
                if (lastEnum == 0 || unchecked(now - lastEnum) >= 2000)
                {
                    try { RefreshSlots(); } catch { }
                    lastEnum = now;
                }

                List<Slot> snapshot = new List<Slot>();
                lock (_slotSync)
                {
                    foreach (Slot s in _slots.Values) snapshot.Add(s);
                }

                bool gotAny = false;
                for (int i = 0; i < snapshot.Count && !_stop; i++)
                {
                    Slot slot = snapshot[i];
                    now = Environment.TickCount;
                    if (slot.Io == null)
                    {
                        if (unchecked(now - slot.NextOpenTryTick) >= 0)
                        {
                            slot.NextOpenTryTick = now + 1500;
                            OpenSlot(slot);
                            if (slot.Io != null) slot.LastDataTick = now;
                        }
                        continue;
                    }

                    byte[] data;
                    int n = slot.Io.Read(10, out data);
                    if (n > 0 && data != null)
                    {
                        slot.LastDataTick = Environment.TickCount;
                        gotAny = true;
                        try { HandleFrame(slot, data); } catch { }
                    }
                    else
                    {
                        int silent = unchecked(now - slot.LastDataTick);
                        // Xenta шлёт кадры каждые ~2 с: если 8 секунд тишины — переоткрываем дескриптор.
                        // Rapoo может молчать минутами, поэтому его переоткрываем редко (раз в 5 минут).
                        if (slot.Kind == PassiveKind.Xenta && silent > 8000)
                        {
                            CloseSlot(slot);
                            slot.NextOpenTryTick = now + 1000;
                        }
                        else if (slot.Kind == PassiveKind.Rapoo && silent > 300000)
                        {
                            CloseSlot(slot);
                            slot.NextOpenTryTick = now + 1000;
                        }
                    }
                }
                if (!gotAny && snapshot.Count > 0) Thread.Sleep(4);
                else if (snapshot.Count == 0) Thread.Sleep(350);
            }
        }

        void RefreshSlots()
        {
            List<HidDeviceInfo> all = HidEnumerator.Enumerate();
            Dictionary<string, HidDeviceInfo> candidates = new Dictionary<string, HidDeviceInfo>(StringComparer.OrdinalIgnoreCase);
            foreach (HidDeviceInfo info in all)
            {
                PassiveKind k = PassiveLayouts.KindOf(info);
                if (k == PassiveKind.None) continue;
                if (!candidates.ContainsKey(info.Path)) candidates[info.Path] = info;
            }

            lock (_slotSync)
            {
                List<string> remove = new List<string>();
                foreach (KeyValuePair<string, Slot> kv in _slots)
                {
                    if (!candidates.ContainsKey(kv.Key))
                    {
                        CloseSlot(kv.Value);
                        remove.Add(kv.Key);
                        _store.Remove(kv.Value.GroupKey);
                    }
                }
                foreach (string p in remove) _slots.Remove(p);

                foreach (KeyValuePair<string, HidDeviceInfo> kv in candidates)
                {
                    if (_slots.ContainsKey(kv.Key)) continue;
                    HidDeviceInfo info = kv.Value;
                    Slot s = new Slot();
                    s.Path = info.Path;
                    s.GroupKey = info.GroupKey;
                    s.Kind = PassiveLayouts.KindOf(info);
                    s.Profile = PassiveLayouts.RapooProfileOf(info);
                    s.Product = info.Product ?? "";
                    s.ProductSource = info.FriendlyName ?? "";
                    s.Vid = info.Vid;
                    s.Pid = info.Pid;
                    s.OutputLen = info.OutputLen;
                    s.NextOpenTryTick = Environment.TickCount;
                    _slots[kv.Key] = s;
                    OpenSlot(s);
                    if (s.Io != null) s.LastDataTick = Environment.TickCount;
                }
            }
        }

        void OpenSlot(Slot slot)
        {
            if (slot.Io != null) return;
            try
            {
                HidIo io = HidIo.Open(slot.Path, false);
                if (io != null && (io.InputLen <= 0 || !io.IsOverlapped))
                {
                    io.Dispose();
                    io = null;
                }
                slot.Io = io;
            }
            catch { slot.Io = null; }
        }

        void CloseSlot(Slot slot)
        {
            if (slot.Io != null)
            {
                try { slot.Io.Dispose(); } catch { }
                slot.Io = null;
            }
        }

        void HandleFrame(Slot slot, byte[] d)
        {
            if (slot.Kind == PassiveKind.Xenta)
            {
                // [03][model][40|41][state][level]  state: 01 = от батареи, 03 = зарядка
                if (d.Length < 5 || d[0] != 0x03 || (d[2] != 0x40 && d[2] != 0x41)) return;
                int state = d[3];
                int level = d[4];
                if (state != 0x01 && state != 0x03) return;
                if (level > 100) return;
                PassiveReading r = new PassiveReading();
                r.GroupKey = slot.GroupKey;
                r.Kind = "Xenta";
                r.Source = "Xenta · 2.4 ГГц";
                r.Product = slot.Product;
                r.Vid = slot.Vid;
                r.Pid = slot.Pid;
                r.Percent = level;
                r.Charging = state == 0x03;
                r.Online = true;
                _store.Update(r);
                return;
            }

            if (slot.Kind == PassiveKind.Rapoo)
            {
                int state = 0, percent = -100, mode = 0;
                if (slot.Profile == RapooProfile.Legacy)
                {
                    if (d.Length < 7 || d[0] != 0xBB || d[1] != 0xB0) return;
                    state = d[5];
                    percent = d[6];
                }
                else
                {
                    if (d.Length < 9 || d[0] != 0x07) return;
                    mode = d[1] & 0x0F;
                    if (mode > 2) return;
                    state = d[7];
                    percent = d[8];
                }
                if (state != 1 && state != 2) return;
                bool charging = state == 2;
                bool legacyChargingNoLevel = slot.Profile == RapooProfile.Legacy && charging && percent == 0x7F;
                if (percent > 100 && !legacyChargingNoLevel) return;
                int level = (percent > 100) ? -1 : percent;
                if (level == 0 && !charging) level = -1;
                PassiveReading r = new PassiveReading();
                r.GroupKey = slot.GroupKey;
                r.Kind = "Rapoo";
                r.Source = mode == 2 ? "Rapoo · кабель" : (mode == 1 ? "Rapoo · Bluetooth" : "Rapoo · 2.4 ГГц");
                r.Product = slot.Product;
                r.Vid = slot.Vid;
                r.Pid = slot.Pid;
                r.Percent = level;
                r.Charging = charging;
                r.Online = true;
                _store.Update(r);
            }
        }
    }
}
