using System.Collections.Generic;
using Piglings.Events;
using Piglings.Presentation;
using Piglings.Rules;
using Piglings.Simulation;

// The landing line inside the picture (#144) and the bonus past the warning line (#143).
partial class P{
static void LineChecks(){
 // --- The landing line ---
 foreach(float bottom in new[]{2.5f,3f}) foreach(float top in new[]{7.7f,10.9f,12.5f}){
   float y=LandingLine.Y(CameraFraming.Night(bottom,top),0.1f);
   Check(System.MathF.Abs(y-(bottom+0.1f))<1e-3f,$"landing line: 0.1 above the night's bottom ({bottom}), roof at {top}");
   Check(y+2f*0.174f<3f+0.54f-0.07f,"landing line: a ball still fits between it and the lowest holds"); }
 Check(LandingLine.Y(CameraFraming.Night(3f,10f),-1f)==3f,"landing line: never under the picture");
 { var x=new ChainExits(); var c=new ChainId(new GameId(1)); var b=new GameId(2);
   x.Join(c,b,0.17f); x.See(c,b,0.5f,4f,3f); bool before=x.Gone(c,out _);
   x.Note(new ChainBodyLeft(b,c,true,0.6f,3.27f,1f,-6f),3f);
   Check(!before && x.Gone(c,out float at) && at==0.6f,"a ball that lands on screen ends the chain's exit there, where it landed"); }

 // --- How close to the roof ---
 Check(LineRisk.Share(0f,1f)==0f && Near(LineRisk.Share(0.5f,1f),0.5f) && LineRisk.Share(3f,1f)==1f && LineRisk.Share(-1f,1f)==0f && LineRisk.Share(1f,0f)==0f,
   "line share: 0 at the line, 1 at the roof, 0 when the roof isn't known");

 // --- What it pays ---
 var curve=new ScoreCurve(10,10,1,1f,0.5f,0.2f,1f,10,30);
 Check(curve.LineBonus(0f)==10 && curve.LineBonus(0.5f)==20 && curve.LineBonus(1f)==30 && curve.LineBonus(9f)==30 && curve.LineBonus(float.NaN)==10,"line bonus: 10 at the line, 30 at the roof, even between");
 Check(!new ScoreCurve().PaysLineBonus && new ScoreCurve(lineBonusAtLine:20,lineBonusAtRoof:5).LineBonusAtRoof==20,"line bonus: off unless asked for; the roof never pays less than the line");
 { var n=new Night(Hours(100000),curve); var paid=new List<LineBonusPaid>(); n.Bus.Subscribe<LineBonusPaid>(e=>paid.Add(e));
   var t=n.ThrowLine(3);   // stone -> r0 -> r1 -> r2: SCORE 40, MULT 3
   n.Bus.Publish(new RobotHitPastLine(t.robots[0],t.chain,0.5f,1.5f,7f));
   var g=n.Gains[^1];
   Check(g.Cause==ChainGainCause.Line && g.ScoreAdded==20 && g.MultAdded==0f && g.Score==60 && g.Source.Equals(t.robots[0]) && n.St.Score==60,"line bonus: goes into the chain's score, not its mult");
   Check(paid.Count==1 && paid[0].Score==20 && paid[0].Share==0.5f && paid[0].X==1.5f && paid[0].Y==7f && paid[0].Robot.Equals(t.robots[0]) && paid[0].Chain.Equals(t.chain),"line bonus: the event says who, how much, how close and where");
   n.Bus.Publish(new RobotHitPastLine(t.robots[0],t.chain,1f,0f,0f)); n.Bus.Publish(new RobotHitPastLine(n.Spawn(),t.chain,1f,0f,0f));
   Check(paid.Count==1,"line bonus: once per wolfbot, and only one this chain knocked off");
   n.Bus.Publish(new RobotHitPastLine(t.robots[2],t.chain,1f,0f,0f));
   Check(paid.Count==2 && n.Gains[^1].Depth==2,"line bonus: a wolfbot knocked by a ball pays too");
   n.Settle(t); Check(n.Chains[^1].Total==270,"line bonus: the chain's mult multiplies it ((40 + 20 + 30) x 3)");
   n.Bus.Publish(new RobotHitPastLine(t.robots[1],t.chain,1f,0f,0f)); Check(paid.Count==2,"line bonus: nothing once the chain is over"); }
 { var n=new Night(Hours(100000),new ScoreCurve()); int paid=0; n.Bus.Subscribe<LineBonusPaid>(_=>paid++);
   var t=n.Throw(1); int gains=n.Gains.Count; n.Bus.Publish(new RobotHitPastLine(t.robots[0],t.chain,1f,0f,0f));
   Check(paid==0 && n.Gains.Count==gains,"line bonus: switched off, it pays and says nothing"); }
 { var n=new Night(Hours(100000),curve); int paid=0; n.Bus.Subscribe<LineBonusPaid>(_=>paid++);
   var r=n.Spawn(); n.Bus.Publish(new RobotEnteredDangerZone(r)); n.Breach(r); Check(paid==0 && n.St.Score==0,"line bonus: a wolfbot that breaches pays nothing"); }
}
}
