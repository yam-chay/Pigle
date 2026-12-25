using System;
using System.Collections.Generic;
using Piglings.Events; using Piglings.Meta; using Piglings.Presentation; using Piglings.Rules; using Piglings.Runtime; using Piglings.Simulation;

// #107 / #108: the barn hub — the night map's rule (which nights can be picked), the picker spots' camera frames, the shelf
// pick and its save, changing the night in place, the tower's change and the glow's shape.
partial class P{
static void BarnHubChecks(){
 // --- The night map: Locked / Open / Won, from the save's dawns (CampaignPlan.StatusOf) ---
 { var plan=new CampaignPlan(new[]{"n1","n2","n3","n4"});
   var bus=new EventBus(); var prog=new Progression(bus,null); var p=prog.Profile;
   Check(plan.StatusOf(p,0)==NightStatus.Open && plan.StatusOf(p,1)==NightStatus.Locked && plan.StatusOf(p,3)==NightStatus.Locked,
         "night map, a new save: night 1 open, the rest locked");
   Check(plan.CanPlay(p,0) && !plan.CanPlay(p,1),"night map: only open (or won) nights can be picked");
   p.Dawns["n1"]=1;
   Check(plan.StatusOf(p,0)==NightStatus.Won && plan.StatusOf(p,1)==NightStatus.Open && plan.StatusOf(p,2)==NightStatus.Locked,
         "a dawn on night 1: it's won, night 2 opens (the Next night rule), night 3 stays locked");
   p.Dawns["n3"]=2;
   Check(plan.StatusOf(p,2)==NightStatus.Won && plan.StatusOf(p,3)==NightStatus.Open,
         "a dawn saved on a night counts as won even if the night before it isn't (a debug edit) — and opens the next");
   p.CurrentNight=1; p.Dawns.Remove("n1");
   Check(plan.StatusOf(p,1)==NightStatus.Open && plan.CanPlay(p,1),"the night the save is on is always open — the player is never stuck");
   Check(plan.StatusOf(p,-1)==NightStatus.Locked && plan.StatusOf(p,4)==NightStatus.Locked && !plan.CanPlay(p,9),
         "night map: outside the campaign = locked, never picked");
   Check(new CampaignPlan(new string[0]).StatusOf(p,0)==NightStatus.Locked,"no nights: nothing to pick");
   prog.Dispose(); }

 // --- The picker spots: a frame that sits to one side (CameraPose.X) ---
 { var barn=new CameraPose(1.16f,1.15f); var spot=new CameraPose(1f,0.6f,-1.5f);
   Check(barn.X==0f,"the whole-barn frames keep x = 0 (where the camera stands): nothing changes for Night / Doors / Barn room / Tower");
   var mid=CameraFraming.Between(barn,spot,0.5f);
   Check(Math.Abs(mid.X+0.75f)<1e-5f && Math.Abs(mid.Y-1.08f)<1e-5f && Math.Abs(mid.Size-0.875f)<1e-5f,
         "between: x moves with y and size (halfway is halfway)");
   Check(CameraFraming.Between(spot,barn,1f).X==0f,"back to the barn room: x lands exactly on 0");
   Check(Math.Abs(CameraFraming.Distance(new CameraPose(1f,1f,-3f),new CameraPose(5f,2f,0f))-5f)<1e-5f,
         "move distance counts sideways too (3 across, 4 down = 5): the descent from the night map gets its time");
   Check(CameraFraming.Distance(new CameraPose(2f,1f),new CameraPose(6f,3f))==4f,"x = 0 frames: the distance is the height difference, as before"); }
 { var s=CameraFraming.Spot(-1f,1.2f,0.4f,0.5f,0.3f,0.5f);
   Check(Math.Abs(s.X+1.5f)<1e-5f && s.Y==1.2f && Math.Abs(s.Size-0.6f)<1e-5f,
         "spot: centred on the thing (x relative to the camera's home), its half height + 50% padding");
   Check(Math.Abs(CameraFraming.Spot(0f,0f,0.1f,0.5f,0.8f,0f).Size-0.8f)<1e-5f,"spot: a small thing never zooms closer than Min Size");
   Check(CameraFraming.Spot(0f,0f,-0.4f,-1f,0f,0f).Size>0f,"spot: bad numbers (negative height / padding) still give a usable frame"); }

 // --- The shelf: which peg types go into the night (ShelfPick, CampaignPlan.ShelfFor) ---
 { string S(IReadOnlyList<string> l)=>string.Join(",",l);
   var three=new[]{"bouncy","bomb","splitter"};
   Check(S(ShelfPick.For(three,new string[0],2))=="bouncy,bomb","shelf: never picked → the first owned types, as many as fit");
   Check(S(ShelfPick.For(new[]{"bouncy"},null,2))=="bouncy","shelf: one type owned, two fit → just that one");
   Check(S(ShelfPick.For(three,new[]{"splitter","bouncy"},2))=="splitter,bouncy","shelf: a saved pick, in the order it was saved (#125: the hand gives it one)");
   Check(S(ShelfPick.For(three,new[]{"splitter"},2))=="splitter","shelf: a place left empty stays empty — nothing fills it behind the player's back");
   Check(S(ShelfPick.For(new[]{"bouncy","bomb"},new[]{"splitter","bomb"},2))=="bomb" && S(ShelfPick.For(new[]{"bouncy","bomb"},new[]{"splitter"},2))=="bouncy,bomb",
         "shelf: a type not owned (any more) drops out; if nothing is left of the pick, the default — never an empty shelf");
   Check(S(ShelfPick.For(three,new[]{"bomb","bomb","splitter"},2))=="bomb,splitter" && S(ShelfPick.For(three,three,2))=="bouncy,bomb" && ShelfPick.For(null,three,2).Count==0,
         "shelf: doubles count once, never more than fit, nothing owned = empty");
   var shelf=ShelfPick.For(three,null,2);
   var full=ShelfPick.Pick(shelf,three,"splitter",2);
   Check(full.Kind==ShelfPickKind.Full && !full.Changed && S(full.Shelf)=="bouncy,bomb","a third type on a full shelf: nothing changes, one has to come off first");
   var off=ShelfPick.Pick(shelf,three,"bouncy",2); var on=ShelfPick.Pick(off.Shelf,three,"splitter",2);
   Check(off.Kind==ShelfPickKind.TakenOff && off.Changed && off.Peg=="bouncy" && S(off.Shelf)=="bomb" && on.Kind==ShelfPickKind.PutIn && S(on.Shelf)=="bomb,splitter" && S(shelf)=="bouncy,bomb",
         "take one off, put another in: the swap, one switch at a time");
   Check(ShelfPick.Pick(off.Shelf,three,"bomb",2).Kind==ShelfPickKind.LastOne && S(ShelfPick.Pick(off.Shelf,three,"bomb",2).Shelf)=="bomb","the only type in can't come off: the night needs one");
   Check(ShelfPick.Pick(shelf,new[]{"bouncy","bomb"},"splitter",2).Kind==ShelfPickKind.Refused,"a locked type: refused");
   { bool undone=true, reach=true, never=true;
     var seen=new HashSet<string>(); var todo=new Queue<List<string>>(); todo.Enqueue(shelf); seen.Add(S(shelf));
     while(todo.Count>0){ var s=todo.Dequeue(); if(s.Count==0||s.Count>2) never=false;
       foreach(var id in three){ var one=ShelfPick.Pick(s,three,id,2); if(!one.Changed){ if(S(one.Shelf)!=S(s)) undone=false; continue; }
         if(S(ShelfPick.Pick(one.Shelf,three,id,2).Shelf)!=S(s)) undone=false;
         if(seen.Add(S(one.Shelf))) todo.Enqueue(new List<string>(one.Shelf)); } }
     foreach(var pair in new[]{"bouncy,bomb","bouncy,splitter","bomb,splitter"}) if(!seen.Contains(pair)) reach=false;
     Check(undone,"from every shelf: a second click on the same type always undoes the first, and a refused click changes nothing");
     Check(reach && never,"every pair can be reached by clicking, and the shelf is never empty or over-full"); }
   Check(ShelfPick.Places(three,2)==2 && ShelfPick.Places(new[]{"bouncy"},2)==1 && ShelfPick.Places(null,2)==0,"places: as many as fit, but none the player has nothing to put in");

   var plan=new CampaignPlan(new[]{"n1","n2","n3"},new[]{"bomb","splitter",null},new[]{"bouncy"});
   var bus=new EventBus(); var prog=new Progression(bus,null); var p=prog.Profile;
   Check(S(plan.ShelfFor(p,2))=="bouncy","campaign shelf, a new save: the starting type");
   p.Dawns["n1"]=1;
   Check(S(plan.ShelfFor(p,2))=="bouncy,bomb","never picked: a dawn's type joins while there's room");
   p.Dawns["n2"]=1;
   Check(S(plan.ShelfFor(p,2))=="bouncy,bomb","the third type stays beside a full shelf…");
   Check(S(plan.NewPegs(p))=="bomb,splitter","…and says so: unlocked types the player hasn't seen in the picker are new, the starting one never is");
   prog.MarkPegsSeen(plan.NewPegs(p)); prog.MarkPegsSeen(new[]{"bomb"});
   Check(plan.NewPegs(p).Count==0 && p.SeenPegs.Count==2 && S(plan.ShelfFor(p,2))=="bouncy,bomb","after a visit nothing is new, and seeing a type doesn't put it on the shelf");

   // The save.
   prog.SetShelf(ShelfPick.Pick(ShelfPick.Pick(plan.ShelfFor(p,2),plan.UnlockedPegs(p),"bouncy",2).Shelf,plan.UnlockedPegs(p),"splitter",2).Shelf);
   var saved=ProfileJson.Read(ProfileJson.Write(p),out var back,out _);
   Check(p.HasProgress && saved==ProfileReadResult.Ok && S(back.Shelf)=="bomb,splitter" && S(plan.ShelfFor(back,2))=="bomb,splitter",
         "the pick is saved and read back");
   Check(S(back.SeenPegs)=="bomb,splitter" && plan.NewPegs(back).Count==0,"what's been seen is saved too");
   Check(ProfileJson.Read("{\"version\":1,\"campaign\":{\"night\":2,\"dawns\":{\"n1\":1,\"n2\":3}},\"tower\":[\"barn\"]}",out var old,out _)==ProfileReadResult.Ok
         && old.Shelf.Count==0 && S(plan.ShelfFor(old,2))=="bouncy,bomb" && old.Tower.Count==1,
         "a save from before the shelf pick: loads, keeps everything, and gets the default shelf");
   Check(S(plan.NewPegs(old))=="bomb,splitter","…and its unlocked types show as new once: that player has never seen the picker");
   Check(ProfileJson.Read("{\"version\":1,\"seenPegs\":[1]}",out _,out _)==ProfileReadResult.Corrupt,"damaged seenPegs: reported");
   Check(ProfileJson.Read("{\"version\":1,\"shelf\":\"bomb\"}",out _,out _)==ProfileReadResult.Corrupt && ProfileJson.Read("{\"version\":1,\"shelf\":[3]}",out _,out _)==ProfileReadResult.Corrupt
         && ProfileJson.Read("{\"version\":1,\"shelf\":[\"\"]}",out _,out _)==ProfileReadResult.Corrupt && ProfileJson.Read("{\"version\":1,\"tower\":[\"\"]}",out _,out _)==ProfileReadResult.Corrupt,
         "a damaged shelf (or tower) is reported, never half-loaded");
   Check(ProfileJson.Read("{\"version\":1,\"shelf\":null}",out var none,out _)==ProfileReadResult.Ok && none.Shelf.Count==0,"\"shelf\": null reads as never picked");
   prog.Dispose(); }

 // --- The peg picker's frame: every peg in view and clear of the panel (CameraFraming.SpotBeside) ---
 { // TestNight's numbers: the v2 board (720×300 px at 400 a unit, scaled 0.95 × 0.9) at (0, 1.793); its holes' columns and rows;
   // a hanging peg is 160 px at 350 a unit × Peg Scale 0.3. The panel starts at 0.56 of the frame (BarnHubTools ▸ PanelLeft).
   const float cx=0f, cy=1.793f, w=720f/400f*0.95f, h=300f/400f*0.9f, peg=160f/350f*0.3f/2f, wide=16f/9f, panel=0.56f;
   float[] columns={44.7f,102f,159.3f,216.7f,274f,331.3f,388.7f,446f,503.3f,560.7f,618f,675.3f}, rows={81.9f,194.1f};
   bool Clear(float aspect,out CameraPose f){ f=CameraFraming.SpotBeside(cx,cy,w/2f,h/2f,0.6f,0.6f,0f,0.03f,panel-0.03f,aspect,wide);
     float box=Math.Min(aspect,wide)*f.Size, left=f.X-aspect*f.Size, panelAt=f.X-box+panel*2f*box; bool ok=true;
     foreach(var px in columns) foreach(var py in rows){ float x=cx-w/2f+px/400f*0.95f, y=cy+h/2f-py/400f*0.9f;
       if(x-peg<left||x+peg>panelAt||y+peg>f.Y+f.Size||y-peg<f.Y-f.Size) ok=false; }
     return ok && cx-w/2f>left && cx+w/2f<panelAt; }
   Check(Clear(wide,out var frame),$"16:9: all 24 peg places of all three types — and the whole board — are in the picture and left of the panel ({frame})");
   Check(Clear(16f/10f,out _) && Clear(21f/9f,out _) && Clear(4f/3f,out _) && Clear(9f/16f,out _),"16:10, 21:9, 4:3 and portrait windows too");
   var before=CameraFraming.Spot(cx,cy,h/2f,0.6f,0.6f,0f);
   Check(cx-w/2f+44.7f/400f*0.95f-peg<before.X+0.373f-wide*before.Size,"(the old frame did cut Bouncy's first peg off: this check would have caught it)");
   var tall=CameraFraming.SpotBeside(-0.5f,0.8f,0.2f,0.5f,0.6f,0.6f,0f,0.03f,0.53f,wide,wide);
   Check(Near(tall.Size,0.8f) && tall.X>-0.5f,"a tall, narrow thing (the pig) is still framed by its height, left of the panel"); }

 // --- Another night (or shelf) in place, before the night begins (Prepare) ---
 { var bus=new EventBus(); var st=new NightState(); var tr=new ChainTracker(bus,st);
   var a=new PegType("bouncy"); var b=new PegType("bomb",effect:PegEffect.Bomb,cooldowns:new[]{5f});
   var rf=new NightReferee(bus,st,tr,new NightGoal(new[]{100},5,0),new PegSetup(new[]{(a,2)},1,14),startImmediately:false);
   var fx=new PegEffects(bus,st,tr,rf.Pegs,new IdAllocator());
   int scoreSeen=-1; bus.Subscribe<ChainGained>(e=>scoreSeen=st.Score);   // a view, subscribed after the Rules as in the scene
   bool ok=tr.Prepare(new ScoreCurve(stoneBase:40)) && rf.Prepare(new NightGoal(new[]{50,120,300},7,2),new PegSetup(new[]{(b,3)},1,21));
   fx.Prepare(rf.Pegs);
   Check(ok && st.Phase==NightPhase.Dusk && st.StonesLeft==7 && st.Sockets.Length==21 && st.Shelf.Count==1 && st.Shelf[0].PegId=="bomb" && st.Shelf[0].Count==3
         && rf.Goal.ThresholdCount==3 && rf.NextThreshold==50,"Prepare in Dusk: the other night's hours, stones, sockets and shelf");
   rf.Begin();
   var c=new ChainId(new GameId(900)); bus.Publish(new ThrowReleased(c,new GameId(901),"stone"));
   Check(st.Score==40 && scoreSeen==40,"after Prepare the night plays with the new curve, and views still see the state the Rules just wrote");
   Check(!rf.Prepare(new NightGoal(new[]{9},1,0),null) && rf.Goal.ThresholdCount==3 && st.Sockets.Length==21 && !tr.Prepare(null),
         "once the night runs (or a chain is open) Prepare is refused and changes nothing");
   fx.Dispose(); rf.Dispose(); tr.Dispose(); }

 // --- The tower turning into another night's (TowerChangeTimeline) ---
 { bool Smooth(TowerChangeTimeline l){ float last=l.RoofY(0f); for(float t=0f;t<=l.Duration+0.1f;t+=0.002f){ float y=l.RoofY(t); if(Math.Abs(y-last)>0.06f) return false; last=y; } return true; }
   var taller=new TowerChangeTimeline(6.2f,9.4f,0,2,0.45f,0.2f,0.4f,0.14f,0.16f);
   var shorter=new TowerChangeTimeline(9.4f,6.2f,2,0,0.45f,0.2f,0.4f,0.14f,0.16f);
   var same=new TowerChangeTimeline(6.2f,6.2f,0,0,0.45f,0.2f,0.4f,0.14f,0.16f);
   Check(Near(taller.RoofY(0f),6.2f) && Near(taller.RoofY(taller.Duration),9.4f) && Near(shorter.RoofY(0f),9.4f) && Near(shorter.RoofY(shorter.Duration),6.2f),
         "tower change: the roof starts on the old tower and ends on the new one");
   Check(Smooth(taller) && Smooth(shorter) && Smooth(same),"tower change: the roof never jumps, the rebuild included");
   Check(taller.InAt(taller.SwapAt,0)==1f && taller.InAt(taller.SwapAt,1)==1f && taller.InAt(taller.LandStarts,0)==0f && taller.InAt(taller.LandStarts,1)==0f,
         "a taller tower: new floors start outside at the rebuild and are all in before the roof lands");
   Check(shorter.OutAt(shorter.LiftEnds,0)==0f && shorter.OutAt(shorter.SwapAt,0)==1f && Near(shorter.OutAt(shorter.SwapAt,1),1f) && shorter.OutAt(shorter.LiftEnds+0.1f,0)>0f && shorter.OutAt(shorter.LiftEnds+0.1f,1)==0f,
         "a shorter tower: the top floor goes first, and all are gone before the rebuild takes them away");
   Check(same.RoofY(same.LiftEnds)>6.6f && same.SwapAt==same.LiftEnds && same.LandStarts==same.SwapAt,"the same tower: the roof still lifts and lands — a pick always moves something"); }

 // --- The glow round any outline (RimGlowShape) ---
 { const int n=120; const float ppu=160f, solid=-0.016f*ppu, reach=0.07f*ppu;
   // Two shapes that overlap, like a rig's parts: an even rim must not care.
   var shape=new byte[n*n]; for(int y=0;y<n;y++) for(int x=0;x<n;x++) if((x-50)*(x-50)+(y-60)*(y-60)<=400 || (x>=60 && x<90 && y>=50 && y<70)) shape[y*n+x]=255;
   var glow=RimGlowShape.Glow(shape,n,n,solid,reach);
   bool inside=true, even=true, gone=true;
   for(int y=0;y<n;y++) for(int x=0;x<n;x++){
     float best=float.MaxValue; if(shape[y*n+x]==0) for(int v=0;v<n;v++) for(int u=0;u<n;u++) if(shape[v*n+u]!=0) best=Math.Min(best,(u-x)*(u-x)+(v-y)*(v-y));
     int g=glow[y*n+x];
     if(shape[y*n+x]!=0){ if(g<220) inside=false; continue; }
     float d=(float)Math.Sqrt(best)-0.5f;
     if(Math.Abs(g-255f*RimGlowShape.AlphaAt(d,solid,reach))>1f) even=false;
     if(d>=reach && g!=0) gone=false; }
   Check(inside && even && gone,"glow: the same alpha at the same distance all the way round (checked against every pixel), solid behind the thing, gone past the reach");
   Check(Math.Abs(RimGlowShape.AlphaAt(0f,-0.016f,0.07f)-0.9f)<0.03f && Math.Abs(RimGlowShape.AlphaAt(0.027f,-0.016f,0.07f)-0.5f)<0.01f && RimGlowShape.AlphaAt(0.07f,-0.016f,0.07f)==0f,
         "glow: the materials pile's measured rim — 0.9 at the outline, half at 0.027 units, gone by 0.07");
   var empty=RimGlowShape.Glow(new byte[16],4,4,solid,reach); bool dark=true; foreach(var g in empty) if(g!=0) dark=false;
   Check(dark,"glow: nothing drawn, nothing glows"); }
}
}
