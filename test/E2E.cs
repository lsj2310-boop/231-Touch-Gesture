using System; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Reflection; using System.Threading; using System.Windows.Forms; using TouchGesture231;
static class E {
 static MainForm f; static Recognizer rec; static long t=100000;
 static void Pump(int ms){ var s=Stopwatch.StartNew(); while(s.ElapsedMilliseconds<ms){Application.DoEvents();Thread.Sleep(5);} }
 static void Swipe(int k,double dx,double dy){ t+=2000; for(int s=0;s<=25;s++){ var l=new List<Contact>(); for(int i=0;i<k;i++) l.Add(new Contact{Id=i,X=30+i*12+dx*s/25,Y=30+dy*s/25,Tip=true,Confident=true}); rec.Frame(l,t+s*8);} rec.Frame(new List<Contact>(),t+210); Pump(700); }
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
