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
   Check(S(ShelfPick.For(three,new[]{"splitter","bouncy"},2))=="splitter,bouncy","shelf: a saved pick keeps its order (first = leaves next)");
   Check(S(ShelfPick.For(new[]{"bouncy","bomb"},new[]{"splitter","bomb"},2))=="bomb,bouncy","shelf: a type not owned (any more) drops out, an owned one fills the place");
   Check(S(ShelfPick.For(three,new[]{"bomb","bomb","splitter"},2))=="bomb,splitter" && S(ShelfPick.For(three,three,1))=="bouncy" && ShelfPick.For(null,three,2).Count==0,
         "shelf: doubles count once, a smaller shelf keeps the first, nothing owned = empty");
   var shelf=ShelfPick.For(three,null,2);
   Check(ShelfPick.NextOut(shelf,three)=="bouncy" && ShelfPick.NextOut(shelf,new[]{"bouncy","bomb"})==null,"next out: the longest there — nobody when everything owned fits");
   var r=ShelfPick.Pick(shelf,three,"splitter");
   Check(r.Kind==ShelfPickKind.Swapped && r.In=="splitter" && r.Out=="bouncy" && S(r.Shelf)=="bomb,splitter" && S(shelf)=="bouncy,bomb",
         "pick a type that's off a full shelf: it comes in, the longest there leaves — and the result names both");
   var m=ShelfPick.Pick(shelf,three,"bomb");
   Check(m.Kind==ShelfPickKind.NextOut && S(m.Shelf)=="bomb,bouncy" && S(ShelfPick.Pick(m.Shelf,three,"splitter").Shelf)=="bouncy,splitter",
         "pick a type that's on it: it's the next to leave — so the player decides who goes (any pair can be reached)");
   Check(ShelfPick.Pick(new[]{"bouncy","bomb"},new[]{"bouncy","bomb"},"bomb").Kind==ShelfPickKind.Kept,"everything fits: a click changes nothing");
   Check(ShelfPick.Pick(shelf,new[]{"bouncy","bomb"},"splitter").Kind==ShelfPickKind.Refused && ShelfPick.Pick(new string[0],three,"bomb").Kind==ShelfPickKind.Refused,
         "a locked type, or no shelf: refused");

   var plan=new CampaignPlan(new[]{"n1","n2","n3"},new[]{"bomb","splitter",null},new[]{"bouncy"});
   var bus=new EventBus(); var prog=new Progression(bus,null); var p=prog.Profile;
   Check(S(plan.ShelfFor(p,2))=="bouncy","campaign shelf, a new save: the starting type");
   prog.SetShelf(new[]{"bouncy"}); p.Dawns["n1"]=1;
   Check(S(plan.ShelfFor(p,2))=="bouncy,bomb","a dawn unlocks a type and there's room: it's on the shelf by itself");
   p.Dawns["n2"]=1;
   Check(S(plan.ShelfFor(p,2))=="bouncy,bomb","the third type waits beside a full shelf");

   // The save.
   prog.SetShelf(ShelfPick.Pick(plan.ShelfFor(p,2),plan.UnlockedPegs(p),"splitter").Shelf);
   Check(p.HasProgress && ProfileJson.Read(ProfileJson.Write(p),out var back,out _)==ProfileReadResult.Ok && S(back.Shelf)=="bomb,splitter" && S(plan.ShelfFor(back,2))=="bomb,splitter",
         "the pick is saved and read back, in order");
   Check(ProfileJson.Read("{\"version\":1,\"campaign\":{\"night\":2,\"dawns\":{\"n1\":1,\"n2\":3}},\"tower\":[\"barn\"]}",out var old,out _)==ProfileReadResult.Ok
         && old.Shelf.Count==0 && S(plan.ShelfFor(old,2))=="bouncy,bomb" && old.Tower.Count==1,
         "a save from before the shelf pick: loads, keeps everything, and gets the default shelf");
   Check(ProfileJson.Read("{\"version\":1,\"shelf\":\"bomb\"}",out _,out _)==ProfileReadResult.Corrupt && ProfileJson.Read("{\"version\":1,\"shelf\":[3]}",out _,out _)==ProfileReadResult.Corrupt
         && ProfileJson.Read("{\"version\":1,\"shelf\":[\"\"]}",out _,out _)==ProfileReadResult.Corrupt && ProfileJson.Read("{\"version\":1,\"tower\":[\"\"]}",out _,out _)==ProfileReadResult.Corrupt,
         "a damaged shelf (or tower) is reported, never half-loaded");
   Check(ProfileJson.Read("{\"version\":1,\"shelf\":null}",out var none,out _)==ProfileReadResult.Ok && none.Shelf.Count==0,"\"shelf\": null reads as never picked");
   prog.Dispose(); }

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
