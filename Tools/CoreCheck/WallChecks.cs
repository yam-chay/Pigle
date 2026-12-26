using System.Collections.Generic;
using Piglings.Events; using Piglings.Meta; using Piglings.Rules; using Piglings.Runtime;

// The walls with a peg each, the handful, and the picked weapon (#149).
partial class P{
static void WallChecks(){
 var bomb=new PegType("peg_bomb",3,true,PegEffect.Bomb,cooldowns:new[]{5f});
 var needle=new PegType("peg_splitter",3,true,PegEffect.Splitter,pieces:new[]{2},maxStonesPerThrow:4);
 var gravity=new PegType("peg_gravity",3,true,PegEffect.Gravity,maxLiftsPerChain:2);
 var bouncy=new PegType("peg_bouncy",3,true,PegEffect.Bouncy,new[]{1f});
 WallRule straw=new WallRule(WallEffect.Burns), wood=new WallRule(WallEffect.Splinters,2,4), brick=new WallRule(WallEffect.BricksUp,1), red=default;
 // Sockets: 0 bomb on straw, 1 needle on wood, 2 gravity on brick, 3 bomb on red, 4 bouncy on straw, 5 needle on brick, 6 empty on wood.
 var pegs=new PegSetup(new[]{(bomb,2),(needle,2),(gravity,1),(bouncy,1)},1,8,new[]{straw,wood,brick,red,straw,brick,wood});
 var n=new Night(Hours(100000),new ScoreCurve(),pegs); var fx=new PegEffects(n.Bus,n.St,n.Tr,pegs,n.Ids); var tally=new MasteryTally(n.Bus,n.St);
 string[] on={"peg_bomb","peg_splitter","peg_gravity","peg_bomb","peg_bouncy","peg_splitter"};
 for(int i=0;i<on.Length;i++){ n.St.Sockets[i].PegId=on[i]; n.St.Sockets[i].Level=1; }
 var fired=new List<WallFired>(); n.Bus.Subscribe<WallFired>(e=>fired.Add(e));
 Check(pegs.WallAt(1).Effect==WallEffect.Splinters && pegs.WallAt(7).Effect==WallEffect.None && pegs.WallAt(-1).Effect==WallEffect.None,"walls: known by socket; past the list, or no socket, is red");

 (ChainId c,GameId s) Throw(){ var c=new ChainId(n.Ids.Next()); var s=n.Ids.Next(); n.Bus.Publish(new ThrowReleased(c,s,"stone")); return (c,s); }
 var down=new List<GameId>(); GameId Fall(ChainId c,Attribution by){ var r=n.Ids.Next(); down.Add(r); n.Bus.Publish(new RobotSpawned(r,"wolf")); n.Bus.Publish(new RobotLostGrip(r,c,by)); return r; }
 var (ch,st)=Throw(); var ball=Fall(ch,Attribution.FromThrowable(st));

 // Straw.
 var burn=fx.Hit(0,PegHitter.Ball,ball,ch);
 Check(burn.Outcome==PegOutcome.Exploded && burn.Wall==WallEffect.Burns && burn.VictimDepth==1 && fired.Count==1 && fired[0].Socket==0,"straw: a bomb burns the floor, its victims as deep as the bomb's own");
 Check(fx.Hit(0,PegHitter.Ball,ball,ch).Wall==WallEffect.None,"straw: a spent bomb burns nothing");
 Check(fx.Hit(3,PegHitter.Ball,ball,ch).Wall==WallEffect.None && fx.Hit(4,PegHitter.Ball,ball,ch).Wall==WallEffect.None && fired.Count==1,"a bomb on red and another peg on straw: exactly as before");

 // Wood.
 var chips=fx.Hit(1,PegHitter.Ball,ball,ch);
 Check(chips.Outcome==PegOutcome.None && chips.Wall==WallEffect.Splinters && chips.WallPieces==2 && chips.WallDepth==1,"wood: a wolfbot on the needle throws 2 splinters, one link deeper than it");
 Check(fx.Hit(1,PegHitter.Ball,ball,ch).Wall==WallEffect.None,"wood: the same wolfbot on the same needle, once");
 var cut=fx.Hit(1,PegHitter.Stone,st,ch);
 Check(cut.Outcome==PegOutcome.Split && cut.NewPieces==1 && cut.Wall==WallEffect.Splinters,"wood: a stone is split and throws splinters too");
 var piece=n.Ids.Next(); n.Bus.Publish(new StonePieceLaunched(ch,piece,st,1));
 Check(fx.Hit(1,PegHitter.Stone,piece,ch).Wall==WallEffect.None,"wood: a stone's new piece throws none at the needle it was born on");
 int more=0; for(int i=0;i<5;i++) if(fx.Hit(1,PegHitter.Ball,Fall(ch,Attribution.FromRobotBall(ball,0)),ch).Wall==WallEffect.Splinters) more++;
 Check(more==2,"wood: 4 touches a chain, however many fall on it");
 Check(fx.Hit(5,PegHitter.Ball,ball,ch).Wall==WallEffect.None && fx.Hit(6,PegHitter.Ball,ball,ch).Wall==WallEffect.None,"a needle on brick, and wood without a needle: nothing");

 // Brick.
 var lift=fx.Hit(2,PegHitter.Ball,ball,ch);
 Check(lift.Outcome==PegOutcome.Flipped && lift.Wall==WallEffect.BricksUp && lift.WallPieces==1,"brick: a lift throws a brick up");
 Check(fx.Hit(2,PegHitter.Ball,ball,ch).Wall==WallEffect.None,"brick: no lift, no brick");
 var a=Fall(ch,Attribution.FromRobotBall(ball,0)); var b=Fall(ch,Attribution.FromRobotBall(ball,0));
 Check(fx.Hit(2,PegHitter.Ball,a,ch).WallPieces==1 && fx.Hit(2,PegHitter.Ball,b,ch).WallPieces==0,"brick: as many as the peg lifts in one chain (2)");

 // The pieces in the chain.
 var shard=n.Ids.Next(); int stones=n.Tr.StonesInFlight(ch), before=n.St.WeaponHits.TryGetValue("stone",out int h)?h:0;
 n.Bus.Publish(new WallPieceLaunched(ch,shard,1));
 Check(n.Tr.StonesInFlight(ch)==stones,"a splinter isn't one of the throw's stones");
 var hit=Fall(ch,Attribution.FromPeg(shard,2));
 Check(n.Tr.DepthOf(ch,hit)==2 && n.St.PegKnocks.TryGetValue("peg_splitter",out int k) && k==1 && (n.St.WeaponHits.TryGetValue("stone",out int h2)?h2:0)==before,
       "what a splinter knocks loose is a link of the chain, counted for the needle and not for the stone");
 Check(n.St.PegTriggers["peg_splitter"][0]==1,"splinters are no extra triggers: only the split was one");
 foreach(var g in down) n.Bus.Publish(new RobotRemoved(g,ch,RemovalReason.HitGround));
 n.Bus.Publish(new ThrowableRemoved(st,ch)); n.Bus.Publish(new ThrowableRemoved(piece,ch));
 Check(n.Tr.IsOpen(ch),"the chain waits for a splinter that is still flying");
 n.Bus.Publish(new WallPieceRemoved(ch,shard));
 Check(!n.Tr.IsOpen(ch),"...and closes when it lands");
 var (c2,s2)=Throw(); var r2=Fall(c2,Attribution.FromThrowable(s2));
 Check(fx.Hit(1,PegHitter.Ball,r2,c2).WallPieces==2,"the next chain starts with all its touches");
 Check(fx.Hit(2,PegHitter.Ball,r2,ChainId.None).Wall==WallEffect.None && fx.Hit(1,PegHitter.Ball,r2,ChainId.None).Wall==WallEffect.None,"a wolfbot outside a chain (the sweep): nothing");
 n.St.Phase=NightPhase.PegPlacement;
 var r3=Fall(c2,Attribution.FromThrowable(s2));
 Check(fx.Hit(1,PegHitter.Ball,r3,c2).Wall==WallEffect.None,"while pegs are being placed the wall is still");
 n.St.Phase=NightPhase.Running;

 // The handful: one throw, and every stone of it counts.
 var (c3,s3)=Throw(); int throws=n.St.ThrowsUsed; var g2=n.Ids.Next(); n.Bus.Publish(new StonePieceLaunched(c3,g2,s3,-1));
 int was=n.St.WeaponHits["stone"]; Fall(c3,Attribution.FromThrowable(g2));
 Check(n.St.WeaponHits["stone"]==was+1 && n.St.ThrowsUsed==throws && n.Tr.StonesInFlight(c3)==2,"gravel: the second stone's hit counts, it's still one throw, and the chain waits for both");
 Check(fx.Hit(5,PegHitter.Stone,g2,c3).Outcome==PegOutcome.Split,"gravel: each of its stones can split");
 fx.Dispose(); tally.Dispose();

 // The save.
 var p=new PlayerProfile(); Check(!ProfileJson.Write(p).Contains("\"weapon\"") && !p.HasProgress,"weapon: never picked, not in the save");
 new Progression(new EventBus(),p).SetWeapon("gravel");
 Check(ProfileJson.Copy(p).EquippedWeapon=="gravel" && p.HasProgress,"weapon: the pick is saved and read back");
 Check(ProfileJson.Read("{\"version\":1,\"weapon\":3}",out _,out _)==ProfileReadResult.Corrupt,"weapon: a save where it isn't text is reported");
}
}
