using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WirelessBattery
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            if (args.Length == 2 && args[0] == "--report") { File.WriteAllText(args[1], Scanner.Report(), Encoding.UTF8); Scanner.Stop(); return; }
            bool mine;
            using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\WirelessBatteryShow", out mine))
            {
                if (!mine) { show.Set(); return; } // уже запущена: показать её окно
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new Main(show, args.Contains("--tray"), args.Contains("--demo")));
            }
        }
    }

    sealed class Main : ApplicationContext
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        readonly Window win;
        readonly NotifyIcon tray = new NotifyIcon();
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 60000 };
        readonly Tracker tracker = new Tracker();
        readonly RegisteredWaitHandle wait;
        readonly bool demo;
        bool busy;

        public Main(EventWaitHandle show, bool hidden, bool demo)
        {
            this.demo = demo;
            win = new Window();
            var handle = win.Handle; // окно нужно для вызовов из других потоков, даже если скрыто
            var auto = new ToolStripMenuItem("Запускать вместе с Windows", null, (s, e) => ToggleAuto((ToolStripMenuItem)s)) { Checked = AutoPath() != null };
            if (auto.Checked) SetAuto(true); // файл могли перенести
            var menu = new ContextMenuStrip();
            menu.Items.Add("Открыть", null, (s, e) => win.Reveal());
            menu.Items.Add("Обновить", null, (s, e) => Refresh());
            menu.Items.Add(auto);
            menu.Items.Add("Скопировать отчёт об устройствах", null, (s, e) => CopyReport());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Выход", null, (s, e) => Quit());
            tray.ContextMenuStrip = menu;
            tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) win.Reveal(); };
            tray.BalloonTipClicked += (s, e) => win.Reveal();
            win.RefreshClicked += Refresh;
            win.ReportClicked += CopyReport;
            SetIcon(null); tray.Text = "Заряд"; tray.Visible = true;
            timer.Tick += (s, e) => Refresh();
            timer.Start();
            wait = ThreadPool.RegisterWaitForSingleObject(show, (s, t) => win.BeginInvoke((Action)win.Reveal), null, -1, false);
            if (!hidden) win.Reveal();
            Refresh();
        }

        async void Refresh()
        {
            if (busy) return;
            busy = true;
            try
            {
                List<Reading> fresh = demo ? Demo() : await Task.Run(() => Scanner.Scan());
                var list = tracker.Update(fresh, DateTime.Now);
                win.ShowDevices(list, demo ? null : Scanner.Problem);
                var low = list.Where(r => r.Online && r.State != "выключено" && r.Percent.HasValue).OrderBy(r => r.Percent).FirstOrDefault();
                SetIcon(low == null ? null : low.Percent);
                var text = low == null ? "Заряд" : low.Name + ": " + low.ValueText;
                tray.Text = text.Length > 63 ? text.Substring(0, 63) : text;
                var warn = tracker.TakeWarnings();
                if (warn.Count > 0) tray.ShowBalloonTip(5000, "Пора зарядить", string.Join("\n", warn.Select(r => r.Name + ": " + r.ValueText)), ToolTipIcon.Warning);
            }
            finally { busy = false; }
        }

        static List<Reading> Demo()
        {
            return new List<Reading> {
                new Reading { Key = "1", Name = "Мышь Logitech G Pro", Source = "Приёмник 2,4 ГГц", Percent = 84 },
                new Reading { Key = "2", Name = "AirPods Pro", Source = "Bluetooth", Percent = 40, Detail = "Л 40%, П 55%, кейс 80%" },
                new Reading { Key = "3", Name = "Клавиатура", Source = "Приёмник 2,4 ГГц", Percent = 15, State = "спит" },
                new Reading { Key = "4", Name = "Геймпад Xbox", Source = "Xbox Wireless", Percent = 50, Level = "Средний" },
                new Reading { Key = "5", Name = "2.4G Receiver", Source = "USB", NoData = true } };
        }

        async void CopyReport()
        {
            var text = await Task.Run(() => Scanner.Report());
            try { Clipboard.SetText(text); win.Status("Отчёт скопирован, вставь его в чат"); }
            catch (Exception) { win.Status("Буфер обмена занят, нажми ещё раз"); }
        }

        void SetIcon(int? percent)
        {
            using (var b = new Bitmap(32, 32))
            using (var g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var br = new SolidBrush(percent.HasValue ? Window.Tone(percent.Value) : Color.Gray)) g.FillEllipse(br, 0, 0, 31, 31);
                var t = percent.HasValue ? percent == 100 ? "✓" : percent.ToString() : "–";
                using (var f = new Font("Segoe UI", 17, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    g.DrawString(t, f, Brushes.Black, new RectangleF(-4, 0, 40, 32), sf);
                var h = b.GetHicon();
                var old = tray.Icon;
                using (var tmp = Icon.FromHandle(h)) tray.Icon = (Icon)tmp.Clone();
                Native.DestroyIcon(h);
                if (old != null) old.Dispose();
            }
        }

        static string AutoPath() { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k == null ? null : k.GetValue("WirelessBattery") as string; }
        static void SetAuto(bool on)
        {
            using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
                if (on) k.SetValue("WirelessBattery", "\"" + Application.ExecutablePath + "\" --tray"); else k.DeleteValue("WirelessBattery", false);
        }
        static void ToggleAuto(ToolStripMenuItem m) { SetAuto(!m.Checked); m.Checked = !m.Checked; }

        void Quit() { timer.Stop(); wait.Unregister(null); tray.Visible = false; tray.Dispose(); win.Quitting = true; win.Close(); Scanner.Stop(); ExitThread(); }
    }
}
