using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace WirelessCharge
{
    /// <summary>Тёмная палитра и мелкие помощники для WPF-интерфейса (без XAML).</summary>
    public static class UiTheme
    {
        public static readonly SolidColorBrush Text = Freeze(0xF1, 0xF5, 0xFB);
        public static readonly SolidColorBrush TextMuted = Freeze(0x93, 0xA0, 0xB8);
        public static readonly SolidColorBrush TextDim = Freeze(0x64, 0x71, 0x8A);
        public static readonly SolidColorBrush Accent = Freeze(0x38, 0xBD, 0xF8);
        public static readonly SolidColorBrush Green = Freeze(0x4A, 0xDE, 0x80);
        public static readonly SolidColorBrush Amber = Freeze(0xFB, 0xBF, 0x24);
        public static readonly SolidColorBrush Red = Freeze(0xF8, 0x71, 0x71);
        public static readonly SolidColorBrush White = Freeze(0xFF, 0xFF, 0xFF);
        public static readonly SolidColorBrush Card = Freeze(0x17, 0x1E, 0x2D);
        public static readonly SolidColorBrush CardHover = Freeze(0x1E, 0x27, 0x39);
        public static readonly SolidColorBrush Track = Freeze(0x27, 0x30, 0x44);
        public static readonly SolidColorBrush Border = Freeze(0x2B, 0x35, 0x49);
        public static readonly SolidColorBrush ButtonBg = Freeze(0x1B, 0x23, 0x34);
        public static readonly SolidColorBrush ButtonHover = Freeze(0x26, 0x31, 0x48);
        public static readonly SolidColorBrush ChipBg = Freeze(0x24, 0x2D, 0x40);
        public static readonly FontFamily Font = new FontFamily("Segoe UI");
        public static readonly FontFamily SymbolFont = new FontFamily("Segoe UI Symbol");
        public static readonly FontFamily MonoFont = new FontFamily("Consolas, Segoe UI");

        public static SolidColorBrush Freeze(byte r, byte g, byte b)
        {
            SolidColorBrush br = new SolidColorBrush(Color.FromRgb(r, g, b));
            br.Freeze();
            return br;
        }

        public static SolidColorBrush BrushFromHex(string hex)
        {
            try
            {
                Color c = (Color)ColorConverter.ConvertFromString(hex);
                SolidColorBrush br = new SolidColorBrush(c);
                br.Freeze();
                return br;
            }
            catch { return Text; }
        }

        public static Color ColorFromHex(string hex)
        {
            try { return (Color)ColorConverter.ConvertFromString(hex); }
            catch { return Color.FromRgb(0xF1, 0xF5, 0xFB); }
        }

        public static SolidColorBrush PercentBrush(int pct)
        {
            if (pct < 0) return TextDim;
            if (pct >= 60) return Green;
            if (pct >= 30) return Amber;
            return Red;
        }

        public static SolidColorBrush KindBack(DeviceKind k)
        {
            switch (k)
            {
                case DeviceKind.Mouse: return Freeze(0x1B, 0x33, 0x55);
                case DeviceKind.Keyboard: return Freeze(0x2F, 0x25, 0x52);
                case DeviceKind.Headset: return Freeze(0x12, 0x3B, 0x35);
                case DeviceKind.Gamepad: return Freeze(0x46, 0x2A, 0x1C);
                case DeviceKind.Touchpad: return Freeze(0x3E, 0x24, 0x47);
                default: return Freeze(0x25, 0x2D, 0x40);
            }
        }

        public static SolidColorBrush KindFore(DeviceKind k)
        {
            switch (k)
            {
                case DeviceKind.Mouse: return Freeze(0x7D, 0xC3, 0xFF);
                case DeviceKind.Keyboard: return Freeze(0xBD, 0xA8, 0xFF);
                case DeviceKind.Headset: return Freeze(0x5E, 0xEA, 0xB8);
                case DeviceKind.Gamepad: return Freeze(0xFD, 0xA4, 0x6A);
                case DeviceKind.Touchpad: return Freeze(0xF0, 0x9B, 0xF7);
                default: return Freeze(0xA9, 0xB6, 0xCC);
            }
        }

        public static TextBlock TextBlock(string text, double size, Brush fg, FontWeight weight)
        {
            TextBlock tb = new TextBlock();
            tb.Text = text;
            tb.FontFamily = Font;
            tb.FontSize = size;
            tb.Foreground = fg;
            tb.FontWeight = weight;
            tb.TextTrimming = TextTrimming.CharacterEllipsis;
            TextOptions.SetTextFormattingMode(tb, TextFormattingMode.Display);
            return tb;
        }

        public static Border Rounded(FrameworkElement child, Brush background, Brush border, double radius, Thickness padding)
        {
            Border b = new Border();
            b.Background = background;
            b.BorderBrush = border;
            b.BorderThickness = new Thickness(1);
            b.CornerRadius = new CornerRadius(radius);
            b.Padding = padding;
            if (child != null) b.Child = child;
            return b;
        }

        public static string Truncate(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            if (s.Length <= max) return s;
            if (max <= 1) return s.Substring(0, Math.Max(0, max));
            return s.Substring(0, max - 1).TrimEnd() + "…";
        }

        public static string FormatTime(DateTime dt)
        {
            if (dt == DateTime.MinValue) return "--:--:--";
            return dt.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        }

        /// <summary>Плоская кнопка без системной хромировки: скруглённый фон + содержимое по центру.</summary>
        public static Button FlatButton(object content, double radius, Thickness padding, Brush background, Brush hover)
        {
            Button b = new Button();
            b.Content = content;
            b.Background = background;
            b.Foreground = Text;
            b.BorderThickness = new Thickness(0);
            b.Padding = padding;
            b.Cursor = Cursors.Hand;
            b.Focusable = true;
            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.SetValue(System.Windows.Controls.Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            bd.SetValue(System.Windows.Controls.Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
            bd.SetValue(System.Windows.Controls.Border.CornerRadiusProperty, new CornerRadius(radius));
            bd.SetValue(System.Windows.Controls.Border.SnapsToDevicePixelsProperty, true);
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            cp.SetValue(ContentPresenter.RecognizesAccessKeyProperty, false);
            bd.AppendChild(cp);
            tpl.VisualTree = bd;
            b.Template = tpl;
            Brush normal = background;
            Brush over = hover;
            b.MouseEnter += delegate { b.Background = over; };
            b.MouseLeave += delegate { b.Background = normal; };
            return b;
        }

        public static System.Windows.Shapes.Path BoltPath(double width, double height, Brush fill)
        {
            System.Windows.Shapes.Path p = new System.Windows.Shapes.Path();
            p.Data = Geometry.Parse("M 13,1 L 4,13 L 10,13 L 8,23 L 19,10 L 12.5,10 Z");
            p.Stretch = Stretch.Uniform;
            p.Width = width;
            p.Height = height;
            p.Fill = fill;
            p.StrokeThickness = 0;
            return p;
        }
    }

    /// <summary>Убирает окна из Alt+Tab/панели задач (WS_EX_TOOLWINDOW) и при необходимости запрещает активацию.</summary>
    public static class WindowChrome
    {
        [DllImport("user32.dll")]
        static extern int GetWindowLong(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll")]
        static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        const int GWL_EXSTYLE = -20;
        const int WS_EX_TOOLWINDOW = 0x00000080;
        const int WS_EX_APPWINDOW = 0x00040000;
        const int WS_EX_NOACTIVATE = 0x08000000;

        public static void MakeToolWindow(Window w, bool noActivate)
        {
            try
            {
                IntPtr h = new WindowInteropHelper(w).Handle;
                if (h == IntPtr.Zero) return;
                int ex = GetWindowLong(h, GWL_EXSTYLE);
                ex = (ex | WS_EX_TOOLWINDOW) & ~WS_EX_APPWINDOW;
                if (noActivate) ex |= WS_EX_NOACTIVATE;
                SetWindowLong(h, GWL_EXSTYLE, ex);
            }
            catch { }
        }
    }
}
