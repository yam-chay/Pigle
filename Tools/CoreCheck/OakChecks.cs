using System;
using System.Collections.Generic;
using System.Linq;
using Piglings.EditorTools;
using Piglings.Events; using Piglings.Meta; using Piglings.Rules; using Piglings.Runtime; using Piglings.Simulation;

// The oak (#164): its rules on the tree the tool writes, the save, and what each ability does in the Rules.
partial class P{
static OakPlan TheOak()=>new OakPlan(OakTable.Groups.Select(g=>new OakGroup(g.id,g.title,g.opensAtHung)),
 OakTable.Nodes.Select(n=>new OakNode(n.Id,n.Group,n.Step,n.Price,n.OrElse,n.NeedsAnyOf,n.Title,n.Line)));
static string J(IEnumerable<string> ids)=>string.Join(" ",ids);
static string J(IEnumerable<OakNode> nodes)=>string.Join(" ",nodes.Select(n=>n.Id));

static void OakChecks(){ OakRuleChecks(); OakSaveChecks(); OakNightChecks(); OakSameChecks(); }

static void OakRuleChecks(){
 var o=TheOak(); var no=new List<string>();
 Check(o.Problems().Count==0&&o.Nodes.Count==10&&o.Groups.Count==3,"oak: the starting tree has ten abilities on three limbs and nothing wrong with it");
 // Every oak that can be reached with 15 apples, by hanging one at a time.
 var seen=new Dictionary<string,List<string>>(); var todo=new Queue<List<string>>(); todo.Enqueue(no); seen[""]=no; bool legal=true,three=true,backOk=true,gate=true,dead=true; int most=0;
 while(todo.Count>0){ var h=todo.Dequeue(); var open=o.Open(h); three&=open.Select(n=>n.Group+n.Step).Distinct().Count()<=3&&open.Select(n=>n.Group).Distinct().Count()<=3; most=Math.Max(most,o.PriceOf(h));
  legal&=J(o.Keep(h,15))==J(h)&&o.PriceOf(h)<=15&&h.All(id=>o.Find(id).OrElse==""||!h.Contains(o.Find(id).OrElse));
  foreach(var n in o.Nodes){ var why=o.CanHang(n.Id,h,15); var s=o.StateOf(n.Id,h);
   dead&=(why==OakRefusal.None||why==OakRefusal.NotEnoughApples)==(s==OakState.Open)&&(s==OakState.Hung)==h.Contains(n.Id);
   if(why==OakRefusal.None){ gate&=n.Group!="dare"||o.PriceOf(h)>=4||h.Any(i=>o.Find(i).Group=="dare"); var next=new List<string>(h){n.Id}; var key=J(next.OrderBy(i=>i)); if(!seen.ContainsKey(key)){ seen[key]=next; todo.Enqueue(next); } } }
  foreach(var id in h){ var back=o.ComingBack(id,h); var left=h.Where(i=>!back.Contains(i)).ToList(); backOk&=back[0]==id&&J(o.Keep(left,15))==J(left)&&back.All(b=>b==id||o.Find(b).Group==o.Find(id).Group&&o.Find(b).Step>o.Find(id).Step); } }
 Check(legal&&seen.Count>50,$"oak: every one of the {seen.Count} oaks 15 apples can hang is legal: needs met, never both halves of a choice, never more than the apples");
 Check(three,"oak: never more than three choices open, one a limb"); Check(dead,"oak: open is exactly what could be hung if there were apples for it");
 Check(gate,"oak: DARE opens at four hung apples"); Check(backOk,"oak: taking one back leaves a legal oak, and only what stood on it comes back with it");
 Check(most==15&&o.PriceOf(o.Nodes.Select(n=>n.Id))>15&&!seen.Values.Any(h=>h.Contains("peg3")&&h.Contains("onemore")&&h.Contains("slide")),"oak: 15 apples never buy everything: with the third peg, either ONE MORE or LANDSLIDE stays off");
 Check(new[]{"goggles onemore wind peg2 grease slide","windup onemore bag peg2 peg3","bag peg2 peg3 thief slide"}.All(b=>o.PriceOf(b.Split(' '))==15&&J(o.Keep(b.Split(' '),15))==b),"oak: the three whole builds cost exactly 15");
 Check(J(o.Open(no))=="goggles windup"&&J(o.Open(new[]{"windup"}))=="onemore bag wind"&&J(o.Open(new[]{"windup","wind"}))=="onemore peg2"&&J(o.Open(new[]{"windup","onemore"}))=="bag wind grease thief","oak: it opens step by step: AIM, then BUILD with one apple up, then DARE");
 Check(o.StateOf("goggles",new[]{"windup"})==OakState.PassedOver&&o.CanHang("goggles",new[]{"windup"},15)==OakRefusal.OtherHangs&&o.CanHang("peg3",no,15)==OakRefusal.Locked&&o.CanHang("nobody",no,15)==OakRefusal.Unknown&&o.CanHang("onemore",new[]{"windup"},4)==OakRefusal.NotEnoughApples&&o.CanHang("onemore",new[]{"windup"},5)==OakRefusal.None,"oak: it says why something can't be hung");
 Check(J(o.ComingBack("wind",new[]{"goggles","wind","peg2","grease","peg3"}))=="wind peg2 peg3"&&o.ComingBack("bag",new[]{"wind"}).Count==0,"oak: SECOND WIND back brings the second and third peg back, and leaves the rest");
 Check(J(o.Keep(new[]{"peg3","future_thing","peg2","bag","wind","wind","slide","goggles"},15))=="bag goggles peg2 peg3"&&o.Keep(new[]{"slide","peg3","onemore"},15).Count==0&&o.Keep(null,15).Count==0,"oak: unknown, doubled, both-halves and unsupported ids in a save are dropped, the rest stays");
 Check(J(o.Keep(new[]{"windup","onemore","bag","peg2"},6))=="windup onemore","oak: fewer apples than it cost: the first ones hung stay");
 // New abilities are data: the rules take the sketch's four-step limbs, an either/or at the tip, and one that only one side names.
 var big=new OakPlan(new[]{new OakGroup("a","A",0)},new[]{new OakNode("a1","a",1,1,"a2"),new OakNode("a2","a",1,1),new OakNode("b","a",2,1,null,new[]{"a1","a2"}),new OakNode("c1","a",3,2,"c2",new[]{"b"}),new OakNode("c2","a",3,2,"c1",new[]{"b"}),new OakNode("d1","a",4,3,"d2",new[]{"c1","c2"}),new OakNode("d2","a",4,5,"d1",new[]{"c1","c2"})});
 Check(big.Problems().Count==0&&big.StateOf("a1",new[]{"a2"})==OakState.PassedOver&&J(big.Open(new[]{"a2","b","c1"}))=="d1 d2"&&J(big.ComingBack("b",new[]{"a2","b","c1","d2"}))=="b c1 d2","oak: a longer limb with a choice at its tip works from data alone");
 var broken=new OakPlan(new[]{new OakGroup("a","A",0)},new[]{new OakNode("x","a",1,1,"gone"),new OakNode("x","a",1,1),new OakNode("y","b",1,1),new OakNode("z","a",2,1,null,new[]{"gone"})});
 Check(broken.Nodes.Count==2&&broken.Problems().Count==3&&new OakPlan().Open(no).Count==0,"oak: broken data is left out and named, and no data is an empty oak");
}

static void OakSaveChecks(){
 var plan=new CampaignPlan(Enumerable.Range(1,15).Select(i=>$"night_{i}").ToArray());
 PlayerProfile Load(string json){ return ProfileJson.Read(json,out var p,out _)==ProfileReadResult.Ok?p:null; }
 // An older save: no word of the oak. Its apples are there the first time it is read.
 var old=Load("{\"version\":1,\"campaign\":{\"night\":7,\"dawns\":{\"night_1\":4,\"night_2\":1,\"night_7\":2,\"night_gone\":1}}}");
 Check(old!=null&&OakTree.EarnedBy(old,plan)==3,"oak: an older save has an apple for each of its nights already won, once each; a night no longer in the campaign gives none");
 Check(!ProfileJson.Write(new PlayerProfile()).Contains("oak"),"oak: a save without anything hung is written as before");
 bool can=true; var bus=new EventBus(); var prog=new Progression(bus,old); int told=0;
 var tree=new OakTree(TheOak(),()=>prog.Profile,()=>plan,()=>can); tree.Changed+=()=>told++;
 Check(tree.ApplesFree==3&&!tree.Hang("onemore")&&tree.Hang("goggles")&&!tree.Hang("windup")&&tree.Hang("wind")&&tree.ApplesFree==0&&told==2&&tree.CanHang("peg2")==OakRefusal.NotEnoughApples,"oak: hanging spends apples, tells once each, and refuses what it can't");
 var back=Load(ProfileJson.Write(prog.Profile)); Check(back!=null&&J(back.Oak)=="goggles wind"&&J(ProfileJson.Copy(prog.Profile).Oak)=="goggles wind","oak: what hangs, and its order, goes through the save");
 can=false; Check(!tree.TakeBack("wind")&&!tree.TakeAllBack()&&tree.CanHang("peg2")==OakRefusal.NightIsOn&&told==2,"oak: nothing changes while the night is on"); can=true;
 prog.RecordNightResult("night_3",true); prog.RecordNightResult("night_3",true); prog.RecordNightResult("night_4",false); Check(tree.ApplesFree==1,"oak: a night won twice gives one apple, a lost one none");
 Check(tree.TakeBack("goggles")&&J(tree.Hung)=="wind"&&tree.ApplesFree==2&&tree.StateOf("wind")==OakState.Hung&&J(tree.Open.Select(n=>n.Id))=="goggles windup peg2","oak: AIM can be taken back whole while BUILD stays up");
 Check(tree.TakeAllBack()&&tree.ApplesFree==4&&tree.ApplesHung==0&&told==4,"oak: all back is free");
 // Bad and future data never costs the save.
 foreach(var bad in new[]{"5","\"goggles\"","null","{\"a\":1}","[5,null,\"\",\"goggles\",\"goggles\",\"from_the_future\"]"}){ var p=Load("{\"version\":1,\"weapons\":{\"stone\":{\"directHits\":137}},\"campaign\":{\"night\":0,\"dawns\":{\"night_1\":1}},\"oak\":"+bad+"}");
  Check(p!=null&&p.DirectHits("stone")==137&&TheOak().Keep(p.Oak,1).All(id=>id=="goggles"),$"oak: \"oak\": {bad} costs nothing but the oak"); }
 var gift=new PlayerProfile{GiftApples=15}; var g2=Load(ProfileJson.Write(gift)); Check(g2.GiftApples==15&&OakTree.EarnedBy(g2,plan)==15&&g2.Origin==""&&Load("{\"version\":1,\"debug\":{\"apples\":-4}}").GiftApples==0,"oak: the debug panel's apples are kept apart, in the debug section");
 Check(ProfileEdits.EditedOrigin("")=="debug edit"&&ProfileEdits.EditedOrigin("debug edit")=="debug edit"&&ProfileEdits.EditedOrigin("scenario A")=="scenario A (edited)"&&ProfileEdits.EditedOrigin("scenario A (edited)")=="scenario A (edited)","the label of an edited save");
}

static void OakNightChecks(){
 // --- ONE MORE ---
 { var n=new Night(new NightGoal(new[]{100000},10,0),new ScoreCurve(10,10,0,1f)); n.Tr.Prepare(n.Tr.Curve,1); var mastery=new MasteryTally(n.Bus,n.St); var pts=new PointsTally(n.Bus,n.St);
   var miss=n.Throw(0); bool none=!n.Tr.CanJoin(out _,out _); n.Bus.Publish(new ThrowableRemoved(miss.stone,miss.chain));
   var t=n.Throw(1); var b=n.Ids.Next(); n.Bus.Publish(new RobotLostGrip(b,t.chain,Attribution.FromRobotBall(t.robots[0],0)));   // depth 1: ×2
   bool can=n.Tr.CanJoin(out var chain,out int depth); int stones=n.St.StonesLeft; var s=n.Ids.Next(); n.Bus.Publish(new StoneJoinedChain(chain,s,"stone",depth));
   Check(none&&can&&chain.Id==t.chain.Id&&depth==1&&n.St.StonesLeft==stones-1&&n.St.ThrowsUsed==3&&n.St.Hours[0].Throws==3&&!n.Tr.CanJoin(out _,out _),"ONE MORE: a throw while wolfbots fall goes into their chain, at its depth; it costs a stone; one a chain, and never into one with nobody falling");
   var piece=n.Ids.Next(); n.Bus.Publish(new StonePieceLaunched(chain,piece,s,0)); Check(n.Tr.StoneDepth(chain,piece)==1&&n.Tr.StoneDepth(chain,t.stone)==0,"ONE MORE: its pieces are as deep as it is");
   var c=n.Ids.Next(); n.Bus.Publish(new RobotLostGrip(c,chain,Attribution.FromThrowable(s,depth))); var d=n.Ids.Next(); n.Bus.Publish(new RobotLostGrip(d,chain,Attribution.FromRobotBall(c,1)));
   n.Settle(t); n.Bus.Publish(new RobotRemoved(b,chain,RemovalReason.HitGround)); n.Bus.Publish(new RobotRemoved(c,chain,RemovalReason.HitGround)); n.Bus.Publish(new RobotRemoved(d,chain,RemovalReason.HitGround)); n.Bus.Publish(new ThrowableRemoved(piece,chain)); bool open=n.Tr.IsOpen(chain); n.Bus.Publish(new ThrowableRemoved(s,chain));
   var last=n.Chains[n.Chains.Count-1]; Check(open&&!n.Tr.IsOpen(chain)&&last.RobotsDropped==4&&last.MaxDepth==2&&last.Total==(10+10+10+10+10+10)*3,$"ONE MORE: one chain, both stones' base, four wolfbots, three links: 60 × 3 (got {last.Total})");
   Check(n.St.WeaponHits["stone"]==2&&n.St.PointsBySource.Values.Sum()==last.Total+10,"ONE MORE: its hits count for the stone's mastery and its points are shared out"); }
 // --- SECOND PEG, THIRD PEG, BAG ---
 { PegSetup Pegs(int hour,int bag,int copies)=>new PegSetup(new (PegType,int)[]{(new PegType("bouncy",followUps:1),copies)},hour,6,bag);
   foreach(int per in new[]{2,3}){ var n=new Night(new NightGoal(new[]{20,100000},10,1),null,Pegs(per,0,9)); n.Play(1); int placed=0; while(n.St.Phase==NightPhase.PegPlacement&&n.Ref.PlacePeg(placed,"bouncy")) placed++; Check(placed==per+1&&n.St.Phase==NightPhase.Running,$"{(per==2?"SECOND":"THIRD")} PEG: {per} pegs in an hour's round, and the follow-up as always"); }
   Night Dusk(PegSetup p){ var n=new Night(new NightGoal(new[]{20,100000},10,1),null,p); n.Ref.Dispose(); n.St.Phase=NightPhase.Dusk; n.Ref=new NightReferee(n.Bus,n.St,n.Tr,new NightGoal(new[]{20,100000},10,1),p,false); n.Phases.Clear(); n.Stones.Clear(); return n; }
   var b=Dusk(Pegs(1,1,3)); b.Ref.Begin(); bool round=b.St.Phase==NightPhase.PegPlacement&&b.St.PegThrowsLeft==1&&!b.St.WallMoving&&b.St.Hour==1&&b.Hours.Count==0&&b.Stones.Count==0;
   bool put=b.Ref.PlacePeg(2,"bouncy"); Check(round&&put&&b.St.Phase==NightPhase.Running&&b.St.Hour==1&&b.St.StonesLeft==10&&b.St.PendingPegRounds==0&&b.Phases.Count==3&&b.Phases[0].From==NightPhase.Dusk&&b.Phases[0].To==NightPhase.Running,"BAG: one peg before anyone climbs, then hour 1: no new hour, no refill, no follow-up");
   b.Play(1); Check(b.St.Hour==2&&b.St.PegThrowsLeft==1&&b.St.StonesLeft==10,"BAG: the first hour's round comes as always after it");
   var e=Dusk(new PegSetup(null,1,6,1)); e.Ref.Begin(); Check(e.St.Phase==NightPhase.Running&&e.Phases.Count==1,"BAG: with no peg on the shelf the night just begins"); }
 // --- SECOND WIND ---
 { var setup=new PegSetup(new (PegType,int)[]{(new PegType("bomb",effect:PegEffect.Bomb,cooldowns:new[]{20f}),1),(new PegType("bouncy",effect:PegEffect.Bouncy,multBonuses:new[]{1f}),1)},1,4);
   var n=new Night(new NightGoal(new[]{100000},10,0),null,setup); var fx=new PegEffects(n.Bus,n.St,n.Tr,setup,n.Ids,4); int again=0,charged=0; n.Bus.Subscribe<PegsReadyAgain>(_=>again++); n.Bus.Subscribe<PegRecharged>(_=>charged++);
   n.Ref.SetSocket(0,"bomb",1); n.Ref.SetSocket(1,"bouncy",1); var t=n.Throw(3);
   bool boom=fx.Hit(0,PegHitter.Stone,t.stone,t.chain).Outcome==PegOutcome.Exploded&&fx.Hit(1,PegHitter.Stone,t.stone,t.chain).Outcome==PegOutcome.Bounced; bool used=n.St.Sockets[0].IsSpent&&fx.Hit(1,PegHitter.Stone,t.stone,t.chain).Outcome==PegOutcome.None&&again==0;
   n.Bus.Publish(new RobotLostGrip(n.Ids.Next(),t.chain,Attribution.FromThrowable(t.stone))); bool ready=again==1&&charged==1&&fx.Hit(0,PegHitter.Stone,t.stone,t.chain).Outcome==PegOutcome.Exploded&&fx.Hit(1,PegHitter.Stone,t.stone,t.chain).Outcome==PegOutcome.Bounced;
   for(int i=0;i<6;i++) n.Bus.Publish(new RobotLostGrip(n.Ids.Next(),t.chain,Attribution.FromThrowable(t.stone))); Check(boom&&used&&ready&&again==1&&n.St.Sockets[0].IsSpent,"SECOND WIND: the fourth in a chain makes the used bomb and the used Bouncy ready again, once a chain"); }
 // --- LANDSLIDE ---
 { var n=new Night(new NightGoal(new[]{100000},10,0)); var slide=new Landslide(n.Bus,n.St,n.Tr,3,0.9f); int slides=0,deep=-1; bool someone=false; var fell=new List<GameId>();
   n.Bus.Subscribe<LandslideStarted>(e=>{ slides++; deep=e.Depth; if(someone) for(int i=0;i<e.Count;i++){ var r=n.Ids.Next(); fell.Add(r); n.Bus.Publish(new RobotLostGrip(r,e.Chain,Attribution.FromRobotBall(e.Robot,e.Depth))); n.Bus.Publish(new RobotHitPastLine(r,e.Chain,0.5f,0f,0f)); } });
   var t=n.Throw(2); n.Bus.Publish(new RobotHitPastLine(t.robots[0],t.chain,0.2f,0f,0f)); bool alone=slides==1&&n.Tr.DroppedIn(t.chain)==2; someone=true; n.Bus.Publish(new RobotHitPastLine(t.robots[1],t.chain,0.2f,0f,0f));
   Check(alone&&slides==2&&deep==0&&fell.Count==3&&n.Tr.DroppedIn(t.chain)==5&&n.Tr.DepthOf(t.chain,fell[0])==1,"LANDSLIDE: three more fall one link deeper, once a chain; with nobody near it isn't used up, and their own line hits start no other");
   n.Bus.Publish(new RobotHitPastLine(t.robots[0],ChainId.None,0.2f,0f,0f)); Check(slides==2,"LANDSLIDE: nothing outside a chain"); }
 // --- STOP THIEF ---
 { var n=new Night(new NightGoal(new[]{100000},3,0)); var a=n.Ids.Next(); n.Bus.Publish(new RobotBreached(a)); bool taken=n.St.StonesLeft==2&&n.St.StonesStolen==1; var t=n.Throw(0);
   n.Bus.Publish(new RobotLostGrip(a,t.chain,Attribution.FromThrowable(t.stone))); n.Bus.Publish(new ThiefCaught(a,t.chain)); n.Bus.Publish(new ThiefCaught(a,t.chain)); var last=n.Stones[n.Stones.Count-1];
   Check(taken&&n.St.StonesLeft==2&&n.St.StonesStolen==0&&n.St.Hours[0].Stolen==0&&n.St.RobotsReachedTop==1&&last.Cause==StoneChange.Returned&&last.Robot==a,"STOP THIEF: the stone comes back once and isn't counted as stolen; the breach stays one");
   var e=new Night(new NightGoal(new[]{100000},1,0)); var throwIt=e.Throw(0); var poor=e.Ids.Next(); e.Bus.Publish(new RobotBreached(poor)); e.Bus.Publish(new ThiefCaught(poor,throwIt.chain)); Check(e.St.StonesLeft==0,"STOP THIEF: one who found an empty pile brings nothing back"); }
 // --- GOGGLES: the bounce ---
 { ThrowSolver.Bounce(3f,-4f,0f,1f,0.5f,out float x,out float y); ThrowSolver.Bounce(3f,4f,0f,1f,0.5f,out float x2,out float y2); ThrowSolver.Bounce(2f,0f,-0.7071068f,0.7071068f,0f,out float x3,out float y3);
   Check(x==3f&&y==2f&&x2==3f&&y2==4f&&Math.Abs(x3-1f)<1e-4f&&Math.Abs(y3-1f)<1e-4f,"GOGGLES: into the surface comes back times the bounciness, along it stays, and moving away isn't a bounce"); }
 { var st=new NightState(); st.Dropped["wolfbot_jumper"]=12; st.Dropped["wolfbot_basic"]=39; st.Swept["wolfbot_basic"]=5; Check(BalanceTally.Falls(st,false)=="wolfbot_basic:34 wolfbot_jumper:12"&&BalanceTally.Falls(st,true)=="wolfbot_basic:5","balance log: falls by kind, play and sweep apart"); }
}

// No apples, no change: a few hundred random nights through the Rules, once set up as before the oak and once as an empty oak sets them up.
static void OakSameChecks(){
 string Play(int seed,bool oak,NightAbilities with=null){
  var none=with??new NightAbilities(); var rnd=new Random(seed); var types=new (PegType,int)[]{(new PegType("bouncy",effect:PegEffect.Bouncy,multBonuses:new[]{1f,2f}),3),(new PegType("bomb",effect:PegEffect.Bomb,cooldowns:new[]{8f}),2)};
  var goal=new NightGoal(new[]{150,500,1500,4000},8,2); var pegs=oak?new PegSetup(types,1+none.MorePegs,8,none.OpeningPegs):new PegSetup(types,1,8);
  var bus=new EventBus(); var st=new NightState(); var ids=new IdAllocator(); var tr=new ChainTracker(bus,st,new ScoreCurve(10,10,1,1f,0.5f,0.2f,1f,10,30)); if(oak) tr.Prepare(tr.Curve,none.JoinsPerChain);
  var re=new NightReferee(bus,st,tr,goal,pegs,false); var fx=oak?new PegEffects(bus,st,tr,pegs,ids,none.PegsReadyAt):new PegEffects(bus,st,tr,pegs,ids); if(oak) new Landslide(bus,st,tr,none.SlideRobots,none.SlideReach);
  var log=new System.Text.StringBuilder(); bus.Subscribe<ChainScored>(e=>log.Append(e.Total).Append('/').Append(e.MaxDepth).Append(' ')); bus.Subscribe<StonesChanged>(e=>log.Append(e.Cause).Append(e.Count).Append(' ')); bus.Subscribe<NightPhaseChanged>(e=>log.Append(e.To).Append(' ')); bus.Subscribe<PegRecharged>(e=>log.Append('r').Append(e.Socket).Append(' '));
  re.Begin(); var alive=new List<(GameId id,ChainId chain,int depth,bool stone)>(); float now=0f;
  for(int i=0;i<600&&!st.Ended;i++){ now+=0.1f; fx.Advance(0.1f); int what=rnd.Next(10);
   if(st.Phase==NightPhase.PegPlacement){ if(!re.PlacePeg(rnd.Next(8),rnd.Next(2)==0?"bouncy":"bomb")&&!re.CanPlaceAnyPeg) re.EndPlacement(); continue; }
   if(what<2&&st.CanThrow){ var s=ids.Next(); if(oak&&tr.CanJoin(out var into,out int at)){ bus.Publish(new StoneJoinedChain(into,s,"stone",at)); alive.Add((s,into,at,true)); } else { var c=new ChainId(ids.Next()); bus.Publish(new ThrowReleased(c,s,"stone")); alive.Add((s,c,0,true)); } }
   else if(what==2) bus.Publish(new RobotBreached(ids.Next()));
   else if(alive.Count>0){ int k=rnd.Next(alive.Count); var a=alive[k];
    if(what<6){ var r=ids.Next(); bus.Publish(new RobotLostGrip(r,a.chain,a.stone?Attribution.FromThrowable(a.id,a.depth):Attribution.FromRobotBall(a.id,a.depth))); if(rnd.Next(3)==0) bus.Publish(new RobotHitPastLine(r,a.chain,0.5f,0f,0f)); alive.Add((r,a.chain,a.stone?a.depth:a.depth+1,false)); }
    else if(what<8) log.Append(fx.Hit(rnd.Next(8),a.stone?PegHitter.Stone:PegHitter.Ball,a.id,a.chain,now).Outcome).Append(' ');
    else { alive.RemoveAt(k); if(a.stone) bus.Publish(new ThrowableRemoved(a.id,a.chain)); else bus.Publish(new RobotRemoved(a.id,a.chain,RemovalReason.HitGround)); } } }
  return log+$"| {st.Score} {st.Phase} {st.Result} {st.Hour} {st.StonesLeft} {st.StonesStolen}"; }
 bool same=true,other=false; for(int s=0;s<400;s++){ var was=Play(s,false); same&=was==Play(s,true); other|=was!=Play(s,true,new NightAbilities{JoinsPerChain=1,MorePegs=1,PegsReadyAt=4}); }
 Check(same,"no apples: 400 random nights play out exactly as without the oak, event by event"); Check(other,"...and with abilities hung they don't");
}
}
