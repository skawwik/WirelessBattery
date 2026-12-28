using System;
using System.Collections.Generic;
using System.Threading;

namespace WirelessCharge
{
    /// <summary>
    /// Фоновый сборщик уровней заряда: пассивные отчёты (Xenta/Rapoo), Logitech HID++,
    /// известные и автоопределяемые 2.4 ГГц-протоколы, стандартные HID-страницы батареи,
    /// Bluetooth PnP и общий список HID-устройств без данных.
    /// </summary>
    public sealed class DeviceService : IDisposable
    {
        public const int RefreshMs = 25000;

        sealed class HidGroup
        {
            public string Key = "";
            public List<HidDeviceInfo> Cols = new List<HidDeviceInfo>();
            public ushort Vid;
            public ushort Pid;
            public CatalogEntry Cat;
            public BtDevice Bt;
            public bool Passive;
            public string PassiveKindName = "";
            public string PassiveSource = "";
            public bool Hidpp;
            public bool BluetoothHid;
            public bool Candidate;
            public bool HasDigitizer;
            public string Name = "";
            public DeviceKind Kind = DeviceKind.Other;
        }

        sealed class ProbeState
        {
            public string Family;
            public ProbeResult LastResult;
            public int LastAnswerTick;
            public int LastProbeTick;
            public int Misses;
            public int NextProbeTick;
            public int LastAskTick;
            public int UnknownMisses;
        }

        readonly PassiveStore _store = new PassiveStore();
        readonly PassiveMonitor _monitor;
        readonly object _pubSync = new object();
        ServiceSnapshot _last;
        Thread _thread;
        readonly AutoResetEvent _wake = new AutoResetEvent(false);
        readonly ManualResetEvent _stopEvent = new ManualResetEvent(false);
        volatile bool _stopping;
        int _manualRequested;
        readonly Dictionary<string, ProbeState> _states = new Dictionary<string, ProbeState>(StringComparer.OrdinalIgnoreCase);
        int _scanCount;

        public event Action<ServiceSnapshot> SnapshotReady;
        public PassiveStore Store { get { return _store; } }

        public DeviceService()
        {
            _monitor = new PassiveMonitor(_store);
            _store.Changed += OnPassiveStoreChanged;
        }

        public void Start()
        {
            _monitor.Start();
            _thread = new Thread(WorkerLoop);
            _thread.IsBackground = true;
            _thread.Name = "WirelessCharge.DeviceService";
            _thread.Start();
        }

        public void RequestRefresh(bool manual)
        {
            if (manual) Interlocked.Exchange(ref _manualRequested, 1);
            try { _wake.Set(); } catch { }
        }

        public void Dispose()
        {
            _stopping = true;
            try { _stopEvent.Set(); } catch { }
            try { _wake.Set(); } catch { }
            _store.Changed -= OnPassiveStoreChanged;
            try { _monitor.Dispose(); } catch { }
            Thread t = _thread;
            if (t != null && t.IsAlive)
            {
                try { t.Join(1800); } catch { }
            }
            try { _stopEvent.Close(); } catch { }
            try { _wake.Close(); } catch { }
        }

        void WorkerLoop()
        {
            while (!_stopping)
            {
                bool manual = Interlocked.Exchange(ref _manualRequested, 0) == 1;
                try
                {
                    ScanOnce(manual);
                }
                catch (Exception ex)
                {
                    SafeLog("scan", ex);
                    try
                    {
                        ServiceSnapshot s;
                        lock (_pubSync) { s = _last; }
                        if (s != null)
                        {
                            ServiceSnapshot copy = CloneSnapshot(s);
                            copy.Scanning = false;
                            copy.UpdatedAt = DateTime.Now;
                            PublishFinal(copy);
                        }
                    }
                    catch { }
                }
                if (_stopping) break;
                try
                {
                    int idx = WaitHandle.WaitAny(new WaitHandle[] { _stopEvent, _wake }, RefreshMs);
                    if (idx == 0) break;
                }
                catch { break; }
            }
        }

        void OnPassiveStoreChanged()
        {
            try { PublishPassiveOverlay(); }
            catch (Exception ex) { SafeLog("passive-overlay", ex); }
        }

        void Publish(ServiceSnapshot snap)
        {
            lock (_pubSync) { _last = snap; }
            Action<ServiceSnapshot> h = SnapshotReady;
            if (h != null)
            {
                try { h(snap); } catch { }
            }
        }

