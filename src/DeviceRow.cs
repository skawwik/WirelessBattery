using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace WirelessCharge
{
    /// <summary>Строка списка устройств в выпадающей панели. Обновляется на месте, не пересоздавая контролы.</summary>
    public sealed class DeviceRow : Border
    {
        readonly Border _glyphBorder;
        readonly TextBlock _glyph;
        readonly TextBlock _name;
        readonly TextBlock _sub;
        readonly TextBlock _pct;
        readonly TextBlock _state;
        readonly Border _barFill;
        readonly Grid _barTrack;

        public string EntryKey = "";

        public DeviceRow()
        {
            Background = UiTheme.Card;
            BorderBrush = UiTheme.Freeze(0x23, 0x2C, 0x3E);
            BorderThickness = new Thickness(1);
            CornerRadius = new CornerRadius(12);
            Padding = new Thickness(11, 9, 11, 9);
            Margin = new Thickness(0, 0, 0, 7);
            SnapsToDevicePixels = true;

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(42) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
            Child = grid;

            _glyphBorder = new Border();
            _glyphBorder.Width = 36;
            _glyphBorder.Height = 36;
            _glyphBorder.CornerRadius = new CornerRadius(10);
            _glyphBorder.VerticalAlignment = VerticalAlignment.Center;
            _glyphBorder.HorizontalAlignment = HorizontalAlignment.Left;
            _glyph = UiTheme.TextBlock("У", 14, UiTheme.Text, FontWeights.SemiBold);
            _glyph.HorizontalAlignment = HorizontalAlignment.Center;
            _glyph.VerticalAlignment = VerticalAlignment.Center;
            _glyph.TextTrimming = TextTrimming.None;
            _glyphBorder.Child = _glyph;
            Grid.SetColumn(_glyphBorder, 0);
            grid.Children.Add(_glyphBorder);

            StackPanel mid = new StackPanel();
            mid.VerticalAlignment = VerticalAlignment.Center;
            mid.Margin = new Thickness(0, 0, 8, 0);
            _name = UiTheme.TextBlock("", 13, UiTheme.Text, FontWeights.SemiBold);
            _name.TextTrimming = TextTrimming.CharacterEllipsis;
            _name.TextWrapping = TextWrapping.NoWrap;
            _sub = UiTheme.TextBlock("", 10.5, UiTheme.TextMuted, FontWeights.Normal);
            _sub.Margin = new Thickness(0, 2, 0, 0);
            _sub.TextTrimming = TextTrimming.CharacterEllipsis;
            _sub.TextWrapping = TextWrapping.NoWrap;
            mid.Children.Add(_name);
            mid.Children.Add(_sub);
            Grid.SetColumn(mid, 1);
            grid.Children.Add(mid);

            StackPanel right = new StackPanel();
            right.VerticalAlignment = VerticalAlignment.Center;
            right.HorizontalAlignment = HorizontalAlignment.Right;
            _pct = UiTheme.TextBlock("", 17, UiTheme.Text, FontWeights.SemiBold);
            _pct.HorizontalAlignment = HorizontalAlignment.Right;
            _pct.TextAlignment = TextAlignment.Right;
            _pct.TextTrimming = TextTrimming.None;
            _state = UiTheme.TextBlock("", 10.5, UiTheme.TextMuted, FontWeights.Normal);
            _state.HorizontalAlignment = HorizontalAlignment.Right;
            _state.TextAlignment = TextAlignment.Right;
            _state.TextTrimming = TextTrimming.None;
            _state.Margin = new Thickness(0, 1, 0, 0);
            _barTrack = new Grid();
            _barTrack.Width = 78;
            _barTrack.Height = 5;
            _barTrack.HorizontalAlignment = HorizontalAlignment.Right;
            _barTrack.Margin = new Thickness(0, 5, 0, 0);
            Border track = new Border();
            track.Background = UiTheme.Track;
            track.CornerRadius = new CornerRadius(2.5);
            _barFill = new Border();
            _barFill.Background = UiTheme.Green;
            _barFill.CornerRadius = new CornerRadius(2.5);
            _barFill.HorizontalAlignment = HorizontalAlignment.Left;
            _barFill.Width = 0;
            _barTrack.Children.Add(track);
            _barTrack.Children.Add(_barFill);
            right.Children.Add(_pct);
            right.Children.Add(_state);
            right.Children.Add(_barTrack);
            Grid.SetColumn(right, 2);
            grid.Children.Add(right);

            MouseEnter += delegate { Background = UiTheme.CardHover; };
            MouseLeave += delegate { Background = UiTheme.Card; };
        }

        public void UpdateEntry(DeviceEntry e)
        {
            EntryKey = e.Key ?? "";
            _glyph.Text = DeviceEntry.KindGlyph(e.Kind);
            _glyph.Foreground = UiTheme.KindFore(e.Kind);
            _glyphBorder.Background = UiTheme.KindBack(e.Kind);

            _name.Text = string.IsNullOrEmpty(e.Name) ? "Беспроводное устройство" : e.Name;
            string kindLabel = DeviceEntry.KindLabel(e.Kind);
            string source = e.Source ?? "";
            string sub = source.Length > 0 ? kindLabel + " · " + source : kindLabel;
            if (!e.Online) sub += " · не в сети";
            else if (e.Stale) sub += " · устарело";
            _sub.Text = sub;

            Opacity = e.Online ? 1.0 : 0.72;
            if (e.HasLevel)
            {
                SolidColorBrush pc = UiTheme.PercentBrush(e.Percent);
                _pct.Text = e.Percent.ToString() + "%";
                _pct.FontSize = 17;
                _pct.Foreground = pc;
                if (e.Full)
                {
                    _state.Text = "полностью заряжен";
                    _state.Foreground = UiTheme.Green;
                    _state.Visibility = Visibility.Visible;
                }
                else if (e.Charging)
                {
                    _state.Text = "заряжается ⚡";
                    _state.Foreground = UiTheme.Accent;
                    _state.Visibility = Visibility.Visible;
                }
                else if (!e.Online)
                {
                    _state.Text = "не в сети";
                    _state.Foreground = UiTheme.TextDim;
                    _state.Visibility = Visibility.Visible;
                }
                else if (e.Stale)
                {
                    _state.Text = "устарело";
                    _state.Foreground = UiTheme.Amber;
                    _state.Visibility = Visibility.Visible;
                }
                else
                {
                    _state.Text = "";
                    _state.Visibility = Visibility.Collapsed;
                }
                double frac = Math.Max(0.0, Math.Min(1.0, e.Percent / 100.0));
                _barFill.Width = Math.Round(78.0 * frac, 1);
                _barFill.Background = pc;
                _barTrack.Visibility = Visibility.Visible;
            }
            else
            {
                _pct.Text = "нет данных";
                _pct.FontSize = 11;
                _pct.Foreground = UiTheme.TextDim;
                _state.Visibility = Visibility.Collapsed;
                _state.Text = "";
                _barFill.Width = 0;
                _barTrack.Visibility = Visibility.Visible;
            }

            string tip = _name.Text + "\n" + kindLabel + " · " + (source.Length > 0 ? source : "источник неизвестен");
            if (!string.IsNullOrEmpty(e.Detail)) tip += "\n" + e.Detail;
            if (e.HasLevel)
            {
                tip += "\nЗаряд: " + e.Percent.ToString() + "%";
                if (e.Charging) tip += e.Full ? " (полностью заряжен)" : " (заряжается)";
            }
            else tip += "\nУровень заряда недоступен";
            ToolTipService.SetToolTip(this, tip);
        }
    }
}
