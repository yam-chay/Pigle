using System;
using System.Collections.Generic;
using System.Linq;
using Piglings.Definitions; using Piglings.Meta; using Piglings.Simulation;

// #125: the peg drum (who hangs where, how it rolls and settles, the shelf by hand) and the moon (its stops, its tower).
partial class P{
static void DrumAndMoonChecks(){
 const PegFamily S=PegFamily.Score, M=PegFamily.Manipulation, E=PegFamily.Environmental;
 const float W=0.97f, R=0.323f, Max=0.118f; const int H=6;   // PegDrumDefinition's defaults
 float Turn(float a){ a=DrumLayout.Wrap(a); return a>180f?a-360f:a; }

 // --- The layout ---
 { var real=DrumLayout.For(new[]{S|M,E,M,M},W,R,Max,H);   // Bouncy, Bomb, Splitter, Gravity
   Check(real.Groups.SequenceEqual(new[]{S,M,E}) && real.Sector==120f && Enumerable.Range(0,3).All(real.HasPegs),"drum, the four real pegs: a side per family, and none of them bare (the gold peg is the Score side)");
   Check(real.PegSize==Max && real.Spots[0].Group==0 && real.Spots[0].X==0f && real.Spots[1].Group==2 && real.Spots[2].Group==1 && real.Spots[2].X<real.Spots[3].X && Near(real.Spots[2].X,-real.Spots[3].X),
         "few pegs hang in the middle of their side");
   var one=DrumLayout.For(new[]{S|M},W,R,Max,H);
   Check(one.HasPegs(0) && !one.HasPegs(1) && !one.HasPegs(2) && one.GroupAt(0f)==0 && one.GroupAt(-61f)==2 && one.GroupAt(61f)==1,"one peg: one side has it, the other two are only wood");
   Check(!Enumerable.Range(0,3).Any(DrumLayout.For(new PegFamily[0],W,R,Max,H).HasPegs),"no pegs: bare wood, no crash");
   var odd=DrumLayout.For(new[]{S,PegFamily.None,S|M|E},W,R,Max,H);
   Check(odd.Spots.Select(x=>x.Group).Distinct().Count()==3,"a peg without a family, and one with all three, hang where there's room"); }
 { var all=new[]{S,S|M,M,M|E,E,E|S,PegFamily.None}; bool own=true, apart=true, inside=true, holes=true; float small=1f;
   var rnd=new Random(125);
   for(int n=1;n<=24;n++) for(int go=0;go<40;go++){
     var f=Enumerable.Range(0,n).Select(_=>all[go<5?0:rnd.Next(all.Length)]).ToArray(); var l=DrumLayout.For(f,W,R,Max,H);
     small=Math.Min(small,l.PegSize);
     for(int i=0;i<n;i++){ var a=l.Spots[i];
       if((f[i]!=PegFamily.None&&(l.Groups[a.Group]&f[i])==0)||l.GroupAt(a.Angle)!=a.Group||!l.HasPegs(a.Group)) own=false;
       if(Math.Abs(a.X)+l.PegSize/2f>W/2f+1e-4f) inside=false;
       int row=(int)Math.Round(DrumLayout.Wrap(a.Angle)/DrumLayout.RowStep)%DrumLayout.Rows, inRow=l.HolesIn(row);
       if(!Enumerable.Range(0,inRow).Any(k=>Math.Abs((k-(inRow-1)/2f)*l.Step-a.X)<1e-4f)) holes=false;
       for(int j=0;j<i;j++){ var b=l.Spots[j]; if(a.Group!=b.Group) continue;
         // On one side, seen from the front: two pegs never touch.
         double ya=R*Math.Sin((a.Angle-l.AngleOf(a.Group))*Math.PI/180), yb=R*Math.Sin((b.Angle-l.AngleOf(a.Group))*Math.PI/180);
         if(Math.Sqrt((a.X-b.X)*(a.X-b.X)+(ya-yb)*(ya-yb))<l.PegSize*0.99) apart=false; } } }
   Check(own,"1 to 24 pegs, any families: every peg hangs on the side of a family it has");
   Check(inside && apart,"…no two pegs of a side touch, and none hangs off the drum's end");
   Check(holes,"…and each hangs in a hole, never between two");
   Check(small>=0.07f,$"…the smallest a peg ever gets is {small:0.###} of a unit"); }

 // --- The roll ---
 { var l=DrumLayout.For(new[]{S|M,E,M,M},W,R,Max,H); var r=new DrumRoll(); r.Set(l,0.4f); r.Show(0);
   int Settle(){ int lands=0; for(int i=0;i<60;i++) if(r.Step(1f/60f)) lands++; return lands; }
   Check(r.Front==0 && r.Angle==0f && Settle()==0,"drum: shown on a side, it stays there");
   r.Grab(); r.DragTo(37f); r.Step(1f/60f);
   Check(r.Angle==37f,"drum: it follows the hand one to one");
   for(int i=0;i<30;i++) r.Step(1f/60f); r.LetGo(); Check(Settle()==1 && Near(r.Angle,0f),"drum: let go near its side, it rolls back, and lands once");
   r.Grab(); for(int i=1;i<=10;i++){ r.DragTo(-i*8f); r.Step(1f/60f); } r.LetGo(); Settle();
   Check(Near(r.Angle,-120f) && r.Front==1,"drum: pulled past halfway, the next side comes to the front");
   r.Show(0); r.Grab(); for(int i=1;i<=3;i++){ r.DragTo(-i*12f); r.Step(1f/60f); } r.LetGo(); Settle();
   Check(r.Front==1 && Near(r.Angle,-120f),"drum: a quick flick is one side, never two");
   r.RollTo(0); Settle(); r.RollBy(-1); Settle(); Check(r.Front==2 && Near(r.Angle,120f),"drum: the side before the first is the last, the short way round");
   bool smooth=true; r.RollTo(1); float last=r.Angle; for(int i=0;i<60;i++){ r.Step(1f/60f); if(Math.Abs(r.Angle-last)>9f) smooth=false; last=r.Angle; }
   Check(smooth && r.Front==1 && Math.Abs(r.Speed)<0.5f,"drum: no jump on the way, and it ends still");
   var two=new DrumRoll(); two.Set(DrumLayout.For(new[]{S,M},W,R,Max,H),0.4f); two.Show(0); two.Grab(); two.DragTo(130f); for(int i=0;i<30;i++) two.Step(1f/60f); two.LetGo(); for(int i=0;i<60;i++) two.Step(1f/60f);
   Check(two.Front>=0 && (Near(Turn(two.Angle),0f)||Near(Turn(two.Angle),-120f)),"drum with two sides in use: it never stops on the bare third");
   var none=new DrumRoll(); none.Set(DrumLayout.For(new PegFamily[0],W,R,Max,H),0.4f); none.Grab(); none.DragTo(50f); none.LetGo(); none.RollBy(1); none.Step(0.1f); Check(none.Front==-1,"drum without pegs: rolls, never crashes"); }

 // --- The shelf by hand (ShelfPick.Put) ---
 { string T(IReadOnlyList<string> x)=>string.Join(",",x); var own=new[]{"bouncy","bomb","splitter","gravity"}; var shelf=new[]{"bouncy","bomb","splitter"};
   var put=ShelfPick.Put(shelf,own,"gravity","bomb",3);
   Check(put.Kind==ShelfPickKind.PutIn && put.Peg=="gravity" && T(put.Shelf)=="bouncy,gravity,splitter" && T(shelf)=="bouncy,bomb,splitter","a peg put on a taken place: it's in and the other is out, in one move, the shelf as full as before");
   Check(ShelfPick.Put(shelf,own,"gravity",null,3).Kind==ShelfPickKind.Full && ShelfPick.Put(new[]{"bouncy","bomb"},own,"gravity",null,3).Kind==ShelfPickKind.PutIn,"an empty place takes a peg; a full shelf needs to know which one goes");
   Check(!ShelfPick.Put(shelf,own,"bomb","bouncy",3).Changed && !ShelfPick.Put(shelf,new[]{"bouncy"},"gravity","bomb",3).Changed,"a peg already on the shelf, or not owned: nothing changes");
   Check(ShelfPick.Put(new[]{"bouncy"},own,"gravity","bouncy",1).Changed,"one place only: the drum can still exchange it (the click couldn't)");
   var p=new ShelfPlaces(); p.Follow(shelf,3); Check(p.At(0)=="bouncy" && p.At(2)=="splitter" && p.PlaceOf("gravity")==-1,"places: the saved shelf, in its order");
   p.Put("gravity",1); p.Follow(put.Shelf,3); Check(p.At(1)=="gravity" && p.At(0)=="bouncy" && p.At(2)=="splitter","places: a peg stays where the hand put it, and the save agrees");
   p.Swap(0,2); p.Follow(put.Shelf,3); Check(p.At(0)=="splitter" && p.At(2)=="bouncy","places: two that traded stay traded");
   Check(p.FirstEmpty==-1,"places: a full shelf has no empty place"); p.Follow(new[]{"splitter","bouncy"},3); Check(p.At(1)==null && p.FirstEmpty==1 && p.At(0)=="splitter" && p.At(2)=="bouncy","places: a peg taken off leaves its place empty, the others stay where they are"); p.Follow(put.Shelf,3);
   p.Follow(new[]{"bouncy","bomb"},3); Check(p.At(2)=="bouncy" && p.At(0)=="bomb" && p.At(1)==null,"places: a type that left leaves its place, a new one takes the first empty one"); }

 { string T(IReadOnlyList<string> x)=>string.Join(",",x); var own=new[]{"bouncy","bomb","splitter"}; var shelf=new[]{"bouncy","bomb","splitter"};
   var p=new ShelfPlaces(); p.Follow(shelf,3); p.Swap(0,2); var moved=ShelfPick.Arrange(shelf,p.InOrder());
   Check(moved.Kind==ShelfPickKind.Arranged && moved.Changed && T(moved.Shelf)=="splitter,bomb,bouncy","two pegs that traded places: the new order is a change to save");
   var bus=new Piglings.Events.EventBus(); var prog=new Progression(bus,null); prog.SetShelf(moved.Shelf); var plan=new CampaignPlan(new[]{"n1"},new string[]{null},own);
   ProfileJson.Read(ProfileJson.Write(prog.Profile),out var back,out _); var again=new ShelfPlaces(); again.Follow(plan.ShelfFor(back,3),3);
   Check(again.At(0)=="splitter" && again.At(2)=="bouncy","…and after a reload they still stand that way"); prog.Dispose();
   Check(!ShelfPick.Arrange(shelf,shelf).Changed && !ShelfPick.Arrange(shelf,new[]{"bomb","splitter"}).Changed && !ShelfPick.Arrange(shelf,new[]{"bomb","bomb","splitter"}).Changed && !ShelfPick.Arrange(shelf,new[]{"bomb","splitter","gravity"}).Changed,"the same order, or other types: nothing to save");
   p.Follow(new[]{"bouncy","bomb"},3); Check(T(p.InOrder())=="bomb,bouncy","an empty place isn't saved, the order around it is"); }

 // --- The hint: something rattles by itself until the player has moved something ---
 { var h=new HintClock(); int n=0; for(float t=0;t<10f;t+=0.02f) if(h.Due(t,4f)) n++; Check(n==3,"hint: after 1.2 s, then every 4 s");
   for(float t=10f;t<20f;t+=0.02f) if(h.Due(t,4f)) n++; Check(n>=5,"hint: it goes on as long as nothing was moved (a stray tap tells it nothing)");
   h.Finish(); Check(!h.Due(100f,4f) && h.Done && !new HintClock().Due(50f,0f),"hint: moved once, never again; 0 = off"); }

 // --- The moon ---
 { var floors=new[]{2,3,4,3,5}; var m=new MoonPath(floors,new[]{true,true,true,false,false});
   Check(m.At(0f)==(-1f,1f) && m.At(2f)==(0f,0f) && m.At(4f)==(1f,1f),"moon: night 1 at the left end, the last at the right, the middle highest");
   bool back=true; for(float x=0f;x<=4f;x+=0.13f) if(!Near(m.PositionAt(m.At(x).across),x)) back=false; Check(back,"moon: the place under the hand is the place it came from");
   Check(m.Hold(1.3f,out var s0)==1.3f && s0==0f && m.Hold(-2f,out _)==0f,"moon: follows the hand, not before night 1");
   float far=m.Hold(4f,out var s1); Check(far>2f && far<=2.45f && s1==2f && m.Nearest(far)==2,"moon: past the last open night it only gives a little, and settles back on it");
   Check(new MoonPath(floors,new[]{true,true,true,true,true}).Hold(9f,out var s2)==4f && s2==0f,"moon: all open, the end is the end (no lock to pull at)");
   Check(m.Nearest(1.4f)==1 && m.Nearest(1.6f)==2,"moon: let go between two nights, the nearer one");
   var holes=new MoonPath(floors,new[]{true,false,true,false,false}); Check(holes.Nearest(1.2f)==2 && holes.Nearest(0.8f)==0 && !holes.IsOpen(1) && !holes.IsOpen(7),"moon: it never settles on a locked night, wherever that night is");
   bool whole=true, smooth=true, within=true; float last=m.FloorsAt(0f); for(int i=0;i<5;i++) if(m.FloorsAt(i)!=floors[i]) whole=false;
   for(float x=0f;x<=4f;x+=0.01f){ float f=m.FloorsAt(x); if(Math.Abs(f-last)>0.04f) smooth=false; if(f<2f||f>5f) within=false; last=f; }
   Check(whole && smooth && within,"moon: every night has its own tower, and between two nights it never jumps");
   Check(m.MostFloors()==4 && new MoonPath(floors,new[]{true,false,false,false,true}).MostFloors()==5 && new MoonPath(new[]{2,6},new[]{true,false}).MostFloors()==4,"moon: the floors to have ready include the locked nights it passes and the little give past the last one");
   var single=new MoonPath(new[]{2},new[]{true}); Check(single.At(0f)==(0f,0f) && single.Hold(5f,out _)==0f && single.Nearest(3f)==0 && new MoonPath(new int[0],new bool[0]).Nearest(0f)==-1,"moon: one night, or none: nothing breaks"); }

 { var m=new MoonPath(new[]{2,3,4},new[]{true,true,true}); var r=new MoonRide(0.4f); r.Set(0f);
   r.Press(0.1f); Check(!r.Moving && !r.Release(m) && r.Position==0f && !r.Going,"moon: a click on it standing still moves nothing");
   r.GoTo(2); for(int i=0;i<20;i++) r.Step(1f/60f); float at=r.Position; r.Press(at+0.05f); bool still=true; for(int i=0;i<20;i++){ r.Step(1f/60f); if(r.Position!=at) still=false; }
   Check(at>0.2f && at<1.8f && still && r.Moving,"moon caught on its way: it stops in the hand, and the choice isn't made yet");
   r.DragTo(at+0.17f,m,out _); Check(Near(r.Position,at+0.12f),"…and goes on from there with the hand: no jump back");
   Check(r.Release(m) && r.Going && r.To==m.Nearest(at+0.12f),"…let go, it settles on the nearest night");
   for(int i=0;i<200 && !r.Step(1f/60f);i++){} Check(r.Position==r.To && !r.Moving,"…and arrives, once");
   r.Set(0f); r.GoTo(2); for(int i=0;i<15;i++) r.Step(1f/60f); r.Press(r.Position); Check(r.Release(m) && r.Going,"moon caught and let go without a move: it still settles, it never hangs between two nights"); }

 // --- The tower by hand: the same curves as the one that changes by itself (TowerChangeTimeline) ---
 { Check(TowerChangeTimeline.AwayAt(3f,2)==0f && TowerChangeTimeline.AwayAt(3f,3)==1f && TowerChangeTimeline.AwayAt(2.5f,2)==0.25f && TowerChangeTimeline.AwayAt(9f,0)==0f,"tower by hand: 3 floors = the third is in and the fourth is out, 2.5 = the third halfway");
   var line=new TowerChangeTimeline(6.2f,7.8f,0,1,0.45f,0.2f,0.4f,0.14f,0.16f); bool same=true;
   for(float t=0f;t<=1f;t+=0.05f) if(Math.Abs(line.InAt(line.SwapAt+t*0.4f,0)-TowerChangeTimeline.AwayAt(2f+t,2))>1e-3f) same=false;
   Check(same,"tower by hand: a floor comes in on the same curve as in the automatic change");
   Check(TowerChangeTimeline.LiftLeft(0f)==1f && TowerChangeTimeline.LiftLeft(1f)==0f && TowerChangeTimeline.LiftLeft(0.5f)==0.75f && Near(line.RoofY(line.LandStarts+0.08f),7.8f+0.45f*0.75f),"tower by hand: the roof falls the same way too"); }
}
}