        void PublishFinal(ServiceSnapshot snap)
        {
            lock (_pubSync) { _last = snap; }
            Action<ServiceSnapshot> h = SnapshotReady;
            if (h != null)
            {
                try { h(snap); } catch { }
            }
        }

        void PublishPassiveOverlay()
        {
            ServiceSnapshot over = null;
            lock (_pubSync)
            {
                if (_last == null) return;
                over = ComposePassive(_last);
                _last = over;
            }
            Action<ServiceSnapshot> h = SnapshotReady;
            if (h != null)
            {
                try { h(over); } catch { }
            }
        }

        static ServiceSnapshot CloneSnapshot(ServiceSnapshot s)
        {
            ServiceSnapshot c = new ServiceSnapshot();
            c.Scanning = s.Scanning;
            c.UpdatedAt = s.UpdatedAt;
            DeviceEntry[] arr = new DeviceEntry[s.Devices != null ? s.Devices.Length : 0];
            for (int i = 0; i < arr.Length; i++) arr[i] = s.Devices[i].Clone();
            c.Devices = arr;
            return c;
        }

        static string RowKey(string groupKey) { return "hid:" + groupKey; }

        static bool IsContainerKey(string key)
        {
            return !string.IsNullOrEmpty(key) && key.Length > 2 && key[0] == '{' && key[key.Length - 1] == '}';
        }

        // ----------------------------- Пассивные отчёты -----------------------------

        ServiceSnapshot ComposePassive(ServiceSnapshot baseSnap)
        {
            List<DeviceEntry> entries = new List<DeviceEntry>();
            Dictionary<string, DeviceEntry> placeholders = new Dictionary<string, DeviceEntry>(StringComparer.OrdinalIgnoreCase);
            if (baseSnap.Devices != null)
            {
                for (int i = 0; i < baseSnap.Devices.Length; i++)
                {
                    DeviceEntry e = baseSnap.Devices[i];
                    if (e.PassiveOwned)
                    {
                        placeholders[e.GroupKey] = e;
                    }
                    else
                    {
                        entries.Add(e.Clone());
                    }
                }
            }

            List<PassiveReading> readings = _store.Snapshot();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (PassiveReading r in readings)
            {
                if (string.IsNullOrEmpty(r.GroupKey) || !seen.Add(r.GroupKey)) continue;
                DeviceEntry ph;
                placeholders.TryGetValue(r.GroupKey, out ph);
                DeviceEntry e = new DeviceEntry();
                e.Key = RowKey(r.GroupKey);
                e.GroupKey = r.GroupKey;
                e.ContainerId = ph != null ? ph.ContainerId : (IsContainerKey(r.GroupKey) ? r.GroupKey : "");
                CatalogEntry cat = Catalog.Find((ushort)(r.Vid & 0xFFFF), (ushort)(r.Pid & 0xFFFF));
                string name = ph != null && !string.IsNullOrEmpty(ph.Name) ? ph.Name : "";
                if (string.IsNullOrEmpty(name) && cat != null) name = cat.Name;
                if (string.IsNullOrEmpty(name)) name = r.Product;
                if (string.IsNullOrEmpty(name)) name = "Беспроводное устройство";
                e.Name = name;
                DeviceKind kind = ph != null && ph.Kind != DeviceKind.Other ? ph.Kind : DeviceKind.Other;
                if (kind == DeviceKind.Other && cat != null) kind = cat.Kind;
                if (kind == DeviceKind.Other) kind = TextUtil.GuessKind(name);
                if (kind == DeviceKind.Mouse && TextUtil.GuessKind(name) == DeviceKind.Touchpad) kind = DeviceKind.Touchpad;
                e.Kind = kind;
                e.Percent = r.Percent;
                e.Charging = r.Charging;
                e.Full = r.Full;
                e.Online = r.Online;
                e.Stale = r.Stale;
                e.Source = r.Source;
                e.Protocol = r.Kind;
                e.Detail = r.Kind == "Rapoo" ? "Пассивный отчёт Rapoo" : "Пассивный отчёт Xenta";
                e.PassiveOwned = true;
                entries.Add(e);
            }

            foreach (KeyValuePair<string, DeviceEntry> kv in placeholders)
            {
                if (seen.Contains(kv.Key)) continue;
                DeviceEntry e = kv.Value.Clone();
                e.Percent = -1;
                e.Charging = false;
                e.Full = false;
                e.Online = true;
                e.Stale = false;
                e.Source = e.Protocol == "Rapoo" ? "Rapoo · 2.4 ГГц / USB" : "Xenta · 2.4 ГГц";
                e.Detail = "Ожидание кадров от устройства";
                e.PassiveOwned = true;
                entries.Add(e);
            }

            SortEntries(entries);
            ServiceSnapshot snap = new ServiceSnapshot();
            snap.Scanning = baseSnap.Scanning;
            snap.UpdatedAt = DateTime.Now;
            snap.Devices = entries.ToArray();
            return snap;
        }

