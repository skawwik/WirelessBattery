using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace WirelessCharge
{
    /// <summary>
    /// Компактная панель, закреплённая над панелью задач справа (рядом с треем).
    /// Показывает заряд до трёх устройств; клик открывает основную панель.
    /// </summary>
    public sealed class StripWindow : Window
    {
        readonly StackPanel _chips = new StackPanel();
        ServiceSnapshot _pending;
        public bool AllowClose;
        public event Action OpenRequested;

        [StructLayout(LayoutKind.Sequential)]
        struct APPBARDATA
        {
            public uint cbSize;
            public IntPtr hWnd;
            public uint uCallbackMessage;
            public uint uEdge;
            public RECT rc;
            public IntPtr lParam;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct RECT
        {
            public int Left, Top, Right, Bottom;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern UIntPtr SHAppBarMessage(uint dwMessage, ref APPBARDATA pData);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        public StripWindow()
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            Topmost = true;
            ResizeMode = ResizeMode.NoResize;
            ShowActivated = false;
            Focusable = false;
            SizeToContent = SizeToContent.WidthAndHeight;
            Title = "Заряд беспроводных девайсов";
            UseLayoutRounding = true;

            Border shadowHost = new Border();
            shadowHost.Margin = new Thickness(8, 4, 8, 9);
            shadowHost.Effect = new DropShadowEffect { BlurRadius = 14, ShadowDepth = 2, Direction = 270, Opacity = 0.45, Color = Colors.Black };

            Border pill = new Border();
            pill.Background = UiTheme.BrushFromHex("#F2141B2A");
            pill.BorderBrush = UiTheme.Border;
            pill.BorderThickness = new Thickness(1);
            pill.CornerRadius = new CornerRadius(13);
            pill.Padding = new Thickness(5, 4, 5, 4);
            pill.Cursor = Cursors.Hand;
            pill.ToolTip = "Заряд беспроводных девайсов — нажмите, чтобы открыть панель";

            _chips.Orientation = Orientation.Horizontal;
            _chips.VerticalAlignment = VerticalAlignment.Center;
            pill.Child = _chips;
            pill.MouseLeftButtonUp += delegate { FireOpen(); };
            shadowHost.Child = pill;
            Content = shadowHost;

            // Стартовая заглушка до первого снимка.
            _chips.Children.Add(MakeTextChip("Заряд · загрузка…", 11, UiTheme.TextMuted, false));

            SourceInitialized += delegate { WindowChrome.MakeToolWindow(this, false); };
            SizeChanged += delegate { Reposition(); };
            Loaded += delegate { Reposition(); };
        }

        void FireOpen()
        {
            Action a = OpenRequested;
            if (a != null) { try { a(); } catch { } }
        }

        public void UpdateSnapshot(ServiceSnapshot snap)
        {
            _pending = snap;
            if (!IsVisible) return;
            Rebuild(snap);
        }

        void Rebuild(ServiceSnapshot snap)
        {
            _chips.Children.Clear();
            DeviceEntry[] devices = snap != null && snap.Devices != null ? snap.Devices : new DeviceEntry[0];
            List<DeviceEntry> measured = new List<DeviceEntry>();
            int unknown = 0;
            for (int i = 0; i < devices.Length; i++)
            {
                if (devices[i].HasLevel) measured.Add(devices[i]);
                else unknown++;
            }

            if (measured.Count == 0)
            {
                if (unknown == 0)
                    _chips.Children.Add(MakeTextChip("Устройства не найдены", 11, UiTheme.TextMuted, false));
                else
                    _chips.Children.Add(MakeTextChip("Заряд: нет данных · устройств: " + unknown.ToString(), 11, UiTheme.TextMuted, false));
                return;
            }

            int show = Math.Min(3, measured.Count);
            for (int i = 0; i < show; i++) _chips.Children.Add(MakeDeviceChip(measured[i]));
            if (measured.Count > show)
                _chips.Children.Add(MakeTextChip("+" + (measured.Count - show).ToString(), 11, UiTheme.TextMuted, false));
            if (unknown > 0)
                _chips.Children.Add(MakeTextChip("без данных: " + unknown.ToString(), 11, UiTheme.TextDim, false));
        }

        static Border MakeChipBase(Brush background)
        {
            Border b = new Border();
            b.Background = background;
            b.CornerRadius = new CornerRadius(9);
            b.Padding = new Thickness(7, 3, 8, 3);
            b.Margin = new Thickness(2, 0, 2, 0);
            b.VerticalAlignment = VerticalAlignment.Center;
            return b;
        }

        static Border MakeTextChip(string text, double size, Brush fg, bool bold)
        {
            Border b = MakeChipBase(UiTheme.BrushFromHex("#1E2739"));
            TextBlock tb = UiTheme.TextBlock(text, size, fg, bold ? FontWeights.SemiBold : FontWeights.Normal);
            tb.TextTrimming = TextTrimming.None;
            tb.VerticalAlignment = VerticalAlignment.Center;
            b.Child = tb;
            return b;
        }

        static Border MakeDeviceChip(DeviceEntry e)
        {
            Border b = MakeChipBase(UiTheme.BrushFromHex("#1E2739"));
            StackPanel sp = new StackPanel();
            sp.Orientation = Orientation.Horizontal;
            sp.VerticalAlignment = VerticalAlignment.Center;

            Border badge = new Border();
            badge.Width = 18;
            badge.Height = 18;
            badge.CornerRadius = new CornerRadius(5);
            badge.Background = UiTheme.KindBack(e.Kind);
            TextBlock glyph = UiTheme.TextBlock(DeviceEntry.KindGlyph(e.Kind), 10, UiTheme.KindFore(e.Kind), FontWeights.Bold);
            glyph.HorizontalAlignment = HorizontalAlignment.Center;
            glyph.VerticalAlignment = VerticalAlignment.Center;
            glyph.TextTrimming = TextTrimming.None;
            badge.Child = glyph;
            badge.VerticalAlignment = VerticalAlignment.Center;
            sp.Children.Add(badge);

            string name = e.Name ?? "";
            if (name.Length > 15) name = name.Substring(0, 14).TrimEnd() + "…";
            TextBlock nm = UiTheme.TextBlock(name, 11.5, UiTheme.Text, FontWeights.SemiBold);
            nm.Margin = new Thickness(6, 0, 5, 0);
            nm.VerticalAlignment = VerticalAlignment.Center;
            nm.TextTrimming = TextTrimming.None;
            sp.Children.Add(nm);

            SolidColorBrush pc = UiTheme.PercentBrush(e.Percent);
            TextBlock pct = UiTheme.TextBlock(e.Percent.ToString() + "%", 11.5, pc, FontWeights.Bold);
            pct.VerticalAlignment = VerticalAlignment.Center;
            pct.TextTrimming = TextTrimming.None;
            sp.Children.Add(pct);

            if (e.Charging && !e.Full)
            {
                System.Windows.Shapes.Path bolt = UiTheme.BoltPath(7, 11, UiTheme.Amber);
                bolt.Margin = new Thickness(4, 0, 0, 0);
                bolt.VerticalAlignment = VerticalAlignment.Center;
                sp.Children.Add(bolt);
            }

            b.Child = sp;
            b.ToolTip = e.Name + " — " + e.Percent.ToString() + "%" +
                (e.Charging && !e.Full ? " (заряжается)" : (e.Charging && e.Full ? " (полностью заряжен)" : "")) +
                (e.Online ? "" : " · не в сети");
            return b;
        }

        public void ShowStrip()
        {
            bool wasHidden = !IsVisible;
            if (wasHidden) Show();
            if (_pending != null)
            {
                ServiceSnapshot s = _pending;
                _pending = null;
                Rebuild(s);
            }
            UpdateLayout();
            Reposition();
        }

        public void SetSnapshot(ServiceSnapshot snap)
        {
            _pending = snap;
            if (IsVisible) Rebuild(snap);
        }

        public void EnsurePositioned()
        {
            Reposition();
        }

        /// <summary>Высота панели задач в DIP-единицах, если она снизу и включено автоскрытие; иначе 0.</summary>
        double AutoHideTaskbarHeight()
        {
            try
            {
                IntPtr tray = FindWindow("Shell_TrayWnd", null);
                if (tray == IntPtr.Zero) return 0;
                APPBARDATA abd = new APPBARDATA();
                abd.cbSize = (uint)Marshal.SizeOf(typeof(APPBARDATA));
                abd.hWnd = tray;
                long state = unchecked((long)SHAppBarMessage(0x00000004, ref abd).ToUInt64());
                if ((state & 0x1) == 0) return 0; // ABS_AUTOHIDE не включён
                APPBARDATA pos = new APPBARDATA();
                pos.cbSize = (uint)Marshal.SizeOf(typeof(APPBARDATA));
                pos.hWnd = tray;
                if (SHAppBarMessage(0x00000005, ref pos).ToUInt64() == 0) return 0; // ABM_GETTASKBARPOS
                if (pos.uEdge != 3) return 0; // ABE_BOTTOM
                double px = pos.rc.Bottom - pos.rc.Top;
                if (px <= 0) return 0;
                double scale = 1.0;
                PresentationSource src = PresentationSource.FromVisual(this);
                if (src != null && src.CompositionTarget != null) scale = src.CompositionTarget.TransformFromDevice.M11;
                return px * scale;
            }
            catch { return 0; }
        }

        public void Reposition()
        {
            try
            {
                Rect wa = SystemParameters.WorkArea;
                double w = ActualWidth > 0 ? ActualWidth : 200;
                double h = ActualHeight > 0 ? ActualHeight : 40;
                double bottom = wa.Bottom;
                // При автоскрытии панели задач рабочая область занимает весь экран: поднимаем полосу
                // над местом, где появляется панель задач, чтобы она не перекрывала системный трей.
                double autoHide = AutoHideTaskbarHeight();
                if (autoHide > 0) bottom -= autoHide + 2;
                Left = Math.Max(wa.Left + 4, wa.Right - w - 6);
                Top = Math.Max(wa.Top + 4, bottom - h - 2);
            }
            catch { }
        }

        protected override void OnContentRendered(EventArgs e)
        {
            base.OnContentRendered(e);
            Reposition();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!AllowClose)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            base.OnClosing(e);
        }
    }
}
