using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace TouchGesture231
{
    class ActionDef { public string Id, Name; public ushort[] Keys; public override string ToString() { return Name; } }

    static class Actions
    {
        const ushort CTRL = 0x11, SHIFT = 0x10, ALT = 0x12, WIN = 0x5B, TAB = 0x09, LEFT = 0x25, RIGHT = 0x27;
        static ActionDef A(string id, string name, params ushort[] k) { return new ActionDef { Id = id, Name = name, Keys = k }; }

        public static readonly ActionDef[] All = {
            A("none", "사용 안 함"),
            A("native", "브라우저 자체 기능 사용"),
            A("back", "이전 페이지", ALT, LEFT),
            A("forward", "다음 페이지", ALT, RIGHT),
            A("closetab", "현재 탭 닫기", CTRL, 0x57),
            A("reopentab", "닫은 탭 다시 열기", CTRL, SHIFT, 0x54),
            A("newtab", "새 탭", CTRL, 0x54),
            A("prevtab", "이전(왼쪽) 탭", CTRL, SHIFT, TAB),
            A("nexttab", "다음(오른쪽) 탭", CTRL, TAB),
            A("refresh", "새로 고침", 0x74),
            A("togglemax", "창 최대화 / 원래 크기"),
            A("f11", "전체화면(F11) / 원래대로", 0x7A),
            A("minimize", "창 최소화"),
            A("closewin", "창 닫기"),
            A("alttab", "직전 창으로 전환", ALT, TAB),
            A("taskview", "열린 창 모두 보기", WIN, TAB),
            A("showdesk", "바탕화면 보기", WIN, 0x44),
            A("deskleft", "왼쪽 가상 데스크톱", WIN, CTRL, LEFT),
            A("deskright", "오른쪽 가상 데스크톱", WIN, CTRL, RIGHT),
            A("copy", "복사", CTRL, 0x43),
            A("paste", "붙여넣기", CTRL, 0x56),
        };
        public static ActionDef Get(string id) { foreach (var a in All) if (a.Id == id) return a; return All[0]; }

        static readonly HashSet<string> shell = new HashSet<string> { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "NotifyIconOverflowWindow" };

        /// 지금 사용 중인 창. 바탕화면·작업 표시줄이면 Zero.
        public static IntPtr Target()
        {
            var h = Native.GetForegroundWindow();
            if (h == IntPtr.Zero) return h;
            var root = Native.GetAncestor(h, 2);
            if (root != IntPtr.Zero) h = root;
            return shell.Contains(Native.ClassName(h)) ? IntPtr.Zero : h;
        }

        /// 손을 모두 뗀 뒤에 실행해야 하는 동작. 남은 손가락의 움직임이 작업 보기 등을 닫을 수 있다.
        public static bool IsGlobal(string id) { return id == "alttab" || id == "taskview" || id == "showdesk" || id == "deskleft" || id == "deskright"; }

        /// '열린 창 모두 보기' 화면이 떠 있는지 (Windows 11 / Windows 10)
        public static bool TaskViewOpen()
        {
            string c = Native.ClassName(Native.GetForegroundWindow());
            return c == "XamlExplorerHostIslandWindow" || c == "MultitaskingViewFrame";
        }

        const int WS_CAPTION = 0xC00000, WS_MAXIMIZEBOX = 0x10000, WS_MINIMIZEBOX = 0x20000;

        public static bool Run(string id, IntPtr target)
        {
            var a = Get(id);
            if (id == "none" || id == "native") return false;
            // Ctrl·Shift·Alt·Win을 누르고 있으면 다른 단축키가 되어 버리므로 실행하지 않는다
            foreach (int k in new[] { 0x10, 0x11, 0x12, 0x5B, 0x5C }) if (Native.GetAsyncKeyState(k) < 0) return false;

            // Win+Tab은 열려 있을 때 누르면 닫히므로 이미 열려 있으면 보내지 않는다
            bool tv = TaskViewOpen();
            if (id == "taskview" && tv) return false;
            if (tv && !IsGlobal(id)) return id == "closewin" && Send(new ushort[] { 0x1B });
            if (!IsGlobal(id) && target == IntPtr.Zero) return false;

            switch (id)
            {
                case "closewin": return Sys(target, 0xF060);
                case "minimize": return (Native.GetWindowLongW(target, -16) & WS_MINIMIZEBOX) != 0 && Sys(target, 0xF020);
                case "togglemax":
                    if (Native.IsZoomed(target)) return Sys(target, 0xF120);
                    if (IsFullScreen(target)) return Send(new ushort[] { 0x7A }); // F11 전체화면이면 먼저 빠져나온다
                    return (Native.GetWindowLongW(target, -16) & WS_MAXIMIZEBOX) != 0 && Sys(target, 0xF030);
            }
            return Send(a.Keys);
        }

        static bool Sys(IntPtr h, int cmd) { return Native.PostMessageW(h, 0x112, new IntPtr(cmd), IntPtr.Zero); }

        static bool IsFullScreen(IntPtr h)
        {
            Native.RECT r;
            if ((Native.GetWindowLongW(h, -16) & WS_CAPTION) == WS_CAPTION || !Native.GetWindowRect(h, out r)) return false;
            var b = System.Windows.Forms.Screen.FromHandle(h).Bounds;
            return r.L <= b.Left && r.T <= b.Top && r.R >= b.Right && r.B >= b.Bottom;
        }

        static Native.INPUT Key(ushort vk, bool up)
        {
            bool ext = vk == LEFT || vk == RIGHT || vk == WIN;
            var i = new Native.INPUT { Type = 1 };
            i.U.K = new Native.KEYBDINPUT { Vk = vk, Scan = (ushort)Native.MapVirtualKeyW(vk, 0), Flags = (ext ? 1u : 0) | (up ? 2u : 0) };
            return i;
        }

        static bool Send(ushort[] keys)
        {
            var l = new List<Native.INPUT>();
            foreach (var k in keys) l.Add(Key(k, false));
            for (int i = keys.Length - 1; i >= 0; i--) l.Add(Key(keys[i], true));
            return Native.SendInput((uint)l.Count, l.ToArray(), Marshal.SizeOf(typeof(Native.INPUT))) == l.Count;
        }
    }
}