        // ----------------------------- Основной скан -----------------------------

        void ScanOnce(bool manual)
        {
            _scanCount++;
            List<HidDeviceInfo> hid = HidEnumerator.Enumerate();
            List<BtDevice> btList = BluetoothScanner.Scan(hid);
            Dictionary<string, BtDevice> btByCid = new Dictionary<string, BtDevice>(StringComparer.OrdinalIgnoreCase);
            foreach (BtDevice b in btList)
                if (!string.IsNullOrEmpty(b.ContainerId)) btByCid[b.ContainerId] = b;

            Dictionary<string, HidGroup> gmap = new Dictionary<string, HidGroup>(StringComparer.OrdinalIgnoreCase);
            List<string> gorder = new List<string>();
            foreach (HidDeviceInfo c in hid)
            {
                string gk = string.IsNullOrEmpty(c.GroupKey) ? "fallback:" + c.IdLabel : c.GroupKey;
                HidGroup g;
                if (!gmap.TryGetValue(gk, out g))
                {
                    g = new HidGroup();
                    g.Key = gk;
                    gmap[gk] = g;
                    gorder.Add(gk);
                }
                g.Cols.Add(c);
            }

            foreach (string gk in gorder)
            {
                HidGroup g = gmap[gk];
                BtDevice bt;
                if (btByCid.TryGetValue(gk, out bt)) g.Bt = bt;
                PrepareGroup(g);
            }

            Dictionary<string, DeviceEntry> rows = new Dictionary<string, DeviceEntry>(StringComparer.OrdinalIgnoreCase);

            // Быстрый предварительный список: устройства видны сразу, ещё до опроса протоколов.
            foreach (string gk in gorder)
            {
                HidGroup g = gmap[gk];
                string rkey = RowKey(g.Key);
                if (g.Passive)
                {
                    rows[rkey] = MakePassivePlaceholder(g);
                }
                else if (g.Hidpp)
                {
                    // Logitech HID++ обрабатывается отдельно (может вернуть несколько устройств с ресивера).
                }
                else if (g.Cat != null || g.Candidate)
                {
                    rows[rkey] = CreateGroupRow(g, rkey);
                    if (g.Bt != null) ApplyBtBaseline(rows[rkey], g.Bt);
                }
            }

            foreach (BtDevice b in btList)
            {
                if (string.IsNullOrEmpty(b.ContainerId)) continue;
                if (gmap.ContainsKey(b.ContainerId)) continue;
                if (!b.HasBattery && !(b.Connected && b.Kind != DeviceKind.Other)) continue;
                string key = "bt:" + b.ContainerId;
                DeviceEntry e = MakeBtOnlyRow(b);
                rows[key] = e;
            }

            Publish(ComposeFromRows(rows, true, DateTime.Now));

            // ---- Logitech HID++ ----
            LogitechResult lr;
            try { lr = LogitechHidpp.Read(hid); }
            catch (Exception ex) { SafeLog("logitech", ex); lr = new LogitechResult(); }
            HashSet<string> logiProduced = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (DeviceEntry d in lr.Devices)
            {
                if (!string.IsNullOrEmpty(d.GroupKey)) logiProduced.Add(d.GroupKey);
                BtDevice bt = null;
                if (!string.IsNullOrEmpty(d.ContainerId) && btByCid.TryGetValue(d.ContainerId, out bt))
                {
                    if (d.Kind == DeviceKind.Other && bt.Kind != DeviceKind.Other) d.Kind = bt.Kind;
                    if (!d.HasLevel && bt.HasBattery)
                    {
                        int pct = HidBatteryReader.GenericLevel(bt.Percent, false);
                        if (pct >= 0)
                        {
                            d.Percent = pct;
                            d.Charging = false;
                            d.Full = false;
                            d.Detail = (d.Detail ?? "") + " · уровень из Bluetooth";
                        }
                    }
                    if (string.IsNullOrEmpty(d.Name) || DeviceClassifier.IsGenericHidName(d.Name) || d.Name == "Logitech wireless device")
                    {
                        if (!string.IsNullOrEmpty(bt.Name)) d.Name = bt.Name;
                    }
                }
                rows[d.Key] = d;
            }
            foreach (string gk in gorder)
            {
                HidGroup g = gmap[gk];
                if (!g.Hidpp || logiProduced.Contains(g.Key)) continue;
                BtDevice bt = g.Bt;
                if (bt != null)
                {
                    if (bt.HasBattery || (bt.Connected && bt.Kind != DeviceKind.Other))
                    {
                        DeviceEntry e = MakeBtOnlyRow(bt);
                        e.GroupKey = g.Key;
                        e.ContainerId = g.Key;
                        if (g.Cat != null || !DeviceClassifier.IsGenericHidName(g.Name)) e.Name = g.Name;
                        if (g.Kind != DeviceKind.Other && bt.Kind == DeviceKind.Other) e.Kind = g.Kind;
                        if (e.Protocol == "Bluetooth") e.Detail = "Bluetooth-устройство Logitech; HID++ не ответил";
                        rows["bt:" + g.Key] = e;
                        continue;
                    }
                }
                DeviceEntry ph = new DeviceEntry();
                ph.Key = RowKey(g.Key);
                ph.GroupKey = g.Key;
                ph.ContainerId = IsContainerKey(g.Key) ? g.Key : "";
                ph.Name = g.Name;
                ph.Kind = g.Kind;
                ph.Percent = -1;
                ph.Source = "Logitech HID++";
                ph.Protocol = "Logitech HID++";
                ph.Detail = g.Cat != null && g.Cat.Family == "Logitech" ? "Устройство не ответило" : "Logitech HID++ не ответил (ресивер или спящее устройство)";
                ph.Online = true;
                rows[ph.Key] = ph;
            }

            // ---- Стандартные HID-страницы батареи ----
            Dictionary<string, bool> genericApplied = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            foreach (string gk in gorder)
            {
                HidGroup g = gmap[gk];
                if (g.Passive || g.Hidpp || g.HasDigitizer) continue;
                if (g.Bt != null && g.Bt.HasBattery) continue;
                GenericBatteryResult gr = null;
                for (int ci = 0; ci < g.Cols.Count; ci++)
                {
                    HidDeviceInfo c = g.Cols[ci];
                    if (c.UsagePage == 0x0084 || c.UsagePage == 0x0085) continue;
                    if (c.NumInputValueCaps == 0 && c.NumFeatureValueCaps == 0) continue;
                    if (c.InputLen <= 0 && c.FeatureLen <= 0) continue;
                    try
                    {
                        GenericBatteryResult r = HidBatteryReader.Read(c);
                        if (r.HasValue) { gr = r; break; }
                    }
                    catch { }
                }
                if (gr == null) continue;
                string rkey = RowKey(g.Key);
                DeviceEntry row;
                if (!rows.TryGetValue(rkey, out row))
                {
                    row = CreateGroupRow(g, rkey);
                    rows[rkey] = row;
                }
                if (row.Percent < 0)
                {
                    row.Percent = gr.Percent;
                    row.Charging = gr.Charging;
                    row.Full = gr.Full;
                    row.Source = g.BluetoothHid ? "HID · Bluetooth" : "HID · стандартный отчёт";
                    row.Protocol = "Generic HID";
                    row.Detail = "Стандартная страница батареи HID";
                    row.Online = true;
                    row.Stale = false;
                    genericApplied[g.Key] = true;
                }
            }

            // ---- Известные и автоопределяемые протоколы 2.4 ГГц ----
            foreach (string gk in gorder)
            {
                HidGroup g = gmap[gk];
                if (g.Passive || g.Hidpp) continue;
                if (g.Bt != null && g.Bt.HasBattery && g.Cat == null) continue;
                string gname = g.Name;
                if (VendorAutoRules.NeverProbe(g.Vid, g.Pid)) continue;
                if (VendorAutoRules.IsBootloaderName(gname)) continue;

                if (g.Cat != null)
                {
                    // Известное по каталогу устройство: сразу его семейство, без чужих проб.
                    string fam = g.Cat.Family;
                    HidDeviceInfo coll = VendorAutoRules.FindCollection(fam, g.Cols);
                    DeviceEntry row = rows[RowKey(g.Key)];
                    if (coll == null)
                    {
                        if (!row.HasLevel && row.Detail == "Ожидание ответа")
                            row.Detail = "Раскладка протокола не найдена";
                        continue;
                    }
                    ProbeState st = GetState(g.Key);
                    st.Family = fam;
                    ProcessProbe(g, row, st, fam, coll, true, manual, sourceLabel: VendorReaders.Label(fam));
                }
                else
                {
                    ProbeState st = GetState(g.Key);
                    int now = Environment.TickCount;
                    if (st.Family != null)
                    {
                        HidDeviceInfo coll = VendorAutoRules.FindCollection(st.Family, g.Cols);
                        if (coll == null) continue;
                        DeviceEntry row;
                        if (!rows.TryGetValue(RowKey(g.Key), out row))
                        {
                            row = CreateGroupRow(g, RowKey(g.Key));
                            rows[RowKey(g.Key)] = row;
                        }
                        string label = "Авто · " + VendorReaders.Label(st.Family);
                        ProcessProbe(g, row, st, st.Family, coll, false, manual, sourceLabel: label);
                    }
                    else
                    {
                        bool attempt = manual || Due(now, st.NextProbeTick);
                        if (!attempt) continue;
                        List<string> candidates = VendorAutoRules.CandidateFamilies(g.Cols, g.Vid, g.Pid);
                        bool bound = false;
                        foreach (string fam in candidates)
                        {
                            HidDeviceInfo coll = VendorAutoRules.FindCollection(fam, g.Cols);
                            if (coll == null) continue;
                            st.LastProbeTick = now;
                            st.LastAskTick = now;
                            ProbeResult res = VendorReaders.Read(fam, coll, false);
                            if (res != null && res.Answered)
                            {
                                st.Family = fam;
                                st.LastResult = res;
                                st.LastAnswerTick = now;
                                st.Misses = 0;
                                st.NextProbeTick = 0;
                                st.UnknownMisses = 0;
                                DeviceEntry row;
                                if (!rows.TryGetValue(RowKey(g.Key), out row))
                                {
                                    row = CreateGroupRow(g, RowKey(g.Key));
                                    rows[RowKey(g.Key)] = row;
                                }
                                string label = "Авто · " + VendorReaders.Label(fam);
                                ApplyAnswer(row, g, res, fam, label, false, false);
                                bound = true;
                                break;
                            }
                        }
                        if (!bound)
                        {
                            st.UnknownMisses++;
                            int delay = st.UnknownMisses <= 5 ? 600000 : 3600000;
                            st.NextProbeTick = unchecked(now + delay);
                        }
                    }
                }
            }

            // Убираем устаревшие записи автоопределения.
            List<string> dropStates = new List<string>();
            foreach (string k in _states.Keys)
                if (!gmap.ContainsKey(k)) dropStates.Add(k);
            foreach (string k in dropStates) _states.Remove(k);

            // Финальные подписи для неответивших устройств.
            foreach (DeviceEntry row in rows.Values)
            {
                if (row.Detail == "Ожидание ответа")
                    row.Detail = "Устройство не ответило (уровень недоступен)";
                else if (row.Detail == "Устройство обнаружено, уровень пока не прочитан")
                    row.Detail = "Уровень заряда недоступен (протокол не распознан)";
            }

            Publish(ComposeFromRows(rows, false, DateTime.Now));
        }

