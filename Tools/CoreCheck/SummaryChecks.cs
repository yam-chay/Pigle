using System;
using System.Linq; using System.Collections.Generic;
using Piglings.Events; using Piglings.Meta; using Piglings.Rules; using Piglings.Runtime; using Piglings.Simulation;

// The night's summary (#154): stones per hour, points by source, the last time, the one sentence, and the page's layout.
partial class P{
static void SummaryChecks(){
 // --- Stones per hour ---
 { var n=new Night(new NightGoal(new[]{50,5000},10,0));
   n.Play(1); n.Settle(n.Throw(3)); n.Ref.EndPlacement();      // hour 1: 2 throws, then the round
   n.Play(1); n.Bus.Publish(new RobotBreached(n.Ids.Next()));
   var h=n.St.Hours;
   Check(h.Count==2&&h[0].Throws==2&&h[0].Stolen==0&&h[1].Throws==1&&h[1].Stolen==1&&n.St.StonesStolen==1,"summary: throws and thefts are counted by the hour they happened in"); }
 { var n=new Night(new NightGoal(new[]{5000},1,0)); var c=n.Throw(1); n.Bus.Publish(new RobotBreached(n.Ids.Next()));
   Check(n.St.Hours[0].Breaches==1&&n.St.Hours[0].Stolen==0,"summary: a breach on an empty pile steals nothing"); n.Settle(c); }
 // --- Points by source ---
 { var n=new Night(new NightGoal(new[]{100000},50,0),new ScoreCurve(10,20,1,1f,0.5f)); var t=new PointsTally(n.Bus,n.St);
   n.St.Sockets=new[]{new PegSocket{PegId="peg_bouncy",Level=1},new PegSocket{PegId="peg_bomb",Level=1},new PegSocket{PegId="peg_splitter",Level=1},new PegSocket()};
   n.Settle(n.Throw(2));                                        // 10 + 40, all the stone's
   Check(n.St.PointsBySource.Count==1&&n.St.PointsBySource["stone"]==n.Chains[0].Total,"points: direct hits and the throw itself are the stone's");
   n.St.PointsBySource.Clear();
   var ch=n.Throw(1); var ball=n.Ids.Next(); n.Bus.Publish(new RobotLostGrip(ball,ch.chain,Attribution.FromRobotBall(ch.robots[0],0)));   // depth 1: mult ×2
   n.Bus.Publish(new RobotRemoved(ball,ch.chain,RemovalReason.HitGround)); n.Settle(ch);
   var by=n.St.PointsBySource; int total=n.Chains[1].Total;      // score 50 ×2 = 100: the stone 30, the ball 20 + the mult's 50
   Check(total==100&&by["stone"]==30&&by[NightState.FromWolfbots]==70,$"points: a wolfbot knocked off by another is the wolfbots', with the depth it added ({by["stone"]}, {by[NightState.FromWolfbots]})");
   by.Clear(); var b=n.Throw(0); var boom=n.Ids.Next(); var v=n.Ids.Next();
   n.Tr.AddPegGain(b.chain,1,b.stone,5,0f);
   n.Bus.Publish(new BombExploded(1,"peg_bomb",1,b.chain,boom,PegHitter.Stone,b.stone,1)); n.Bus.Publish(new RobotLostGrip(v,b.chain,Attribution.FromPeg(boom,1)));
   n.Tr.AddPegGain(b.chain,0,b.stone,0,1f); n.Bus.Publish(new RobotRemoved(v,b.chain,RemovalReason.HitGround)); n.Settle(b);
   Check(by.Values.Sum()==n.Chains[2].Total&&by["peg_bomb"]>by["peg_bouncy"]&&by["peg_bouncy"]>0&&by["stone"]>0&&!by.ContainsKey(NightState.FromWolfbots),"points: what a Bomb throws is the Bomb's, a Bouncy gets what its mult was worth, and the parts add up to the chain");
   by.Clear(); var s=n.Throw(0); var piece=n.Ids.Next(); var w=n.Ids.Next();
   n.Bus.Publish(new StonePieceLaunched(s.chain,piece,s.stone,2)); n.Bus.Publish(new RobotLostGrip(w,s.chain,Attribution.FromThrowable(piece)));
   n.Tr.TouchPlain(s.chain,3,s.stone,0f); n.Bus.Publish(new ThrowableRemoved(piece,s.chain)); n.Bus.Publish(new RobotRemoved(w,s.chain,RemovalReason.HitGround)); n.Settle(s);
   Check(by.Count==2&&by["peg_splitter"]==20&&by["stone"]==n.Chains[3].Total-20,"points: a Splitter's piece is the Splitter's; a plain hold is whoever touched it");
   by.Clear(); var wc=n.Throw(0); var splinters=n.Ids.Next(); var sv=n.Ids.Next();
   n.Bus.Publish(new WallReacted(2,WallReaction.ThrowPieces,"peg_splitter",1,wc.chain,splinters,PegHitter.Stone,wc.stone,1,false));
   n.Bus.Publish(new RobotLostGrip(sv,wc.chain,Attribution.FromPeg(splinters,1))); n.Bus.Publish(new RobotRemoved(sv,wc.chain,RemovalReason.HitGround)); n.Settle(wc);
   Check(by.TryGetValue("peg_splitter",out var bySplinters)&&bySplinters>0&&!by.ContainsKey(NightState.FromWolfbots),"points: a wolfbot a splinter knocked off is the Splitter's");
   t.Dispose(); }
 // --- The save ---
 { var p=new PlayerProfile(); var prog=new Progression(new EventBus(),p);
   var st=new NightState{Result=NightResult.Lost,Hour=3,StonesLeft=0}; st.Hours.Add(new HourStats{Throws=4,Stolen=1}); st.Hours.Add(new HourStats{Throws=6});
   prog.RecordLastNight("n1",st); st.Result=NightResult.Won; st.StonesLeft=7; prog.RecordLastNight("n2",st); prog.RecordLastNight("",st);
   bool ok=ProfileJson.Read(ProfileJson.Write(p),out var back,out _)==ProfileReadResult.Ok; var a=back.LastNights["n1"];
   Check(ok&&back.LastNights.Count==2&&!a.Won&&a.Hour==3&&a.Stones.SequenceEqual(new[]{5,6,0})&&back.LastNights["n2"].Won&&back.LastNights["n2"].StonesLeft==7,"last time: saved per night and read back, an hour without a throw included");
   Check(ProfileJson.Read("{\"version\":1,\"campaign\":{\"night\":1}}",out var old,out _)==ProfileReadResult.Ok&&old.LastNights.Count==0&&!ProfileJson.Write(old).Contains("lastNights"),"last time: an older save loads and has nothing to compare with");
   Check(ProfileJson.Read("{\"version\":1,\"lastNights\":{\"n1\":{\"stones\":[1,-2]}}}",out _,out _)==ProfileReadResult.Corrupt,"last time: a damaged one is reported"); }
 // --- What the summary says ---
 NightState State(bool won,params (int thrown,int stolen)[] hours){ var st=new NightState{Result=won?NightResult.Won:NightResult.Lost,Hour=hours.Length,Score=900,StonesLeft=won?8:0}; foreach(var (a,b) in hours) st.Hours.Add(new HourStats{Throws=a,Stolen=b}); return st; }
 PostRunReport Report(int from,int to,params PegProgressRow[] pegs){ var r=new PostRunReport{Stone=PostRunProgress.StoneRow(from,to,new StoneProgression(new[]{10,20,40},10))}; r.Pegs.AddRange(pegs); return r; }
 PegProgressRow Peg(string id,int before,int after){ var rule=new PegProgression(new[]{10,30}); var b=rule.For(new[]{before}); var a=rule.For(new[]{after}); return new PegProgressRow{PegId=id,Before=b,After=a,CopiesBefore=b.Copies}; }
 { var last=new LastNight{Won=true,StonesLeft=5,Hour=3}; last.Stones.AddRange(new[]{3,5,5});
   var s=NightSummary.Build(State(true,(3,0),(4,1),(6,1)),3,900,"stone",last,Report(12,15,Peg("peg_bomb",12,28),Peg("peg_new",0,30)));
   Check(s.Won&&s.StonesLeft==8&&s.Hours.Select(h=>h.AgainstLast).SequenceEqual(new[]{0,0,1})&&s.Hours[1].Cost==5,"summary: each hour's stones against the last time, stolen ones included");
   Check(s.Growing.Count==2&&s.Growing[0].Id=="peg_bomb"&&s.Growing[0].Left==2&&!s.Growing[0].IsStone&&s.Growing[1].IsStone&&s.Growing[1].Left==5,"summary: the nearest next one first; a type at its most has none");
   Check(s.Advice.Kind==AdviceKind.NextPeg&&s.Advice.Id=="peg_bomb"&&s.Advice.Count==2,"what to try: a won night, the nearest next peg");
   var g=NightSummary.Build(State(true,(3,0)),1,900,"stone",null,Report(8,12)); Check(g.Growing[0].Gained==1&&g.Growing[0].Before==0f&&g.Growing[0].Left==8&&g.Hours[0].Last==-1&&g.Advice.Kind==AdviceKind.NextStone,"summary: a stone earned tonight, then the way to the next; the first time there's nothing to compare");
   var full=NightSummary.Build(State(true,(3,0),(5,0)),2,900,"stone",null,Report(50,60)); Check(full.Growing.Count==0&&full.Advice.Kind==AdviceKind.CostlyHour&&full.Advice.Hour==2,"what to try: nothing left to grow, the hour that cost the most"); }
 { var s=NightSummary.Build(State(false,(4,0),(5,3),(9,1)),7,1000,"stone",null,Report(0,1));
   Check(!s.Won&&s.Missing==100&&s.Hours.Count==7&&s.Hours[2].Played&&!s.Hours[3].Played&&s.Advice.Kind==AdviceKind.StolenHour&&s.Advice.Hour==2&&s.Advice.Count==3,"what to try: a lost night, the hour the wolfbots stole the most in");
   s=NightSummary.Build(State(false,(4,1),(9,0)),7,1000,"stone",null,Report(0,1)); Check(s.Advice.Kind==AdviceKind.CostlyHour&&s.Advice.Hour==2&&s.Advice.Count==9,"what to try: one theft isn't the story, the hour that cost the most is");
   Check(NightSummary.Build(State(false,(0,0)),7,1000,"stone",null,null).Advice.Kind==AdviceKind.None,"what to try: an empty night says nothing"); }
 { var st=State(true,(1,0)); st.PointsBySource["a"]=1; st.PointsBySource["b"]=1; st.PointsBySource["c"]=1; var s=NightSummary.Build(st,1,1,"stone",null,null);
   Check(s.Sources.Sum(x=>x.Percent)==100&&s.Sources.Select(x=>x.Id).SequenceEqual(new[]{"a","b","c"}),"summary: the shares make 100%");
   for(int i=0;i<9;i++) st.PointsBySource["p"+i]=100+i; s=NightSummary.Build(st,1,1,"stone",null,null); Check(s.Sources.Count==NightSummary.MostSources&&s.Sources[0].Id=="p8","summary: only the biggest sources, the biggest first"); }
 // --- The page ---
 for(int n=1;n<=8;n++) foreach(int most in new[]{0,3,6,7,12,18,30,45}){ int across=SummaryPage.Across(most); float half=(across-1)/2f*SummaryPage.StoneStepX+SummaryPage.StoneSize/2f, foot=0f; int drawn=0;
   while(SummaryPage.TryStone(drawn,across,out float x,out float y)){ foot=MathF.Max(foot,y+SummaryPage.StoneSize/2f); if(MathF.Abs(x)+SummaryPage.StoneSize/2f>half+0.01f) Check(false,"page: a stone off its string"); drawn++; }
   if(half*2f>SummaryPage.HourWidth(n)||foot>1080f*0.43f||drawn<Math.Min(most,30)||SummaryPage.HourX(0,n)-SummaryPage.HourWidth(n)/2f<120f) Check(false,$"page: {n} hours, {most} stones: across {across}, half {half}, foot {foot}, drawn {drawn}"); }
 Check(true,"page: 1 to 8 hours, up to 30 stones each: the strings stay apart, off the barn and inside the picture");
 Check(SummaryPage.EndsAt(7,5,4)<6f&&SummaryPage.SourcesAt(5)<SummaryPage.GrowingAt(5,3)&&SummaryPage.GrowingAt(5,3)<SummaryPage.AdviceAt(5,3,2),$"page: written in under 6 seconds, one part after the other ({SummaryPage.EndsAt(7,5,4):0.0} s)");
 foreach(int floors in new[]{2,3,4,6}){ var c=CameraFraming.Summary(3f+1.6f*floors+3.3f,0.43f,0.10f); float px=540f/c.Size, ground=540f+c.Y*px, roof=540f-(3f+1.6f*floors+3.3f-c.Y)*px;
   if(MathF.Abs(ground-972f)>0.5f||MathF.Abs(roof-464.4f)>0.5f||4f*px>240f) Check(false,$"page: {floors} floors, ground {ground}, roof {roof}"); }
 Check(true,"page: on every tower the barn stands in the same free place, clear of the two lists");
}
}
