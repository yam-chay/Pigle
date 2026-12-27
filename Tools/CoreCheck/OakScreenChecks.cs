using System;
using System.Collections.Generic;
using System.Linq;
using Piglings.Definitions; using Piglings.EditorTools; using Piglings.Meta; using Piglings.Presentation; using Piglings.Simulation;

// The oak's screen (#164): in every oak that can be hung nothing touches or leaves the picture, everything can be turned round, and the demos show what they say.
partial class P{
// Counts what is drawn, and where.
sealed class Page:IOakPaint{ public int N; public float Left,Right,Top,Bottom; public bool Bad,Wall; public List<string> Says=new List<string>(); public List<(OakPiece p,float x,float y,float w)> All=new List<(OakPiece,float,float,float)>();
 public void Clear(){ N=0; Says.Clear(); All.Clear(); Left=Top=9999; Right=Bottom=-9999; }
 static bool No(float v)=>float.IsNaN(v)||float.IsInfinity(v);
 public void Piece(OakPiece p,float x,float y,float w,float h,float turn,OakTint t){ N++; Bad|=No(x)||No(y)||No(w)||No(h)||No(turn)||No(t.A); All.Add((p,x,y,w)); if(p>=OakPiece.Crown_aim0&&p<=OakPiece.Crown_dare1){ float r=w*66f/250f*1.72f; Left=Math.Min(Left,x-r); Right=Math.Max(Right,x+r); Top=Math.Min(Top,y-r); Bottom=Math.Max(Bottom,y+r); } }
 public void Words(string s,float x,float y,float size,OakTint t){ N++; Says.Add(s); Bad|=No(x)||No(y)||No(size); } public float WidthOf(string s,float size)=>s.Length*size*0.56f; public void OnWall(bool on)=>Wall=on; }

sealed class Oak{ public readonly OakPlan Plan=TheOak(); public List<string> Hung=new List<string>(); public int Apples; public OakPlay Play; public OakPicture Picture; public readonly Page Page=new Page(); public int Changes;
 public Oak(int apples,string hung="",int fresh=0){ Apples=apples; Hung=hung.Split(' ',StringSplitOptions.RemoveEmptyEntries).ToList(); Play=new OakPlay(Plan,15); Picture=new OakPicture(Play,new OakBrush{Paint=Page},new OakWords());
  Play.Hang=id=>{ if(Plan.CanHang(id,Hung,Apples)!=OakRefusal.None) return false; Hung=new List<string>(Hung){id}; Changed(); return true; };
  Play.TakeBack=id=>{ var back=Plan.ComingBack(id,Hung); if(back.Count==0) return false; Hung=Hung.Where(i=>!back.Contains(i)).ToList(); Changed(); return true; };
  Play.ComingWith=(n,into)=>into.AddRange(Plan.ComingBack(n.Id,Hung).Skip(1).Select(Play.Shape.Find)); Play.Enter(Plan,Hung,Apples,fresh); Play.Zoom=1f; }
 public void Changed(){ Changes++; Play.Follow(Plan,Hung,Apples); }
 public void Run(float s){ for(int i=0;i<(int)Math.Round(s*60);i++){ Play.Step(1/60f); Picture.Step(1/60f); } }
 public void Draw(){ Page.Clear(); Picture.Draw(1f); }
 public (float x,float y) At(string id){ Play.Spot(Play.Shape.Find(id),out float x,out float y); return (x,y); }
 public bool Tap(float x,float y){ Play.Press(x,y); return Play.Release(x,y); } public bool Tap(string id){ var (x,y)=At(id); return Tap(x,y); }
 public void Drag((float x,float y) a,(float x,float y) b){ Play.Press(a.x,a.y); for(int i=1;i<=8;i++){ Play.Move(a.x+(b.x-a.x)*i/8f,a.y+(b.y-a.y)*i/8f,8f); Run(.03f); } Play.Release(b.x,b.y); }
 public (float x,float y) Top(){ Play.SlotAt(Play.Lying-1,out float x,out float y); return (x,y); }
 // Every apple is somewhere, and as many hang as the rules say.
 public bool Right()=>Play.Apples.Count==Apples&&Play.Shape.Nodes.All(n=>n.Own==Hung.Contains(n.Id)&&Play.Apples.Count(a=>a.At==n.Index)==(n.Own?n.Price:0));
 public float Nearest(){ var seen=Play.Shape.Nodes.Where(n=>n.There.At>.7f).ToList(); float d=999; for(int i=0;i<seen.Count;i++) for(int j=0;j<i;j++) d=Math.Min(d,OakStage.Far(seen[i].X-seen[j].X,seen[i].Y-seen[j].Y)); return d; } }

static void OakScreenChecks(){
 { // every legal oak, at rest
  var plan=TheOak(); var seen=new Dictionary<string,string>(); var todo=new Queue<string>(); todo.Enqueue(""); seen[""]=""; while(todo.Count>0){ var h=todo.Dequeue(); var ids=h.Split(' ',StringSplitOptions.RemoveEmptyEntries); foreach(var n in plan.Nodes) if(plan.CanHang(n.Id,ids,15)==OakRefusal.None){ var next=(h+" "+n.Id).Trim(); var key=J(next.Split(' ').OrderBy(i=>i)); if(!seen.ContainsKey(key)){ seen[key]=next; todo.Enqueue(next); } } }
  float near=999,basket=999,left=999,right=0,top=999,bottom=0,over=999; int most=0; bool names=true,bad=false,drawn=true,flowers=true; string worst="";
  foreach(var h in seen.Values){ var o=new Oak(15,h); o.Run(.1f); o.Draw(); if(o.Nearest()<near){ near=o.Nearest(); worst=h; } left=Math.Min(left,o.Page.Left); right=Math.Max(right,o.Page.Right); top=Math.Min(top,o.Page.Top); bottom=Math.Max(bottom,o.Page.Bottom); most=Math.Max(most,o.Page.N); bad|=o.Page.Bad;
   foreach(var n in o.Play.Shape.Nodes){ var s=plan.StateOf(n.Id,o.Hung); drawn&=(s==OakState.Open||s==OakState.Hung)==(n.There.At>.5f); }
   foreach(var l in o.Play.Shape.Limbs) if(l.Open.At>.5f){ o.Play.Shape.NameAt(l,out float x,out float y); foreach(var n in o.Play.Shape.Nodes) if(n.There.At>.5f) over=Math.Min(over,Math.Max(Math.Abs(n.X-x)-26f,Math.Abs(n.Y-y)-9f)); }
   foreach(var n in o.Play.Shape.Nodes) if(n.There.At>.5f){ var (x,y)=o.At(n.Id); flowers&=o.Play.FlowerAt(x,y)==n; int lies=o.Play.Lying; float high=lies==0?46:lies<5?62:lies<10?80:lies<14?96:112; basket=Math.Min(basket,OakStage.Far(Math.Max(0,Math.Max(OakStage.BasketX-55-x,x-OakStage.BasketX-55)),Math.Max(0,OakStage.BasketY-high-y))); } }
  Check(near>OakShape.Apart*.95f,$"oak screen: in all {seen.Count} oaks no two flowers or apples touch (nearest {near:0} units, {OakShape.Apart:0} wanted; {worst})");
  Check(left>8&&right<OakStage.Width-10&&top>8&&bottom<OakStage.GroundY+12,$"oak screen: every crown is inside the picture and over the ground (left {left:0}, right {right:0}, top {top:0}, bottom {bottom:0})");
  Check(basket>34f,$"oak screen: no flower is behind the basket or its apples (nearest {basket:0} units)");
  Check(over>24f,$"oak screen: a limb's name is never on a flower ({over:0} units from its middle)"); Check(names&&!bad&&most<260,$"oak screen: at most {most} pieces, no broken number"); Check(drawn,"oak screen: open and hung are drawn, locked and passed over never"); Check(flowers,"oak screen: a touch on a flower finds that flower"); }
 { // on the map: beside every barn, in its picture, under the moon's way
  bool fits=true,moon=true; string where=""; foreach(var (floors,grow) in new[]{(2,0f),(3,0f),(3,.5f),(4,.5f),(4,1f),(5,1f)}){ float eaves=BarnWidth.NarrowRoof+2*grow, topY=3f+1.6f*floors, high=topY+2.8f+3.3f+.45f, half=high/2f*16f/9f, trunk=OakStage.TrunkX(0,eaves), full=trunk-240f*OakStage.Pixel, right=trunk+240f*OakStage.Pixel;
   fits&=full>-half&&right<-eaves/2; where+=$" {floors}:{full+half:0.0}"; float tall=(360f)*OakStage.Pixel-.12f; moon&=tall<topY+2.8f+3.3f-1.35f-1.1f-.85f*1.3f;
   fits&=OakStage.TreeX+(-eaves/2f-trunk)/OakStage.Pixel<OakStage.Width+40f&&OakStage.TreeX+(-eaves/2f-trunk)/OakStage.Pixel>OakStage.Width-10f; }
  Check(fits,"oak screen: the fullest oak stands between the picture's edge and the eaves on every barn, and the barn is out of the oak's own picture; room at the left:"+where); Check(moon,"oak screen: the moon's way is over it");
  var f=OakStage.Frame(-7f,-.12f,16f/9f,0f); Check(Math.Abs(f.Size-OakStage.Height/2f*OakStage.Pixel)<1e-3f&&Math.Abs((-7f-f.X)/(f.Size*16f/9f)*.5f+.5f-OakStage.TreeX/OakStage.Width)<1e-3f,"oak screen: the camera's frame puts the trunk where the picture has it"); Check(OakStage.Frame(0,0,1f,0).Size>f.Size*1.7f,"oak screen: a narrower picture steps back until all of it fits"); }
 { // by hand
  var o=new Oak(3); o.Run(1); o.Drag(o.Top(),o.At("windup")); bool hung=J(o.Hung)=="windup"&&o.Right(); o.Run(1); hung&=o.Play.Lying==2&&o.Play.Shape.Find("goggles").There.At<.1f&&o.Play.Shape.Find("bag").There.At>.9f;
  Check(hung,"oak screen: an apple dragged to a flower hangs, the other half goes, the next choices come out");
  o.Tap("wind"); bool looked=o.Play.Selected?.Id=="wind"&&o.Hung.Count==1; o.Run(.5f); o.Tap("wind"); o.Run(1.5f); Check(looked&&J(o.Hung)=="windup wind"&&o.Play.Lying==0&&o.Play.Selected==null,"oak screen: a touch looks, a second one hangs");
  int c=o.Changes; o.Tap("peg2"); o.Run(.5f); o.Tap("peg2"); bool no=o.Changes==c&&o.Play.No?.Id=="peg2"&&o.Play.NoFor<.1f; o.Run(.4f); o.Draw(); no&=o.Page.All.Count(p=>p.p==OakPiece.Ring)==3&&o.Page.Says.Contains("TAKE BACK 3 APPLES FIRST"); Check(no,"oak screen: without enough apples nothing changes, and the empty places say so");
  Check(!o.Tap(700,40)&&o.Play.Selected==null&&o.Tap(700,40)&&!o.Tap(OakStage.TreeX,OakStage.GroundY-20),"oak screen: a touch outside puts away what is looked at, then leaves; the tree itself never leaves");
  var (x,y)=o.At("windup"); o.Drag((x,y),(x+4,y+30)); bool stays=o.Hung.Count==2; o.Run(1); o.Drag(o.At("windup"),(x,y+75)); stays&=J(o.Hung)=="wind"; o.Run(2); Check(stays&&o.Right()&&o.Play.Lying==1,"oak screen: pulled a little it stays, pulled off it comes back");
  o=new Oak(15,"windup onemore bag peg2 peg3"); o.Run(1); o.Play.Press(o.At("bag").x,o.At("bag").y); o.Play.Move(o.At("bag").x,o.At("bag").y+70,8); Check(J(o.Play.Shape.Pulling.Select(n=>n.Id))=="bag peg2 peg3"&&o.Play.PullFar,"oak screen: what would come back with it shakes first"); o.Play.Release(0,0); o.Run(3); Check(o.Play.Lying==10&&o.Right(),"oak screen: and all of it comes back"); }
 { // turned round at any moment, by a hand that never waits
  var r=new Random(164); var o=new Oak(15); bool right=true,whole=true; float closest=999; for(int i=0;i<900;i++){ var n=o.Play.Shape.Nodes[r.Next(10)]; if(r.Next(2)==0) o.Play.Hang(n.Id); else o.Play.TakeBack(n.Id); if(i%150==149){ o.Hung.Clear(); o.Apples=r.Next(16); o.Changed(); o.Apples=15; o.Changed(); o.Play.Land(k=>(500,-50)); } o.Run((float)r.NextDouble()*.25f); right&=o.Right(); closest=Math.Min(closest,o.Nearest()); o.Draw(); whole&=!o.Page.Bad&&o.Page.Top>-30&&!o.Page.Wall; }
  foreach(var id in o.Hung.ToList()) o.Play.TakeBack(id); o.Run(8); Check(right&&whole,"oak screen: 900 changes in mid-air: no apple is lost, nothing breaks"); Check(closest>OakShape.Apart*.6f,$"oak screen: nor do two flowers run into each other on the way (nearest {closest:0} units)");
  Check(o.Play.Lying==15&&Math.Abs(o.Play.Shape.Limbs[0].X)<2f&&o.Play.Shape.Nodes.Count(n=>n.There.At>.5f)==2&&o.Play.Shape.Limbs[1].Open.At<.02f,$"oak screen: everything back: the sapling again, with its first choice"); }
 { // the apples that were just won
  var o=new Oak(1,"",1); o.Play.Zoom=0; o.Run(.5f); o.Draw(); bool mound=!o.Play.Shape.Stands&&o.Page.All.Any(p=>p.p==OakPiece.Mound)&&!o.Page.All.Any(p=>p.p==OakPiece.Basket||p.p==OakPiece.Flower_aim); o.Play.Land(i=>(500,-100)); o.Run(1.5f); bool up=o.Play.Shape.Stands; o.Run(2.5f); Check(mound&&up&&o.Play.Lying==1&&o.Play.Waiting==0,"oak screen: before the first apple there's only a mound; it plants the oak, then lies in the basket");
  o=new Oak(0); o.Run(.5f); o.Draw(); Check(!o.Play.Shape.Stands&&o.Page.N==2&&o.Play.OnTree(OakStage.TreeX,OakStage.GroundY-10)&&!o.Play.OnTree(OakStage.TreeX,OakStage.GroundY-120),$"oak screen: no night won: the mound, and only it can be touched ({o.Page.N} pieces: {string.Join(" ",o.Page.All.Select(q=>q.p))} {string.Join(",",o.Page.Says)})");
  o=new Oak(7,"windup wind",1); o.Run(.2f); Check(o.Play.Lying==3&&o.Play.Waiting==1&&o.Play.Shape.Stands,"oak screen: a new apple waits in the sky, the others are where they were"); o.Play.Land(i=>(300,-200)); o.Run(.1f); o.Play.Hang("peg2"); o.Run(3); Check(o.Right()&&o.Play.Lying==1,"oak screen: it can be spent while it's still falling");
  o.Play.Enter(o.Plan,o.Hung,7,0); Check(o.Play.Lying==1&&o.Play.Shape.Find("peg2").Landed==3,"oak screen: back from the barn everything hangs at once");
  o=new Oak(22,"",0); o.Run(.3f); o.Draw(); Check(o.Play.Lying==22&&!o.Page.Bad,"oak screen: more apples than fifteen still lie in the basket"); }
 { // the save's part of it
  var plan=new CampaignPlan(new[]{"night_1","night_2","night_3"}); var p=new PlayerProfile(); p.Dawns["night_1"]=2; p.Dawns["night_2"]=1; var tree=new OakTree(TheOak(),()=>p,()=>plan,()=>true); bool seen=tree.ApplesNew==2&&tree.SeeApples()&&tree.ApplesNew==0&&!tree.SeeApples(); p.Dawns["night_3"]=1; seen&=tree.ApplesNew==1; var ok=ProfileJson.Read(ProfileJson.Write(p),out var back,out _)==ProfileReadResult.Ok&&back.SeenApples==2;
  Check(seen&&ok&&!ProfileJson.Write(new PlayerProfile()).Contains("seenApples"),"oak screen: an apple comes down once, and the save remembers"); Check(ProfileJson.Read("{\"version\":1,\"seenApples\":\"many\"}",out var odd,out _)==ProfileReadResult.Ok&&odd.SeenApples==0,"oak screen: a broken count of seen apples never costs the save"); }
 { // the demos: before and after, for each of the ten
  var d=new OakDemo(); int Fell(string id,bool with){ d.Start(id,with); while(!d.Over) d.Step(1/60f); return d.Fell; }
  foreach(var n in OakTable.Nodes){ int before=Fell(n.Id,false),after=Fell(n.Id,true); bool more=n.Id=="goggles"?after>=1&&before==0:after>before; Check(OakDemo.Has(n.Id)&&more&&Enum.IsDefined(typeof(OakPiece),"Icon_"+n.Id),$"oak demo: {n.Title}: {before} fall without it, {after} with it"); Check(Fell(n.Id,true)==after&&Fell(n.Id,false)==before,$"oak demo: {n.Title} plays the same every time"); }
  var o=new Oak(15); o.Run(.6f); o.Tap("windup"); o.Run(.6f); o.Draw(); bool one=o.Page.Says.Contains("WIND-UP")&&o.Page.Says.Contains("HANG IT")&&o.Page.All.Count(p=>p.p==OakPiece.Wall)==1&&!o.Play.With; o.Run(2.4f); one&=o.Play.With; o.Tap(OakStage.DemoX,OakStage.DemoBottom-50); one&=!o.Play.With&&o.Play.Selected!=null; Check(one,"oak screen: a flower's demo goes from without to with by itself, and a touch on it turns it over"); }
 { // a frame makes nothing new
  var o=new Oak(9,"windup wind"); o.Tap("onemore"); var quiet=new Quiet(); var pic=new OakPicture(o.Play,new OakBrush{Paint=quiet},new OakWords()); for(int i=0;i<1200;i++){ o.Play.Step(1/60f); pic.Step(1/60f); pic.Draw(1); } long was=GC.GetAllocatedBytesForCurrentThread(); for(int i=0;i<600;i++){ o.Play.Step(1/60f); pic.Step(1/60f); pic.Draw(1); } long made=(GC.GetAllocatedBytesForCurrentThread()-was)/600; Check(made<40,$"oak screen: a frame with a demo makes {made} bytes"); }
 { float a=0; for(int i=0;i<OakSheet.Count;i++){ var (x,y,w,h)=OakSheet.RectOf((OakPiece)i); if(x<0||y<0||x+w>OakSheet.Wide||y+h>OakSheet.High) a=-9999; for(int j=0;j<i;j++){ var q=OakSheet.RectOf((OakPiece)j); if(x<q.x+q.wide+6&&q.x<x+w+6&&y<q.y+q.high+6&&q.y<y+h+6) a=-9999; } } Check(a==0&&OakSheet.Count==Enum.GetValues(typeof(OakPiece)).Length,"oak sheet: every piece has its own place, with a gap"); }
}
sealed class Quiet:IOakPaint{ public void Piece(OakPiece p,float x,float y,float w,float h,float t,OakTint c){} public void Words(string s,float x,float y,float z,OakTint t){} public float WidthOf(string s,float z)=>s.Length*z*.56f; public void OnWall(bool on){} }
}
