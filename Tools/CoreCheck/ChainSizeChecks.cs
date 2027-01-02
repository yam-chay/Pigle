using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Piglings.EditorTools;
using Piglings.Events;
using Piglings.Presentation;
using Piglings.Rules;
using Piglings.Runtime;
using Piglings.Simulation;

partial class P{
// #185: how big a chain is, for this night and its score. One rule, and everything that answers a big chain reads it.
static void ChainSizeChecks(){
 const int least=250; var rule=new ChainSizeRule(); var tuned=new ChainSizeRule(least:least); var nights=BaselineTable.Nights.Select(n=>new NightGoal(n.After,1,0)).ToArray();

 // ---------- the bar, on the fifteen nights ----------
 { bool rises=true,sane=true; string bad=""; for(int n=0;n<nights.Length;n++){ var g=nights[n]; for(int h=1;h<=g.ThresholdCount;h++){ int big=tuned.Big(g,h); float part=big/(float)g.HourGap(h);
     if(h>1&&g.HourGap(h)>=g.HourGap(h-1)&&big<tuned.Big(g,h-1)) rises=false; if(big>least&&(part<0.4f||part>1.6f)){ sane=false; bad+=$" n{n+1} h{h} {part:0.00}"; } } }
   Check(rises,"big chain: an hour that takes more points never asks for a smaller big chain"); Check(sane,"big chain: always about an hour's points, from 0.4 to 1.6 of it, or the floor of the small nights"+bad); }
 { var g=nights[0]; int big=tuned.Big(g,1); Check(rule.Big(g,1)<least&&big>240&&big<340,$"big chain, night 1: {big} points in the first hour, what a deep chain of 5 to 7 brings");
   Check(rule.Big(nights[14],1)<nights[14].HourGap(1)&&rule.Big(nights[14],7)<nights[14].HourGap(7)/2,"big chain, night 15: its hours are so long that a part of one is already big"); }
 Check(rule.Big(new NightGoal(new[]{1},1,0),1)==1&&new ChainSizeRule(0f,5f,0f,-1f,0f).Big(new NightGoal(new[]{int.MaxValue-1,int.MaxValue},1,0),2)>=1,"big chain: strange numbers never give a bar of 0");

 // ---------- one chain: up the steps, once each ----------
 { var n=new Night(new NightGoal(new[]{200,400},50,0),new ScoreCurve(0,20,1,0f,0f)); var sizes=new ChainSizes(n.Bus,n.Tr,n.Ref.Goal,rule); var told=new List<ChainStep>(); n.Bus.Subscribe<ChainStepReached>(e=>told.Add(e.Step));
   n.Ref.Begin(); ChainSize atClose=default; n.Bus.Subscribe<ChainClosed>(e=>atClose=sizes.Of(e.Chain));
   Check(sizes.BigAt(1)==200&&sizes.GoodAt(1)==100&&sizes.BigAt(0)==200&&sizes.BigAt(9)==200,"chain size: equal hours, so big is exactly an hour and good is half; past the ends it holds");
   var t=n.Throw(4); bool ordinary=sizes.Of(t.chain).Step==ChainStep.Ordinary&&sizes.Of(t.chain).Size<ChainSize.AtGood; GameId More(ChainId c){ var r=n.Ids.Next(); n.Bus.Publish(new RobotLostGrip(r,c,Attribution.FromThrowable(t.stone))); return r; }
   var more=new List<GameId>{More(t.chain)}; var good=sizes.Of(t.chain); for(int i=0;i<4;i++) more.Add(More(t.chain)); var almost=sizes.Of(t.chain); more.Add(More(t.chain)); var first=sizes.Of(t.chain); more.Add(More(t.chain));
   Check(ordinary&&good.Step==ChainStep.Good&&good.Size==ChainSize.AtGood&&almost.Step==ChainStep.Good&&almost.Size<ChainSize.AtBig,"chain size: 80 ordinary, 100 good, 180 still good");
   Check(first.Step==ChainStep.Record&&first.Size==1f&&string.Join(",",told)=="Good,Record","chain size: the first big one is the night's record; each step is said once");
   n.Settle(t); foreach(var r in more) n.Bus.Publish(new RobotRemoved(r,t.chain,RemovalReason.HitGround));
   Check(atClose.Step==ChainStep.Record&&atClose.Worth==n.Chains[0].Total,"chain size: inside ChainClosed it still answers, with the points the chain brings"); Check(sizes.Of(t.chain).Step==ChainStep.Ordinary&&sizes.Of(ChainId.None).Step==ChainStep.Ordinary,"chain size: a closed chain, or none, is ordinary"); 
   int bar=sizes.BigAt(1); told.Clear(); var o=n.Throw(10); var big=sizes.Of(o.chain); Check(big.Step==ChainStep.Big&&big.Size==ChainSize.AtBig&&sizes.BigAt(1)==bar,"chain size: later a smaller big one is big, not a record, and the bar hasn't moved");
   var two=n.Throw(12); bool better=sizes.Of(two.chain).Step==ChainStep.Record; Check(better,"chain size: a bigger one is the record again");
   sizes.Prepare(new NightGoal(new[]{100},1,0),rule); Check(sizes.BigAt(1)==100&&sizes.Of(o.chain).Step==ChainStep.Ordinary,"chain size: another night has its own bar and starts clean");
   var pretend=new ChainId(n.Ids.Next()); sizes.Pretend(pretend,0.5f,1); var half=sizes.Of(pretend).Step; sizes.Pretend(pretend,1f,1); var whole=sizes.Of(pretend); sizes.Forget(pretend); Check(half==ChainStep.Good&&whole.Step>=ChainStep.Big&&sizes.Of(pretend).Step==ChainStep.Ordinary,"chain size: the debug panel's pretend chain is one like the others"); sizes.Dispose(); }
 { var n=new Night(new NightGoal(new[]{10,20},50,0),new ScoreCurve(500,20)); var sizes=new ChainSizes(n.Bus,n.Tr,n.Ref.Goal,rule); n.Ref.Begin(); var t=n.Throw(0); Check(sizes.Of(t.chain).Step==ChainStep.Ordinary,"chain size: a throw that hit nobody is never big, whatever it scored"); }

 // ---------- many random nights: never down while it falls, and always what it brings ----------
 { bool up=true,same=true,bars=true; var rnd=new Random(185); for(int k=0;k<120;k++){ var g=nights[k%15]; var n=new Night(new NightGoal(g.Thresholds.ToArray(),9999,0),new ScoreCurve()); var sizes=new ChainSizes(n.Bus,n.Tr,n.Ref.Goal,rule); n.Ref.Begin();
     var said=new Dictionary<GameId,ChainStep>(); n.Bus.Subscribe<ChainStepReached>(e=>{ if(said.TryGetValue(e.Chain.Id,out var was)&&e.Step<=was) up=false; said[e.Chain.Id]=e.Step; });
     int worth=0; n.Bus.Subscribe<ChainClosed>(e=>worth=sizes.Of(e.Chain).Worth); n.Bus.Subscribe<ChainScored>(e=>same&=worth==e.Total); int before=sizes.BigAt(2);
     for(int i=0;i<12&&n.St.Phase==NightPhase.Running;i++){ int many=rnd.Next(0,20); var t=rnd.Next(2)==0?n.Throw(many):n.ThrowLine(many); float last=sizes.Of(t.chain).Size; for(int j=0;j<5;j++){ n.Tr.AddPegGain(t.chain,0,t.stone,rnd.Next(0,60),rnd.Next(3)*0.5f); float now=sizes.Of(t.chain).Size; up&=now>=last-1e-6f; last=now; } n.Settle(t); }
     bars&=before==sizes.BigAt(2); }
   Check(up,"chain size: while a chain falls it only grows"); Check(same,"chain size: at its end it is worth exactly what it brings"); Check(bars,"chain size: the bar never moves inside a night"); }

 // ---------- the tuned looks, on the new size ----------
 { var ms=new[]{6,10}; ChainSize At(int worth,bool record=false)=>new ChainSize(worth<100?ChainStep.Ordinary:worth<200?ChainStep.Good:record?ChainStep.Record:ChainStep.Big,worth,100,200);
   int L(int worth)=>ComboMilestones.For(At(worth),ms); bool grows=true; for(int w=1;w<500;w++) grows&=L(w)>=L(w-1);
   Check(L(0)==0&&L(99)==5&&L(100)==6&&L(199)==9&&L(200)==10&&L(300)==17&&L(400)==25&&L(9999)==25&&grows,"looks: a good chain plays as the 6, a big one as the 10, twice a big one as the 25 of before");
   Check(ComboMilestones.For(At(200,true),ms)==25&&ComboMilestones.For(At(200,true),ms,40)==40,"looks: the night's record plays in full");
   Check(ComboMilestones.For(At(300),null)==0&&ComboMilestones.For(At(300),new int[0])==0&&ComboMilestones.For(At(150),new[]{8})==8&&ComboMilestones.For(default,ms)==0,"looks: no milestones, one milestone, no chain");
   Check(NightLightBlend.ComboCloseRamp(L(99),ms,2f)<0f&&NightLightBlend.ComboCloseRamp(L(100),ms,2f)==0f&&NightLightBlend.ComboCloseRamp(L(200),ms,2f)==1f,"looks: the light plays nothing, gentle and big at those three");
   Check(AudioMath.ChainEndTier(L(99),ms)==-1&&AudioMath.ChainEndTier(L(199),ms)==0&&AudioMath.ChainEndTier(L(200),ms)==1&&AudioMath.ChainEndIntensity(L(400),10,25)==1f,"looks: the sound says big at the same chain");
   Check(ComboMilestones.Tier(ChainStep.Ordinary,ms)==-1&&ComboMilestones.Tier(ChainStep.Good,ms)==0&&ComboMilestones.Tier(ChainStep.Big,ms)==1&&ComboMilestones.Tier(ChainStep.Record,ms)==1&&ComboMilestones.Tier(ChainStep.Big,null)==-1,"looks: the freeze's list, by step"); }

 // ---------- nobody counts wolfbots on his own ----------
 { var dir=new DirectoryInfo(AppContext.BaseDirectory); while(dir!=null&&!Directory.Exists(Path.Combine(dir.FullName,"Assets"))) dir=dir.Parent; string scripts=Path.Combine(dir.FullName,"Assets","_Piglings","Scripts");
   var own=new List<string>(); foreach(var f in Directory.GetFiles(scripts,"*.cs",SearchOption.AllDirectories)) foreach(var line in File.ReadAllLines(f)) if(line.Contains("RobotsDropped")&&(line.Contains("ilestone")||line.Contains("Ramp(")||line.Contains("Tier("))) own.Add(Path.GetFileName(f));
   Check(own.Count==0,"big chain: no view decides by a count of wolfbots "+string.Join(" ",own)); }

 // ---------- the sum on the screen ----------
 { var c=new ScoreCurve(); bool adds=true; for(int score=10;score<400;score+=7) for(float mult=1f;mult<9f;mult+=0.5f) for(int hour=0;hour<7;hour++){ string m=Numbers.Mult(mult),h=Numbers.Mult(c.HourMultiplier(hour)); var inv=System.Globalization.CultureInfo.InvariantCulture;
     adds&=(int)Math.Round(score*double.Parse(m,inv)*double.Parse(h,inv),MidpointRounding.AwayFromZero)==c.Result(score,mult,c.HourMultiplier(hour)); }
   Check(adds,"the chain's end: score × mult × the hour's multiplier, as printed, is the total"); }
}
}
