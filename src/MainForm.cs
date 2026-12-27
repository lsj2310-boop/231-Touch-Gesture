using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace TouchGesture231
{
    class MainForm : Form
    {
        public const string Version = "1.0.1";
        readonly Settings cfg = Settings.Load();
        readonly Browsers browsers; readonly TouchpadReader reader; readonly Recognizer rec = new Recognizer(); readonly Toast toast = new Toast();
        readonly NotifyIcon tray = new NotifyIcon(); readonly Timer idle = new Timer { Interval = 150 };
        readonly uint showMsg; readonly Timer later = new Timer { Interval = 120 }; string pending; bool touching, taskViewAtStart, conflict; bool exiting, paused, startHidden, browserTab = true;

        PadView pad; Panel rows, banner; Label bannerText; FlatBtn bannerBtn, padSettings, pauseBtn, tabB, tabO; ToolStripMenuItem pauseItem;

        public MainForm(bool hidden, uint msg)
        {
            startHidden = hidden; showMsg = msg;
            using (var g = CreateGraphics()) Ui.K = g.DpiX / 96f;
            Text = "231 터치 제스처"; AutoScaleMode = AutoScaleMode.None; Font = Ui.F(9);
            BackColor = Ui.Bg; ForeColor = Ui.Ink; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen; ClientSize = new Size(Ui.S(880), Ui.S(612));
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            browsers = new Browsers(cfg.ExtraBrowsers);
            Build();

            rec.Sensitivity = cfg.Factor; rec.Gesture += OnGesture;
            rec.Released += () => { if (pending != null) { later.Stop(); later.Start(); } };
            later.Tick += (s, e) => { later.Stop(); RunPending(); };
            reader = new TouchpadReader();
            reader.Frame += (f, ms) =>
            {
                bool any = false; foreach (var c in f) any |= c.Tip;
                if (any && !touching) taskViewAtStart = Actions.TaskViewOpen();
                touching = any;
                if (!paused) rec.Frame(f, ms);
                if (Visible) { pad.PadW = reader.PadW; pad.PadH = reader.PadH; pad.Feed(f); }
            };
            reader.DevicesChanged += RefreshPad;
            idle.Tick += (s, e) => rec.Idle(reader.Now); idle.Start();

            var menu = new ContextMenuStrip();
            menu.Items.Add("설정 열기", null, (s, e) => Reveal());
            pauseItem = new ToolStripMenuItem("제스처 일시 정지", null, (s, e) => TogglePause()); menu.Items.Add(pauseItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("종료", null, (s, e) => { exiting = true; Close(); });
            tray.Icon = Icon; tray.Text = Text; tray.ContextMenuStrip = menu; tray.Visible = true;
            tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) Reveal(); };
            RefreshPad(); RefreshBanner();
        }

        T Put<T>(Control parent, T c, double x, double y, double w, double h) where T : Control
        { c.SetBounds(Ui.S(x), Ui.S(y), Ui.S(w), Ui.S(h)); parent.Controls.Add(c); return c; }
        Label Lbl(Control p, string t, float pt, bool bold, Color c, double x, double y, double w, double h)
        { return Put(p, new Label { Text = t, Font = Ui.F(pt, bold), ForeColor = c, BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleLeft }, x, y, w, h); }

        void Build()
        {
            Lbl(this, "231 터치 제스처", 15, true, Ui.Ink, 22, 14, 300, 34);
            pauseBtn = Put(this, new FlatBtn("일시 정지", false), 748, 16, 108, 32); pauseBtn.Click += (s, e) => TogglePause();

            banner = Put(this, new Panel(), 24, 60, 832, 46);
            bannerText = Lbl(banner, "", 9, false, Ui.Ink, 14, 3, 548, 40);
            padSettings = Put(banner, new FlatBtn("Windows 터치패드 설정", false), 568, 8, 158, 30);
            padSettings.Click += (s, e) => { try { Process.Start("ms-settings:devices-touchpad"); } catch (Exception) { } };
            bannerBtn = Put(banner, new FlatBtn("끄기", true), 734, 8, 88, 30); bannerBtn.Click += (s, e) => ToggleWindows();

            // 왼쪽: 실시간 터치패드
            pad = Put(this, new PadView(), 24, 122, 344, 213);
            var opts = Put(this, new Panel { BackColor = Ui.Card }, 24, 349, 344, 217);
            Lbl(opts, "감도", 9, true, Ui.Ink, 14, 10, 60, 28);
            Lbl(opts, "길게 긁어야", 8, false, Ui.Sub, 70, 10, 66, 28);
            Lbl(opts, "짧게 긁어도", 8, false, Ui.Sub, 270, 10, 70, 28);
            var tb = Put(opts, new TrackBar { Minimum = 1, Maximum = 5, AutoSize = false, BackColor = Ui.Card, Value = cfg.Sensitivity }, 134, 10, 134, 34);
            tb.ValueChanged += (s, e) => { cfg.Sensitivity = tb.Value; rec.Sensitivity = cfg.Factor; cfg.Save(); };
            var c1 = Put(opts, new CheckBox { Text = "실행한 동작을 화면 아래에 잠깐 표시", Checked = cfg.Toast }, 16, 52, 316, 28);
            c1.CheckedChanged += (s, e) => { cfg.Toast = c1.Checked; cfg.Save(); };
            var c2 = Put(opts, new CheckBox { Text = "Windows를 켤 때 자동으로 실행", Checked = Settings.AutoStart }, 16, 82, 316, 28);
            c2.CheckedChanged += (s, e) => Settings.AutoStart = c2.Checked;
            var bb = Put(opts, new FlatBtn("브라우저로 취급할 프로그램 추가…", false), 14, 122, 316, 32); bb.Click += (s, e) => PickBrowsers();
            Lbl(opts, "어사이드·브레이브·웨일·크롬·엣지·파이어폭스는\n자동으로 브라우저로 인식합니다.", 8, false, Ui.Sub, 14, 160, 316, 44);

            // 오른쪽: 제스처 표
            tabB = Put(this, new FlatBtn("브라우저에서", false), 388, 122, 130, 34); tabO = Put(this, new FlatBtn("그 외 프로그램에서", false), 517, 122, 150, 34);
            tabB.Click += (s, e) => { browserTab = true; FillRows(); }; tabO.Click += (s, e) => { browserTab = false; FillRows(); };
            var reset = Put(this, new FlatBtn("기본값으로", false), 762, 124, 94, 30);
            reset.Click += (s, e) => { var d = new Settings(); if (browserTab) cfg.Browser = d.Browser; else cfg.Other = d.Other; cfg.Save(); FillRows(); };
            rows = Put(this, new Panel { BackColor = Ui.Card }, 388, 156, 468, 410);
            FillRows();

            Lbl(this, "231 터치 제스처 v" + Version, 8, false, Ui.Sub, 22, 576, 300, 24);
            var by = Lbl(this, "Made by Lee Sangil", 8, false, Ui.Sub, 556, 576, 300, 24); by.TextAlign = ContentAlignment.MiddleRight;
        }

        void FillRows()
        {
            foreach (var t in new[] { tabB, tabO }) { bool on = (t == tabB) == browserTab; t.BackColor = on ? Ui.Accent : Ui.Card; t.ForeColor = on ? Color.White : Ui.Sub; t.FlatAppearance.BorderColor = on ? Ui.Accent : Ui.Line; t.FlatAppearance.MouseOverBackColor = on ? Ui.Accent : Ui.Tint; }
            rows.SuspendLayout();
            while (rows.Controls.Count > 0) rows.Controls[0].Dispose();
            var map = browserTab ? cfg.Browser : cfg.Other; double y = 7;
            foreach (var key in Settings.Keys)
            {
                string k = key;
                Put(rows, new GestureIcon(k), 14, y + 3, 46, 33);
                Lbl(rows, Ui.GestureName(k), 9.5f, false, Ui.Ink, 72, y, 170, 39);
                var cb = Put(rows, new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Ui.F(9.5f), MaxDropDownItems = 24 }, 246, y + 7, 208, 26);
                cb.AccessibleName = Ui.GestureName(k);
                foreach (var a in Actions.All)
                {
                    if (a.Id == "native" && !(browserTab && k[0] == '2')) continue;
                    cb.Items.Add(a.Id == "native" ? new ActionDef { Id = "native", Name = k == "2Right" ? "이전 페이지 (브라우저 기능)" : "다음 페이지 (브라우저 기능)" }
                        : (a.Id == "back" || a.Id == "forward") && browserTab && k[0] == '2' ? new ActionDef { Id = a.Id, Name = a.Name + " (이 프로그램)" } : a);
                    if (a.Id == map[k]) cb.SelectedIndex = cb.Items.Count - 1;
                }
                if (cb.SelectedIndex < 0) cb.SelectedIndex = 0;
                cb.SelectedIndexChanged += (s, e) =>
                {
                    map[k] = ((ActionDef)cb.SelectedItem).Id; cfg.Save();
                    if (browserTab && k[0] == '2' && (map[k] == "back" || map[k] == "forward"))
                        MessageBox.Show(this, "브라우저에도 두 손가락 앞/뒤 이동 기능이 있으면 두 페이지씩 이동할 수 있습니다.\n\n그럴 때는 브라우저 설정의 '접근성'에서 스와이프로 페이지를 이동하는 기능을 끄거나, 여기서 '브라우저 기능'을 선택하세요.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                };
                cb.MouseWheel += (s, e) => { if (!cb.DroppedDown) ((HandledMouseEventArgs)e).Handled = true; }; // 스크롤로 값이 바뀌지 않게
                y += 39.6;
            }
            rows.ResumeLayout();
        }

        void RefreshBanner()
        {
            bool on = WindowsGestures.Active;
            bool warn = on || conflict;
            banner.BackColor = warn ? Ui.Warn : Ui.Tint; bannerText.ForeColor = warn ? Ui.WarnInk : Ui.Accent;
            bannerText.Text = on ? "Windows 기본 세·네 손가락 제스처가 켜져 있습니다. 끄지 않으면 두 동작이 함께 실행됩니다."
                : conflict ? "Windows 기본 제스처가 아직 동작하고 있습니다. 로그아웃했다가 다시 로그인하면 꺼집니다."
                : "Windows 기본 세·네 손가락 제스처가 꺼져 있어, 이 프로그램의 제스처만 동작합니다.";
            bannerBtn.Text = on ? "끄기" : "되돌리기"; bannerBtn.Visible = on || WindowsGestures.HasBackup;
        }

        void ToggleWindows()
        {
            bool off = WindowsGestures.Active;
            try { if (off) WindowsGestures.TurnOff(); else WindowsGestures.Restore(); }
            catch (Exception e) { MessageBox.Show(this, "설정을 바꾸지 못했습니다.\n" + e.Message, Text); return; }
            conflict = false; RefreshBanner();
            MessageBox.Show(this, (off ? "Windows 기본 제스처를 껐습니다." : "Windows 기본 제스처를 원래대로 되돌렸습니다.") +
                "\n\nPC에 따라 바로 적용되지 않을 수 있습니다. 그럴 때는 로그아웃했다가 다시 로그인하세요.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        void RefreshPad()
        {
            bool ok = TouchpadReader.HasTouchpad();
            pad.Message = !ok ? "정밀 터치패드를 찾지 못했습니다.\n\n일반 마우스로 인식되는 터치패드에서는\n제스처를 사용할 수 없습니다."
                : paused ? "일시 정지 중입니다." : "터치패드를 긁어 보세요.\n손가락 움직임이 여기에 보입니다.";
            pad.Invalidate();
        }

        void TogglePause()
        {
            paused = !paused; rec.Reset(); pending = null; pauseItem.Checked = paused; pauseBtn.Text = paused ? "다시 시작" : "일시 정지";
            tray.Text = Text + (paused ? " (일시 정지)" : ""); RefreshPad();
        }

        void OnGesture(int n, Dir d)
        {
            string key = n + d.ToString();
            var target = Actions.Target();
            // 설정 창을 보고 있을 때는 연습 모드: 표시만 하고 실행하지 않는다
            if (target == Handle)
            {
                var a = Actions.Get((browserTab ? cfg.Browser : cfg.Other)[key]);
                pad.Message = Ui.GestureName(key) + "  →  " + (a.Id == "native" ? (d == Dir.Right ? "이전 페이지" : "다음 페이지") : a.Name); pad.Invalidate(); return;
            }
            bool br = target != IntPtr.Zero && browsers.Is(Native.ExeName(target));
            string id = (br ? cfg.Browser : cfg.Other)[key];
            pending = null;
            if (Actions.IsGlobal(id)) { pending = id; return; } // 손을 모두 뗀 뒤 실행
            if (Actions.Run(id, target) && cfg.Toast) toast.Say(Actions.Get(id).Name);
        }

        void RunPending()
        {
            string id = pending; pending = null;
            if (id == null || paused) return;
            // 손을 댈 때는 없던 작업 보기가 저절로 열렸다면 Windows 기본 제스처가 아직 살아 있는 것이다
            if (id == "taskview" && !taskViewAtStart && Actions.TaskViewOpen())
            {
                if (!conflict) { conflict = true; RefreshBanner(); }
                return;
            }
            Actions.Run(id, IntPtr.Zero); // 화면 전체가 바뀌는 동작이라 알림은 띄우지 않는다
        }

        void PickBrowsers()
        {
            var found = new SortedDictionary<string, bool>();
            foreach (var b in cfg.ExtraBrowsers) found[b] = true;
            Native.EnumWindows((h, l) =>
            {
                if (Native.IsWindowVisible(h) && Native.GetWindowTextLengthW(h) > 0)
                {
                    var e = Native.ExeName(h);
                    if (e != "" && e != "explorer" && e != "applicationframehost" && e != "textinputhost" && !browsers.IsKnown(e) && !found.ContainsKey(e)
                        && h != Handle) found[e] = false;
                }
                return true;
            }, IntPtr.Zero);
            using (var f = new Form { Text = "브라우저로 취급할 프로그램", Font = Font, BackColor = Ui.Bg, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterParent, ClientSize = new Size(Ui.S(360), Ui.S(360)), AutoScaleMode = AutoScaleMode.None, ShowInTaskbar = false })
            {
                Lbl(f, "지금 실행 중인 프로그램입니다. 목록에 없으면\n그 프로그램을 켠 뒤 다시 여세요.", 9, false, Ui.Sub, 16, 10, 328, 42);
                var list = Put(f, new CheckedListBox { CheckOnClick = true, BorderStyle = BorderStyle.FixedSingle, IntegralHeight = false }, 16, 58, 328, 244);
                foreach (var p in found) list.Items.Add(p.Key, p.Value);
                var ok = Put(f, new FlatBtn("저장", true) { DialogResult = DialogResult.OK }, 160, 314, 88, 32);
                var no = Put(f, new FlatBtn("취소", false) { DialogResult = DialogResult.Cancel }, 256, 314, 88, 32);
                f.AcceptButton = ok; f.CancelButton = no;
                if (f.ShowDialog(this) != DialogResult.OK) return;
                cfg.ExtraBrowsers.Clear(); foreach (var o in list.CheckedItems) cfg.ExtraBrowsers.Add((string)o);
                browsers.SetExtra(cfg.ExtraBrowsers); cfg.Save();
            }
        }

        void Reveal()
        {
            startHidden = false; RefreshBanner(); RefreshPad(); Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate(); Native.SetForegroundWindow(Handle);
        }

        protected override void SetVisibleCore(bool v)
        {
            if (startHidden && v) { if (!IsHandleCreated) CreateHandle(); v = false; }
            base.SetVisibleCore(v);
        }
        protected override void OnActivated(EventArgs e) { base.OnActivated(e); if (banner != null) RefreshBanner(); }
        protected override void WndProc(ref Message m)
        {
            if (showMsg != 0 && m.Msg == showMsg) { if (m.WParam == new IntPtr(1)) { exiting = true; Close(); } else Reveal(); return; }
            base.WndProc(ref m);
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!exiting && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true; Hide();
                if (cfg.Toast) toast.Say("작업 표시줄 알림 영역에서 계속 실행 중입니다");
                return;
            }
            base.OnFormClosing(e);
        }
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            idle.Stop(); tray.Visible = false; tray.Dispose(); reader.Dispose(); base.OnFormClosed(e); Application.Exit();
        }
    }
}
