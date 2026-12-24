using System;
using Piglings.Definitions; using Piglings.Events; using Piglings.Rules; using Piglings.Runtime; using Piglings.Simulation;

// The Kicker (#120): throws a stone or a falling ball sideways, once per peg per hitter.
partial class P{
static void KickerChecks(){
 // Sockets: 0 = Kicker L1, 1 = Kicker L2, 2 = Bouncy L1, 3 = Bomb L1. The real default curve: base 10, wolves 10, plain holds +1.
 var kicker=new PegType("peg_kicker",3,true,PegEffect.Kicker,scoreValues:new[]{1,3,9});
 var bouncy=new PegType("peg_bouncy",3,true,PegEffect.Bouncy,new[]{1f});
 var bomb=new PegType("peg_bomb",3,true,PegEffect.Bomb,cooldowns:new[]{5f});
 var pegs=new PegSetup(new[]{(kicker,5),(bouncy,1),(bomb,1)},1,4);
 var n=new Night(Hours(100000),new ScoreCurve(),pegs); var fx=new PegEffects(n.Bus,n.St,n.Tr,pegs,n.Ids); var tally=new MasteryTally(n.Bus,n.St);
 void Put(int socket,string id,int level){ n.St.Sockets[socket].PegId=id; n.St.Sockets[socket].Level=level; }
 Put(0,"peg_kicker",1); Put(1,"peg_kicker",2); Put(2,"peg_bouncy",1); Put(3,"peg_bomb",1);
 var kicks=new System.Collections.Generic.List<PegKicked>(); n.Bus.Subscribe<PegKicked>(e=>kicks.Add(e));
 int hits=0; n.Bus.Subscribe<PegHit>(e=>{ if(e.Effect==PegEffect.Kicker) hits++; });
 ChainGained Last()=>n.Gains[n.Gains.Count-1];

 var c=new ChainId(n.Ids.Next()); var s=n.Ids.Next(); var r=n.Ids.Next();
 n.Bus.Publish(new ThrowReleased(c,s,"stone")); n.Bus.Publish(new RobotLostGrip(r,c,Attribution.FromThrowable(s)));
 Check(fx.Hit(0,PegHitter.Ball,r,c).Outcome==PegOutcome.Kicked && kicks.Count==1 && kicks[0].Socket==0 && kicks[0].HitterId.Equals(r)
       && kicks[0].Hitter==PegHitter.Ball && kicks[0].Chain.Id==c.Id,"a falling ball on a Kicker: kicked, PegKicked says who, where and which chain");
 Check(Last().Cause==ChainGainCause.Peg && Last().ScoreAdded==1 && Near(Last().MultAdded,0f),"the kick adds the peg's score value, no mult by default");
 // Once per peg per hitter; afterwards it's a plain hold for that one, never worth less.
 Check(fx.Hit(0,PegHitter.Ball,r,c).Outcome==PegOutcome.None && kicks.Count==1 && hits==2 && Last().Cause==ChainGainCause.PlainPeg && Last().ScoreAdded==1,
       "the same ball again: no second kick, it scores like a plain hold");
 int gains=n.Gains.Count; fx.Hit(0,PegHitter.Ball,r,c);
 Check(n.Gains.Count==gains,"...with the plain hold's cooldown");
 Check(fx.Hit(0,PegHitter.Stone,s,c).Outcome==PegOutcome.Kicked && kicks.Count==2 && kicks[1].Hitter==PegHitter.Stone,"a stone is kicked too: once per hitter, not once per peg");
 Check(fx.Hit(1,PegHitter.Ball,r,c).Outcome==PegOutcome.Kicked && Last().ScoreAdded==3,"another Kicker kicks the same ball again (level 2: +3)");
 // It feeds the other pegs by contact only: the kicked bodies trigger them as usual.
 Check(fx.Hit(2,PegHitter.Ball,r,c).Outcome==PegOutcome.Bounced && fx.Hit(3,PegHitter.Stone,s,c).Outcome==PegOutcome.Exploded,"kicked bodies still set off a Bouncy and a Bomb");
 Check(n.St.PegTriggers["peg_kicker"][0]==2 && n.St.PegTriggers["peg_kicker"][1]==1,"peg mastery: every kick is a trigger, per level");
 // A split piece is its own hitter.
 var piece=n.Ids.Next(); n.Bus.Publish(new StonePieceLaunched(c,piece,s,2));
 Check(fx.Hit(0,PegHitter.Stone,piece,c).Outcome==PegOutcome.Kicked,"a Splitter's piece is a new hitter: kicked too");
 // No open chain (the end-of-night sweep's balls), and the closed chain.
 int before=kicks.Count;
 Check(fx.Hit(0,PegHitter.Ball,n.Ids.Next(),ChainId.None).Outcome==PegOutcome.None && kicks.Count==before,"a ball outside a chain: nothing");
 fx.Dispose(); tally.Dispose();

 // Night over: nothing.
 var n2=new Night(new NightGoal(new[]{1000},1,0),null,pegs); var fx2=new PegEffects(n2.Bus,n2.St,n2.Tr,pegs,n2.Ids);
 n2.St.Sockets[0].PegId="peg_kicker"; n2.St.Sockets[0].Level=1; n2.Play(0);
 Check(n2.St.Ended && fx2.Hit(0,PegHitter.Ball,n2.Ids.Next(),ChainId.None).Outcome==PegOutcome.None,"once the night has ended: no kick");
 fx2.Dispose();

 // --- Which way (KickShot): the socket decides ---
 foreach(var x in new[]{-1.7f,-1.1f,-0.55f}) Check(KickShot.Side(KickSide.AwayFromNearerWall,x)==1 && KickShot.Side(KickSide.AwayFromNearerWall,-x)==-1,$"a hold {-x} left of the middle kicks right, {-x} right of it kicks left");
 Check(KickShot.Side(KickSide.AwayFromNearerWall,0f)==1 && KickShot.Side(KickSide.AwayFromNearerWall,-0.0001f)==1 && KickShot.Side(KickSide.AwayFromNearerWall,0.0001f)==1,"the middle hold always kicks right, rounding or not");
 Check(KickShot.Side(KickSide.TowardNearerWall,-1.7f)==-1 && KickShot.Side(KickSide.TowardNearerWall,1.7f)==1,"Toward Nearer Wall is the other way round");
 Check(KickShot.Side(KickSide.AlwaysLeft,-1.7f)==-1 && KickShot.Side(KickSide.AlwaysRight,1.7f)==1,"Always Left / Right ignore the socket");

 // --- How (KickShot.Velocity) ---
 (float x,float y,float speed) Shot(int side,float impact,float height){ KickShot.Velocity(side,3f,0.25f,impact,15f,15f,height,out var vx,out var vy); return (vx,vy,MathF.Sqrt(vx*vx+vy*vy)); }
 var right=Shot(1,4f,0f); var left=Shot(-1,4f,0f);
 Check(right.x>0f && Near(right.x,-left.x) && Near(right.y,left.y) && Near(right.speed,4f),"3 + a quarter of the incoming 4 = 4; left mirrors right");
 Check(Shot(1,8f,0f).speed>Shot(1,2f,0f).speed+1f,"a harder hit flies clearly faster");
 Check(Shot(1,4f,1f).y>Shot(1,4f,0f).y && Shot(1,4f,-1f).y<Shot(1,4f,0f).y,"hit on top flies higher, hit from below flatter");
 bool sideways=true; for(float h=-1f;h<=1f;h+=0.1f){ var v=Shot(1,5f,h); if(v.x<=MathF.Abs(v.y)) sideways=false; }
 Check(sideways,"with the default numbers it's more sideways than up or down, wherever it's hit");
 KickShot.Velocity(1,3f,0f,0f,60f,45f,1f,out var steepX,out _);
 Check(steepX>0f,"even the steepest settings still kick to its side");
}
}
