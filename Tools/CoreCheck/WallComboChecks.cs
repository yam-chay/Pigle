using System.Collections.Generic;
using Piglings.Events; using Piglings.Rules; using Piglings.Runtime;

// The walls and their pegs (#149): straw + bomb, wood + splitter, brick + gravity. Who answers, how often, and who gets the credit.
partial class P{
static void WallComboChecks(){
 // Sockets: 0 = Bomb, 1 = Splitter, 2 = Gravity, 3 = Bouncy, 4 = empty.
 var bomb=new PegType("peg_bomb",3,true,PegEffect.Bomb,cooldowns:new[]{5f},scoreValues:new[]{5});
 var needle=new PegType("peg_splitter",3,true,PegEffect.Splitter,pieces:new[]{2},maxStonesPerThrow:12,scoreValues:new[]{1});
 var gravity=new PegType("peg_gravity",3,true,PegEffect.Gravity,scoreValues:new[]{1},maxLiftsPerChain:2);
 var bouncy=new PegType("peg_bouncy",3,true,PegEffect.Bouncy,new[]{1f});
 var straw=new WallRule(WallReaction.Burn,PegEffect.Bomb);
 var wood=new WallRule(WallReaction.ThrowPieces,PegEffect.Splitter,anyTouch:true,pieces:2,maxPerChain:4);
 var brick=new WallRule(WallReaction.ThrowPieces,PegEffect.Gravity,pieces:1);
 var pegs=new PegSetup(new[]{(bomb,1),(needle,1),(gravity,1),(bouncy,1)},1,5);
 var n=new Night(Hours(100000),new ScoreCurve(),pegs); var fx=new PegEffects(n.Bus,n.St,n.Tr,pegs,n.Ids); var tally=new MasteryTally(n.Bus,n.St);
 string[] on={"peg_bomb","peg_splitter","peg_gravity","peg_bouncy"};
 for(int i=0;i<4;i++){ n.St.Sockets[i].PegId=on[i]; n.St.Sockets[i].Level=1; }
 var said=new List<WallReacted>(); n.Bus.Subscribe<WallReacted>(e=>said.Add(e));
 var booms=new List<BombExploded>(); n.Bus.Subscribe<BombExploded>(e=>booms.Add(e));
 int Triggers(string id)=>n.St.PegTriggers.TryGetValue(id,out var t)?t[0]:0;
 int Of(IDictionary<string,int> d,string id)=>d.TryGetValue(id,out int x)?x:0;
 GameId Robot(){ var id=n.Ids.Next(); n.Bus.Publish(new RobotSpawned(id,"wolfbot")); return id; }
 (ChainId ch,GameId st) Throw(){ var ch=new ChainId(n.Ids.Next()); var st=n.Ids.Next(); n.Bus.Publish(new ThrowReleased(ch,st,"stone")); return (ch,st); }
 GameId Fall(ChainId ch,Attribution by){ var r=Robot(); n.Bus.Publish(new RobotLostGrip(r,ch,by)); return r; }

 // --- Straw: the bomb's own explosion gets the floor ---
 var (c,s)=Throw();
 Check(fx.Hit(0,PegHitter.Stone,s,c).Wall.Reaction==WallReaction.None && said.Count==0 && booms.Count==1,"a bomb on red: only the bomb");
 fx.Advance(5f);
 var burn=fx.Hit(0,PegHitter.Stone,s,c,wall:straw);
 Check(burn.Outcome==PegOutcome.Exploded && burn.Wall.Reaction==WallReaction.Burn && burn.Wall.Source.Equals(booms[1].Explosion) && burn.Wall.VictimDepth==1,"straw: the bomb still goes off, and the floor burns as the same explosion, as deep");
 int hits=Of(n.St.WeaponHits,"stone"), knocks=Of(n.St.PegKnocks,"peg_bomb");
 var v=Fall(c,Attribution.FromPeg(burn.Wall.Source,burn.Wall.VictimDepth));
 Check(Of(n.St.WeaponHits,"stone")==hits+1 && Of(n.St.PegKnocks,"peg_bomb")==knocks+1 && n.Tr.DepthOf(c,v)==1,"who burns is the bomb's knock, and the stone's hit when the stone set it off");
 Check(Triggers("peg_bomb")==2,"one explosion is one trigger, however many burn");
 Check(fx.Hit(0,PegHitter.Stone,s,c,wall:straw).Wall.Reaction==WallReaction.None && said.Count==1,"a spent bomb sets nothing alight");
 fx.Advance(5f);
 var byBall=fx.Hit(0,PegHitter.Ball,v,c,wall:straw);
 hits=Of(n.St.WeaponHits,"stone"); Fall(c,Attribution.FromPeg(byBall.Wall.Source,byBall.Wall.VictimDepth));
 Check(byBall.Wall.VictimDepth==2 && Of(n.St.WeaponHits,"stone")==hits,"set off by a falling wolfbot: one deeper, and no hit for the stone");
 Check(fx.Hit(3,PegHitter.Stone,s,c,wall:straw).Wall.Reaction==WallReaction.None && fx.Hit(4,PegHitter.Stone,s,c,wall:straw).Wall.Reaction==WallReaction.None,"another peg or an empty hold on straw: as on red");

 // --- Wood: any touch of the needle, once per body, four a chain ---
 (c,s)=Throw(); said.Clear(); int before=Triggers("peg_splitter");
 var split=fx.Hit(1,PegHitter.Stone,s,c,wall:wood);
 Check(split.Outcome==PegOutcome.Split && split.Wall.Pieces==2 && !said[0].ByTouchAlone && Triggers("peg_splitter")==before+1,"wood: a stone splits and throws splinters, one trigger");
 var piece=n.Ids.Next(); n.Bus.Publish(new StonePieceLaunched(c,piece,s,1));
 Check(fx.Hit(1,PegHitter.Stone,piece,c,wall:wood).Wall.Pieces==0,"the new piece, born on the needle, throws none");
 var r1=Fall(c,Attribution.FromThrowable(s)); int score=n.St.Score;
 var touch=fx.Hit(1,PegHitter.Ball,r1,c,wall:wood);
 Check(touch.Outcome==PegOutcome.None && touch.Wall.Pieces==2 && touch.Wall.VictimDepth==1 && said[said.Count-1].ByTouchAlone && Triggers("peg_splitter")==before+2 && n.St.Score==score+1,
       "a falling wolfbot on the needle: no split, but splinters, and the needle triggered (its score, its mastery)");
 Check(fx.Hit(1,PegHitter.Ball,r1,c,wall:wood).Wall.Pieces==0,"the same wolfbot rattling on it: once");
 Check(fx.Hit(1,PegHitter.Ball,Fall(c,Attribution.FromThrowable(s)),c).Wall.Pieces==0,"a needle on red ignores wolfbots, as today");
 int more=0; for(int i=0;i<6;i++) if(fx.Hit(1,PegHitter.Ball,Fall(c,Attribution.FromThrowable(s)),c,wall:wood).Wall.Pieces>0) more++;
 Check(more==2,"four times a chain at most");
 int peg=Of(n.St.PegKnocks,"peg_splitter"); Fall(c,Attribution.FromPeg(touch.Wall.Source,touch.Wall.VictimDepth));
 Check(Of(n.St.PegKnocks,"peg_splitter")==peg+1,"who a splinter knocks loose is the needle's knock");
 var (c2,s2)=Throw();
 Check(fx.Hit(1,PegHitter.Stone,s2,c2,wall:wood).Wall.Pieces==2,"the next chain starts fresh");
 Check(fx.Hit(1,PegHitter.Ball,n.Ids.Next(),ChainId.None,wall:wood).Wall.Pieces==0,"a wolfbot of the end-of-night sweep throws none");

 // --- Brick: with every lift, so the peg's own limit holds ---
 (c,s)=Throw(); int lifted=0,bricks=0;
 for(int i=0;i<5;i++){ var x=fx.Hit(2,PegHitter.Ball,Fall(c,Attribution.FromThrowable(s)),c,wall:brick); if(x.Outcome==PegOutcome.Flipped) lifted++; bricks+=x.Wall.Pieces; }
 Check(lifted==2 && bricks==2,"brick: one a lift, two lifts a chain");

 // --- The chain waits for a flying piece, and is still scored when only the piece was left ---
 (c,s)=Throw(); var hit=fx.Hit(2,PegHitter.Stone,s,c,wall:brick); var flying=n.Ids.Next();
 n.Bus.Publish(new WallPieceLaunched(c,flying)); int stones=n.Tr.StonesInFlight(c);
 n.Bus.Publish(new ThrowableRemoved(s,c));
 Check(n.Tr.IsOpen(c) && stones==1,"a brick in the air keeps its chain open, and is no stone");
 int dropped=n.Tr.DroppedIn(c); var last=Fall(c,Attribution.FromPeg(hit.Wall.Source,hit.Wall.VictimDepth));
 n.Bus.Publish(new WallPieceRemoved(c,flying));
 Check(n.Tr.DroppedIn(c)==dropped+1 && n.Tr.IsOpen(c),"...what it knocks loose joins the chain");
 n.Bus.Publish(new RobotRemoved(last,c,RemovalReason.HitGround));
 Check(!n.Tr.IsOpen(c),"...and it closes when that one lands");

 Check(!default(WallRule).IsOn && !new WallRule(WallReaction.Burn,PegEffect.Plain).IsOn && !new WallRule(WallReaction.ThrowPieces,PegEffect.Gravity).IsOn,"switched off, no partner, or no pieces: the wall adds nothing");
 // --- Gravel: a handful is one throw, and every stone of it counts for its own weapon ---
 var gc=new ChainId(n.Ids.Next()); var g1=n.Ids.Next(); int throws=n.St.ThrowsUsed, stoneHits=Of(n.St.WeaponHits,"stone");
 n.Bus.Publish(new ThrowReleased(gc,g1,"gravel")); var g2=n.Ids.Next(); n.Bus.Publish(new StonePieceLaunched(gc,g2,g1,-1));
 fx.Advance(5f); Fall(gc,Attribution.FromThrowable(g1)); Fall(gc,Attribution.FromThrowable(g2));
 Check(Of(n.St.WeaponHits,"gravel")==2 && Of(n.St.WeaponHits,"stone")==stoneHits && n.St.ThrowsUsed==throws+1,"gravel: both stones' hits are gravel's, none the stone's, and it is one throw");
 var fire=fx.Hit(0,PegHitter.Stone,g2,gc,wall:straw); Fall(gc,Attribution.FromPeg(fire.Wall.Source,fire.Wall.VictimDepth));
 Check(fire.Wall.Reaction==WallReaction.Burn && Of(n.St.WeaponHits,"gravel")==3,"...a floor its second stone set alight is gravel's too");
 Check(fx.Hit(1,PegHitter.Stone,g1,gc,wall:wood).Outcome==PegOutcome.Split && fx.Hit(1,PegHitter.Stone,g2,gc,wall:wood).Outcome==PegOutcome.Split,"...each of its stones can split");
 n.Bus.Publish(new ThrowableRemoved(g1,gc)); Check(n.Tr.IsOpen(gc) && n.Tr.StonesInFlight(gc)==1,"...and the chain waits for the last one");

 // --- The pick in the save ---
 var p=new Piglings.Meta.PlayerProfile(); Check(!Piglings.Meta.ProfileJson.Write(p).Contains("\"weapon\"") && !p.HasProgress,"weapon: never picked, not in the save");
 Check(Piglings.Meta.ProfileJson.Read(Piglings.Meta.ProfileJson.Write(p),out var old,out _)==Piglings.Meta.ProfileReadResult.Ok && old.EquippedWeapon=="","an old save without a pick loads: the campaign's own stone");
 new Piglings.Meta.Progression(new EventBus(),p).SetWeapon("gravel");
 Check(Piglings.Meta.ProfileJson.Copy(p).EquippedWeapon=="gravel" && p.HasProgress,"weapon: the pick is saved and read back");
 fx.Dispose(); tally.Dispose();
}
}