        // ----------------------------- Подготовка групп -----------------------------

        static bool IsHidppCollection(HidDeviceInfo c)
        {
            if (c.Vid != 0x046D) return false;
            bool pt = c.Pid == 0xC54F || c.Pid == 0xC0A9 || c.Pid == 0xC0A4 || c.Pid == 0xC36D;
            bool s = c.OutputLen == 7 && ((c.UsagePage == 0xFF00 && c.Usage == 0x0001) ||
                                          (pt && c.UsagePage == 0xFF43 && c.Usage == 0x0301));
            bool l = c.OutputLen == 20 && ((c.UsagePage == 0xFF00 && c.Usage == 0x0002) ||
                                           (c.UsagePage == 0xFF43 && (c.Usage == 0x0202 || (pt && c.Usage == 0x0302))));
            return s || l;
        }

        void PrepareGroup(HidGroup g)
        {
            ushort vid = 0, pid = 0;
            bool gotIds = false;
            bool anyVendor = false, allPower = true;
            bool hasBatteryPage = false, hasMouse = false, hasKeyboard = false;
            for (int i = 0; i < g.Cols.Count; i++)
            {
                HidDeviceInfo c = g.Cols[i];
                if (!gotIds && (c.Vid != 0 || c.Pid != 0)) { vid = c.Vid; pid = c.Pid; gotIds = true; }
                if (c.UsagePage >= 0xFF00) anyVendor = true;
                if (c.UsagePage == 0x000D) g.HasDigitizer = true;
                if (c.UsagePage == 0x0006 || c.UsagePage == 0x0084 || c.UsagePage == 0x0085) hasBatteryPage = true;
                if (c.UsagePage == 0x0001 && c.Usage == 0x0002) hasMouse = true;
                if (c.UsagePage == 0x0001 && c.Usage == 0x0006) hasKeyboard = true;
                if (c.UsagePage != 0x0084 && c.UsagePage != 0x0085) allPower = false;
                if (c.BluetoothHid) g.BluetoothHid = true;
                if (!g.Hidpp && IsHidppCollection(c)) g.Hidpp = true;
                PassiveKind pk = PassiveLayouts.KindOf(c);
                if (pk != PassiveKind.None && !g.Passive)
                {
                    g.Passive = true;
                    g.PassiveKindName = pk == PassiveKind.Xenta ? "Xenta" : "Rapoo";
                    g.PassiveSource = pk == PassiveKind.Xenta ? "Xenta · 2.4 ГГц" : "Rapoo · 2.4 ГГц / USB";
                }
            }
            g.Vid = vid;
            g.Pid = pid;
            if (vid != 0 || pid != 0) g.Cat = Catalog.Find(vid, pid);

            // Кандидаты для списка: всё, что связано с беспроводными периферийными устройствами.
            // Обычные проводные HID (например, регуляторы громкости USB-микрофонов и колонок,
            // состоящие только из consumer-страницы 0x0C) в список не попадают.
            bool candidate = g.Passive || g.Hidpp || g.Bt != null || g.BluetoothHid || g.Cat != null ||
                             anyVendor || (hasBatteryPage && !allPower);
            // Комбо-ресиверы без vendor-коллекций: клавиатура и мышь в одном контейнере.
            if (!candidate && hasMouse && hasKeyboard && !g.HasDigitizer) candidate = true;
            g.Candidate = candidate;

            // Имя: каталог > HID product > Bluetooth имя.
            g.Name = DeviceClassifier.MakeDisplayName(g.Cols, g.Cat, g.Bt != null ? g.Bt.Name : "", DeviceKind.Other, vid, pid);

            DeviceKind kind = DeviceKind.Other;
            if (g.Cat != null) kind = g.Cat.Kind;
            if (kind == DeviceKind.Other) kind = DeviceClassifier.KindFromCollections(g.Cols, vid, pid);
            if (kind == DeviceKind.Other && g.Bt != null) kind = g.Bt.Kind;
            if (kind == DeviceKind.Other) kind = DeviceClassifier.KindFromBleIds(vid, pid);
            if (kind == DeviceKind.Other) kind = TextUtil.GuessKind(g.Name);
            if (kind == DeviceKind.Mouse && TextUtil.GuessKind(g.Name) == DeviceKind.Touchpad) kind = DeviceKind.Touchpad;
            g.Kind = kind;
        }

