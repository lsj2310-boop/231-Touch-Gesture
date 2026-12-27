using System; using System.Collections.Generic; using TouchGesture231;
static class T {
  static int fail, n;
  static List<string> got;
  static void Check(string name, string want){ n++; var g=string.Join(",",got.ToArray()); bool ok=g==want; if(!ok)fail++; Console.WriteLine((ok?"PASS ":"FAIL ")+name+"  ["+g+"]"); }
  static Contact C(int id,double x,double y,bool tip=true,bool conf=true){ return new Contact{Id=id,X=x,Y=y,Tip=tip,Confident=conf}; }
  static Recognizer New(){ got=new List<string>(); var r=new Recognizer(); r.Gesture+=(k,d)=>got.Add(k+d.ToString()); return r; }
  // n fingers, dx,dy total, over ms; stagger = ms between landings; lifts one at a time
  static void Swipe(Recognizer r,int k,double dx,double dy,int ms=250,int stagger=0,long t0=0,bool lift=true){
    int steps=ms/8;
    for(int s=0;s<=steps;s++){ var f=new List<Contact>(); for(int i=0;i<k;i++){ if(s*8<i*stagger)continue; f.Add(C(i,30+i*15+dx*s/steps,30+dy*s/steps)); } r.Frame(f,t0+s*8); }
    if(!lift)return;
    for(int j=1;j<=k;j++){ var f=new List<Contact>(); for(int i=0;i<k;i++) if(i>=j-1) f.Add(C(i,30+i*15+dx,30+dy,i>=j)); r.Frame(f,t0+ms+j*8); }
  }
  static int Main(){
    Recognizer r;
    r=New(); Swipe(r,2,35,2); Check("2 right","2Right");
    r=New(); Swipe(r,2,-35,2); Check("2 left","2Left");
    r=New(); Swipe(r,2,2,35); Check("2-finger vertical scroll ignored","");
    r=New(); Swipe(r,2,35,2,1200); Check("slow horizontal scroll ignored","");
    r=New(); Swipe(r,2,30,20); Check("diagonal scroll ignored","");
    r=New(); Swipe(r,3,1,20); Check("3 down","3Down");
    r=New(); Swipe(r,3,1,-20); Check("3 up","3Up");
    r=New(); Swipe(r,3,-20,1); Check("3 left","3Left");
    r=New(); Swipe(r,4,1,20); Check("4 down","4Down");
    r=New(); Swipe(r,4,1,24,250,25); Check("4 down, staggered landing: not mistaken for 3","4Down");
    r=New(); Swipe(r,3,0,3); Check("3-finger tap ignored","");
    r=New(); Swipe(r,5,0,25); Check("5 fingers ignored","");
    r=New(); Swipe(r,3,0,20); Swipe(r,3,0,20,250,0,1000); Check("two swipes fire twice","3Down,3Down");
    r=New(); Swipe(r,3,0,20,250,0,0,false); r.Idle(1000); r.Idle(2000); Check("lost lift reports: fires once on idle","3Down");
    // swipe down then back up = cancel
    r=New(); for(int s=0;s<=40;s++){ double y=s<20?s:40-s; r.Frame(new[]{C(0,30,30+y),C(1,45,30+y),C(2,60,30+y)},s*8);} r.Frame(new[]{C(0,30,30,false),C(1,45,30),C(2,60,30)},330); Check("return to start cancels","");
    // pinch
    r=New(); for(int s=0;s<=20;s++) r.Frame(new[]{C(0,40-s,30),C(1,60+s*3,30)},s*8); r.Frame(new Contact[0],170); Check("pinch ignored","");
    // 2-finger scroll + resting thumb (confident)
    r=New(); for(int s=0;s<=20;s++) r.Frame(new[]{C(0,40,30+s),C(1,60,30+s),C(2,10,60)},s*8); r.Frame(new Contact[0],170); Check("scroll + resting thumb ignored","");
    // 3 fingers + palm => still 3
    r=New(); for(int s=0;s<=20;s++) r.Frame(new[]{C(0,40,30+s),C(1,60,30+s),C(2,80,30+s),C(3,5,60,true,false)},s*8); r.Frame(new Contact[0],170); Check("palm not counted","3Down");
    // one finger flicker early
    r=New(); for(int s=0;s<=30;s++){ var f=new List<Contact>{C(0,40,20+s),C(1,60,20+s)}; if(s!=4) f.Add(C(s<4?2:7,80,20+s)); r.Frame(f,s*8);} r.Frame(new Contact[0],260); Check("brief dropout still recognised","3Down");
    // assembler
    var a=new FrameAssembler(); var x=new[]{C(0,0,0),C(1,0,0)};
    got=new List<string>(); var q=a.Add(4,x); got.Add(q==null?"-":q.Count.ToString()); q=a.Add(0,x); got.Add(q==null?"-":q.Count.ToString()); q=a.Add(0,x); got.Add(q==null?"-":q.Count.ToString()); q=a.Add(1,x); got.Add(q==null?"-":q.Count.ToString());
    Check("frame split over reports","-,4,-,1");
    Console.WriteLine((n-fail)+"/"+n); return fail;
  }
}
