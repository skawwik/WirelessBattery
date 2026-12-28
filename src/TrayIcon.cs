using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Text;
using System.Windows.Forms;

namespace WirelessCharge
{
    /// <summary>
    /// Значок в области уведомлений (панели задач): живая иконка батареи, всплывающая подсказка,
    /// тёмное контекстное меню и уведомление о низком заряде.
    /// </summary>
    public sealed class TrayIcon : IDisposable
    {
        readonly NotifyIcon _ni = new NotifyIcon();
        readonly ContextMenuStrip _menu;
        readonly ToolStripMenuItem _pinItem;
        readonly ToolStripMenuItem _autoItem;
        Icon _currentIcon;
        bool _disposed;
        bool _pin;
        bool _auto;

        public event Action OpenRequested;
        public event Action RefreshRequested;
        public event Action PinToggleRequested;
        public event Action AutoStartToggleRequested;
        public event Action ExitRequested;
        public event Action BalloonClicked;

        public TrayIcon()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Renderer = new DarkMenuRenderer();
            menu.BackColor = DarkMenuRenderer.MenuBack;
            menu.ForeColor = DarkMenuRenderer.TextColor;
            menu.ShowImageMargin = false;
            menu.ShowCheckMargin = true;
            menu.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular, GraphicsUnit.Point);
            menu.Padding = new Padding(2, 4, 2, 4);