        DeviceEntry MakePassivePlaceholder(HidGroup g)
        {
            DeviceEntry e = new DeviceEntry();
            e.Key = RowKey(g.Key);
            e.GroupKey = g.Key;
            e.ContainerId = IsContainerKey(g.Key) ? g.Key : "";
            e.Name = g.Name;
            e.Kind = g.Kind;
            e.Percent = -1;
            e.Source = g.PassiveSource;
            e.Protocol = g.PassiveKindName;
            e.Detail = "Ожидание кадров от устройства";
            e.Online = true;
            e.PassiveOwned = true;
            return e;
        }

        DeviceEntry MakeBtOnlyRow(BtDevice b)
        {
            DeviceEntry e = new DeviceEntry();
            e.Key = "bt:" + b.ContainerId;
            e.GroupKey = b.ContainerId;
            e.ContainerId = b.ContainerId;
            e.Name = string.IsNullOrEmpty(b.Name) ? "Bluetooth device" : b.Name;
            e.Kind = b.Kind;
            e.Online = b.Connected;
            e.Protocol = "Bluetooth";
            if (b.HasBattery)
            {
                e.Percent = HidBatteryReader.GenericLevel(b.Percent, false);
                e.Source = "Bluetooth · Windows";
                e.Detail = e.HasLevel ? "Уровень заряда из Windows Bluetooth" : "Windows не сообщил уровень";
            }
            else
            {
                e.Percent = -1;
                e.Source = "Bluetooth";
                e.Detail = "Уровень заряда недоступен";
            }
            return e;
        }

