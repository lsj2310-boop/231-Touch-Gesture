using System; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Reflection; using System.Threading; using System.Windows.Forms; using TouchGesture231;
static class E {
 static MainForm f; static Recognizer rec; static long t=100000;
 static void Pump(int ms){ var s=Stopwatch.StartNew(); while(s.ElapsedMilliseconds<ms){Application.DoEvents();Thread.Sleep(5);} }
 static void Swipe(int k,double dx,double dy){ t+=2000; for(int s=0;s<=25;s++){ var l=new List<Contact>(); for(int i=0;i<k;i++) l.Add(new Contact{Id=i,X=30+i*12+dx*s/25,Y=30+dy*s/25,Tip=true,Confident=true}); rec.Frame(l,t+s*8);} rec.Frame(new List<Contact>(),t+210); Pump(700); }
 static string tvKeys="";
 delegate IntPtr WP(IntPtr h,uint m,IntPtr w,IntPtr l);
 [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential,CharSet=System.Runtime.InteropServices.CharSet.Unicode)] struct WC{public uint style;public WP proc;public int a,b;public IntPtr inst,icon,cur,br;public string menu,name;}
 [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)] static extern ushort RegisterClassW(ref WC c);
 [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)] static extern IntPtr CreateWindowExW(uint ex,string c,string n,uint s,int x,int y,int w,int h,IntPtr p,IntPtr m,IntPtr i,IntPtr l);
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr DefWindowProcW(IntPtr h,uint m,IntPtr w,IntPtr l);
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr h);
 static WP keep=(h,m,w,l)=>{ if(m==0x87) return new IntPtr(4); if(m==0x100) tvKeys+=w+" "; return DefWindowProcW(h,m,w,l); };
 static IntPtr TaskView(){ var c=new WC{proc=keep,name="XamlExplorerHostIslandWindow"}; RegisterClassW(ref c); var h=CreateWindowExW(0,c.name,"Task View",0x10CF0000,50,50,600,400,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero); Native.SetForegroundWindow(h); return h; }
 static void UpPart(){ t+=2000; for(int s=0;s<=25;s++){ var l=new List<Contact>(); for(int i=0;i<4;i++) l.Add(new Contact{Id=i,X=30+i*12,Y=50-20*s/25.0,Tip=true,Confident=true}); rec.Frame(l,t+s*8);} var r=new List<Contact>(); for(int i=0;i<3;i++) r.Add(new Contact{Id=i,X=30+i*12,Y=30,Tip=true,Confident=true}); rec.Frame(r,t+208); Pump(250); }
 static int bad;
 static Process Start(string exe,string log){ File.Delete(log); File.WriteAllText(log,""); var p=Process.Start(exe,log); p.WaitForInputIdle(); Pump(2500); Native.SetForegroundWindow(p.MainWindowHandle); Pump(700); return p; }
 static void Exp(string log,string name,string want){ var got=string.Join("; ",File.ReadAllLines(log)); File.WriteAllText(log,""); bool ok=got==want; if(!ok)bad++; Console.WriteLine((ok?"PASS ":"FAIL ")+name+" -> ["+got+"] fg="+Native.ExeName(Native.GetForegroundWindow())); }
 [STAThread] static int Main(){
  f=new MainForm(true,0); var h=f.Handle; rec=(Recognizer)typeof(MainForm).GetField("rec",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(f);
  var c=(Settings)typeof(MainForm).GetField("cfg",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(f);
  var b=Start("brave.exe","b.log");
  Swipe(2,35,0); Exp("b.log","browser 2-right (browser's own)","");
  c.Browser["2Right"]="back"; Swipe(2,35,0); Exp("b.log","browser 2-right (this app)","key Left, Alt"); 
  Swipe(3,0,20); Exp("b.log","browser 3-down","key W, Control");
  Swipe(3,0,-20); Exp("b.log","browser 3-up","state Maximized"); Swipe(3,0,-20); Exp("b.log","browser 3-up again","state Normal");
  Swipe(3,20,0); Exp("b.log","browser 3-right","key Tab, Shift, Control"); Swipe(3,-20,0); Exp("b.log","browser 3-left","key Tab, Control");
  // 네 손가락 위로: 손가락이 하나씩 떨어지는 동안에는 실행하지 않고, 모두 뗀 뒤 한 번만
  UpPart(); Exp("b.log","4-up, 3 fingers still down: waits",""); rec.Frame(new List<Contact>(),t+230); Pump(700); Exp("b.log","4-up, all lifted: Win+Tab once","key LWin; key Tab");
  // Windows가 먼저 작업 보기를 연 경우 (충돌 재현)
  UpPart(); var tv=TaskView(); Pump(500); rec.Frame(new List<Contact>(),t+230); Pump(700);
  bool cf=(bool)typeof(MainForm).GetField("conflict",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(f); if(!cf||!Actions.TaskViewOpen())bad++; Console.WriteLine("conflict detected "+cf+", still open "+Actions.TaskViewOpen()+", keys sent to it ["+tvKeys+"]"); if(tvKeys!="")bad++;
  Swipe(4,0,20); if(tvKeys!="27 ")bad++; Console.WriteLine("4-down on task view -> keys ["+tvKeys+"]"); DestroyWindow(tv); Pump(500); Native.SetForegroundWindow(b.MainWindowHandle); Pump(700); Exp("b.log","browser untouched by it","");
  Swipe(4,0,20); Exp("b.log","browser 4-down","closed");
  var n=Start("myapp.exe","n.log");
  Swipe(3,0,20); Exp("n.log","other 3-down: nothing","");
  Swipe(3,0,-20); Exp("n.log","other 3-up","state Maximized");
  c.ExtraBrowsers.Add("myapp"); ((Browsers)typeof(MainForm).GetField("browsers",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(f)).SetExtra(c.ExtraBrowsers);
  Swipe(3,0,20); Exp("n.log","added as browser 3-down","key W, Control");
  Swipe(4,0,20); Exp("n.log","other 4-down","closed");
  typeof(MainForm).GetMethod("Reveal",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(f,null); Pump(1500);
  var pv=(PadView)typeof(MainForm).GetField("pad",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(f); Console.WriteLine("settings fg "+(Actions.Target()==f.Handle));
  for(int s=0;s<=25;s++){ var l=new List<Contact>(); for(int i=0;i<3;i++) l.Add(new Contact{Id=i,X=30+i*20,Y=18+(i==1?-4:0)+s*0.9,Tip=true,Confident=true}); rec.Frame(l,900000+s*8); pv.Feed(l);} var e0=new List<Contact>(); rec.Frame(e0,900210); pv.Feed(e0);
  ((Toast)typeof(MainForm).GetField("toast",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(f)).Say("현재 탭 닫기"); Pump(400); File.WriteAllText("shot",""); Pump(300); Pump(2500);
  // registry round trip
  using(var k=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\PrecisionTouchPad")){ k.DeleteValue("ThreeFingerSlideEnabled",false); k.SetValue("FourFingerSlideEnabled",2);
   bool a1=WindowsGestures.Active; WindowsGestures.TurnOff(); bool a2=WindowsGestures.Active; WindowsGestures.TurnOff(); WindowsGestures.Restore();
   bool ok=a1&&!a2&&k.GetValue("ThreeFingerSlideEnabled")==null&&(int)k.GetValue("FourFingerSlideEnabled")==2&&!WindowsGestures.HasBackup; if(!ok)bad++; Console.WriteLine((ok?"PASS":"FAIL")+" Windows gesture off/restore"); }
  Settings.AutoStart=true; bool as1=Settings.AutoStart; Settings.AutoStart=false; if(!as1||Settings.AutoStart)bad++; Console.WriteLine("autostart "+as1+" "+Settings.AutoStart);
  c.Sensitivity=5; c.Save(); var c2=Settings.Load(); if(c2.Sensitivity!=5||c2.Browser["2Right"]!="back"||c2.ExtraBrowsers.Count!=1)bad++;
  if(Browsers.ExeOf("\"C:\\Program Files\\A b\\Aside.exe\" --x")!="aside")bad++;
  Console.WriteLine("mm "+TouchpadReader.Millimetres(0xE,0x11,0,1050)+" bad="+bad); return bad; } }
