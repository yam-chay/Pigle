using System;
using System.Collections.Generic;
using System.Linq;
using Piglings.EditorTools;
using Piglings.Meta; using Piglings.Presentation; using Piglings.Simulation;

// The wolf's tree's screen (#164): the hand and the tyre, the places, the picture, the demos. The rules themselves are in WolfTreeChecks.
partial class P{
sealed class WolfPage:IWolfPaint{ public readonly List<(string p,float x,float y,float w,float h,float t,OakTint c)> All=new(); public readonly List<(string s,float x,float y,float z)> Texts=new(); public bool Bad;
 void Add(string p,float x,float y,float w,float h,float t,OakTint c){ All.Add((p,x,y,w,h,t,c)); Bad|=!float.IsFinite(x+y+w+h+t+c.A); }
 public void Piece(TowerPiece p,float x,float y,float w,float h,float t,OakTint c)=>Add("w"+(int)p,x,y,w,h,t,c); public void Piece(OakPiece p,float x,float y,float w,float h,float t,OakTint c)=>Add("o"+(int)p,x,y,w,h,t,c);
 public void Words(string s,float x,float y,float z,OakTint c){ Texts.Add((s,x,y,z)); Bad|=!float.IsFinite(x+y+z); All.Add((s,x,y,z,-1,0,c)); } public float WidthOf(string s,float z)=>s.Length*z*.56f; public void OnWall(bool on)=>All.Add(("mask",0,0,on?1:0,0,0,OakTint.White)); }
sealed class WolfHand{ public string Night="night_10",Lead=KPlain; public int Index=9; public bool Can=true; public readonly PlayerProfile Save=new PlayerProfile(); public readonly WolfTree Tree; public readonly WolfPlay Play; public readonly List<WolfTreeBeat> Beats=new(); public readonly WolfPicture Pic; public readonly WolfPage Page=new WolfPage();
 public WolfHand(int places=1,int index=9,string night="night_10",string lead=KPlain){ Index=index; Night=night; Lead=lead; Tree=new WolfTree(TheWolfTree(places),()=>Save,()=>new WolfTonight(Night,Index,Lead),()=>Can); Play=new WolfPlay(Tree); Tree.Changed+=Play.Follow; Play.Beat+=Beats.Add; Play.Enter(); Play.Zoom=1; Pic=new WolfPicture(Play,Page,new WolfWords()); Run(.2f); }
 public void Run(float s){ for(float t=0;t<s;t+=1/60f){ Play.Step(1/60f); Pic.Step(1/60f); } } public void Draw(){ Page.All.Clear(); Page.Texts.Clear(); Pic.Draw(1); } public bool Says(string s){ Draw(); return Page.Texts.Any(t=>t.s==s); }
 public WolfSeat Seat(string id)=>Play.Seats.First(s=>s.Kind.Id==id); public (float x,float y) At(string id){ Play.Spot(Seat(id),out float x,out float y); return (x,y); } public (float x,float y) Tyre(int i){ Play.TyreAt(i,out float x,out float y); return (x,y); }
 public bool Tap((float x,float y) p){ Play.Press(p.x,p.y); return Play.Release(p.x,p.y); } public void Take((float x,float y) a,(float x,float y) b){ Play.Press(a.x,a.y); for(int i=1;i<=10;i++){ Play.Move(a.x+(b.x-a.x)*i/10,a.y+(b.y-a.y)*i/10,0); Run(1/60f); } } public void Drag((float x,float y) a,(float x,float y) b){ Take(a,b); Play.Release(b.x,b.y); } }

static void WolfScreenChecks(){
 { // places
  var h=new WolfHand(2); bool right=h.Play.Seats.Count==5&&h.Play.Seats.All(s=>WolfStage.Spots[s.Spot].Place==s.Kind.Place); float near=999,low=0,left=999,rightmost=0,top=999; var all=WolfStage.Spots.Take(8).ToArray(); foreach(var a in all) foreach(var b in all) if(a.X!=b.X||a.Y!=b.Y) near=Math.Min(near,OakStage.Far(a.X-b.X,a.Y-b.Y)*WolfStage.Size);
  foreach(var a in all){ left=Math.Min(left,WolfStage.TreeX+a.X*WolfStage.Size-34); rightmost=Math.Max(rightmost,WolfStage.TreeX+a.X*WolfStage.Size+34); top=Math.Min(top,OakStage.GroundY+a.Y*WolfStage.Size-34); low=Math.Max(low,a.Y); }
  Check(right&&near>60&&left>8&&rightmost<WolfStage.DemoX-WolfStage.DemoWide/2-20&&top>8,$"wolf's tree screen: every kind has a place of his own on the tower, inside the picture and off the words (nearest {near:0}, left {left:0}, right {rightmost:0}, top {top:0})");
  foreach(var s in h.Play.Seats) for(int i=0;i<2;i++){ WolfPlay.HomeOf(s,out float x,out float y); var t=h.Tyre(i); near=Math.Min(near,OakStage.Far(x-t.x,y-t.y)); } Check(near>50,$"wolf's tree screen: no tyre hangs on anybody ({near:0} units)");
  var f=WolfStage.Frame(7f,-.12f,16f/9f,0f); Check(Math.Abs((7f-f.X)/(f.Size*16f/9f)*.5f+.5f-WolfStage.TreeX/OakStage.Width)<1e-3f&&Math.Abs(WolfStage.TrunkX(0,5)+OakStage.TrunkX(0,5))<1e-4f,"wolf's tree screen: it stands as far from the barn as the oak, and the camera puts it where the picture has it"); }
 { // the tyre by hand
  var h=new WolfHand(); Check(h.Play.Tyres==1&&h.Says("DRAG ONE INTO THE TYRE"),"wolf's tree screen: an invite night has one tyre, and says what to do");
  h.Take(h.At(KSprings),h.Tyre(0)); bool held=h.Play.Held==h.Seat(KSprings)&&h.Play.HotTyre==0&&h.Says("LET GO"); var t=h.Tyre(0); h.Play.Release(t.x,t.y); Check(held&&J(h.Tree.Invited)==KSprings&&h.Seat(KSprings).Tyre==0&&h.Beats.Last()==WolfTreeBeat.Invited,"wolf's tree screen: dragged into the tyre he is tonight's guest");
  h.Run(1); h.Drag(h.At(KDodger),h.Tyre(0)); Check(J(h.Tree.Invited)==KDodger&&h.Seat(KSprings).Tyre<0,"wolf's tree screen: on a full tyre he takes the place, the other goes home");
  h.Run(1); h.Take(h.At(KDodger),(60,60)); bool says=h.Says("LET GO TO SEND HIM HOME"); h.Play.Release(60,60); Check(says&&h.Tree.Invited.Count==0&&h.Seat(KDodger).Tyre<0&&h.Beats.Last()==WolfTreeBeat.SentHome,"wolf's tree screen: dragged out he goes home");
  h.Run(1); int beats=h.Beats.Count; h.Drag(h.At(KSprings),(60,60)); Check(h.Tree.Invited.Count==0&&h.Beats.Count==beats+1,"wolf's tree screen: let go anywhere else nothing changes"); h.Run(1);
  h.Drag(h.At(KPlain),h.Tyre(0)); bool lead=h.Tree.Invited.Count==0&&h.Beats.Last()==WolfTreeBeat.Refused; h.Drag(h.At(KPlungers),h.Tyre(0)); Check(lead&&h.Tree.Invited.Count==0&&h.Play.Held==null,"wolf's tree screen: the leader and one who wasn't met only shake");
  h.Take(h.At(KSprings),h.Tyre(0)); h.Play.LetGo(); Check(h.Play.Held==null&&h.Tree.Invited.Count==0,"wolf's tree screen: a window opens while he is held: he goes back"); }
 { var h=new WolfHand(2); h.Drag(h.At(KSprings),h.Tyre(1)); h.Run(1); h.Drag(h.At(KDodger),h.Tyre(1)); h.Run(1); Check(h.Play.Tyres==2&&J(h.Tree.Invited)==KSprings+" "+KDodger||h.Tree.Invited.Count==2,"wolf's tree screen: two places hang two tyres"); }
 { // no invitation tonight
  var h=new WolfHand(1,8,"night_9",KDodger); h.Drag(h.At(KSprings),(290,200)); bool none=h.Play.Tyres==0&&h.Play.Held==null&&h.Says("TOUCH A WOLFBOT")&&!h.Page.All.Any(p=>p.p=="w"+(int)TowerPiece.Tyre); h.Tap(h.At(KSprings)); h.Run(.5f); Check(none&&h.Says("NO GUESTS TONIGHT"),"wolf's tree screen: another night has no tyre");
  h.Play.Back(); h.Night="night_10"; h.Index=9; h.Lead=KPlain; h.Play.Follow(); Check(h.Play.Tyres==1&&h.Seat(KPlain).Leads&&!h.Seat(KDodger).Leads,"wolf's tree screen: the moon goes to another night and it follows"); }
 { // looking
  var h=new WolfHand(); h.Tap(h.At(KSprings)); h.Run(.5f); bool one=h.Play.Selected?.Kind.Id==KSprings&&h.Says("SPRINGS")&&h.Says("KNOCK HIM OFF")&&h.Says("INVITE HIM"); h.Run(3); one&=h.Says("LET HIM CLIMB"); Check(one,"wolf's tree screen: a touch shows what he gives, then what he does");
  h.Tap((WolfStage.LampX,WolfPlay.LampY(2))); bool no=h.Play.Level==1; WolfTree.SetFalls(h.Save,KSprings,150); h.Tap((WolfStage.LampX,WolfPlay.LampY(2))); Check(no&&h.Play.Level==2,"wolf's tree screen: only a level he has reached can be looked at");
  h.Tap((WolfStage.DemoX,h.Play.ActY)); Check(J(h.Tree.Invited)==KSprings&&h.Play.Selected==null,"wolf's tree screen: the words invite him too"); h.Run(1); h.Tap(h.At(KSprings)); h.Run(.5f); bool home=h.Says("SEND HIM HOME"); h.Tap(h.At(KSprings)); Check(home&&h.Tree.Invited.Count==0,"wolf's tree screen: and so does the second touch, home again");
  h.Run(1); h.Tap(h.At(KPlain)); h.Run(.5f); Check(h.Says("HE LEADS TONIGHT")&&!h.Tap((860,460))&&h.Play.Selected==null&&h.Tap((860,460))&&!h.Tap(h.At(KPlungers))&&h.Play.Selected==null,"wolf's tree screen: a touch outside puts him away, then leaves; one who wasn't met can't be looked at"); }
 { // the picture, on every night of the campaign
  bool bad=false; int most=0; for(int n=0;n<15;n++) foreach(int places in new[]{1,2}){ var h=new WolfHand(places,n,"night_"+(n+1),FirstLeads.Last(l=>l.Value<=n).Key); foreach(var s in h.Play.Seats){ h.Tap(h.At(s.Kind.Id)); for(int i=0;i<14;i++){ h.Run(.5f); h.Draw(); bad|=h.Page.Bad; most=Math.Max(most,h.Page.All.Count); } h.Play.Back(); h.Run(.5f); } }
  Check(!bad&&most<200,$"wolf's tree screen: at most {most} pieces, no broken number"); bool looks=WolfTreeTable.Kinds.All(k=>Enum.TryParse("Bot_"+k.Id.Replace("wolfbot_",""),out TowerPiece b)&&(b+1).ToString().StartsWith("Lead_")&&(b+2).ToString().StartsWith("Rim_")); Check(looks&&TowerPiece.Arm_low_left+3==TowerPiece.Arm_high_left,"wolf's tree screen: every kind has his own drawing"); }
 { // the demos
  string said=""; bool more=true; foreach(var k in WolfTreeTable.Kinds){ var d=new WolfDemo(); var fell=new int[4]; var high=new float[4]; for(int l=1;l<=3;l++){ d.Start(k.Id,l,false); while(!d.Over) d.Step(1/60f); fell[l]=d.Fell; d.Start(k.Id,l,true); for(int i=0;i<120;i++) d.Step(1/60f); high[l]=d.HisY; }
   said+=$" {k.Title} {fell[1]}/{fell[2]}/{fell[3]} up {high[1]:0}/{high[2]:0}/{high[3]:0};"; more&=fell[1]>=2&&(k.Id==KPlungers||(fell[2]>fell[1]||fell[3]>fell[1])&&fell[3]>=fell[2])&&high[2]<=high[1]+.5f&&high[3]<=high[2]+.5f; }
  Check(more,"wolf's tree demos: a higher level gives more, and climbs higher:"+said); }
 { bool fits=true; for(int i=0;i<WolfTreeSheet.Count;i++){ var (x,y,w,q)=WolfTreeSheet.RectOf((TowerPiece)i); fits&=x>=0&&y>=0&&x+w<=WolfTreeSheet.Wide&&y+q<=WolfTreeSheet.High; } Check(fits&&WolfTreeSheet.Count==Enum.GetValues(typeof(TowerPiece)).Length,"wolf's tree sheet: every piece is in it"); }
 var shot=Environment.GetEnvironmentVariable("WOLF_SHOTS"); if(shot!=null){ var h=new WolfHand(); void Shot(string n){ h.Draw(); System.IO.File.WriteAllLines(shot+"/"+n+".txt",h.Page.All.Select(p=>FormattableString.Invariant($"{p.p}|{p.x}|{p.y}|{p.w}|{p.h}|{p.t}|{p.c.R}|{p.c.G}|{p.c.B}|{p.c.A}"))); }
  h.Run(1); Shot("1"); h.Tap(h.At(KSprings)); h.Run(1.1f); Shot("2"); h.Tap(h.At(KSprings)); h.Run(1); h.Take(h.At(KDodger),(330,300)); Shot("3"); }
}
}