        void ApplyBtBaseline(DeviceEntry row, BtDevice b)
        {
            if (row == null || b == null) return;
            if (b.HasBattery)
            {
                int pct = HidBatteryReader.GenericLevel(b.Percent, false);
                if (pct >= 0)
                {
                    row.Percent = pct;
                    row.Charging = false;
                    row.Full = false;
                    row.Source = "Bluetooth · Windows";
                    row.Protocol = "Bluetooth";
                    row.Detail = "Уровень заряда из Windows Bluetooth";
                    row.Online = true;
                }
            }
            if (row.Kind == DeviceKind.Other && b.Kind != DeviceKind.Other) row.Kind = b.Kind;
        }

        DeviceEntry CreateGroupRow(HidGroup g, string rkey)
        {
            DeviceEntry e = new DeviceEntry();
            e.Key = rkey;
            e.GroupKey = g.Key;
            e.ContainerId = IsContainerKey(g.Key) ? g.Key : "";
            e.Name = string.IsNullOrEmpty(g.Name) ? "Беспроводное устройство" : g.Name;
            e.Kind = g.Kind;
            e.Percent = -1;
            e.Online = true;
            if (g.Passive)
            {
                e.Source = g.PassiveSource;
                e.Protocol = g.PassiveKindName;
                e.Detail = "Ожидание кадров от устройства";
                e.PassiveOwned = true;
            }
            else if (g.Cat != null)
            {
                e.Source = VendorReaders.Label(g.Cat.Family);
                e.Protocol = g.Cat.Family;
                e.Detail = "Ожидание ответа";
            }
            else
            {
                e.Source = g.BluetoothHid ? "Bluetooth HID" : (g.Candidate ? "HID" : "HID");
                e.Protocol = "";
                e.Detail = "Устройство обнаружено, уровень пока не прочитан";
            }
            return e;
        }

