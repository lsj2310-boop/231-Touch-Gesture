using System; using System.IO; using System.Windows.Forms;
class P { static string log; static void L(string s){ File.AppendAllText(log,s+"\n"); }
 class F:Form{ public F(){KeyPreview=true;Width=500;Height=300;Text=log;}
  FormWindowState st; protected override void OnResize(EventArgs e){base.OnResize(e); if(WindowState!=st){st=WindowState;L("state "+st);} }
  protected override bool ProcessCmdKey(ref Message m, Keys k){ var c=k&Keys.KeyCode; if(c!=Keys.ControlKey&&c!=Keys.ShiftKey&&c!=Keys.Menu) L("key "+k); return true; }
  protected override void OnFormClosed(FormClosedEventArgs e){L("closed");base.OnFormClosed(e);} }
 [STAThread] static void Main(string[] a){ log=a[0]; Application.Run(new F()); } }