            ToolStripMenuItem head = new ToolStripMenuItem("Заряд беспроводных девайсов");
            head.Enabled = false;
            head.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold, GraphicsUnit.Point);
            menu.Items.Add(head);
            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem open = new ToolStripMenuItem("Открыть панель");
            open.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold, GraphicsUnit.Point);
            open.Click += delegate { Fire(OpenRequested); };
            menu.Items.Add(open);

            ToolStripMenuItem refresh = new ToolStripMenuItem("Обновить заряд");
            refresh.Click += delegate { Fire(RefreshRequested); };
            menu.Items.Add(refresh);
            menu.Items.Add(new ToolStripSeparator());

            _pinItem = new ToolStripMenuItem("Панель над панелью задач");
            _pinItem.Click += delegate { Fire(PinToggleRequested); };
            menu.Items.Add(_pinItem);

            _autoItem = new ToolStripMenuItem("Автозапуск с Windows");
            _autoItem.Click += delegate { Fire(AutoStartToggleRequested); };
            menu.Items.Add(_autoItem);
            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem exit = new ToolStripMenuItem("Выход");
            exit.Click += delegate { Fire(ExitRequested); };
            menu.Items.Add(exit);

            _menu = menu;
            _currentIcon = BuildIcon(-1, false, false);
            _ni.Icon = _currentIcon;
            _ni.Text = Truncate("Заряд беспроводных девайсов", 63);
            _ni.ContextMenuStrip = _menu;
            _ni.Visible = true;
            _ni.MouseUp += OnMouseUp;
            _ni.BalloonTipClicked += delegate { Fire(BalloonClicked); };
        }

        static void Fire(Action a)
        {
            if (a != null) { try { a(); } catch { } }
        }

        void OnMouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) Fire(OpenRequested);
        }

        public void UpdatePinned(bool pinned)
        {
            _pin = pinned;
            if (_pinItem != null) _pinItem.Checked = pinned;
        }

        public void UpdateAutoStart(bool enabled)
        {
            _auto = enabled;
            if (_autoItem != null) _autoItem.Checked = enabled;
        }

        public void UpdateSnapshot(ServiceSnapshot snap)
        {
            if (_disposed || snap == null) return;
            DeviceEntry[] devices = snap.Devices ?? new DeviceEntry[0];
            int withLevel = 0;
            DeviceEntry lowest = null;
            DeviceEntry charging = null;
            List<DeviceEntry> known = new List<DeviceEntry>();
            for (int i = 0; i < devices.Length; i++)
            {
                DeviceEntry d = devices[i];
                if (d.HasLevel)
                {
                    withLevel++;
                    if (lowest == null || d.Percent < lowest.Percent) lowest = d;
                    if (charging == null && (d.Charging || d.Full)) charging = d;
                }
                if (d.HasLevel || known.Count < 8) known.Add(d);
            }

            // --- Иконка ---
            int pct = -1;
            bool isCharging = false;
            if (withLevel > 0)
            {
                if (charging != null) { pct = charging.Percent; isCharging = true; }
                else if (lowest != null) pct = lowest.Percent;
            }
            SetIcon(BuildIcon(pct, isCharging, withLevel > 0));

            // --- Подсказка (не длиннее 63 символов) ---
            try { _ni.Text = BuildTooltip(devices, withLevel); } catch { }
        }

        const int TipMax = 63;

        static string TipSegment(DeviceEntry d, int nameMax)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(ShortName(d.Name, nameMax));
            sb.Append(" ");
            sb.Append(d.Percent);
            sb.Append("%");
            if (d.Charging && !d.Full) sb.Append("⚡");
            return sb.ToString();
        }

        /// <summary>
        /// Собирает текст всплывающей подсказки так, чтобы в 63 символа помещались целые
        /// фрагменты «имя %» (без обрезки посреди процента). При нехватке места сначала
        /// убирается хвост «без данных», затем сокращаются имена и число устройств.
        /// </summary>
        static string BuildTooltip(DeviceEntry[] devices, int withLevel)
        {
            if (devices.Length == 0) return "Заряд беспроводных девайсов: устройства не найдены";
            if (withLevel == 0)
            {
                string none = "Заряд: нет данных о заряде";
                string tail = " · устройств: " + devices.Length;
                if (none.Length + tail.Length <= TipMax) none += tail;
                return none;
            }

            List<DeviceEntry> measured = new List<DeviceEntry>();
            for (int i = 0; i < devices.Length && measured.Count < 3; i++)
                if (devices[i].HasLevel) measured.Add(devices[i]);

            int unknown = devices.Length - withLevel;
            string suffix = unknown > 0 ? " · без данных: " + unknown : "";
            for (int count = measured.Count; count >= 1; count--)
            {
                for (int pass = 0; pass < 2; pass++)
                {
                    // С хвостом «без данных» имена не режем короче 12 символов; без хвоста — до 4.
                    string suf = pass == 0 ? suffix : "";
                    int minName = pass == 0 ? 12 : 4;
                    for (int maxName = 16; maxName >= minName; maxName -= 2)
                    {
                        StringBuilder s = new StringBuilder("Заряд: ");
                        for (int i = 0; i < count; i++)
                        {
                            if (i > 0) s.Append(" · ");
                            s.Append(TipSegment(measured[i], maxName));
                        }
                        s.Append(suf);
                        if (s.Length <= TipMax) return s.ToString();
                    }
                }
            }
            return Truncate("Заряд: " + TipSegment(measured[0], 4), TipMax);
        }

        public void ShowLowBattery(string name, int percent)
        {
            if (_disposed) return;
            try
            {
                _ni.ShowBalloonTip(7000, "Низкий заряд: " + percent + "%",
                    ShortName(name, 40) + " — осталось " + percent + "%. Подключите устройство к зарядке.",
                    ToolTipIcon.Warning);
            }
            catch { }
        }

        public void ShowBalloon(string title, string text, ToolTipIcon icon)
        {
            if (_disposed) return;
            try { _ni.ShowBalloonTip(5000, title, text, icon); } catch { }
        }

        void SetIcon(Icon icon)
        {
            Icon old = _currentIcon;
            _currentIcon = icon;
            try { _ni.Icon = icon; } catch { }
            if (old != null) { try { old.Dispose(); } catch { } }
        }

        static string ShortName(string name, int max)
        {
            if (string.IsNullOrEmpty(name)) return "Устройство";
            name = name.Trim();
            if (name.Length <= max) return name;
            return name.Substring(0, Math.Max(1, max - 1)).TrimEnd() + "…";
        }

        static string Truncate(string s, int max)
        {
            if (s == null) return "";
            if (s.Length <= max) return s;
            return s.Substring(0, Math.Max(0, max - 1)) + "…";
        }

        // ------------------------- Рисование иконки -------------------------

        static GraphicsPath RoundedRect(float x, float y, float w, float h, float r)
        {
            GraphicsPath p = new GraphicsPath();
            if (w <= 0f || h <= 0f) return p;
            float d = Math.Min(r * 2f, Math.Min(w, h));
            p.AddArc(x, y, d, d, 180f, 90f);
            p.AddArc(x + w - d, y, d, d, 270f, 90f);
            p.AddArc(x + w - d, y + h - d, d, d, 0f, 90f);
            p.AddArc(x, y + h - d, d, d, 90f, 90f);
            p.CloseFigure();
            return p;
        }

        static Icon BuildIcon(int percent, bool charging, bool hasData)
        {
            Color main;
            if (!hasData) main = Color.FromArgb(148, 163, 184);
            else if (percent >= 60) main = Color.FromArgb(74, 222, 128);
            else if (percent >= 30) main = Color.FromArgb(251, 191, 36);
            else main = Color.FromArgb(248, 113, 113);

            using (Bitmap bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.Clear(Color.Transparent);

                    // Тёмная подложка, чтобы батарея читалась и на светлой, и на тёмной панели задач.
                    using (SolidBrush back = new SolidBrush(Color.FromArgb(235, 15, 23, 42)))
                    using (GraphicsPath bp = RoundedRect(1.5f, 3.5f, 29f, 25f, 7f))
                        g.FillPath(back, bp);

                    using (GraphicsPath body = RoundedRect(5f, 10f, 19f, 14f, 3.2f))
                    using (Pen pen = new Pen(main, 2.2f))
                    {
                        pen.LineJoin = LineJoin.Round;
                        g.DrawPath(pen, body);
                    }
                    using (SolidBrush cap = new SolidBrush(main))
                        g.FillRectangle(cap, 25f, 14f, 2.8f, 6f);

                    if (hasData)
                    {
                        int pct = Math.Max(0, Math.Min(100, percent));
                        float w = 13f * pct / 100f;
                        if (w >= 1.2f)
                        {
                            using (SolidBrush fill = new SolidBrush(Color.FromArgb(245, main)))
                            using (GraphicsPath inner = RoundedRect(7.2f, 12.2f, w, 9.6f, 1.6f))
                                g.FillPath(fill, inner);
                        }
                        else if (pct > 0)
                        {
                            using (SolidBrush fill = new SolidBrush(Color.FromArgb(245, main)))
                                g.FillRectangle(fill, 7.2f, 12.2f, 1.6f, 9.6f);
                        }
                    }
                    else
                    {
                        using (SolidBrush ghost = new SolidBrush(Color.FromArgb(90, 148, 163, 184)))
                        using (GraphicsPath inner = RoundedRect(7.2f, 12.2f, 14.6f, 9.6f, 1.6f))
                            g.FillPath(ghost, inner);
                    }

                    if (charging)
                    {
                        PointF[] shadow = new PointF[]
                        {
                            new PointF(17.6f, 2.6f), new PointF(8.8f, 17.2f), new PointF(14.6f, 17.2f), new PointF(12.4f, 29.4f),
                            new PointF(23.2f, 13.4f), new PointF(17.0f, 13.4f)
                        };
                        using (SolidBrush dark = new SolidBrush(Color.FromArgb(230, 15, 23, 42)))
                            g.FillPolygon(dark, shadow);
                        PointF[] bolt = new PointF[]
                        {
                            new PointF(17.3f, 4.6f), new PointF(10.4f, 16.2f), new PointF(15.0f, 16.2f), new PointF(13.2f, 26.6f),
                            new PointF(21.6f, 13.6f), new PointF(16.4f, 13.6f)
                        };
                        using (SolidBrush yellow = new SolidBrush(Color.FromArgb(253, 224, 71)))
                            g.FillPolygon(yellow, bolt);
                    }
                }

                IntPtr h = bmp.GetHicon();
                try
                {
                    using (Icon tmp = Icon.FromHandle(h))
                        return (Icon)tmp.Clone();
                }
                finally { Native.DestroyIcon(h); }
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            try { _ni.Visible = false; } catch { }
            try { _ni.MouseUp -= OnMouseUp; } catch { }
            try { _ni.Dispose(); } catch { }
            try { _menu.Dispose(); } catch { }
            if (_currentIcon != null) { try { _currentIcon.Dispose(); } catch { } _currentIcon = null; }
        }
    }

    /// <summary>Тёмная отрисовка ContextMenuStrip в стиле панели.</summary>
    sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        public static readonly Color MenuBack = Color.FromArgb(18, 24, 36);
        public static readonly Color HoverBack = Color.FromArgb(38, 49, 72);
        public static readonly Color BorderColor = Color.FromArgb(43, 53, 73);
        public static readonly Color TextColor = Color.FromArgb(241, 245, 251);
        public static readonly Color DisabledText = Color.FromArgb(100, 113, 138);
        public static readonly Color Accent = Color.FromArgb(56, 189, 248);

        readonly Font _checkFont = new Font("Segoe UI Symbol", 9f, FontStyle.Bold, GraphicsUnit.Point);

        public DarkMenuRenderer() : base(new ProfessionalColorTable()) { }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (SolidBrush b = new SolidBrush(MenuBack)) e.Graphics.FillRectangle(b, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            Rectangle r = new Rectangle(0, 0, e.AffectedBounds.Width - 1, e.AffectedBounds.Height - 1);
            using (Pen p = new Pen(BorderColor)) e.Graphics.DrawRectangle(p, r);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle full = new Rectangle(0, 0, e.Item.Width, e.Item.Height);
            using (SolidBrush bg = new SolidBrush(MenuBack)) g.FillRectangle(bg, full);
            if (e.Item.Selected && e.Item.Enabled)
            {
                Rectangle r = new Rectangle(4, 1, e.Item.Width - 8, e.Item.Height - 2);
                using (SolidBrush hb = new SolidBrush(HoverBack)) g.FillRectangle(hb, r);
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? TextColor : DisabledText;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            using (Pen p = new Pen(BorderColor))
                e.Graphics.DrawLine(p, 10, y, Math.Max(11, e.Item.Width - 10), y);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Rectangle b = e.Item.Bounds;
            Rectangle r = new Rectangle(b.X, b.Y, 22, b.Height);
            TextRenderer.DrawText(e.Graphics, "✓", _checkFont, r, Accent,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }
}
