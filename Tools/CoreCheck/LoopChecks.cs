using System;
using System.Linq; using System.Collections.Generic;
using Piglings.Meta; using Piglings.Runtime;
using Piglings.Presentation; using Piglings.Simulation;

// The loop without buttons (#148).
partial class P{
static void LoopChecks(){
 const float dt=1f/60f;
 // --- Hold the moon ---
 { var h=new HoldFill(); int fired=0; float at=0f, was=0f; bool rises=true;
   for(int i=1;i<=180;i++){ if(h.Step(dt,true,2f,0.7f)){ fired++; at=i*dt; } rises&=h.Fill>=was; was=h.Fill; }
   Check(fired==1&&MathF.Abs(at-2f)<0.03f&&rises&&h.Fill==1f,$"hold: the moon fills in 2 seconds and starts the night once (at {at:0.00})");
   h.Step(1f,false,2f,0.7f); Check(h.Fill==1f&&!h.Step(5f,true,2f,0.7f),"hold: full stays full, a second hold can't start it again");
   h.Reset(); Check(h.Fill==0f&&h.Shown==0f,"hold: back in the barn it's empty again"); }
 { var h=new HoldFill(); bool fired=false; for(int i=0;i<114;i++) fired|=h.Step(dt,true,2f,0.7f);   // 1.9 s
   float high=h.Fill, biggest=0f, was=high; int frames=0; while(h.Fill>0f&&frames<600){ fired|=h.Step(dt,false,2f,0.7f); biggest=MathF.Max(biggest,was-h.Fill); was=h.Fill; frames++; }
   Check(!fired&&high>0.9f&&frames*dt>0.5f&&frames*dt<0.75f&&biggest<0.03f,$"hold: let go at 1.9 s it starts nothing and empties gently ({frames*dt:0.00} s)");
   for(int i=0;i<60;i++) fired|=h.Step(dt,true,2f,0.7f); for(int i=0;i<60;i++) fired|=h.Step(dt,false,2f,0.7f); for(int i=0;i<90;i++) fired|=h.Step(dt,true,2f,0.7f);
   Check(!fired,"hold: two short holds don't add up to one"); }
 { var h=new HoldFill(); h.Step(dt,true,2f,0.7f); h.Tease(); float top=0f; bool fired=false; for(int i=0;i<90;i++){ fired|=h.Step(dt,false,2f,0.7f); top=MathF.Max(top,h.Shown); }
   Check(!fired&&top>0.2f&&top<0.5f&&!h.Teasing&&h.Shown==0f,"hold: a tap starts nothing, it shows a little of the filling and is quiet again");
   h.Tease(); h.Step(dt,true,2f,0.7f); Check(!h.Teasing,"hold: holding it for real ends the hint"); }
 // --- The flow without buttons ---
 { var all=(FlowState[])Enum.GetValues(typeof(FlowState));
   Check(all.Where(FlowSteps.CanStartNight).SequenceEqual(new[]{FlowState.NightMap}),"flow: a night starts from the sky only");
   Check(FlowSteps.Forward(FlowState.BarnRoom)==ForwardStep.ToTheSky&&FlowSteps.Forward(FlowState.NightMap)==ForwardStep.HoldTheMoon,"flow: Enter pulls the cord in the barn and holds the moon in the sky");
   Check(all.Where(FlowSteps.CanGoToBarn).OrderBy(s=>s).SequenceEqual(new[]{FlowState.Tower,FlowState.PegPicker,FlowState.WeaponPicker,FlowState.NightMap,FlowState.Oak,FlowState.WolfTree}.OrderBy(s=>s)),"flow: Esc and the barn lead back from every close-up and from the sky");
   Check(all.All(s=>(FlowSteps.Arrow(s)==ArrowWhen.Always)==FlowSteps.IsCloseUp(s)),"arrow: it's always there in the close-ups, and only there");
   Check(FlowSteps.Arrow(FlowState.Night)==ArrowWhen.Never&&!FlowSteps.ArrowShows(ArrowWhen.Never,99f,5f)&&!FlowSteps.ArrowShows(ArrowWhen.AfterWait,4.9f,5f)&&FlowSteps.ArrowShows(ArrowWhen.AfterWait,5f,5f)&&FlowSteps.ArrowShows(ArrowWhen.Always,0f,5f),"arrow: elsewhere it waits for a quiet hand, and never comes in the night"); }
 // --- After the night ---
 { string Way(bool lost,bool opened,bool news){ var s=FlowState.PostRun; var way=s.ToString(); for(int i=0;i<6;i++){ var n=FlowSteps.AfterNight(s,lost,opened,news); if(n==s) break; s=n; way+=" "+s; } return way; }
   Check(Way(false,true,true)=="PostRun WhatOpened RoofNews Home Summary","after a dawn: the result, what opened, the roof, home, the summary");
   Check(Way(false,false,true)=="PostRun RoofNews Home Summary"&&Way(false,true,false)=="PostRun WhatOpened Home Summary"&&Way(false,false,false)=="PostRun Home Summary","after a dawn: a step with nothing to show is passed over");
   Check(Way(true,true,true)=="PostRun Summary","after a loss: straight to the summary");
   Check(FlowSteps.AfterNight(FlowState.Night,false,true,true)==FlowState.Night,"after the night: the night itself isn't a step of it");
   Check(FlowSteps.Forward(FlowState.PostRun)==ForwardStep.Skip&&FlowSteps.Forward(FlowState.WhatOpened)==ForwardStep.Skip&&FlowSteps.Forward(FlowState.RoofNews)==ForwardStep.Skip&&FlowSteps.Forward(FlowState.Home)==ForwardStep.Skip&&FlowSteps.Forward(FlowState.Summary)==ForwardStep.IntoTheBarn&&FlowSteps.Forward(FlowState.PostRun,true)==ForwardStep.TryAgain&&FlowSteps.Forward(FlowState.Summary,true)==ForwardStep.TryAgain,"after the night: a won one goes on at a touch until the summary, a lost one can be tried again all along");
   Check(FlowSteps.Arrow(FlowState.PostRun)==ArrowWhen.Never&&FlowSteps.Arrow(FlowState.PostRun,true)==ArrowWhen.Never&&FlowSteps.Arrow(FlowState.Home)==ArrowWhen.Never&&FlowSteps.Arrow(FlowState.Summary)==ArrowWhen.AfterWait&&FlowSteps.Arrow(FlowState.Summary,true)==ArrowWhen.AfterWait,"arrow: not while the end plays; at the summary it waits"); }
 // --- The result ---
 { List<HourStats> H(params int[] best)=>best.Select(b=>new HourStats{BestThrow=b}).ToList();
   Check(NightRanking.BestHour(H(100,900,300))==2&&NightRanking.BestHour(H(500,200,500))==1&&NightRanking.BestHour(H(0,0))==0&&NightRanking.BestHour(null)==0,"result: the best throw's hour stands out, the first one on a tie, none in an empty night");
   Check(NightRanking.BestOf(H(5,7),2)==7&&NightRanking.BestOf(H(5,7),3)==0&&NightRanking.BestOf(H(5,7),0)==0,"result: an hour that wasn't played has no throw");
   Check(NightRanking.IsBestEver(new RecordsBroken(true,false,false,false))&&NightRanking.IsBestEver(new RecordsBroken(false,true,false,false))&&NightRanking.IsBestEver(new RecordsBroken(false,false,false,true))&&!NightRanking.IsBestEver(new RecordsBroken(false,false,true,false,true)),"result: the ribbon is for the score, the best throw and the longest chain only");
   Check(NightRanking.Missing(60000,52300)==7700&&NightRanking.Missing(100,100)==0,"result: a lost night says what was missing"); }
 for(int n=2;n<=7;n++){ bool even=true,same=true,apart=true; float step=(762f-284f)/n;
   for(int i=1;i<=n+1;i++){ float night=LadderLayout.Foot(i,n,n,0f,118f,762f,240f,120f), end=LadderLayout.ResultFoot(night,i,n,1f,284f,762f);
     even&=MathF.Abs(end-(762f-(i-1)*step))<0.01f; same&=LadderLayout.ResultFoot(night,i,n,0f,284f,762f)==night;
     if(i>1) for(int k=0;k<=10;k++) apart&=LadderLayout.ResultFoot(night,i,n,k/10f,284f,762f)<LadderLayout.ResultFoot(LadderLayout.Foot(i-1,n,n,0f,118f,762f,240f,120f),i-1,n,k/10f,284f,762f)-10f; }
   if(!even||!same||!apart) Check(false,$"result: {n} hours' rungs (even {even}, starts from the night {same}, apart {apart})"); }
 Check(true,"result: 2 to 7 hours, the rungs end even under the score and never cross on the way");
 { var night=CameraFraming.Night(3f,3f+1.6f*3+3.3f,0.15f); var (x,y,scale)=BoardPlace.At(-916f,466f,540f,night,0f,night.Y,night.Size);
   Check(MathF.Abs(x+916f)<0.01f&&MathF.Abs(y-466f)<0.01f&&MathF.Abs(scale-1f)<1e-4f,"board: in the night's own frame it stands exactly where it's laid out");
   var home=CameraFraming.Night(-0.7f,3f+1.6f*3+3.3f,0.2f); var (hx,hy,hs)=BoardPlace.At(-916f,466f,540f,night,0f,home.Y,home.Size); float post=BoardPlace.PostLength(466f-920f,540f,night,-0.05f);
   float foot=hy-(920f+post)*hs, ground=(-0.05f-home.Y)*540f/home.Size;
   Check(hs<1f&&hx>-960f&&hy<540f&&hx+392f*hs<(-3.2f)*540f/home.Size&&MathF.Abs(foot-ground)<0.5f,$"board: from home it's whole in the picture, clear of the barn, its post on the ground (scale {hs:0.00})"); }
 { var r=new PostRunReport{Stone=new StoneProgressRow{HitsBefore=5,HitsAfter=5}}; bool none=r.AnyProgress; r.Stone.HitsAfter=6; Check(!none&&r.AnyProgress,"roof: it's shown when tonight moved something, and only then"); }
 // --- The arrow's picture: whole inside its square, outline included ---
 { float edge=9f; for(int i=0;i<=200;i++){ float t=i/100f-1f; edge=MathF.Min(edge,MathF.Min(MathF.Min(LoopShapes.Arrow(t,1f),LoopShapes.Arrow(t,-1f)),MathF.Min(LoopShapes.Arrow(1f,t),LoopShapes.Arrow(-1f,t)))); }
   Check(edge>0.16f&&LoopShapes.Arrow(0f,0f)<0f&&LoopShapes.Arrow(0.6f,0.5f)>0f&&MathF.Abs(LoopShapes.Arrow(0.4f,-0.1f)-LoopShapes.Arrow(-0.4f,-0.1f))<1e-4f,$"arrow: it fits its picture with its outline ({edge:0.00}) and both sides are the same"); }
}
}
