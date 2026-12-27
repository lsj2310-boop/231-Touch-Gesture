using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TouchGesture231
{
    static class Ui
    {
        public static readonly Color Bg = Color.FromArgb(244, 246, 248), Card = Color.White, Ink = Color.FromArgb(27, 36, 46), Sub = Color.FromArgb(94, 106, 118),
            Line = Color.FromArgb(221, 226, 231), Accent = Color.FromArgb(13, 110, 102), Tint = Color.FromArgb(226, 240, 238),
            Pad = Color.FromArgb(43, 51, 60), Dot = Color.FromArgb(255, 183, 77), Warn = Color.FromArgb(255, 244, 222), WarnInk = Color.FromArgb(122, 77, 0);
        public static float K = 1;
        public static int S(double v) { return (int)Math.Round(v * K); }
        public static Font F(float pt, bool bold = false) { return new Font("맑은 고딕", pt, bold ? FontStyle.Bold : FontStyle.Regular); }
        public static GraphicsPath Round(RectangleF r, float d)
        {
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }
        public static string DirName(string d) { return d == "Left" ? "왼쪽으로" : d == "Right" ? "오른쪽으로" : d == "Up" ? "위로" : "아래로"; }
        public static string GestureName(string key) { return (key[0] == '2' ? "두" : key[0] == '3' ? "세" : "네") + " 손가락 " + DirName(key.Substring(1)); }
    }

    class FlatBtn : Button
    {
        public FlatBtn(string text, bool primary)
        {
            Text = text; FlatStyle = FlatStyle.Flat; Cursor = Cursors.Hand; Font = Ui.F(9);
            BackColor = primary ? Ui.Accent : Ui.Card; ForeColor = primary ? Color.White : Ui.Ink;
            FlatAppearance.BorderColor = primary ? Ui.Accent : Ui.Line; FlatAppearance.BorderSize = 1;
            FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(10, 90, 84) : Ui.Tint;
        }
    }

    /// 손가락 수와 방향을 보여 주는 작은 그림
    class GestureIcon : Control
    {
        readonly int n; readonly string dir;
        public GestureIcon(string key) { n = key[0] - '0'; dir = key.Substring(1); DoubleBuffered = true; TabStop = false; }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            float w = Width, h = Height, r = Ui.S(2.6);
            using (var p = Ui.Round(new RectangleF(0.5f, 0.5f, w - 1.5f, h - 1.5f), Ui.S(8))) using (var b = new SolidBrush(Ui.Pad)) g.FillPath(b, p);
            bool horiz = dir == "Left" || dir == "Right"; float s = dir == "Right" || dir == "Down" ? 1 : -1;
            using (var b = new SolidBrush(Ui.Dot)) using (var pen = new Pen(Color.FromArgb(150, Ui.Dot), Ui.S(2)))
            {
                pen.StartCap = LineCap.Round;
                for (int i = 0; i < n; i++)
                {
                    float o = (i - (n - 1) / 2f) * Ui.S(6.6), len = horiz ? Ui.S(10) : Ui.S(6.5);
                    float cx = w / 2 + (horiz ? 0 : o), cy = h / 2 + (horiz ? o * (n == 4 ? 0.92f : 1) : 0);
                    float x1 = cx - (horiz ? s * len : 0), y1 = cy - (horiz ? 0 : s * len), x2 = cx + (horiz ? s * len * 0.7f : 0), y2 = cy + (horiz ? 0 : s * len * 0.7f);
                    g.DrawLine(pen, x1, y1, x2, y2);
                    g.FillEllipse(b, x2 - r, y2 - r, 2 * r, 2 * r);
                }
            }
        }
    }

    /// 실제 터치패드 위의 손가락을 그대로 보여 주는 판
    class PadView : Control
    {
        public double PadW = 105, PadH = 65; public string Message = ""; public bool Found = true;
        readonly Dictionary<int, List<PointF>> trail = new Dictionary<int, List<PointF>>(); bool lifted = true;
        public PadView() { DoubleBuffered = true; }
        public void Feed(IList<Contact> cs)
        {
            bool any = false; foreach (var c in cs) any |= c.Tip;
            if (any && lifted) trail.Clear();
            foreach (var c in cs)
            {
                if (!c.Tip) continue;
                List<PointF> l; if (!trail.TryGetValue(c.Id, out l)) trail[c.Id] = l = new List<PointF>();
                l.Add(new PointF((float)(c.X / PadW), (float)(c.Y / PadH))); if (l.Count > 90) l.RemoveAt(0);
            }
            lifted = !any; Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var p = Ui.Round(new RectangleF(0, 0, Width - 1, Height - 1), Ui.S(22))) using (var b = new SolidBrush(Ui.Pad)) g.FillPath(b, p);
            foreach (var l in trail.Values)
            {
                var pts = l.ConvertAll(q => new PointF(q.X * Width, q.Y * Height)).ToArray();
                if (pts.Length > 1) using (var pen = new Pen(Color.FromArgb(lifted ? 90 : 140, Ui.Dot), Ui.S(5)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) g.DrawLines(pen, pts);
                var c = pts[pts.Length - 1]; float r = Ui.S(11);
                using (var b = new SolidBrush(Color.FromArgb(lifted ? 120 : 255, Ui.Dot))) g.FillEllipse(b, c.X - r, c.Y - r, 2 * r, 2 * r);
            }
            if (Message != "")
                using (var f = Ui.F(trail.Count == 0 ? 9.5f : 11, trail.Count > 0)) using (var b = new SolidBrush(Color.FromArgb(235, 240, 244)))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = trail.Count == 0 ? StringAlignment.Center : StringAlignment.Far })
                    g.DrawString(Message, f, b, new RectangleF(Ui.S(14), Ui.S(12), Width - Ui.S(28), Height - Ui.S(26)), sf);
        }
    }

    /// 제스처를 실행했을 때 잠깐 뜨는 알림. 클릭과 포커스를 가로채지 않는다.
    class Toast : Form
    {
        readonly Timer t = new Timer(); string text = "";
        public Toast()
        {
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual;
            BackColor = Ui.Pad; Opacity = 0.92; DoubleBuffered = true; Font = Ui.F(12, true);
            t.Interval = 800; t.Tick += (s, e) => { t.Stop(); Native.ShowWindow(Handle, 0); };
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x08000000 | 0x20 | 0x80 | 0x80000 | 8; return c; } }
        public void Say(string s)
        {
            text = s;
            var sz = TextRenderer.MeasureText(s, Font); var wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            int w = sz.Width + Ui.S(44), h = sz.Height + Ui.S(22);
            using (var p = Ui.Round(new RectangleF(0, 0, w, h), Ui.S(20))) Region = new Region(p);
            t.Stop(); Invalidate();
            // 포커스를 뺏지 않도록 활성화 없이 직접 띄운다 (맨 위, NOACTIVATE | SHOWWINDOW)
            Native.SetWindowPos(Handle, new IntPtr(-1), wa.Left + (wa.Width - w) / 2, wa.Bottom - h - Ui.S(48), w, h, 0x10 | 0x40);
            t.Start();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            TextRenderer.DrawText(e.Graphics, text, Font, ClientRectangle, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}
