using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace TouchGesture231
{
    class Settings
    {
        public static readonly string Dir_ = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "231 TouchGesture");
        static string FilePath { get { return Path.Combine(Dir_, "settings.ini"); } }

        // 화면에 보이는 순서
        public static readonly string[] Keys = { "2Right", "2Left", "3Down", "3Up", "3Right", "3Left", "4Down", "4Up", "4Right", "4Left" };

        public Dictionary<string, string> Browser = new Dictionary<string, string> {
            {"2Right","native"},{"2Left","native"},{"3Down","closetab"},{"3Up","togglemax"},{"3Right","prevtab"},{"3Left","nexttab"},
            {"4Down","closewin"},{"4Up","taskview"},{"4Right","deskleft"},{"4Left","deskright"} };
        public Dictionary<string, string> Other = new Dictionary<string, string> {
            {"2Right","none"},{"2Left","none"},{"3Down","none"},{"3Up","togglemax"},{"3Right","alttab"},{"3Left","alttab"},
            {"4Down","closewin"},{"4Up","taskview"},{"4Right","deskleft"},{"4Left","deskright"} };
        public List<string> ExtraBrowsers = new List<string>();
        public int Sensitivity = 3; // 1~5
        public bool Toast = true;

        public double Factor { get { return new[] { 0.65, 0.8, 1.0, 1.3, 1.7 }[Math.Max(1, Math.Min(5, Sensitivity)) - 1]; } }

        public static Settings Load()
        {
            var s = new Settings();
            try
            {
                if (!File.Exists(FilePath)) return s;
                foreach (var line in File.ReadAllLines(FilePath, Encoding.UTF8))
                {
                    int i = line.IndexOf('='); if (i < 1) continue;
                    string k = line.Substring(0, i).Trim(), v = line.Substring(i + 1).Trim(); int n;
                    if (k == "sensitivity" && int.TryParse(v, out n)) s.Sensitivity = Math.Max(1, Math.Min(5, n));
                    else if (k == "toast") s.Toast = v == "1";
                    else if (k == "browsers") { foreach (var b in v.Split('|')) if (b != "") s.ExtraBrowsers.Add(b); }
                    else if (k.StartsWith("browser.") && s.Browser.ContainsKey(k.Substring(8))) s.Browser[k.Substring(8)] = Actions.Get(v).Id;
                    else if (k.StartsWith("other.") && s.Other.ContainsKey(k.Substring(6))) s.Other[k.Substring(6)] = Actions.Get(v).Id;
                }
            }
            catch (Exception) { }
            return s;
        }

        public void Save()
        {
            var sb = new StringBuilder();
            sb.AppendLine("sensitivity=" + Sensitivity).AppendLine("toast=" + (Toast ? "1" : "0")).AppendLine("browsers=" + string.Join("|", ExtraBrowsers.ToArray()));
            foreach (var k in Keys) sb.AppendLine("browser." + k + "=" + Browser[k]);
            foreach (var k in Keys) sb.AppendLine("other." + k + "=" + Other[k]);
            try { Directory.CreateDirectory(Dir_); File.WriteAllText(FilePath, sb.ToString(), Encoding.UTF8); } catch (Exception) { }
        }

        // ---- 자동 실행 ----
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", RunName = "231 TouchGesture";
        public static bool AutoStart
        {
            get { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue(RunName) != null; }
            set
            {
                using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
                    if (value) k.SetValue(RunName, "\"" + System.Windows.Forms.Application.ExecutablePath + "\" --tray");
                    else k.DeleteValue(RunName, false);
            }
        }
    }

    /// 브라우저 판별: 잘 알려진 이름 + 윈도우에 브라우저로 등록된 프로그램 + 사용자가 추가한 프로그램
    class Browsers
    {
        readonly HashSet<string> known = new HashSet<string> { "aside", "brave", "whale", "chrome", "msedge", "firefox", "opera", "vivaldi", "comet", "arc", "dia", "chromium", "librewolf", "waterfox", "zen", "thorium" };
        readonly HashSet<string> extra = new HashSet<string>();

        public Browsers(IEnumerable<string> user)
        {
            foreach (var root in new[] { Registry.CurrentUser, Registry.LocalMachine })
                foreach (var path in new[] { @"SOFTWARE\Clients\StartMenuInternet", @"SOFTWARE\WOW6432Node\Clients\StartMenuInternet" })
                    try { Scan(root, path); } catch (Exception) { }
            known.Remove("iexplore");
            SetExtra(user);
        }
        void Scan(RegistryKey root, string path)
        {
            using (var k = root.OpenSubKey(path))
            {
                if (k == null) return;
                foreach (var n in k.GetSubKeyNames())
                    using (var c = k.OpenSubKey(n + @"\shell\open\command"))
                    {
                        var e = ExeOf(c == null ? null : c.GetValue("") as string);
                        if (e != "") known.Add(e);
                    }
            }
        }
        public static string ExeOf(string cmd)
        {
            if (string.IsNullOrEmpty(cmd)) return "";
            int i = cmd.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
            if (i < 0) return "";
            cmd = cmd.Substring(0, i).Trim('"', ' ');
            return cmd.Substring(cmd.LastIndexOf('\\') + 1).ToLowerInvariant();
        }
        public void SetExtra(IEnumerable<string> user) { extra.Clear(); foreach (var u in user) extra.Add(u); }
        public bool IsKnown(string exe) { return known.Contains(exe); }
        public bool Is(string exe) { return exe != "" && (known.Contains(exe) || extra.Contains(exe)); }
    }

    /// 윈도우가 기본으로 처리하는 세·네 손가락 밀기. 원래 값을 저장해 두었다가 되돌린다.
    static class WindowsGestures
    {
        const string Pad = @"Software\Microsoft\Windows\CurrentVersion\PrecisionTouchPad", Backup = @"Software\231 TouchGesture";
        static readonly string[] Names = { "ThreeFingerSlideEnabled", "FourFingerSlideEnabled" };

        public static bool Active
        {
            get
            {
                using (var k = Registry.CurrentUser.OpenSubKey(Pad))
                    foreach (var n in Names) { var v = k == null ? null : k.GetValue(n); if (v == null || !(v is int) || (int)v != 0) return true; }
                return false;
            }
        }
        public static bool HasBackup { get { using (var b = Registry.CurrentUser.OpenSubKey(Backup)) return b != null && b.GetValue("Saved") != null; } }

        public static void TurnOff()
        {
            using (var k = Registry.CurrentUser.CreateSubKey(Pad))
            {
                if (!HasBackup)
                    using (var b = Registry.CurrentUser.CreateSubKey(Backup))
                    {
                        foreach (var n in Names) { var v = k.GetValue(n); if (v is int) b.SetValue(n, (int)v, RegistryValueKind.DWord); }
                        b.SetValue("Saved", 1, RegistryValueKind.DWord);
                    }
                foreach (var n in Names) k.SetValue(n, 0, RegistryValueKind.DWord);
            }
            Notify();
        }
        public static void Restore()
        {
            if (!HasBackup) return;
            using (var k = Registry.CurrentUser.CreateSubKey(Pad))
            using (var b = Registry.CurrentUser.OpenSubKey(Backup))
                foreach (var n in Names)
                {
                    var v = b.GetValue(n);
                    if (v is int) k.SetValue(n, (int)v, RegistryValueKind.DWord); else k.DeleteValue(n, false);
                }
            Registry.CurrentUser.DeleteSubKeyTree(Backup);
            Notify();
        }
        static void Notify()
        {
            IntPtr r; Native.SendMessageTimeoutW(new IntPtr(0xffff), 0x1A, IntPtr.Zero, Pad, 2, 500, out r);
        }
    }
}
