using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace WirelessBattery
{
    sealed class Window : Form
    {
        public event Action RefreshClicked = delegate { }, ReportClicked = delegate { };
        public bool Quitting;
        List<Reading> items;
        readonly Label status = new Label();
        readonly Panel list;
        readonly float k;
        int S(int v) { return (int)(v * k); }

        sealed class Canvas : Panel { public Canvas() { DoubleBuffered = true; ResizeRedraw = true; } }

        public Window()
        {
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) k = g.DpiX / 96f;
            Text = "Заряд"; Font = new Font("Segoe UI", 10); AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.FromArgb(24, 26, 30); ForeColor = Color.White;
            ClientSize = new Size(S(400), S(470)); MinimumSize = new Size(S(340), S(260));
            StartPosition = FormStartPosition.CenterScreen; Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            list = new Canvas { Dock = DockStyle.Fill, AutoScroll = true };
            list.Paint += PaintList;
            var bar = new Panel { Dock = DockStyle.Bottom, Height = S(76), Padding = new Padding(S(12), 0, S(12), S(10)) };
            var row = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            row.Controls.Add(Btn("Обновить", () => RefreshClicked())); row.Controls.Add(Btn("Скопировать отчёт", () => ReportClicked()));
            status.Dock = DockStyle.Top; status.Height = S(24); status.ForeColor = Color.FromArgb(160, 165, 175); status.Font = new Font("Segoe UI", 9);
            bar.Controls.Add(row); bar.Controls.Add(status);
            Controls.Add(list); Controls.Add(bar);
        }

        Button Btn(string t, Action a)
        {
            var b = new Button { Text = t, Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(48, 52, 60), ForeColor = Color.White };
            b.FlatAppearance.BorderSize = 0; b.Click += (s, e) => a(); return b;
        }

        public void Status(string s) { status.Text = s; }
        public void Reveal() { Show(); if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal; Activate(); }
        public void ShowDevices(List<Reading> l, string problem)
        {
            items = l; list.AutoScrollMinSize = new Size(0, S(12) + l.Count * S(72)); list.Invalidate();
            Status(problem ?? "Обновлено в " + DateTime.Now.ToString("HH:mm"));
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!Quitting && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); } // прячемся в трей
            base.OnFormClosing(e);
        }

        public static Color Tone(int p) { return p <= 20 ? Color.FromArgb(255, 99, 88) : p <= 45 ? Color.FromArgb(255, 196, 64) : Color.FromArgb(88, 214, 141); }

        void PaintList(object s, PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            var muted = Color.FromArgb(160, 165, 175);
            if (items == null || items.Count == 0)
            {
                TextRenderer.DrawText(g, items == null ? "Ищу устройства…" : "Заряд пока не прочитан ни у одного устройства.\n\nНажми «Скопировать отчёт» и пришли его в чат: по нему добавлю твои модели.",
                    Font, new Rectangle(S(24), 0, list.ClientSize.Width - S(48), list.ClientSize.Height), muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                return;
            }
            using (var small = new Font("Segoe UI", 9)) using (var big = new Font("Segoe UI", 13, FontStyle.Bold)) using (var back = new SolidBrush(Color.FromArgb(48, 52, 60)))
            {
                int y = S(12) + list.AutoScrollPosition.Y, w = list.ClientSize.Width - S(24);
                foreach (var r in items)
                {
                    int x = S(12);
                    var level = r.Percent ?? (r.Level == "Полный" ? 100 : r.Level == "Хороший" || r.Level == "Высокий" ? 75 : r.Level == "Средний" ? 50 : r.Level == "Низкий" ? 20 : r.Level == null ? 0 : 5);
                    var live = r.Online && !r.NoData && r.State == null;
                    var tone = live ? Tone(level) : Color.Gray;
                    var sub = !r.Online ? "не в сети, данные на " + r.At.ToString("HH:mm") : (r.State ?? (r.NoData ? "спит или не отдаёт заряд" : r.Charging ? "заряжается" : null));
                    if (r.Online) sub = string.Join(", ", new[] { r.Source, sub, r.Detail }.Where(t => !string.IsNullOrEmpty(t)));
                    var one = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
                    TextRenderer.DrawText(g, r.Name, Font, new Rectangle(x, y, w - S(110), S(24)), live ? Color.White : muted, one);
                    TextRenderer.DrawText(g, sub, small, new Rectangle(x, y + S(24), w - S(110), S(20)), muted, one);
                    TextRenderer.DrawText(g, r.ValueText, r.NoData ? small : big, new Rectangle(x + w - S(110), y + S(4), S(110), S(34)), tone, TextFormatFlags.Right);
                    g.FillRectangle(back, x + S(3), y + S(50), w - S(6), S(6));
                    using (var br = new SolidBrush(tone)) g.FillRectangle(br, x + S(3), y + S(50), (w - S(6)) * level / 100, S(6));
                    y += S(72);
                }
            }
        }
    }
}
