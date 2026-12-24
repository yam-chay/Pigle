using System;
using Piglings.Definitions; using Piglings.Events; using Piglings.Rules; using Piglings.Runtime; using Piglings.Simulation;

// The gravity peg (#120): a stone or a falling ball falls up until the golden line, then down again. And the peg families.
partial class P{
static void GravityPegChecks(){
 // Sockets: 0 = Gravity L1, 1 = Gravity L2, 2 = Splitter L1, 3 = Bomb L1, 4 = Bouncy L1. The real default curve: plain holds +1.
 var gravity=new PegType("peg_gravity",3,true,PegEffect.Gravity,scoreValues:new[]{2,3,9});
 var splitter=new PegType("peg_splitter",3,true,PegEffect.Splitter,pieces:new[]{2},maxStonesPerThrow:4);
 var bomb=new PegType("peg_bomb",3,true,PegEffect.Bomb,cooldowns:new[]{5f});
 var bouncy=new PegType("peg_bouncy",3,true,PegEffect.Bouncy,new[]{1f});
 var pegs=new PegSetup(new[]{(gravity,5),(splitter,1),(bomb,1),(bouncy,1)},1,5);
 var n=new Night(Hours(100000),new ScoreCurve(),pegs); var fx=new PegEffects(n.Bus,n.St,n.Tr,pegs,n.Ids); var tally=new MasteryTally(n.Bus,n.St);
 void Put(int socket,string id,int level){ n.St.Sockets[socket].PegId=id; n.St.Sockets[socket].Level=level; }
 Put(0,"peg_gravity",1); Put(1,"peg_gravity",2); Put(2,"peg_splitter",1); Put(3,"peg_bomb",1); Put(4,"peg_bouncy",1);
 var flips=new System.Collections.Generic.List<PegGravityFlipped>(); n.Bus.Subscribe<PegGravityFlipped>(e=>flips.Add(e));
 ChainGained Last()=>n.Gains[n.Gains.Count-1];
 void Down(GameId id,ChainId ch,PegHitter k)=>n.Bus.Publish(new GravityRestored(k,id,ch,GravityRestoreReason.ReachedLine));

 var c=new ChainId(n.Ids.Next()); var s=n.Ids.Next(); var r=n.Ids.Next();
 n.Bus.Publish(new ThrowReleased(c,s,"stone")); n.Bus.Publish(new RobotLostGrip(r,c,Attribution.FromThrowable(s)));
 Check(fx.Hit(0,PegHitter.Ball,r,c).Outcome==PegOutcome.Flipped && flips.Count==1 && flips[0].Socket==0 && flips[0].HitterId.Equals(r)
       && flips[0].Hitter==PegHitter.Ball && flips[0].Chain.Id==c.Id,"a falling ball on a gravity peg: flipped, and the event says who, where and which chain");
 Check(Last().Cause==ChainGainCause.Peg && Last().ScoreAdded==2 && Near(Last().MultAdded,0f),"the flip adds the peg's score value, no mult by default");
 // Going up: another gravity peg neither flips it back nor is used up; it scores like a plain hold.
 Check(fx.Hit(1,PegHitter.Ball,r,c,1f).Outcome==PegOutcome.None && flips.Count==1 && Last().Cause==ChainGainCause.PlainPeg && Last().ScoreAdded==1,"a second gravity peg on the way up: no flip back, a plain hold's score");
 Down(r,c,PegHitter.Ball);
 Check(fx.Hit(1,PegHitter.Ball,r,c,2f).Outcome==PegOutcome.Flipped && Last().ScoreAdded==3,"...and it still lifts the ball when it comes down again (level 2: +3)");
 Down(r,c,PegHitter.Ball);
 Check(fx.Hit(0,PegHitter.Ball,r,c,3f).Outcome==PegOutcome.None && fx.Hit(1,PegHitter.Ball,r,c,3f).Outcome==PegOutcome.None && flips.Count==2,
       "both pegs used: the ball can't go round again, so its chain can close");
 // The line, and bodies outside a chain.
 Check(fx.Hit(0,PegHitter.Stone,s,c,3f,belowLine:false).Outcome==PegOutcome.None && Last().Cause==ChainGainCause.PlainPeg,"at or above the golden line: not flipped, a plain hold");
 Check(fx.Hit(0,PegHitter.Stone,s,c,4f).Outcome==PegOutcome.Flipped && flips.Count==3 && flips[2].Hitter==PegHitter.Stone,"...which didn't use the peg up: below the line it lifts the stone");
 int before=flips.Count;
 Check(fx.Hit(0,PegHitter.Ball,n.Ids.Next(),ChainId.None).Outcome==PegOutcome.None && flips.Count==before,"a ball outside a chain (the sweep) just falls");
 // Splitter on the way up: the piece goes on up with its stone, and peg 0 can't lift it again.
 Check(fx.Hit(2,PegHitter.Stone,s,c,4f).Outcome==PegOutcome.Split,"a stone going up still splits on a Splitter");
 var piece=n.Ids.Next(); n.Bus.Publish(new StonePieceLaunched(c,piece,s,2));
 Check(fx.Hit(1,PegHitter.Stone,piece,c,4f).Outcome==PegOutcome.None,"its piece is going up too: another gravity peg doesn't flip it back");
 Down(piece,c,PegHitter.Stone);
 Check(fx.Hit(0,PegHitter.Stone,piece,c,5f).Outcome==PegOutcome.None && fx.Hit(1,PegHitter.Stone,piece,c,5f).Outcome==PegOutcome.Flipped,
       "coming down, the piece isn't lifted by the peg that lifted its stone, only by a new one");
 // Bomb and Bouncy by contact, on the way up.
 Check(fx.Hit(4,PegHitter.Stone,s,c,5f).Outcome==PegOutcome.Bounced && fx.Hit(3,PegHitter.Stone,s,c,5f).Outcome==PegOutcome.Exploded,"a stone going up still gets the Bouncy bonus and sets off a Bomb");
 // Chain scoring on the way up: what a lifted body knocks loose is a normal link.
 var v=n.Ids.Next(); n.Bus.Publish(new RobotLostGrip(v,c,Attribution.FromRobotBall(r,0)));
 Check(Last().Cause==ChainGainCause.Wolf && n.Tr.DepthOf(c,v)==1,"a wolfbot knocked loose from below scores as a normal link, one deeper");
 Check(n.St.PegTriggers["peg_gravity"][0]==2 && n.St.PegTriggers["peg_gravity"][1]==2,"peg mastery: every flip is a trigger, per level");
 // Removed on the way up: forgotten, and the chain closes.
 foreach(var ball in new[]{r,v}) n.Bus.Publish(new RobotRemoved(ball,c,RemovalReason.TimedOut));
 foreach(var stone in new[]{s,piece}) n.Bus.Publish(new ThrowableRemoved(stone,c));
 Check(!n.Tr.IsOpen(c),"bodies removed on their way up: the chain still closes");
 fx.Dispose(); tally.Dispose();

 // --- A chain can't feed itself: every lifted ball knocks two new robots loose, and each of them finds all three pegs ---
 (int flips,int most,bool closed,int next) Feed(int limit){
  var peg=new PegType("peg_gravity",3,true,PegEffect.Gravity,maxLiftsPerChain:limit); var set=new PegSetup(new[]{(peg,3)},1,3);
  var f=new Night(Hours(100000),new ScoreCurve(),set); var e=new PegEffects(f.Bus,f.St,f.Tr,set,f.Ids);
  for(int i=0;i<3;i++){ f.St.Sockets[i].PegId="peg_gravity"; f.St.Sockets[i].Level=1; }
  var per=new int[3]; int all=0; f.Bus.Subscribe<PegGravityFlipped>(x=>{ per[x.Socket]++; all++; });
  var ch=new ChainId(f.Ids.Next()); var st=f.Ids.Next(); f.Bus.Publish(new ThrowReleased(ch,st,"stone"));
  var falling=new System.Collections.Generic.Queue<GameId>();
  GameId Knock(Attribution by){ var x=f.Ids.Next(); f.Bus.Publish(new RobotLostGrip(x,ch,by)); falling.Enqueue(x); return x; }
  Knock(Attribution.FromThrowable(st)); f.Bus.Publish(new ThrowableRemoved(st,ch));
  while(falling.Count>0 && all<500){
   var ball=falling.Dequeue(); int depth=f.Tr.DepthOf(ch,ball);
   for(int i=0;i<3;i++) if(e.Hit(i,PegHitter.Ball,ball,ch).Outcome==PegOutcome.Flipped){
    Knock(Attribution.FromRobotBall(ball,depth)); Knock(Attribution.FromRobotBall(ball,depth));
    f.Bus.Publish(new GravityRestored(PegHitter.Ball,ball,ch,GravityRestoreReason.ReachedLine)); }
   f.Bus.Publish(new RobotRemoved(ball,ch,RemovalReason.HitGround));
  }
  bool closed=!f.Tr.IsOpen(ch); int most=Math.Max(per[0],Math.Max(per[1],per[2])), flipsInChain=all;
  // The next throw's chain starts fresh.
  var ch2=new ChainId(f.Ids.Next()); f.Bus.Publish(new ThrowReleased(ch2,f.Ids.Next(),"stone")); int next=0;
  for(int i=0;i<4;i++){ var s2=f.Ids.Next(); f.Bus.Publish(new StonePieceLaunched(ch2,s2,GameId.None,9)); if(e.Hit(0,PegHitter.Stone,s2,ch2).Outcome==PegOutcome.Flipped) next++; }
  e.Dispose(); return (flipsInChain,most,closed,next);
 }
 var free=Feed(0); var two=Feed(2);
 Check(!free.closed && free.flips>=500,"without a limit the chain feeds itself: still open after 500 lifts");
 Check(two.closed && two.most==2 && two.flips==6,$"with 2 lifts per peg per chain it closes after {two.flips} lifts (3 pegs), however many robots join");
 Check(two.next==2,"the next chain gets its own 2 lifts, stones and balls alike");

 // --- How a trip ends (GravityLift) ---
 Check(GravityLift.FlippedScale(1f,1f)==-1f && GravityLift.FlippedScale(2f,1.5f)==-3f && GravityLift.FlippedScale(1f,0f)==-1f,"flipped gravity: the body's own, upside down, x the strength; an empty strength counts as 1");
 const float line=6.28f, step=0.02f;   // TestNight's line, Unity's default physics step
 (float t,GravityRestoreReason why,float y) Trip(float y,float vy,float ceiling){
  var l=new GravityLift(); l.Start(5f,0.4f,0.1f); float t=0f;
  while(true){
   vy+=9.81f*step; y+=vy*step; if(y>ceiling){ y=ceiling; vy=0f; } t+=step;
   if(l.Step(step,y,line,MathF.Abs(vy),out var why)) return (t,why,y);
   if(t>60f) return (t,why,y);
  }
 }
 var low=Trip(0.5f,-5f,100f);
 Check(low.why==GravityRestoreReason.ReachedLine && low.t<5f && low.y>=line && low.y<line+0.3f,$"from the lowest holds, still falling at 5: reaches the line in {low.t:0.0} s, inside the 5 s limit");
 var under=Trip(2f,0f,3f);
 Check(under.why==GravityRestoreReason.Stuck && under.t<1.5f,$"held against the underside of a hold: falls again after {under.t:0.0} s");
 var none=new GravityLift(); none.Start(5f,0.4f,0.1f); float air=0f; GravityRestoreReason end=default;
 while(air<10f){ air+=step; if(none.Step(step,2f,float.PositiveInfinity,1f,out end)) break; }
 Check(end==GravityRestoreReason.TimeLimit && MathF.Abs(air-5f)<0.05f,"moving about but never at the line (or no line in the scene): the time limit ends it");
 Check(!none.IsActive && !none.Step(step,9f,line,1f,out _),"a trip ends once");
 var parent=new GravityLift(); parent.Start(1f,0f,0f); parent.Step(0.6f,0f,line,1f,out _); var child=new GravityLift(); child.ContinueFrom(parent);
 Check(child.IsActive && !child.Step(0.3f,0f,line,1f,out _) && child.Step(0.2f,0f,line,1f,out end) && end==GravityRestoreReason.TimeLimit,"a piece gets the time its stone had left, not a new trip");

 // --- Families ---
 var game=new[]{ ("plain",PegFamily.Score), ("gold",PegFamily.Score|PegFamily.Manipulation), ("splitter",PegFamily.Manipulation), ("bomb",PegFamily.Environmental), ("gravity",PegFamily.Manipulation), ("gold",PegFamily.Score|PegFamily.Manipulation) };
 var of=new System.Collections.Generic.Dictionary<string,PegFamily>(); var ids=new System.Collections.Generic.List<string>{null};
 foreach(var (id,f) in game){ of[id]=f; ids.Add(id); }
 string Find(PegFamily f)=>string.Join(",",PegFamilies.Search(ids,id=>of[id],f));
 Check(Find(PegFamily.Score)=="plain,gold" && Find(PegFamily.Manipulation)=="gold,splitter,gravity" && Find(PegFamily.Environmental)=="bomb","search by family: the gold peg shows up under both of its families, each peg once");
 Check(Find(PegFamily.Score|PegFamily.Manipulation)=="gold" && Find(PegFamily.Score|PegFamily.Environmental)=="","two families at once: only the pegs in both");
 Check(Find(PegFamily.None)=="plain,gold,splitter,bomb,gravity","no family picked: every peg");
}
}
