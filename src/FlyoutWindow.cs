using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace WirelessCharge
{
    /// <summary>Основная выпадающая панель над панелью задач: список устройств, заряд, действия.</summary>
    public sealed class FlyoutWindow : Window
    {
        public event Action RefreshRequested;
        public event Action<bool> PinnedChanged;
        public event Action<bool> AutoStartChanged;
        public event Action ExitRequested;

        readonly StackPanel _rowsPanel = new StackPanel();
        readonly StackPanel _emptyPanel = new StackPanel();
        readonly ScrollViewer _scroll = new ScrollViewer();
        readonly Dictionary<string, DeviceRow> _rowByKey = new Dictionary<string, DeviceRow>(StringComparer.OrdinalIgnoreCase);
        readonly List<string> _rowOrder = new List<string>();
        TextBlock _emptyTitle;
        TextBlock _emptyHint;
        TextBlock _chipFound;
        TextBlock _chipCharged;
        TextBlock _chipUpdated;
        Border _chipAlert;
        TextBlock _chipAlertText;
        Button _btnPin;
        Button _btnAuto;
        TextBlock _btnPinLabel;
        TextBlock _btnAutoLabel;
        TextBlock _btnPinDot;
        TextBlock _btnAutoDot;

        ServiceSnapshot _snapshot;
        double _bottomReserve;
        int _shownTick;
        int _hiddenTick;
        bool _pinned = true;
        bool _autoStart;
        public bool AllowClose;

        public int HiddenTick { get { return _hiddenTick; } }

        public FlyoutWindow()
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            Topmost = true;
            ResizeMode = ResizeMode.NoResize;
            Width = 464;
            SizeToContent = SizeToContent.Height;
            Title = "Заряд беспроводных девайсов";
            UseLayoutRounding = true;
            ShowActivated = true;

            BuildUi();

            SourceInitialized += delegate { WindowChrome.MakeToolWindow(this, false); };
            Deactivated += OnDeactivated;
            KeyDown += OnKeyDown;
            SizeChanged += delegate { Reposition(); };
            LocationChanged += delegate { };
        }

        static void Fire(Action a)
        {
            if (a != null) { try { a(); } catch { } }
        }

        // ------------------------------ Построение UI ------------------------------

        static TextBlock ButtonLabel(string text)
        {
            TextBlock t = UiTheme.TextBlock(text, 12, UiTheme.Text, FontWeights.SemiBold);
            t.TextTrimming = TextTrimming.None;
            return t;
        }

        void BuildUi()
        {
            Border inner = new Border();
            inner.Background = UiTheme.BrushFromHex("#0F1522");
            inner.CornerRadius = new CornerRadius(16);
            inner.BorderBrush = UiTheme.Border;
            inner.BorderThickness = new Thickness(1);
            inner.Padding = new Thickness(16, 14, 16, 12);

            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // header
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // chips
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // list
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // footer
            inner.Child = root;

            // ---------- Заголовок ----------
            Grid header = new Grid();
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Border badge = new Border();
            badge.Width = 38;
            badge.Height = 38;
            badge.CornerRadius = new CornerRadius(11);
            badge.Background = UiTheme.BrushFromHex("#15324A");
            badge.VerticalAlignment = VerticalAlignment.Top;
            System.Windows.Shapes.Path bolt = UiTheme.BoltPath(15, 22, UiTheme.Accent);
            bolt.HorizontalAlignment = HorizontalAlignment.Center;
            bolt.VerticalAlignment = VerticalAlignment.Center;
            badge.Child = bolt;
            Grid.SetColumn(badge, 0);
            header.Children.Add(badge);

            StackPanel titles = new StackPanel();
            titles.Margin = new Thickness(11, 0, 8, 0);
            titles.VerticalAlignment = VerticalAlignment.Center;
            TextBlock title = UiTheme.TextBlock("Заряд беспроводных девайсов", 16.5, UiTheme.Text, FontWeights.SemiBold);
            title.TextTrimming = TextTrimming.None;
            TextBlock subtitle = UiTheme.TextBlock("Мыши · клавиатуры · гарнитуры · 2.4 ГГц / USB / Bluetooth", 10.5, UiTheme.TextMuted, FontWeights.Normal);
            subtitle.Margin = new Thickness(0, 3, 0, 0);
            titles.Children.Add(title);
            titles.Children.Add(subtitle);
            Grid.SetColumn(titles, 1);
            header.Children.Add(titles);

            TextBlock closeGlyph = UiTheme.TextBlock("✕", 12, UiTheme.TextMuted, FontWeights.Normal);
            closeGlyph.FontFamily = UiTheme.SymbolFont;
            closeGlyph.TextTrimming = TextTrimming.None;
            Button close = UiTheme.FlatButton(closeGlyph, 9, new Thickness(8, 5, 8, 5), Brushes.Transparent, UiTheme.ButtonHover);
            close.VerticalAlignment = VerticalAlignment.Top;
            close.ToolTip = "Скрыть панель (Esc)";
            close.Click += delegate { HideFlyout(); };
            Grid.SetColumn(close, 2);
            header.Children.Add(close);

            Grid.SetRow(header, 0);
            root.Children.Add(header);

            // ---------- Чипы состояния ----------
            WrapPanel chips = new WrapPanel();
            chips.Margin = new Thickness(0, 12, 0, 0);
            _chipFound = AddChip(chips, "Найдено: —", UiTheme.Text, "#182133", null, 0);
            _chipCharged = AddChip(chips, "С зарядом: —", UiTheme.Text, "#182133", null, 0);
            _chipUpdated = AddChip(chips, "Сканирование…", UiTheme.TextMuted, "#182133", null, 0);
            Border alertBorder;
            _chipAlertText = AddChip(chips, "", UiTheme.BrushFromHex("#FCA5A5"), "#3A1D22", "#7F1D1D", 1, out alertBorder);
            _chipAlert = alertBorder;
            _chipAlert.Visibility = Visibility.Collapsed;
            Grid.SetRow(chips, 1);
            root.Children.Add(chips);

            // ---------- Список ----------
            _scroll.MaxHeight = 340;
            _scroll.Margin = new Thickness(0, 4, 0, 0);
            _scroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            _scroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            _scroll.Focusable = false;
            _scroll.Padding = new Thickness(0, 4, 4, 0);

            StackPanel listHost = new StackPanel();
            listHost.Margin = new Thickness(0, 0, 4, 0);
            _rowsPanel.Margin = new Thickness(0, 0, 0, 0);
            listHost.Children.Add(_rowsPanel);

            _emptyPanel.HorizontalAlignment = HorizontalAlignment.Center;
            _emptyPanel.Margin = new Thickness(14, 26, 14, 26);
            System.Windows.Shapes.Path emptyBolt = UiTheme.BoltPath(20, 28, UiTheme.TextDim);
            emptyBolt.HorizontalAlignment = HorizontalAlignment.Center;
            _emptyPanel.Children.Add(emptyBolt);
            _emptyTitle = UiTheme.TextBlock("Поиск устройств…", 14, UiTheme.Text, FontWeights.SemiBold);
            _emptyTitle.HorizontalAlignment = HorizontalAlignment.Center;
            _emptyTitle.TextAlignment = TextAlignment.Center;
            _emptyTitle.Margin = new Thickness(0, 9, 0, 0);
            _emptyTitle.TextTrimming = TextTrimming.None;
            _emptyPanel.Children.Add(_emptyTitle);
            _emptyHint = UiTheme.TextBlock(
                "Подключите мышь, клавиатуру, гарнитуру или геймпад по USB-ресиверу, кабелю или Bluetooth и нажмите «Обновить».",
                11.5, UiTheme.TextMuted, FontWeights.Normal);
            _emptyHint.HorizontalAlignment = HorizontalAlignment.Center;
            _emptyHint.TextAlignment = TextAlignment.Center;
            _emptyHint.TextWrapping = TextWrapping.Wrap;
            _emptyHint.Margin = new Thickness(0, 5, 0, 0);
            _emptyHint.MaxWidth = 320;
            _emptyPanel.Children.Add(_emptyHint);
            listHost.Children.Add(_emptyPanel);

            _scroll.Content = listHost;
            Grid.SetRow(_scroll, 2);
            root.Children.Add(_scroll);

            // ---------- Нижняя часть ----------
            StackPanel footer = new StackPanel();
            Grid.SetRow(footer, 3);
            root.Children.Add(footer);

            Border sep = new Border();
            sep.Height = 1;
            sep.Background = UiTheme.Border;
            sep.Margin = new Thickness(0, 9, 0, 10);
            footer.Children.Add(sep);

            Grid buttons = new Grid();
            buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Button refresh = UiTheme.FlatButton(ButtonLabel("Обновить"), 9, new Thickness(11, 7, 11, 7), UiTheme.ButtonBg, UiTheme.ButtonHover);
            refresh.Margin = new Thickness(0, 0, 6, 0);
            refresh.ToolTip = "Опросить устройства заново (F5)";
            refresh.Click += delegate { Fire(RefreshRequested); };
            Grid.SetColumn(refresh, 0);
            buttons.Children.Add(refresh);

            _btnPinDot = UiTheme.TextBlock("●", 10, UiTheme.Green, FontWeights.Normal);
            _btnPinDot.VerticalAlignment = VerticalAlignment.Center;
            _btnPinDot.TextTrimming = TextTrimming.None;
            _btnPinLabel = ButtonLabel("Панель: вкл");
            _btnPinLabel.Margin = new Thickness(5, 0, 0, 0);
            _btnPinLabel.VerticalAlignment = VerticalAlignment.Center;
            StackPanel pinContent = new StackPanel();
            pinContent.Orientation = Orientation.Horizontal;
            pinContent.Children.Add(_btnPinDot);
            pinContent.Children.Add(_btnPinLabel);
            _btnPin = UiTheme.FlatButton(pinContent, 9, new Thickness(10, 7, 10, 7), UiTheme.ButtonBg, UiTheme.ButtonHover);
            _btnPin.Margin = new Thickness(0, 0, 6, 0);
            _btnPin.ToolTip = "Показывать компактную панель с зарядом над панелью задач";
            _btnPin.Click += delegate { Fire2(PinnedChanged, !_pinned); };
            Grid.SetColumn(_btnPin, 1);
            buttons.Children.Add(_btnPin);

            _btnAutoDot = UiTheme.TextBlock("●", 10, UiTheme.TextDim, FontWeights.Normal);
            _btnAutoDot.VerticalAlignment = VerticalAlignment.Center;
            _btnAutoDot.TextTrimming = TextTrimming.None;
            _btnAutoLabel = ButtonLabel("Автозапуск: выкл");
            _btnAutoLabel.Margin = new Thickness(5, 0, 0, 0);
            _btnAutoLabel.VerticalAlignment = VerticalAlignment.Center;
            StackPanel autoContent = new StackPanel();
            autoContent.Orientation = Orientation.Horizontal;
            autoContent.Children.Add(_btnAutoDot);
            autoContent.Children.Add(_btnAutoLabel);
            _btnAuto = UiTheme.FlatButton(autoContent, 9, new Thickness(10, 7, 10, 7), UiTheme.ButtonBg, UiTheme.ButtonHover);
            _btnAuto.Margin = new Thickness(0, 0, 6, 0);
            _btnAuto.ToolTip = "Запускать программу вместе с Windows (значок в трее)";
            _btnAuto.Click += delegate { Fire2(AutoStartChanged, !_autoStart); };
            Grid.SetColumn(_btnAuto, 2);
            buttons.Children.Add(_btnAuto);

            Button exit = UiTheme.FlatButton(ButtonLabel("Выход"), 9, new Thickness(11, 7, 11, 7), UiTheme.ButtonBg, UiTheme.ButtonHover);
            exit.HorizontalAlignment = HorizontalAlignment.Right;
            exit.ToolTip = "Полностью закрыть программу";
            exit.Click += delegate { Fire(ExitRequested); };
            Grid.SetColumn(exit, 3);
            buttons.Children.Add(exit);
            footer.Children.Add(buttons);

            TextBlock note = UiTheme.TextBlock(
                "По воздуху заряжать устройства нельзя: программа только читает и показывает заряд уже подключённых мышей, клавиатур, гарнитур и геймпадов.",
                10.5, UiTheme.TextDim, FontWeights.Normal);
            note.TextWrapping = TextWrapping.Wrap;
            note.TextTrimming = TextTrimming.None;
            note.Margin = new Thickness(0, 10, 0, 0);
            footer.Children.Add(note);

            Border shadowHost = new Border();
            shadowHost.Margin = new Thickness(12);
            shadowHost.Effect = new DropShadowEffect { BlurRadius = 22, ShadowDepth = 4, Direction = 270, Opacity = 0.55, Color = Colors.Black };
            shadowHost.Child = inner;
            Content = shadowHost;
        }

        static TextBlock AddChip(WrapPanel panel, string text, Brush fg, string bgHex, string borderHex, double top)
        {
            Border unused;
            return AddChip(panel, text, fg, bgHex, borderHex, top, out unused);
        }

        static TextBlock AddChip(WrapPanel panel, string text, Brush fg, string bgHex, string borderHex, double top, out Border border)
        {
            Border b = new Border();
            b.Background = UiTheme.BrushFromHex(bgHex);
            if (borderHex != null)
            {
                b.BorderBrush = UiTheme.BrushFromHex(borderHex);
                b.BorderThickness = new Thickness(1);
            }
            b.CornerRadius = new CornerRadius(8);
            b.Padding = new Thickness(9, 4, 9, 4);
            b.Margin = new Thickness(0, 0, 6, 6);
            TextBlock tb = UiTheme.TextBlock(text, 11, fg, FontWeights.Normal);
            tb.TextTrimming = TextTrimming.None;
            b.Child = tb;
            panel.Children.Add(b);
            border = b;
            return tb;
        }

        static void Fire2(Action<bool> a, bool value)
        {
            if (a != null) { try { a(value); } catch { } }
        }

        // ------------------------------ Обновление данных ------------------------------

        public void UpdateSnapshot(ServiceSnapshot snap)
        {
            _snapshot = snap;
            DeviceEntry[] devices = snap != null && snap.Devices != null ? snap.Devices : new DeviceEntry[0];

            int found = devices.Length;
            int charged = 0;
            DeviceEntry low = null;
            for (int i = 0; i < devices.Length; i++)
            {
                DeviceEntry d = devices[i];
                if (!d.HasLevel) continue;
                charged++;
                if (!d.Charging && !d.Full && d.Percent <= 20)
                {
                    if (low == null || d.Percent < low.Percent) low = d;
                }
            }

            _chipFound.Text = "Найдено: " + found.ToString();
            _chipCharged.Text = "С зарядом: " + charged.ToString();
            if (snap != null && snap.Scanning)
                _chipUpdated.Text = "Сканирование…";
            else
                _chipUpdated.Text = "Обновлено: " + UiTheme.FormatTime(snap != null ? snap.UpdatedAt : DateTime.MinValue);

            if (low != null)
            {
                string nm = low.Name ?? "";
                if (nm.Length > 26) nm = nm.Substring(0, 25).TrimEnd() + "…";
                _chipAlertText.Text = "⚠ " + nm + " — " + low.Percent.ToString() + "%";
                _chipAlert.Visibility = Visibility.Visible;
            }
            else
            {
                _chipAlert.Visibility = Visibility.Collapsed;
            }

            // --- строки ---
            HashSet<string> alive = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<string> order = new List<string>();
            for (int i = 0; i < devices.Length; i++)
            {
                DeviceEntry d = devices[i];
                string k = string.IsNullOrEmpty(d.Key) ? ("#row" + i.ToString()) : d.Key;
                DeviceRow row;
                if (!_rowByKey.TryGetValue(k, out row))
                {
                    row = new DeviceRow();
                    _rowByKey[k] = row;
                }
                row.UpdateEntry(d);
                alive.Add(k);
                order.Add(k);
            }

            List<string> dead = new List<string>();
            foreach (KeyValuePair<string, DeviceRow> kv in _rowByKey)
                if (!alive.Contains(kv.Key)) dead.Add(kv.Key);
            for (int i = 0; i < dead.Count; i++)
            {
                DeviceRow row = _rowByKey[dead[i]];
                _rowsPanel.Children.Remove(row);
                _rowByKey.Remove(dead[i]);
            }

            bool sameOrder = _rowOrder.Count == order.Count && _rowsPanel.Children.Count == order.Count;
            if (sameOrder)
            {
                for (int i = 0; i < order.Count; i++)
                {
                    DeviceRow row = _rowByKey[order[i]];
                    if (i >= _rowsPanel.Children.Count || !object.ReferenceEquals(_rowsPanel.Children[i], row)) { sameOrder = false; break; }
                }
            }
            if (!sameOrder)
            {
                double offset = 0;
                bool restoreScroll = _scroll.IsLoaded;
                if (restoreScroll) offset = _scroll.VerticalOffset;
                _rowsPanel.Children.Clear();
                for (int i = 0; i < order.Count; i++) _rowsPanel.Children.Add(_rowByKey[order[i]]);
                if (restoreScroll)
                {
                    double target = offset;
                    Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(delegate { try { _scroll.ScrollToVerticalOffset(target); } catch { } }));
                }
            }
            _rowOrder.Clear();
            _rowOrder.AddRange(order);

            if (found == 0)
            {
                _emptyTitle.Text = snap == null ? "Поиск устройств…" : "Устройства не найдены";
                _emptyHint.Text = "Подключите мышь, клавиатуру, гарнитуру или геймпад по USB-ресиверу, кабелю или Bluetooth и нажмите «Обновить».";
                _emptyPanel.Visibility = Visibility.Visible;
            }
            else
            {
                _emptyPanel.Visibility = Visibility.Collapsed;
            }
        }

        public void SetPinned(bool pinned)
        {
            _pinned = pinned;
            if (_btnPinDot != null) _btnPinDot.Foreground = pinned ? UiTheme.Green : UiTheme.TextDim;
            if (_btnPinLabel != null) _btnPinLabel.Text = pinned ? "Панель: вкл" : "Панель: выкл";
        }

        public void SetAutoStart(bool enabled)
        {
            _autoStart = enabled;
            if (_btnAutoDot != null) _btnAutoDot.Foreground = enabled ? UiTheme.Green : UiTheme.TextDim;
            if (_btnAutoLabel != null) _btnAutoLabel.Text = enabled ? "Автозапуск: вкл" : "Автозапуск: выкл";
        }

        // ------------------------------ Показ и позиционирование ------------------------------

        public void OpenNear(double bottomReserve)
        {
            _bottomReserve = bottomReserve;
            _shownTick = Environment.TickCount;
            if (!IsVisible) Show();
            UpdateLayout();
            Reposition();
            try { Activate(); Focus(); } catch { }
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(delegate
            {
                try { UpdateLayout(); Reposition(); } catch { }
            }));
        }

        public void SetBottomReserve(double reserve)
        {
            _bottomReserve = reserve;
            if (IsVisible) Reposition();
        }

        public void HideFlyout()
        {
            if (IsVisible)
            {
                Hide();
                _hiddenTick = Environment.TickCount;
            }
        }

        void OnDeactivated(object sender, EventArgs e)
        {
            int elapsed = unchecked(Environment.TickCount - _shownTick);
            if (elapsed >= 0 && elapsed < 320) return; // защита от мгновенного скрытия при открытии
            HideFlyout();
        }

        void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                HideFlyout();
                e.Handled = true;
            }
            else if (e.Key == Key.F5)
            {
                Fire(RefreshRequested);
                e.Handled = true;
            }
        }

        public void Reposition()
        {
            try
            {
                Rect wa = SystemParameters.WorkArea;
                double maxH = Math.Max(240, wa.Height - 24 - _bottomReserve);
                if (double.IsNaN(MaxHeight) || Math.Abs(MaxHeight - maxH) > 0.5) MaxHeight = maxH;
                double w = double.IsNaN(Width) ? 464 : Width;
                double h = ActualHeight > 0 ? ActualHeight : 420;
                if (h > maxH) h = maxH;
                Left = wa.Right - w - 12;
                double top = wa.Bottom - h - 12 - _bottomReserve;
                if (top < wa.Top + 12) top = wa.Top + 12;
                Top = top;
            }
            catch { }
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!AllowClose)
            {
                e.Cancel = true;
                HideFlyout();
                return;
            }
            base.OnClosing(e);
        }
    }
}