        // ----------------------------- Опрос протоколов -----------------------------

        ProbeState GetState(string key)
        {
            ProbeState st;
            if (!_states.TryGetValue(key, out st)) { st = new ProbeState(); _states[key] = st; }
            return st;
        }

        static bool Due(int now, int dueTick)
        {
            return unchecked(now - dueTick) >= 0;
        }

        static int Since(int now, int pastTick)
        {
            return unchecked(now - pastTick);
        }

        static bool IsEvisionFamily(string family)
        {
            return family == VendorReaders.Evision || family == VendorReaders.EvisionMouse || family == VendorReaders.Iqunix;
        }

        static int MissDelay(int misses)
        {
            if (misses <= 2) return 0;
            if (misses == 3) return 300000;
            if (misses == 4) return 600000;
            if (misses == 5) return 1200000;
            return 3600000;
        }

        void ProcessProbe(HidGroup g, DeviceEntry row, ProbeState st, string family, HidDeviceInfo coll,
            bool knownVendor, bool manual, string sourceLabel)
        {
            int now = Environment.TickCount;
            bool evisionThrottle = !manual && IsEvisionFamily(family) && st.LastProbeTick != 0 &&
                                   st.LastAnswerTick != 0 && Since(now, st.LastProbeTick) < 600000;
            bool backoff = !manual && st.Misses > 0 && st.NextProbeTick != 0 && !Due(now, st.NextProbeTick);
            ProbeResult res = null;
            bool attempted = false;
            if (!evisionThrottle && !backoff)
            {
                attempted = true;
                st.LastProbeTick = now;
                st.LastAskTick = now;
                res = VendorReaders.Read(family, coll, knownVendor);
                if (res != null && res.Answered)
                {
                    st.LastResult = res;
                    st.LastAnswerTick = now;
                    st.Misses = 0;
                    st.NextProbeTick = 0;
                }
                else
                {
                    st.Misses++;
                    int delay = MissDelay(st.Misses);
                    st.NextProbeTick = unchecked(now + delay);
                }
            }

            if (res != null && res.Answered)
            {
                ApplyAnswer(row, g, res, family, sourceLabel, false, false);
                return;
            }

            // Нет свежего ответа: показываем последний успешный ответ, пока он не устарел (5 минут).
            if (st.LastResult != null && st.LastResult.Answered)
            {
                int age = Since(now, st.LastAnswerTick);
                if (age < 0) age = 0;
                if (st.LastResult.Offline)
                {
                    ApplyAnswer(row, g, st.LastResult, family, sourceLabel, false, age > 60000);
                    return;
                }
                if (age <= 300000)
                {
                    ApplyAnswer(row, g, st.LastResult, family, sourceLabel, true, age > 60000);
                    return;
                }
            }

            // Данных нет: не затираем универсальный HID-фолбэк, если он уже сработал.
            if (!row.HasLevel)
            {
                row.Source = sourceLabel;
                row.Protocol = VendorReaders.Label(family);
                if (row.Detail == "Ожидание ответа" || string.IsNullOrEmpty(row.Detail) ||
                    row.Detail == "Устройство обнаружено, уровень пока не прочитан")
                    row.Detail = attempted ? "Устройство не ответило (уровень недоступен)" : "Ожидание следующей попытки опроса";
                if (attempted && st.Misses >= 3) row.Detail = "Нет ответа; следующая попытка позже";
            }
        }

