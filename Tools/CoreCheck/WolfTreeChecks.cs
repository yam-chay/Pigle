using System;
using System.Collections.Generic;
using System.Linq;
using Piglings.EditorTools;
using Piglings.Events; using Piglings.Meta; using Piglings.Rules; using Piglings.Runtime; using Piglings.Simulation;

// The wolf's tree (#164): levels from falls, the tyre, the save's start, the guests in the night's mix, the lent peg, and what a kind gives as he falls.
partial class P{
const string KPlain="wolfbot_basic", KSprings="wolfbot_jumper", KDodger="wolfbot_dodger", KPlungers="wolfbot_plungers", KPath="wolfbot_pathfinder";
static readonly Dictionary<string,int> FirstLeads=new Dictionary<string,int>{[KPlain]=0,[KSprings]=2,[KDodger]=8,[KPlungers]=11,[KPath]=13};
static WolfTreePlan TheWolfTree(int places=1)=>new WolfTreePlan(WolfTreeTable.Kinds.Select(k=>new WolfKind(k.Id,k.Title,k.Place,k.Climbs,FirstLeads[k.Id],k.Levels.Select(l=>new WolfLevel(l.Falls,l.KnockHimOff,l.LetHimClimb)).ToList())),
 new[]{"night_8","night_10","night_13","night_15"},places);

static void WolfTreeChecks(){ WolfTreeRuleChecks(); WolfTreeSaveChecks(); GuestMixChecks(); LentPegChecks(); KindGiftChecks(); }

static void WolfTreeRuleChecks(){
 var plan=TheWolfTree(); var k=plan.Find(KSprings);
 Check(plan.Problems().Count==0&&plan.Kinds.Count==5&&plan.Kinds.All(x=>x.Levels.Count==3&&x.Levels[0].Falls==0&&x.Levels.All(l=>l.KnockHimOff.Length>0&&l.LetHimClimb.Length>0&&l.KnockHimOff.Length<=60&&l.LetHimClimb.Length<=60)),"wolf's tree: five kinds, three levels each, every level with its two short lines");
 Check(plan.Kinds.All(x=>FirstLeads.ContainsKey(x.Id))&&plan.Kinds.Select(x=>x.MetOnNight).SequenceEqual(plan.Kinds.Select(x=>x.MetOnNight).OrderBy(n=>n)),"wolf's tree: in the order they are met; the dish isn't on it");
 int two=k.Levels[1].Falls,three=k.Levels[2].Falls; Check(k.LevelAt(0)==1&&k.LevelAt(two-1)==1&&k.LevelAt(two)==2&&k.LevelAt(three-1)==2&&k.LevelAt(three)==3&&k.LevelAt(int.MaxValue)==3,"wolf's tree: a level comes exactly at its falls, and there is none after the third");
 Check(new WolfTreePlan(new[]{new WolfKind("a","A","","",0,new[]{new WolfLevel(5),new WolfLevel(5)}),new WolfKind("a","twice","","",0,null),new WolfKind("","none","","",0,null)}).Problems().Count==2&&new WolfTreePlan().Kinds.Count==0,"wolf's tree: broken data is named, and no data is an empty tree");
 // The tyre.
 var profile=new PlayerProfile(); string night="night_10",lead=KPlain; int index=9; bool can=true; int told=0;
 var tree=new WolfTree(plan,()=>profile,()=>new WolfTonight(night,index,lead),()=>can); tree.Changed+=()=>told++;
 Check(tree.IsMet(KDodger)&&!tree.IsMet(KPlungers)&&!tree.IsMet("wolfbot_dish")&&tree.NextToMeet.Id==KPlungers&&tree.Leader==KPlain&&tree.IsInviteNight&&tree.Places==1&&tree.Invited.Count==0,"wolf's tree: on night 10 the plungers are the next to meet, and the tyre is empty");
 Check(tree.CanInvite(KPlain)==InviteRefusal.LeadsTonight&&tree.CanInvite(KPlungers)==InviteRefusal.NotMet&&tree.CanInvite("nobody")==InviteRefusal.Unknown&&tree.CanInvite(KSprings)==InviteRefusal.None&&!tree.Invite(KPlain)&&!tree.SendHome(KSprings)&&told==0,"wolf's tree: never tonight's leader and never one he hasn't met");
 Check(tree.Invite(KSprings)&&tree.CanInvite(KSprings)==InviteRefusal.AlreadyInvited&&tree.CanInvite(KDodger)==InviteRefusal.Full&&!tree.Invite(KDodger)&&tree.Invite(KDodger,KSprings)&&J(tree.Invited)==KDodger&&told==2,"wolf's tree: a full tyre: he takes the place and the other goes home");
 can=false; Check(tree.CanInvite(KSprings)==InviteRefusal.NightIsOn&&!tree.Invite(KSprings,KDodger)&&!tree.SendHome(KDodger)&&J(tree.Invited)==KDodger,"wolf's tree: nobody comes or goes while the night is on"); can=true;
 night="night_9"; index=8; Check(tree.Invited.Count==0&&tree.Places==0&&tree.CanInvite(KSprings)==InviteRefusal.NotAnInviteNight,"wolf's tree: no tyre on night 9, and night 10's guest isn't on it");
 tree.InviteAnyNight=true; Check(tree.CanInvite(KSprings)==InviteRefusal.None,"wolf's tree: the debug panel's tyre hangs on any night"); tree.InviteAnyNight=false;
 night="night_10"; index=9; lead=KDodger; Check(tree.Invited.Count==0,"wolf's tree: a saved guest who leads now isn't one"); lead=KPlain; Check(J(tree.Invited)==KDodger&&tree.SendHome(KDodger)&&tree.Invited.Count==0&&!profile.Wolf.Guests.ContainsKey("night_10")&&told==3,"wolf's tree: sent home");
 var both=new WolfTree(TheWolfTree(2),()=>profile,()=>new WolfTonight(night,index,lead),()=>true); Check(both.Invite(KSprings)&&both.Invite(KDodger)&&both.CanInvite(KSprings)==InviteRefusal.AlreadyInvited&&J(both.Invited)==KSprings+" "+KDodger&&J(tree.Invited)==KSprings,"wolf's tree: two places are only data; with one again the first one stays");
 // He was met on a later night: night 8 may have him.
 night="night_8"; index=7; lead=KSprings; Check(tree.CanInvite(KPlungers)==InviteRefusal.NotMet,"wolf's tree: night 8, before the plungers"); profile.Robot(KPlungers).Dropped=3; Check(tree.CanInvite(KPlungers)==InviteRefusal.None,"wolf's tree: once some of them fell they may come to night 8 too");
 // Progress and lines.
 profile=new PlayerProfile(); profile.Robot(KSprings).Dropped=two/2+7; profile.Robot(KSprings).Swept=7;
 Check(tree.FallsOf(KSprings)==two/2&&tree.LevelOf(KSprings)==1&&tree.NextLevelAt(KSprings)==two&&Math.Abs(tree.ProgressOf(KSprings)-0.5f)<0.01f&&tree.KnockHimOff(KSprings)==k.Levels[0].KnockHimOff&&tree.LetHimClimb(KSprings,3)==k.Levels[2].LetHimClimb,"wolf's tree: what the night's end swept down doesn't count; progress goes from level to level");
 WolfTree.SetFalls(profile,KSprings,three+50); Check(tree.LevelOf(KSprings)==3&&tree.NextLevelAt(KSprings)==0&&tree.ProgressOf(KSprings)==1f&&profile.Robot(KSprings).Swept==7,"wolf's tree: the last level is full");
 WolfTree.SetFalls(profile,KSprings,0); WolfTree.SetFalls(profile,KPath,0); Check(tree.LevelOf(KSprings)==1&&tree.FallsOf(KSprings)==0&&profile.Robot(KSprings).KnockedInPlay==three+50&&!profile.Robots.ContainsKey(KPath),"wolf's tree: a reset forgets no fall, it only stops counting them for the tree");
}

static void WolfTreeSaveChecks(){
 var plan=TheWolfTree(); PlayerProfile Load(string json)=>ProfileJson.Read(json,out var p,out _)==ProfileReadResult.Ok?p:null;
 int Level(PlayerProfile p,string id)=>plan.Find(id).LevelAt(WolfTree.FallsIn(p,id));
 // Yam's own numbers, 2026-12-27: thousands of falls from before there was a tree.
 string save="{\"version\":1,\"robots\":{\"wolfbot_basic\":{\"dropped\":1089,\"swept\":84},\"wolfbot_dish\":{\"dropped\":547,\"swept\":37},\"wolfbot_dodger\":{\"dropped\":10,\"swept\":0},\"wolfbot_jumper\":{\"dropped\":767,\"swept\":58},\"wolfbot_pathfinder\":{\"dropped\":9,\"swept\":1},\"wolfbot_plungers\":{\"dropped\":226,\"swept\":16}}}";
 var old=Load(save); Check(!old.Wolf.Begun&&!ProfileJson.Write(old).Contains("wolfTree")&&WolfTree.Begin(old,plan)&&!WolfTree.Begin(old,plan),"wolf's save: an older one gets its start once");
 Check(plan.Kinds.All(k=>Level(old,k.Id)==1)&&WolfTree.FallsIn(old,KPlain)==plan.Find(KPlain).Levels[1].Falls/2&&WolfTree.FallsIn(old,KSprings)==plan.Find(KSprings).Levels[1].Falls/2&&WolfTree.FallsIn(old,KDodger)==10&&WolfTree.FallsIn(old,KPath)==8&&old.Robot(KPlain).Dropped==1089,"wolf's save: thousands of old falls leave every kind on level 1, half way at most, and no count is lost");
 var back=Load(ProfileJson.Write(old)); Check(back.Wolf.Begun&&plan.Kinds.All(k=>WolfTree.FallsIn(back,k.Id)==WolfTree.FallsIn(old,k.Id))&&!WolfTree.Begin(back,plan),"wolf's save: its start goes through the save");
 // A new player.
 var bus=new EventBus(); var prog=new Progression(bus,new PlayerProfile()); WolfTree.Begin(prog.Profile,plan); int need=plan.Find(KPlain).Levels[1].Falls;
 bus.Publish(new NightBanked(MasteryDestination.Lineage,KPlain,MasteryStat.Dropped,need+30,1)); bus.Publish(new NightBanked(MasteryDestination.Lineage,KPlain,MasteryStat.Swept,31,1)); bool almost=Level(prog.Profile,KPlain)==1&&WolfTree.FallsIn(prog.Profile,KPlain)==need-1;
 bus.Publish(new NightBanked(MasteryDestination.Lineage,KPlain,MasteryStat.Dropped,1,1)); var again=ProfileJson.Copy(prog.Profile); Check(almost&&Level(prog.Profile,KPlain)==2&&again.Wolf.Begun&&!WolfTree.Begin(again,plan)&&Level(again,KPlain)==2,"wolf's save: a new one counts every fall of its banked nights from the first");
 again.Wolf.Guests["night_10"]=new List<string>{KSprings,KDodger}; var g=Load(ProfileJson.Write(again)); Check(J(g.Wolf.Guests["night_10"])==KSprings+" "+KDodger,"wolf's save: who was invited, and to which night");
 foreach(var bad in new[]{"5","null","[]","{\"before\":5,\"guests\":[1]}","{\"before\":{\"wolfbot_basic\":-4,\"\":3},\"guests\":{\"night_10\":\"x\",\"night_8\":[5,null,\"\",\"wolfbot_basic\",\"wolfbot_basic\"]}}"}){ var p=Load(save.Substring(0,save.Length-1)+",\"wolfTree\":"+bad+"}"); if(p!=null) WolfTree.Begin(p,plan); Check(p!=null&&p.Wolf.Begun&&p.Robot(KPlain).Dropped==1089&&p.Wolf.Guests.Values.All(l=>J(l)==KPlain),$"wolf's save: \"wolfTree\": {bad} never costs the save"); }
 var none=Load(save); Check(!WolfTree.Begin(none,new WolfTreePlan())&&!none.Wolf.Begun,"wolf's save: with no tree in the campaign nothing is written");
 Check(Enumerable.Range(0,3000).All(n=>plan.Kinds.All(k=>k.LevelAt(plan.FallsToStartWith(k.Id,n))==1))&&new WolfTreePlan(plan.Kinds,null,1,1f).FallsToStartWith(KPlain,9999)==need-1,"wolf's save: no number of old falls starts above level 1, even with the whole head start");
}

// The night's mix as it was before anybody could be invited (studio/test-8, 266a21b), to compare with.
sealed class MixBefore{
 readonly Random _random; readonly List<string> _guests=new List<string>(),_pack=new List<string>(),_ahead=new List<string>(); int _next; public string Lead; public IReadOnlyList<string> Guests=>_guests; public int LeadCards;
 public MixBefore(string lead,IEnumerable<string> kinds,float leadShare,int fewest,int most,int seed){ Lead=lead; _random=new Random(seed); var open=new List<string>(); if(kinds!=null) foreach(var kind in kinds) if(!string.IsNullOrEmpty(kind)&&kind!=lead&&!open.Contains(kind)) open.Add(kind);
  Shuffle(open); fewest=Math.Max(0,fewest); int wanted=_random.Next(fewest,Math.Max(fewest,most)+1); leadShare=Math.Max(0.5f,Math.Min(1f,leadShare)); if(leadShare<0.99f) for(int i=0;i<open.Count&&i<wanted;i++) _guests.Add(open[i]); LeadCards=_guests.Count==0?1:Math.Max(1,(int)Math.Round(_guests.Count*leadShare/(1f-leadShare))); }
 public string Next(){ if(_ahead.Count==0) return Draw(); string kind=_ahead[0]; _ahead.RemoveAt(0); return kind; }
 public string Peek(int ahead){ while(_ahead.Count<=ahead) _ahead.Add(Draw()); return _ahead[ahead]; }
 string Draw(){ if(_guests.Count==0) return Lead; if(_next>=_pack.Count) Deal(); return _pack[_next++]; }
 void Deal(){ bool first=_pack.Count==0; _pack.Clear(); _pack.AddRange(_guests); for(int i=0;i<LeadCards;i++) _pack.Add(Lead); Shuffle(_pack); if(first){ int at=_pack.IndexOf(Lead); _pack[at]=_pack[0]; _pack[0]=Lead; } _next=0; }
 void Shuffle(List<string> list){ for(int i=list.Count-1;i>0;i--){ int j=_random.Next(i+1); (list[i],list[j])=(list[j],list[i]); } } }

static void GuestMixChecks(){
 var all=new[]{KPlain,KSprings,KDodger,KPlungers,KPath}; bool same=true; int nights=0;
 foreach(float share in new[]{0.5f,0.7f,0.8f,0.95f,1f}) for(int fewest=0;fewest<=3;fewest++) for(int seed=0;seed<150;seed++){ int met=1+seed%5; string lead=all[seed%met]; int most=fewest+seed%2; nights++;
  var was=new MixBefore(lead,all.Take(met),share,fewest,most,seed); var now=seed%3==0?new NightMix(lead,all.Take(met),share,fewest,most,seed):new NightMix(lead,all.Take(met),share,fewest,most,seed,seed%3==1?new string[0]:new[]{lead,null,""},0.2f); var look=new Random(seed);
  same&=was.Guests.SequenceEqual(now.Guests)&&was.LeadCards==now.LeadCards; for(int i=0;i<120;i++){ if(look.Next(3)==0){ int far=look.Next(9); same&=was.Peek(far)==now.Peek(far); } same&=was.Next()==now.Next(); } }
 Check(same,$"guests: with nobody invited {nights} nights send exactly the wolfbots they sent before, one by one, looked ahead at or not");
 bool there=true,first=true,half=true,share20=true,peek=true,room=true; double least=1,most2=0;
 for(int seed=0;seed<600;seed++){ int met=2+seed%4; string lead=all[seed%met]; var invited=all.Where(k=>k!=lead).Skip(seed%2).Take(1).ToList(); if(invited.Count==0) invited.Add(all.First(k=>k!=lead)); var m=new NightMix(lead,all.Take(met),0.8f,2,3,seed,invited,0.2f); var other=new NightMix(lead,all.Take(met),0.8f,2,3,seed,invited,0.2f);
  var got=new List<string>(); for(int i=0;i<300;i++){ string soon=other.Peek(i%7); got.Add(m.Next()); if(i%7==0) peek&=soon==got[i]; other.Next(); }
  there&=m.Guests[0]==invited[0]&&got.Take(15).Contains(invited[0]); first&=got[0]==lead; double part=got.Count(k=>k==invited[0])/300.0,leads=got.Count(k=>k==lead)/300.0; half&=leads>=0.5&&leads>=part; share20&=part>0.17&&part<0.23; least=Math.Min(least,leads); most2=Math.Max(most2,leads); room&=m.Guests.Count<=3&&m.Guests.Distinct().Count()==m.Guests.Count; }
 Check(there&&first,"guests: an invited one always comes, in the first pack, and the night still opens with its leader"); Check(share20,"guests: he is one in five");
 Check(half&&room,$"guests: the leader stays the most of them ({least:P0} to {most2:P0}), and an invited one takes a random one's place"); Check(peek,"guests: the walkers on the hill still show who really comes");
 var two=new NightMix(KPlain,all,0.8f,2,3,7,new[]{KPath,KSprings},0.2f); var n2=new List<string>(); for(int i=0;i<600;i++) n2.Add(two.Next()); Check(two.Guests[0]==KPath&&two.Guests[1]==KSprings&&n2.Count(k=>k==KPath)>100&&n2.Count(k=>k==KSprings)>100&&n2.Count(k=>k==KPlain)>=300,"guests: two invited both come, and the leader keeps half");
 var alone=new NightMix(KPlain,new[]{KPlain},1f,0,0,3,new[]{KSprings},0.2f); var n3=new List<string>(); for(int i=0;i<300;i++) n3.Add(alone.Next()); Check(n3.Count(k=>k==KSprings)==60&&new NightMix(KSprings,all,0.8f,2,3,3,new[]{KSprings},0.2f).Next()==KSprings,"guests: also on a night without guests of its own; the leader is never his own guest");
 bool sameOthers=true; for(int seed=0;seed<200;seed++){ var a=new NightMix(KPlain,all,0.8f,2,3,seed); var b=new NightMix(KPlain,all,0.8f,2,3,seed,new[]{a.Guests[0]},0.2f); sameOthers&=a.Guests.OrderBy(x=>x).SequenceEqual(b.Guests.OrderBy(x=>x)); } Check(sameOthers,"guests: inviting one who would have come anyway only gives him a bigger part");
}

static void LentPegChecks(){
 var bouncy=new PegType("peg_bouncy",effect:PegEffect.Bouncy,multBonuses:new[]{1f,2f,3f}); var bomb=new PegType("peg_bomb",effect:PegEffect.Bomb,cooldowns:new[]{8f});
 // Bouncy isn't on this player's shelf.
 var setup=new PegSetup(new (PegType,int)[]{(bomb,3)},1,3,lends:bouncy); var n=new Night(new NightGoal(new[]{60,100000},10,0),null,setup); var fx=new PegEffects(n.Bus,n.St,n.Tr,setup,n.Ids); var tally=new MasteryTally(n.Bus,n.St); int set=0; n.Bus.Subscribe<PegSocketSet>(_=>set++);
 bool put=n.Ref.LendPeg(1,2,1); Check(put&&n.St.Sockets[1].Lent&&n.St.Sockets[1].PegId=="peg_bouncy"&&n.St.Sockets[1].Level==2&&set==1&&!n.Ref.LendPeg(1,1,3)&&!n.Ref.LendPeg(2,1,1)&&!n.Ref.LendPeg(0,0,3)&&!n.Ref.LendPeg(9,1,3)&&n.St.Shelf.Count==1,"PLUNGERS: he leaves a Bouncy peg on an empty hold, one at a time, whatever is on the shelf");
 Check(n.Ref.LendPeg(2,1,2)&&n.St.Sockets[2].Lent,"PLUNGERS: a second one where two may be up");
 var t=n.Throw(1); var hit=fx.Hit(1,PegHitter.Ball,t.robots[0],t.chain); Check(hit.Outcome==PegOutcome.Bounced&&!n.St.PegTriggers.ContainsKey("peg_bouncy"),"PLUNGERS: it bounces and scores like any other, and gives no mastery");
 Check(!n.Ref.IsValidTarget(1,"peg_bomb"),"PLUNGERS: while it is up its hold is taken");
 bool free=false; n.Bus.Subscribe<HourReached>(_=>free=n.St.Sockets.All(s=>s.IsEmpty)); n.Settle(t); if(n.St.Phase!=NightPhase.PegPlacement) n.Play(3);
 Check(n.St.Phase==NightPhase.PegPlacement&&free&&n.St.Sockets.All(s=>s.IsEmpty&&!s.Lent)&&set==4&&n.Ref.IsValidTarget(1,"peg_bomb")&&!n.Ref.LendPeg(1,1,2),"PLUNGERS: with the next hour they are gone before the player looks for a place, and none comes during the round");
 n.Ref.PlacePeg(1,"peg_bomb"); Check(n.St.Phase==NightPhase.Running&&!n.St.Sockets[1].Lent&&!n.Ref.LendPeg(1,1,2)&&n.Ref.LendPeg(0,1,2),"PLUNGERS: the player's own peg is never his");
 n.Ref.SetSocket(0,"peg_bomb",1); Check(!n.St.Sockets[0].Lent&&n.Ref.LendPeg(2,1,1),"PLUNGERS: one that the debug panel changed isn't counted any more");
 Check(!new Night(new NightGoal(new[]{60},10,0),null,new PegSetup(null,1,3)).Ref.LendPeg(0,1,1)&&new PegSetup(null,1,3).Lends==null,"PLUNGERS: with no tree there is nothing to leave"); tally.Dispose();
}

static void KindGiftChecks(){
 var none=new KindPowers(); Check(none.ClimbTimes==1f&&none.WaitTimes==1f&&none.LeapTimes==1f&&none.LeapsInARow==1&&none.OffBalanceTimes==1f&&none.Hits==2&&none.SlipTimes==1f&&none.RestTimes==1f&&none.MassTimes==1f&&none.SizeTimes==1f&&none.GoesThrough==0f&&none.Bounce==0f&&none.HopUp==0f&&none.Swing==0f&&none.PegLevel==0&&none.PegsHeHits==0,"level 1: nothing changes");
 { float x=1.5f,y=-2f; KindLaunch.Apply(ref x,ref y,0f,0f,1); bool still=x==1.5f&&y==-2f; KindLaunch.Apply(ref x,ref y,3f,0f,0); bool up=x==1.5f&&y==3f; x=-1f; y=-2f; KindLaunch.Apply(ref x,ref y,0f,3f,1); Check(still&&up&&x==4f&&y==0f,"gifts: without one the hit's push stays; SPRINGS goes up whatever hit him, DODGER off to the side he leaned to"); }
 // PLUNGERS: two hits as ever, or three.
 { const float dt=0.02f; int Falls(int hits){ var g=new PlungerGrip(0.45f,0.3f,0.2f,hits); int n=0; while(true){ n++; if(!g.Holds(false)) return n; if(!g.Holds(false)) return -1; for(int i=0;i<30;i++) g.Step(dt); } } Check(Falls(2)==2&&Falls(3)==3&&Falls(1)==1&&!new PlungerGrip(0.45f,0.3f,0.2f,3).Holds(true),"PLUNGERS: he falls at his last hit, one stone never counts twice, and a bomb takes him at once"); }
 // DODGER: one leap as ever, or two.
 { const float dt=0.02f; (int leaps,bool offAfter) Leaps(int row){ var d=new HopDodge(1,0f,1.6f,2.4f,0.12f,0.3f,1f,-4f,4f,row); var crowd=new Crowd(); float x=0f; int leaps=0; for(int i=0;i<400;i++){ if(d.Part==DodgePart.Leans){ if(leaps==row) return (leaps,false); d.Go(x,3f,crowd); leaps++; } x+=d.Step(dt,x); if(d.Part==DodgePart.OffBalance) return (leaps,x>=-4f&&x<=4f); } return (leaps,false); } Check(Leaps(1)==(1,true)&&Leaps(2)==(2,true),"DODGER: off balance after his last leap, never past the walls"); }
 // PATHFINDER: down a wall of pins, does he fall into the special peg?
 { var map=new PegMap(); int n=0; map.Resize(28); for(int f=0;f<4;f++) for(int q=0;q<2;q++){ int k=q==1?4:3; for(int i=0;i<k;i++) map.Set(n++,(i-(k-1)/2f)*1.12f,3f+1.6f*f+(q==1?0.54f:1.12f),(f==2&&q==0&&i==2)||(f==1&&q==1&&i==0)); }
   const float dt=0.02f; int Fall(int pegs,int seed){ var r=new Random(seed); float x=(float)r.NextDouble()*3f-1.5f,y=9.2f,vx=(float)r.NextDouble()*3f-1.5f,vy=0f; var aim=new PegAim(pegs); var hit=new HashSet<int>(); for(int i=0;i<600&&y>3f;i++){ vx=aim.Step(dt,x,y,vx,vy,9.81f,map); vy-=9.81f*dt; x+=vx*dt; y+=vy*dt; if(Math.Abs(x)>2f){ x=Math.Sign(x)*2f; vx*=-0.5f; }
      for(int p=0;p<map.Count;p++){ float dx=x-map.X(p),dy=y-map.Y(p),d=(float)Math.Sqrt(dx*dx+dy*dy); if(d>=0.244f||d<1e-6f) continue; dx/=d; dy/=d; x=map.X(p)+dx*0.244f; y=map.Y(p)+dy*0.244f; float v=vx*dx+vy*dy; if(v<0f){ vx-=1.35f*v*dx; vy-=1.35f*v*dy; } if(map.IsSpecial(p)) hit.Add(p); } } return hit.Count; }
   double by0=0,by1=0,by3=0; for(int s=0;s<400;s++){ by0+=Fall(0,s); by1+=Fall(1,s); by3+=Fall(3,s); } by0/=400; by1/=400; by3/=400; Check(by1>by0+0.2&&by3>by1+0.2,$"PATHFINDER: of two special pegs under him he falls into {by0:0.00} by chance, {by1:0.00} when he aims at one, {by3:0.00} at three");
   var empty=new PegMap(); empty.Resize(3); Check(new PegAim(3).Step(dt,0f,5f,1.2f,-3f,9.81f,empty)==1.2f&&new PegAim(0).Step(dt,0f,9f,1.2f,-3f,9.81f,map)==1.2f&&new PegAim(1).At==-1,"PATHFINDER: with no special peg under him he just falls"); }
}
}
