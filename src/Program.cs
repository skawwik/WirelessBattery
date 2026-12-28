using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;

namespace WirelessCharge
{
    public static class Log
    {
        public static void Write(string where, Exception ex)
        {
            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WirelessCharge");
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, "errors.log");
                FileInfo fi = new FileInfo(path);
                if (fi.Exists && fi.Length > 262144) { try { fi.Delete(); } catch { } }
                File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " [" + where + "] " +
                    (ex != null ? ex.ToString() : "") + "\r\n", Encoding.UTF8);
            }
            catch { }
        }
    }

    /// <summary>Связывает фоновый сборщик заряда с иконкой в трее, выпадающей панелью и полосой над панелью задач.</summary>
    sealed class AppController
    {
        readonly Application _app;
        readonly EventWaitHandle _showEvent;
        readonly AppSettings _settings;
        readonly DeviceService _service = new DeviceService();
        TrayIcon _tray;
        FlyoutWindow _flyout;
        StripWindow _strip;
        ServiceSnapshot _latest;
        Thread _showThread;
        readonly ManualResetEvent _stopShow = new ManualResetEvent(false);
        readonly Dictionary<string, bool> _lowNotified = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        bool _shuttingDown;
        bool _shutdownDone;

        public AppController(Application app, EventWaitHandle showEvent)
        {
            _app = app;
            _showEvent = showEvent;
            _settings = AppSettings.Load();
        }

        public void Start(bool autostart)
        {
            try
            {
                _tray = new TrayIcon();
                _tray.OpenRequested += OnTrayOpen;
                _tray.RefreshRequested += delegate { _service.RequestRefresh(true); };
                _tray.PinToggleRequested += delegate { SetPinned(!_settings.Pinned); };
                _tray.AutoStartToggleRequested += delegate { SetAutoStart(!_settings.AutoStart); };
                _tray.ExitRequested += ExitApp;
                _tray.BalloonClicked += OpenFlyout;

                _flyout = new FlyoutWindow();
                _flyout.RefreshRequested += delegate { _service.RequestRefresh(true); };
                _flyout.PinnedChanged += SetPinned;
                _flyout.AutoStartChanged += SetAutoStart;
                _flyout.ExitRequested += ExitApp;

                _strip = new StripWindow();
                _strip.OpenRequested += OpenFlyout;

                SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
                SystemEvents.UserPreferenceChanged += OnUserPrefChanged;

                _tray.UpdatePinned(_settings.Pinned);
                _tray.UpdateAutoStart(_settings.AutoStart);
                _flyout.SetPinned(_settings.Pinned);
                _flyout.SetAutoStart(_settings.AutoStart);

                if (_settings.Pinned) _strip.ShowStrip();

                _service.SnapshotReady += OnSnapshotFromWorker;
                _service.Start();

                _showThread = new Thread(ShowWatcherLoop);
                _showThread.IsBackground = true;
                _showThread.Name = "WirelessCharge.ShowWatcher";
                _showThread.Start();

                if (!autostart)
                    _app.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(OpenFlyout));
            }
            catch (Exception ex)
            {
                Log.Write("start", ex);
            }
        }

        // ------------------------------ Потоки -> UI ------------------------------

        void OnSnapshotFromWorker(ServiceSnapshot snap)
        {
            if (_shuttingDown || snap == null) return;
            try
            {
                _app.Dispatcher.BeginInvoke((Action)delegate { ApplySnapshot(snap); });
            }
            catch { }
        }

        void ShowWatcherLoop()
        {
            try
            {
                WaitHandle[] handles = new WaitHandle[] { _stopShow, _showEvent };
                while (true)
                {
                    int idx = WaitHandle.WaitAny(handles);
                    if (idx == 0) break;
                    if (idx == 1 && !_shuttingDown)
                    {
                        try { _app.Dispatcher.BeginInvoke((Action)delegate { OpenFlyout(); }); }
                        catch { }
                    }
                }
            }
            catch { }
        }

        // ------------------------------ UI-события ------------------------------

        void OnTrayOpen()
        {
            if (_shuttingDown) return;
            if (_flyout.IsVisible)
            {
                _flyout.HideFlyout();
                return;
            }
            // Если панель только что скрылась из-за этого же клика по трею (Deactivated), не открываем её снова.
            int sinceHidden = unchecked(Environment.TickCount - _flyout.HiddenTick);
            if (_flyout.HiddenTick != 0 && sinceHidden >= 0 && sinceHidden < 320) return;
            OpenFlyout();
        }

        double ComputeFlyoutReserve()
        {
            if (!_settings.Pinned || _strip == null || !_strip.IsVisible) return 0;
            if (double.IsNaN(_strip.Top)) return 46;
            double reserve = SystemParameters.WorkArea.Bottom - _strip.Top + 4;
            if (reserve < 0) reserve = 0;
            return reserve;
        }

        void OpenFlyout()
        {
            if (_shuttingDown || _flyout == null) return;
            double reserve = ComputeFlyoutReserve();
            if (_latest != null) _flyout.UpdateSnapshot(_latest);
            _flyout.SetPinned(_settings.Pinned);
            _flyout.SetAutoStart(_settings.AutoStart);
            _flyout.OpenNear(reserve);
        }

        void ApplySnapshot(ServiceSnapshot snap)
        {
            if (_shuttingDown || snap == null) return;
            _latest = snap;
            try { _tray.UpdateSnapshot(snap); } catch (Exception ex) { Log.Write("tray-update", ex); }

            string lowName;
            int lowPct;
            CheckLowBattery(snap, out lowName, out lowPct);
            if (lowName != null) { try { _tray.ShowLowBattery(lowName, lowPct); } catch { } }

            if (_flyout != null && _flyout.IsVisible)
            {
                try { _flyout.UpdateSnapshot(snap); } catch (Exception ex) { Log.Write("flyout-update", ex); }
            }
            if (_strip != null && _strip.IsVisible)
            {
                try { _strip.SetSnapshot(snap); } catch (Exception ex) { Log.Write("strip-update", ex); }
            }
        }

        void CheckLowBattery(ServiceSnapshot snap, out string lowName, out int lowPct)
        {
            lowName = null;
            lowPct = 0;
            if (snap.Devices == null) return;
            for (int i = 0; i < snap.Devices.Length; i++)
            {
                DeviceEntry e = snap.Devices[i];
                if (string.IsNullOrEmpty(e.Key)) continue;
                if (!e.HasLevel || !e.Online)
                {
                    continue;
                }
                if (e.Charging || e.Full || e.Percent > 25)
                {
                    _lowNotified.Remove(e.Key);
                    continue;
                }
                if (e.Percent <= 20 && !_lowNotified.ContainsKey(e.Key))
                {
                    _lowNotified[e.Key] = true;
                    if (lowName == null) { lowName = e.Name; lowPct = e.Percent; }
                }
            }
        }

        void SetPinned(bool value)
        {
            if (_shuttingDown) return;
            _settings.Pinned = value;
            AppSettings.Save(_settings);
            try
            {
                if (value)
                {
                    if (_latest != null) _strip.SetSnapshot(_latest);
                    _strip.ShowStrip();
                    _strip.EnsurePositioned();
                }
                else
                {
                    _strip.Hide();
                }
            }
            catch (Exception ex) { Log.Write("pin", ex); }
            if (_tray != null) _tray.UpdatePinned(value);
            if (_flyout != null) _flyout.SetPinned(value);
            if (value && _flyout != null && _flyout.IsVisible) OpenFlyout();
        }

        void SetAutoStart(bool value)
        {
            if (_shuttingDown) return;
            AppSettings.SetAutoStart(value);
            _settings.AutoStart = AppSettings.IsAutoStartEnabled();
            if (_tray != null) _tray.UpdateAutoStart(_settings.AutoStart);
            if (_flyout != null) _flyout.SetAutoStart(_settings.AutoStart);
            if (_settings.AutoStart != value && _tray != null)
            {
                _tray.ShowBalloon("Автозапуск", "Не удалось изменить параметр автозапуска в реестре пользователя.",
                    System.Windows.Forms.ToolTipIcon.Warning);
            }
        }

        void OnDisplayChanged(object sender, EventArgs e)
        {
            RepositionAll();
        }

        void OnUserPrefChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            RepositionAll();
        }

        void RepositionAll()
        {
            if (_shuttingDown) return;
            try
            {
                _app.Dispatcher.BeginInvoke((Action)delegate
                {
                    try
                    {
                        if (_strip != null && _strip.IsVisible) _strip.EnsurePositioned();
                        if (_flyout != null && _flyout.IsVisible)
                        {
                            _flyout.SetBottomReserve(ComputeFlyoutReserve());
                            _flyout.Reposition();
                        }
                    }
                    catch { }
                });
            }
            catch { }
        }

        void ExitApp()
        {
            if (_shuttingDown) return;
            _shuttingDown = true;
            try { _app.Shutdown(); } catch { }
        }

        public void Shutdown()
        {
            if (_shutdownDone) return;
            _shutdownDone = true;
            _shuttingDown = true;
            try
            {
                SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
                SystemEvents.UserPreferenceChanged -= OnUserPrefChanged;
            }
            catch { }
            try
            {
                _service.SnapshotReady -= OnSnapshotFromWorker;
                _service.Dispose();
            }
            catch (Exception ex) { Log.Write("service-dispose", ex); }
            try { _stopShow.Set(); } catch { }
            try { if (_showThread != null) _showThread.Join(700); } catch { }
            try { _stopShow.Close(); } catch { }
            try
            {
                if (_flyout != null) { _flyout.AllowClose = true; _flyout.Close(); }
            }
            catch { }
            try
            {
                if (_strip != null) { _strip.AllowClose = true; _strip.Close(); }
            }
            catch { }
            try { if (_tray != null) _tray.Dispose(); } catch { }
        }
    }

    public sealed class WirelessChargeApp : Application
    {
        readonly bool _autostart;
        readonly EventWaitHandle _showEvent;
        AppController _controller;

        public WirelessChargeApp(bool autostart, EventWaitHandle showEvent)
        {
            _autostart = autostart;
            _showEvent = showEvent;
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            DispatcherUnhandledException += OnUiException;
            AppDomain.CurrentDomain.UnhandledException += OnDomainException;
            _controller = new AppController(this, _showEvent);
            _controller.Start(_autostart);
        }

        void OnUiException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            Log.Write("ui", e.Exception);
            e.Handled = true;
        }

        void OnDomainException(object sender, UnhandledExceptionEventArgs e)
        {
            Log.Write("domain", e.ExceptionObject as Exception);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            try { if (_controller != null) _controller.Shutdown(); } catch { }
            base.OnExit(e);
        }
    }

    public static class Program
    {
        const string MutexName = "Local\\WirelessCharge_SingleInstance";
        const string ShowEventName = "Local\\WirelessCharge_Show";

        [STAThread]
        public static void Main(string[] args)
        {
            bool autostart = false;
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], "--autostart", StringComparison.OrdinalIgnoreCase)) autostart = true;

            bool createdNew;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    // Второй экземпляр только просит уже запущенную программу показать панель.
                    try
                    {
                        using (EventWaitHandle ev = EventWaitHandle.OpenExisting(ShowEventName)) ev.Set();
                    }
                    catch { }
                    return;
                }

                EventWaitHandle showEvent;
                try { showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName); }
                catch { showEvent = new EventWaitHandle(false, EventResetMode.AutoReset); }

                try { System.Windows.Forms.Application.EnableVisualStyles(); } catch { }
                try { System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false); } catch { }

                try
                {
                    WirelessChargeApp app = new WirelessChargeApp(autostart, showEvent);
                    app.Run();
                }
                catch (Exception ex)
                {
                    Log.Write("main", ex);
                }
                finally
                {
                    try { showEvent.Close(); } catch { }
                    GC.KeepAlive(mutex);
                }
            }
        }
    }
}
