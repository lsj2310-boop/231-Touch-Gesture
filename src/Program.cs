using System;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("231 터치 제스처")]
[assembly: AssemblyProduct("231 터치 제스처")]
[assembly: AssemblyCompany("Lee Sangil")]
[assembly: AssemblyCopyright("Made by Lee Sangil")]
[assembly: AssemblyDescription("터치패드 제스처로 브라우저와 창을 조작하는 프로그램")]
[assembly: AssemblyVersion("1.0.1.0")]
[assembly: AssemblyFileVersion("1.0.1.0")]

namespace TouchGesture231
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            uint msg = Native.RegisterWindowMessageW("231TouchGesture.Show");
            bool quit = Array.IndexOf(args, "--quit") >= 0, uninstall = Array.IndexOf(args, "--uninstall") >= 0, hidden = Array.IndexOf(args, "--tray") >= 0;
            bool first;
            using (var mx = new Mutex(true, "231TouchGesture.Single", out first))
            {
                if (quit || uninstall)
                {
                    if (!first) Native.PostMessageW(new IntPtr(0xffff), msg, new IntPtr(1), IntPtr.Zero);
                    if (uninstall) { try { WindowsGestures.Restore(); } catch (Exception) { } try { Settings.AutoStart = false; } catch (Exception) { } }
                    return;
                }
                if (!first)
                {
                    if (!hidden) { Native.AllowSetForegroundWindow(-1); Native.PostMessageW(new IntPtr(0xffff), msg, IntPtr.Zero, IntPtr.Zero); }
                    return;
                }
                Native.SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                var f = new MainForm(hidden, msg);
                Application.Run(f);
                GC.KeepAlive(mx);
            }
        }
    }
}