        void ApplyAnswer(DeviceEntry row, HidGroup g, ProbeResult res, string family, string sourceLabel, bool fromCache, bool stale)
        {
            if (row.Kind == DeviceKind.Other)
            {
                DeviceKind dk = VendorReaders.DefaultKind(family);
                if (dk != DeviceKind.Other) row.Kind = dk;
            }
            row.Source = sourceLabel;
            row.Protocol = VendorReaders.Label(family);
            row.Stale = stale && !res.Offline;
            if (res.Offline)
            {
                row.Online = false;
                row.Percent = -1;
                row.Charging = false;
                row.Full = false;
                row.Detail = "Устройство не в сети (нет связи с ресивером)";
                return;
            }
            row.Online = true;
            if (res.HasLevel)
            {
                row.Percent = res.Percent;
                row.Charging = res.Charging;
                row.Full = res.Full;
                row.Detail = (fromCache ? "Последние данные · " : "") + "Протокол " + VendorReaders.Label(family);
                if (stale) row.Detail = "Данные могли устареть · " + VendorReaders.Label(family);
            }
            else
            {
                // Протокол ответил, но уровень не сообщил (например, только признак зарядки).
                if (res.Charging)
                {
                    row.Charging = true;
                    row.Detail = "Зарядка (уровень не сообщается)";
                }
                else if (string.IsNullOrEmpty(row.Detail) || row.Detail == "Ожидание ответа")
                {
                    row.Detail = "Устройство ответило, уровень недоступен";
                }
            }
        }

        // ----------------------------- Сборка и сортировка -----------------------------

        ServiceSnapshot ComposeFromRows(Dictionary<string, DeviceEntry> rows, bool scanning, DateTime updated)
        {
            ServiceSnapshot baseSnap = new ServiceSnapshot();
            baseSnap.Scanning = scanning;
            baseSnap.UpdatedAt = updated;
            List<DeviceEntry> list = new List<DeviceEntry>();
            foreach (DeviceEntry e in rows.Values) list.Add(e.Clone());
            baseSnap.Devices = list.ToArray();
            return ComposePassive(baseSnap);
        }

        static int KindOrder(DeviceKind k)
        {
            switch (k)
            {
                case DeviceKind.Mouse: return 0;
                case DeviceKind.Keyboard: return 1;
                case DeviceKind.Headset: return 2;
                case DeviceKind.Gamepad: return 3;
                case DeviceKind.Touchpad: return 4;
                default: return 5;
            }
        }

        static int CompareEntries(DeviceEntry a, DeviceEntry b)
        {
            bool ha = a.HasLevel, hb = b.HasLevel;
            if (ha != hb) return ha ? -1 : 1;
            if (ha)
            {
                int c = a.Percent.CompareTo(b.Percent);
                if (c != 0) return c;
            }
            else
            {
                if (a.Online != b.Online) return a.Online ? -1 : 1;
            }
            int k = KindOrder(a.Kind).CompareTo(KindOrder(b.Kind));
            if (k != 0) return k;
            int n = string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            if (n != 0) return n;
            return string.CompareOrdinal(a.Key, b.Key);
        }

        static void SortEntries(List<DeviceEntry> entries)
        {
            entries.Sort(CompareEntries);
        }

        static void SafeLog(string where, Exception ex)
        {
            try
            {
                string dir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WirelessCharge");
                System.IO.Directory.CreateDirectory(dir);
                System.IO.File.AppendAllText(System.IO.Path.Combine(dir, "errors.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " [" + where + "] " + ex.ToString() + "\r\n");
            }
            catch { }
        }
    }
}
