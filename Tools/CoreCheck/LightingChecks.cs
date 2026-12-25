using System;
using Piglings.Presentation;
using Piglings.Simulation;
using Piglings.Events; using Piglings.Rules; using Piglings.Runtime;

// The night lighting (#92): night → dawn (DawnReached, faded) → day (the flow's Daylight). The weights must always add up
// to one look, day must always win, and a light keeps its At Dawn share at dawn and goes out by day.
partial class P{
static void LightingChecks(){
 bool Near(float a,float b)=>Math.Abs(a-b)<1e-5f;
 var n=NightLightBlend.Blend(0f,0f); Check(Near(n.Night,1f)&&Near(n.Dawn,0f)&&Near(n.Day,0f),"lighting: no dawn, no daylight = all night");
 var d=NightLightBlend.Blend(1f,0f); Check(Near(d.Dawn,1f)&&Near(d.Night,0f),"lighting: full dawn at the night frame = all dawn");
 var day=NightLightBlend.Blend(0.3f,1f); Check(Near(day.Day,1f)&&Near(day.Night+day.Dawn,0f),"lighting: daylight 1 = all day, whatever the dawn did (the barn is plain day)");
 bool sums=true; for(float a=-0.5f;a<=1.5f;a+=0.25f) for(float b=-0.5f;b<=1.5f;b+=0.25f){ var w=NightLightBlend.Blend(a,b); if(!Near(w.Night+w.Dawn+w.Day,1f)||w.Night<0f||w.Dawn<0f||w.Day<0f) sums=false; }
 Check(sums,"lighting: the three weights are never negative and always sum to 1 (inputs clamped)");
 Check(Near(NightLightBlend.Blend(0.5f,0f).Mix(0.65f,0.9f,1f),0.775f),"lighting: halfway to dawn, the world's intensity is halfway between night 0.65 and dawn 0.9");
 Check(NightLightBlend.DawnProgress(-1f,2.5f)==0f && NightLightBlend.DawnProgress(0f,2.5f)==0f,"lighting: before DawnReached the dawn fade hasn't started");
 Check(Near(NightLightBlend.DawnProgress(1.25f,2.5f),0.5f) && NightLightBlend.DawnProgress(10f,2.5f)==1f,"lighting: the fade is linear over Dawn Seconds, then holds at 1");
 Check(NightLightBlend.DawnProgress(0.1f,0f)==1f,"lighting: Dawn Seconds 0 = dawn at once (no divide by zero)");
 Check(Near(NightLightBlend.LightShare(n,0.3f),1f) && Near(NightLightBlend.LightShare(d,0.3f),0.3f) && Near(NightLightBlend.LightShare(day,0.3f),0f),
   "lighting: a light is full at night, its At Dawn share at dawn, off by day");
 Check(Near(NightLightBlend.FloorLineIntensity(1.3f,0.45f),0.585f),"lighting: a floor line is its share of the danger line's intensity (1.3 x 0.45)");
 bool weaker=true; for(float s=-0.5f;s<=2f;s+=0.1f){ float f=NightLightBlend.FloorLineIntensity(1.3f,s); if(f<0f||f>1.3f*NightLightBlend.MaxFloorLineShare+1e-5f) weaker=false; }
 Check(weaker && NightLightBlend.MaxFloorLineShare<1f,"lighting: the floor lines can never reach the danger line's strength (share capped below 1, never negative)");
 Check(Near(NightLightBlend.FloorLineIntensity(1.3f,0.45f,true),1.3f) && Near(NightLightBlend.FloorLineIntensity(1.3f,0.45f,false),0.585f),"lighting: Match Danger Line = exactly the danger line's intensity (no cap); off = the capped share");
 Check(NightLightBlend.DangerWarning(6f,float.NegativeInfinity,2.5f)==0f && NightLightBlend.DangerWarning(6f,3f,2.5f)==0f,"lighting: no climbing robot, or one far below, = no danger warning (the danger line looks like the floor lines)");
 Check(Near(NightLightBlend.DangerWarning(6f,4.75f,2.5f),0.5f) && NightLightBlend.DangerWarning(6f,6.3f,2.5f)==1f,"lighting: the warning rises linearly as the highest robot nears the line, full at and above it");
 Check(NightLightBlend.LineLit(0f,true,0.08f,0.35f,0.08f)==1f && Near(NightLightBlend.LineLit(1f,false,0.08f,0.35f,0.175f),0.5f) && NightLightBlend.LineLit(0f,false,0.08f,0.35f,1f)==0f && NightLightBlend.LineLit(0f,true,0f,0f,0f)==1f,"lighting: the warning line comes on fast at a touch, goes out slower, and stays off with no wolfbot past it (#143)");
 Check(NightLightBlend.LineFlare(0f,0.45f,1f,0.5f)==1f && NightLightBlend.LineFlare(0f,0.45f,0f,0.5f)==0.5f && NightLightBlend.LineFlare(0.45f,0.45f,1f,0.5f)==0f && NightLightBlend.LineFlare(float.PositiveInfinity,0.45f,1f,0.5f)==0f,"lighting: the line's bonus flare peaks higher nearer the roof and is over in its time (#143)");
 Check(NightLightBlend.DangerBoost(0f,1.2f,1f,0.5f)==1f,"lighting: no warning = the danger line's own intensity, unboosted");
 Check(Near(NightLightBlend.DangerBoost(1f,1.2f,1f,0.5f),2.2f) && Near(NightLightBlend.DangerBoost(1f,1.2f,0f,0.5f),1.6f),"lighting: full warning pulses between 1 + boost x (1 - depth) and 1 + boost");
 { // the combo flash reads the chain's own count: ChainTracker.DroppedIn, as each wolf's ChainGained is published
  var bus=new EventBus(); var st=new NightState(); var ids=new IdAllocator(); var tr=new ChainTracker(bus,st);
  var ch=new ChainId(ids.Next()); var stone=ids.Next(); var seen=new System.Collections.Generic.List<int>();
  bus.Subscribe<ChainGained>(e=>{ if(e.Cause==ChainGainCause.Wolf) seen.Add(tr.DroppedIn(e.Chain)); });
  bus.Publish(new ThrowReleased(ch,stone,"stone"));
  for(int i=0;i<5;i++) bus.Publish(new RobotLostGrip(ids.Next(),ch,Attribution.FromThrowable(stone)));
  Check(string.Join(",",seen)=="1,2,3,4,5","combo flash: each wolf's ChainGained sees the chain's running count 1..5 (the 5th flashes)");
  Check(tr.DroppedIn(ChainId.None)==0 && tr.DroppedIn(new ChainId(ids.Next()))==0,"combo flash: no chain / a closed chain counts 0");
  tr.Dispose();
 }
 var ms=new[]{5,10};
 Check(NightLightBlend.ComboTier(5,ms,5)==0 && NightLightBlend.ComboTier(10,ms,5)==1,"combo flash: 5 in a chain = the small flash, 10 = the big one");
 Check(NightLightBlend.ComboTier(4,ms,5)==-1 && NightLightBlend.ComboTier(7,ms,5)==-1 && NightLightBlend.ComboTier(0,ms,5)==-1,"combo flash: counts between milestones flash nothing");
 Check(NightLightBlend.ComboTier(15,ms,5)==1 && NightLightBlend.ComboTier(20,ms,5)==1 && NightLightBlend.ComboTier(15,ms,0)==-1,"combo flash: past the last milestone the big flash repeats every Repeat Every (0 = never)");
 Check(NightLightBlend.ComboTier(5,null,5)==-1 && NightLightBlend.ComboTier(5,new int[0],5)==-1,"combo flash: no milestones = no flash");
 Check(NightLightBlend.FlashEnvelope(-0.1f,0.06f,0.45f)==0f && Near(NightLightBlend.FlashEnvelope(0.03f,0.06f,0.45f),0.5f) && Near(NightLightBlend.FlashEnvelope(0.06f,0.06f,0.45f),1f),"combo flash: rises linearly over Attack to full");
 Check(Near(NightLightBlend.FlashEnvelope(0.06f+0.225f,0.06f,0.45f),0.25f) && NightLightBlend.FlashEnvelope(0.6f,0.06f,0.45f)==0f,"combo flash: falls ease-out over Decay (a quarter left halfway), then gone");
 Check(Near(NightLightBlend.FlashEnvelope(0f,0f,0.45f),1f) && NightLightBlend.FlashEnvelope(0.1f,0.06f,0f)==0f,"combo flash: Attack 0 = full at once; Decay 0 = gone after the attack");
 Check(NightLightBlend.ScreenFlash(-0.01f,0.08f,0.5f)==0f && NightLightBlend.ScreenFlash(0f,0.08f,0.5f)==1f && NightLightBlend.ScreenFlash(0.07f,0.08f,0.5f)==1f,"screen flash: pops to full at once and holds for Hold (short)");
 Check(Near(NightLightBlend.ScreenFlash(0.08f+0.25f,0.08f,0.5f),0.25f) && NightLightBlend.ScreenFlash(0.6f,0.08f,0.5f)==0f,"screen flash: then falls ease-out over Decay and is gone after Hold + Decay");
 Check(NightLightBlend.FloorLineIntensity(-1f,0.5f)==0f,"lighting: a negative danger line intensity gives dark floor lines, not negative light");
 // #110 subtle combo styles: photosensitivity, the edge glow and the impact wave ring.
 Check(NightLightBlend.ComboPulseAllowed(0f,float.NegativeInfinity,0.5f) && !NightLightBlend.ComboPulseAllowed(10.3f,10f,0.5f) && NightLightBlend.ComboPulseAllowed(10.5f,10f,0.5f),"combo pulse: the first is always allowed; the next waits Min Gap");
 Check(!NightLightBlend.ComboPulseAllowed(10.3f,10f,0f) && NightLightBlend.ComboPulseAllowed(10.34f,10f,0f),"combo pulse: never closer than 1/3 s whatever the asset says (at most 3 a second)");
 {
  int pulses=0; float last=float.NegativeInfinity; for(int i=0;i<600;i++){ float now=i/60f; if(NightLightBlend.ComboPulseAllowed(now,last,0.34f)){ pulses++; last=now; } }
  Check(pulses<=30,"combo pulse: a milestone every frame for 10 s still gives at most 3 pulses a second");
 }
 Check(NightLightBlend.SoftPulse(-0.1f,0.22f,0.12f,0.7f)==0f && NightLightBlend.SoftPulse(0f,0.22f,0.12f,0.7f)==0f && Near(NightLightBlend.SoftPulse(0.11f,0.22f,0.12f,0.7f),0.5f),"edge boost: starts at 0 and rises smoothly (half at half the attack), no pop");
 Check(NightLightBlend.SoftPulse(0.3f,0.22f,0.12f,0.7f)==1f && Near(NightLightBlend.SoftPulse(0.34f+0.35f,0.22f,0.12f,0.7f),0.25f) && NightLightBlend.SoftPulse(1.1f,0.22f,0.12f,0.7f)==0f,"edge boost: holds, then falls ease-out over Release, then gone");
 Check(NightLightBlend.EdgeGlow(0f,0f,16f/9f,0.7f,5f,1.6f)==0f && NightLightBlend.EdgeGlow(0f,0f,9f/16f,0.7f,5f,1.6f)==0f && NightLightBlend.EdgeGlow(0.5f,0.3f,16f/9f,0.7f,5f,1.6f)==0f,"edge boost: the middle of the screen is never covered, either orientation");
 Check(Near(NightLightBlend.EdgeGlow(1f,0f,16f/9f,0.7f,5f,1.6f),1f) && Near(NightLightBlend.EdgeGlow(0f,-1f,9f/16f,0.7f,5f,1.6f),1f),"edge boost: full at the screen's edges");
 Check(NightLightBlend.EdgeGlow(0.8f,0f,1f,0.55f,5f,1f)<NightLightBlend.EdgeGlow(0.9f,0f,1f,0.55f,5f,1f),"edge boost: grows toward the edge");
 {
  // Aspect-correct: in portrait (9:16, short side = width) the top band is as thick in screen units as the side band.
  // Side: x from the edge inward over half-width (=1 short unit); top: y from the edge over half-height (=16/9 short units).
  float a=9f/16f, side=NightLightBlend.EdgeGlow(1f-0.15f,0f,a,0.7f,5f,1f), top=NightLightBlend.EdgeGlow(0f,1f-0.15f*a,a,0.7f,5f,1f);
  Check(Near(side,top) && side>0f,"edge boost: same band thickness on every edge in portrait (the top band doesn't grow over the pig's hole)");
  float l=16f/9f, side2=NightLightBlend.EdgeGlow(1f-0.15f/l,0f,l,0.7f,5f,1f), top2=NightLightBlend.EdgeGlow(0f,1f-0.15f,l,0.7f,5f,1f);
  Check(Near(side2,top2) && side2>0f,"edge boost: same band thickness on every edge in landscape");
  Check(NightLightBlend.EdgeGlow(0f,1f-0.31f*a,a,0.7f,5f,1f)==0f,"edge boost: Inner 0.7 = a band 30% of the short half, nothing past it");
 }
 {
  // WCAG area: at the default Edge Band 0.25 / top alpha 0.42 the area brightened noticeably stays under a quarter of the screen.
  foreach(float aspect in new[]{16f/9f,9f/16f}){
   int hit=0,all=0; for(int y=0;y<256;y++) for(int x=0;x<256;x++){ float u=(x+0.5f)/128f-1f, v=(y+0.5f)/128f-1f; all++; if(0.42f*NightLightBlend.EdgeGlow(u,v,aspect,0.75f,5f,1.6f)>=0.1f) hit++; }
   Check(hit<all/4,$"edge boost: at the defaults (band 0.25, alpha 0.42, aspect {aspect:0.00}) {100f*hit/all:0}% of the screen gets a noticeable lift, under 25% (not a WCAG general flash)");
  }
 }
 Check(NightLightBlend.WaveWidth(0f,0.3f,0.05f)==0.3f && Near(NightLightBlend.WaveWidth(1f,0.3f,0.05f),0.05f) && NightLightBlend.WaveWidth(0.5f,0.3f,0.05f)<0.3f,"impact wave: the line starts thick and ends thin (a shockwave)");
 {
  var r=NightLightBlend.Ring(2f,0.2f,0.5f);
  Check(Near(r.Inner,1.9f) && Near(r.Outer,2.1f) && Near(r.InnerFade,1.8f) && Near(r.OuterFade,2.2f),"impact wave: a full line Width wide, soft for Softness × Width on each side");
  Check(r.InnerFade>0f,"impact wave: hollow — the ring's inside is empty (not the bomb's filled burst)");
  var z=NightLightBlend.Ring(0.05f,0.3f,0.6f); Check(z.InnerFade==0f && z.Inner==0f,"impact wave: a ring smaller than its line never goes inside out");
 }
 {
  // Sprite fallback (#110 review): ring textures whose outer fade ends exactly at the texture's edge, the same profile as the mesh.
  var e=NightLightBlend.Ring(2f,0.2f,0.5f);
  Check(NightLightBlend.RingAlphaAt(0f,e)==0f && NightLightBlend.RingAlphaAt(2f,e)==1f && Near(NightLightBlend.RingAlphaAt(1.85f,e),0.5f) && NightLightBlend.RingAlphaAt(2.3f,e)==0f,"wave sprite: hollow, full on the line, linear soft edges, nothing outside");
  float r=NightLightBlend.SpriteRingRadius(0.1f,0.6f); var t=NightLightBlend.Ring(r,0.1f*r,0.6f);
  Check(Near(t.OuterFade,1f) && t.InnerFade>0f,"wave sprite: the texture's ring fades out exactly at its edge and stays hollow");
  var ws=new[]{0.4f,0.2f,0.1f,0.04f};
  Check(NightLightBlend.ClosestWidth(ws,0.5f)==0 && NightLightBlend.ClosestWidth(ws,0.03f)==3 && NightLightBlend.ClosestWidth(ws,0.12f)==2 && NightLightBlend.ClosestWidth(null,0.1f)==-1 && NightLightBlend.ClosestWidth(new[]{0f},0.1f)==-1,"wave sprite: shows the closest width (thick to thin as it spreads); none = none");
 }
 {
  // Yam, 2026-12-24: one flash at the chain's close, sized by the chain (milestones 6 / 10 as in his asset).
  var m=new[]{6,10};
  Check(NightLightBlend.ComboCloseRamp(5,m,2f)==-1f && NightLightBlend.ComboCloseRamp(0,m,2f)==-1f,"close flash: a chain under the first milestone flashes nothing");
  Check(NightLightBlend.ComboCloseRamp(6,m,2f)==0f && NightLightBlend.ComboCloseRamp(10,m,2f)==1f && Near(NightLightBlend.ComboCloseRamp(8,m,2f),0.25f) && Near(NightLightBlend.ComboCloseRamp(8,m,1f),0.5f),"close flash: gentle at the first milestone, big at the top, rising like the shake's trauma² (power 2)");
  bool rising=true; float prev=-2f; for(int size=6;size<=40;size++){ float sv=NightLightBlend.Sized(0.2f,0.3f,NightLightBlend.ComboCloseRamp(size,m,2f),NightLightBlend.ComboCloseGrowth(size,m,1.3f,10f)); if(sv<prev-1e-6f) rising=false; prev=sv; }
  Check(rising,"close flash: never gets smaller as the chain gets bigger");
  Check(NightLightBlend.ComboCloseGrowth(10,m,1.3f,10f)==1f && NightLightBlend.ComboCloseGrowth(20,m,1.3f,10f)>1.15f && NightLightBlend.ComboCloseGrowth(1000,m,1.3f,10f)<=1.3f+1e-5f,"close flash: past the top it keeps growing slowly, never past the cap");
  Check(NightLightBlend.ComboCloseGrowth(30,m,1f,10f)==1f && NightLightBlend.ComboCloseRamp(3,new[]{3},2f)==1f && NightLightBlend.ComboCloseRamp(3,null,2f)==-1f,"close flash: cap 1 = no growth; one milestone = full from it; none = never");
  Check(Near(NightLightBlend.Sized(0.2f,0.3f,0f,1f),0.2f) && Near(NightLightBlend.Sized(0.2f,0.3f,1f,1.3f),0.39f),"close flash: per-tier values run from the first entry to the last, times the growth");
 }
 Check(NightLightBlend.TierBlend(float.PositiveInfinity,0.2f)==1f && NightLightBlend.TierBlend(0f,0.2f)==0f && Near(NightLightBlend.TierBlend(0.1f,0.2f),0.5f) && NightLightBlend.TierBlend(0.05f,0f)==1f,"combo takeover: a higher tier blends in smoothly (no radius or alpha jump); 0 s = at once");
 Check(NightLightBlend.WaveSpread(0f,1f)==0f && NightLightBlend.WaveSpread(0.5f,1f)>0.5f && NightLightBlend.WaveSpread(1f,1f)==1f,"impact wave: spreads ease-out (fast start, slow soft end)");
 Check(NightLightBlend.WaveStrength(0f,1f,0.08f)==0f && Near(NightLightBlend.WaveStrength(0.04f,1f,0.08f),0.5f) && NightLightBlend.WaveStrength(1f,1f,0.08f)==0f,"impact wave: fades in over Rise (no pop) and is gone at Seconds");
 Check(NightLightBlend.WaveStrength(0.5f,1f,0.08f)<NightLightBlend.WaveStrength(0.2f,1f,0.08f),"impact wave: fades as it spreads");
 // The big combo's freeze (Yam's director, 2026-12-22): a short beat at the flash's milestones, eased back, never stacked.
 Check(ComboMilestones.Tier(10,ms,5)==NightLightBlend.ComboTier(10,ms,5) && ComboMilestones.Tier(7,ms,5)==NightLightBlend.ComboTier(7,ms,5),"combo freeze: the flash and the freeze share one milestone rule");
 Check(ComboFreeze.ScaleAt(0f,0.35f,0.15f,0f)==0f && ComboFreeze.ScaleAt(0.34f,0.35f,0.15f,0f)==0f,"combo freeze: stopped dead for the whole hold");
 Check(Near(ComboFreeze.ScaleAt(0.35f+0.075f,0.35f,0.15f,0f),0.25f) && ComboFreeze.ScaleAt(0.5f,0.35f,0.15f,0f)==1f && ComboFreeze.ScaleAt(-1f,0.35f,0.15f,0f)==1f,"combo freeze: eases in back to full speed over Ease (a quarter halfway), full before and after");
 Check(Near(ComboFreeze.ScaleAt(0.4f,0.35f,0f,0f),1f) && Near(ComboFreeze.ScaleAt(0.1f,0.35f,0.15f,0.05f),0.05f) && Near(ComboFreeze.ScaleAt(0.1f,0.35f,0.15f,2f),1f),"combo freeze: Ease 0 snaps back; a crawl scale holds; a scale over 1 is clamped (never a speed-up)");
 {
  // The screen flash must peak inside the freeze: its hold (0.08 s) ends before the freeze's 0.35 s does.
  Check(NightLightBlend.ScreenFlash(0.2f,0.08f,0.5f)>0.4f && ComboFreeze.ScaleAt(0.2f,0.35f,0.15f,0f)==0f,"combo freeze: the big flash is still bright while the game is stopped");
  var f=new ComboFreeze();
  Check(!f.IsActive && f.Scale==1f,"combo freeze: idle = full speed");
  Check(!f.TryStart(0f,0f,0.15f,0f,1.5f),"combo freeze: a tier with 0 seconds (the 5-chain) never freezes");
  Check(f.TryStart(10f,0.35f,0.15f,0f,1.5f) && f.IsActive && f.Scale==0f,"combo freeze: the 10-chain starts a freeze");
  Check(!f.TryStart(10.1f,0.35f,0.15f,0f,1.5f),"combo freeze: one under way is never restarted or lengthened");
  bool ended=false; float t=0f; while(t<2f){ f.Advance(1f/60f); t+=1f/60f; if(!f.IsActive){ ended=true; break; } }
  Check(ended && t>=0.5f-1e-3f && t<0.5f+0.02f && f.Scale==1f,"combo freeze: over after hold + ease (0.5 s real time), then full speed");
  Check(!f.TryStart(11f,0.35f,0.15f,0f,1.5f),"combo freeze: a 15-chain 1 s later gets no second freeze (min gap 1.5 s), no stutter");
  Check(f.TryStart(11.6f,0.35f,0.15f,0f,1.5f),"combo freeze: after the min gap the next big combo freezes again");
  f.Advance(0f); f.Advance(-1f); Check(f.IsActive && f.Scale==0f,"combo freeze: no time passing (F2 pause) doesn't eat the freeze");
  f.Stop(); Check(!f.IsActive && f.Scale==1f,"combo freeze: leaving Running stops it at once");
 }
 foreach(var ms2 in new[]{new[]{6},new[]{6,10},new[]{6,10,15}}){
  var edge=new[]{0.32f,0.42f}; int first=ms2[0], topAt=ms2[ms2.Length-1];
  float At(int size)=>NightLightBlend.SizedEnds(edge,NightLightBlend.ComboCloseRamp(size,ms2,2f),1f);
  Check(Near(At(topAt),0.42f) && Near(At(topAt+20),0.42f) && Near(At(first),ms2.Length==1?0.42f:0.32f),$"chain end: with {ms2.Length} milestone(s) the edge glow is at its top value on the biggest chains, never 0");
 }
 Check(NightLightBlend.SizedEnds(null,1f,1f)==0f && NightLightBlend.SizedEnds(new float[0],0f,1f,1f)==1f && Near(NightLightBlend.SizedEnds(new[]{0.5f},0f,1f),0.5f),"chain end: an empty list gives its fallback; one entry = that value at every size");
 FountainChecks();
}
// The chain-end fountain (#110, Yam 2026-12-24): it rises where the chain's last body left the screen.
static void FountainChecks(){
 bool Near(float a,float b)=>Math.Abs(a-b)<1e-3f;
 var ids=new IdAllocator(); var c=new ChainId(ids.Next()); var other=new ChainId(ids.Next()); const float bottom=2.5f;
 ChainBodyLeft Left(ChainId ch,bool landed,float x,float y,float vx=0f,float vy=-8f)=>new ChainBodyLeft(ids.Next(),ch,landed,x,y,vx,vy);
 var ex=new ChainExits(); bool Take(ChainExits from,ChainId ch,out float at){ bool gone=from.Gone(ch,out at); from.Forget(ch); return gone; }
 ex.Note(Left(c,true,-1f,0f),bottom); ex.Note(Left(c,true,1.5f,0f),bottom); ex.Note(Left(other,true,3f,0f),bottom);
 Check(Take(ex,c,out float x1) && Near(x1,1.5f),"chain exit: the LAST body to fall out gives the x, whatever it was; other chains don't mix in");
 Check(!Take(ex,c,out _) && Take(ex,other,out float xo) && Near(xo,3f),"chain exit: taken once, then forgotten");
 ex.Note(Left(c,true,-1f,0f),bottom); ex.Note(Left(c,false,0.7f,5f,0f,0f),bottom);
 Check(Take(ex,c,out float x2) && Near(x2,-1f),"chain exit: a ball stuck on a hold at the end doesn't replace the last one that really fell out");
 ex.Note(Left(c,false,0.7f,5f,0f,0f),bottom); Check(Take(ex,c,out float x3) && Near(x3,0.7f),"chain exit: nothing fell out = straight below where the last body ended");
 ex.Note(Left(c,false,0.7f,5f,0f,0f),bottom); ex.Note(Left(c,false,2f,1f),bottom); Check(Take(ex,c,out float x4) && Near(x4,2f),"chain exit: a stone whose time ran out below the screen had already left it");
 Check(Near(ChainExits.EdgeX(Left(c,true,1f,0.5f,2f,-8f),bottom),0.5f),"chain exit: goes back along the fall to where it crossed the edge");
 Check(ChainExits.EdgeX(Left(c,true,1f,-1000f,0f,-1f),bottom)==1f && Math.Abs(ChainExits.EdgeX(Left(c,true,1f,0f,2f,-0.02f),bottom)-1f)<=1.001f,"chain exit: F2's pretend body exits exactly at its x; a slow body is never sent far off");
 { // Yam, 2026-12-25: exactly when the last link leaves the screen, not when it lands. Edge 2.5, radius 0.25: out below 2.25.
  var w=new ChainExits(); GameId stone=ids.Next(), a=ids.Next(), b=ids.Next(); w.Join(c,stone,0.25f); w.Join(c,a,0.25f); w.Join(c,b,0.25f);
  Check(!w.Gone(c,out _),"chain watch: a chain that has just started is not gone");
  w.See(c,stone,0f,5f,bottom); w.See(c,a,1f,3f,bottom); w.See(c,b,-1f,6f,bottom);
  w.See(c,stone,0f,2f,bottom); w.See(c,a,1f,2.3f,bottom); Check(!w.Gone(c,out _),"chain watch: a ball whose top still shows is on screen; the chain waits for it");
  w.See(c,a,2f,2.2f,bottom); w.See(c,b,-1f,2.5f,bottom); Check(!w.Gone(c,out _),"chain watch: one ball left on screen = not yet");
  w.See(c,b,-2f,2f,bottom); Check(w.Gone(c,out float gx) && Near(gx,-1.5f),"chain watch: gone on the very frame the last one is under the edge, at the x where it crossed (between the two frames), with nothing landed yet");
  w.Note(new ChainBodyLeft(b,c,true,-3f,0f,0f,-8f),bottom); w.Note(new ChainBodyLeft(a,c,true,4f,0f,0f,-8f),bottom);
  Check(w.Gone(c,out float gx2) && Near(gx2,-1.5f),"chain watch: landing later, in another order, doesn't move the exit");
  w.Forget(c); Check(!w.Gone(c,out _),"chain watch: forgotten at the close");
 }
 { // The last link never leaves: stuck on a hold, or its time runs out on screen.
  var w=new ChainExits(); GameId stone=ids.Next(), a=ids.Next(); w.Join(c,stone,0.1f); w.Join(c,a,0.2f);
  w.See(c,stone,1f,3f,bottom); w.See(c,a,-1f,5f,bottom); w.See(c,stone,1f,2f,bottom); w.See(c,a,-1f,5f,bottom);
  Check(!w.Gone(c,out _),"chain watch: a ball stuck on a hold keeps the chain open");
  w.Note(new ChainBodyLeft(a,c,false,-1f,5f,0f,0f),bottom); Check(w.Gone(c,out float sx2) && Near(sx2,1f),"chain watch: when the stuck ball is removed the chain is gone at once, at the last real exit, though the stone hasn't landed");
  var lone=new ChainExits(); lone.Join(c,a,0.2f); lone.See(c,a,-1f,5f,bottom); lone.Note(new ChainBodyLeft(a,c,false,-1f,5f,0f,0f),bottom);
  Check(lone.Gone(c,out float lx) && Near(lx,-1f),"chain watch: nothing ever left = the bottom edge, straight below it");
 }
 { // Bouncing back, a climber hit below the edge, two chains at once, one frame from screen to ground.
  var w=new ChainExits(); GameId a=ids.Next(), b=ids.Next(), o=ids.Next(), low=ids.Next(); w.Join(c,a,0.2f); w.Join(other,o,0.2f);
  w.See(c,a,0f,3f,bottom); w.See(other,o,2f,3f,bottom); w.See(c,a,0f,2f,bottom); w.See(other,o,2f,2f,bottom);
  Check(w.Gone(c,out float t1) && w.Gone(other,out float t2) && Near(t1,0f) && Near(t2,2f),"chain watch: two chains leaving on the same frame each keep their own place");
  w.Join(c,low,0.2f); w.See(c,low,3f,1.5f,bottom); Check(w.Gone(c,out float t3) && Near(t3,0f),"chain watch: a climber hit below the edge was never on screen, so it doesn't move the exit");
  w.See(c,a,0.5f,2.6f,bottom); Check(!w.Gone(c,out _),"chain watch: a ball that bounces back into view is on screen again");
  var fast=new ChainExits(); fast.Join(c,b,0.2f); fast.See(c,b,1f,4f,bottom); fast.Note(new ChainBodyLeft(b,c,true,1.5f,0f,2f,-10f),bottom);
  Check(fast.Gone(c,out float fx) && Near(fx,1f),"chain watch: from the screen to the ground within one frame still gives where it crossed");
 }
 { // The density follows the combo (Yam, 2026-12-25). The asset's defaults: 3 and 5 pieces a robot, 100 at most.
  var ms=new[]{6,10}; int N(int robots)=>FountainMath.Count(robots,ms,3f,5f,100);
  Check(N(5)==0 && N(6)==18 && N(10)==50 && N(15)==75 && N(20)==100 && N(60)==100,"fountain count: 18 / 50 / 75 / 100 for 6 / 10 / 15 / 20 robots, then the budget holds");
  bool more=true, denser=true; float before=0f;
  for(int robots=6;robots<=20;robots++){
   if(robots>6 && N(robots)<=N(robots-1)) more=false;
   float ramp=NightLightBlend.ComboCloseRamp(robots,ms,2f), growth=NightLightBlend.ComboCloseGrowth(robots,ms,1.3f,10f);
   float density=N(robots)/(NightLightBlend.Sized(0.34f,0.52f,ramp,growth)*NightLightBlend.Sized(0.2f,0.25f,ramp,growth));
   if(density<before*0.95f) denser=false; before=Math.Max(before,density);
  }
  Check(more,"fountain count: every extra robot adds pieces, up to the budget"); Check(denser,"fountain density: pieces per area of the spray never thin out as the chain grows (it widens too)");
  Check(FountainMath.Share(50,100)==50 && FountainMath.Share(50,30)==30 && FountainMath.Share(50,0)==17 && FountainMath.Share(1,0)==1,"fountain budget: two chains ending together share it; the second always gets at least a third of its own");
  Check(FountainMath.Count(8,new[]{6},3f,5f,100)==40 && FountainMath.Count(8,null,3f,5f,100)==0,"fountain count: one milestone = the top value from it on; none = no fountain");
  FountainMath.Swallow(0f,0f,0.35f,out _,out float at0); FountainMath.Swallow(0.4f,0f,0.35f,out _,out float at1); Check(at0==1f && at1==0f,"fountain: with no delay the glow is there on the same frame as the burst, then fades");
 }
 { // The real order on the bus: the body's ChainBodyLeft, its removal, ChainClosed inside it.
  var bus=new EventBus(); var tr=new ChainTracker(bus,new NightState()); var exits=new ChainExits(); float got=float.NaN; int closes=0;
  bus.Subscribe<ChainBodyLeft>(e=>exits.Note(e,bottom)); bus.Subscribe<ChainClosed>(e=>{ closes++; if(Take(exits,e.Chain,out float gx)) got=gx; });
  var ch=new ChainId(ids.Next()); var stone=ids.Next(); var bot=ids.Next();
  bus.Publish(new ThrowReleased(ch,stone,"stone")); bus.Publish(new RobotLostGrip(bot,ch,Attribution.FromThrowable(stone)));
  bus.Publish(new ChainBodyLeft(bot,ch,true,-2f,0f,0f,-8f)); bus.Publish(new RobotRemoved(bot,ch,RemovalReason.HitGround));
  bus.Publish(new ChainBodyLeft(stone,ch,true,1f,0f,0f,-8f)); bus.Publish(new ThrowableRemoved(stone,ch));
  Check(closes==1 && Near(got,1f),"chain exit: at ChainClosed the exit is the body that closed the chain (here the stone)"); tr.Dispose();
 }
 { // F2's pretend chain: the Rules never opened it, so nothing is counted.
  var bus=new EventBus(); var st=new NightState(); var tr=new ChainTracker(bus,st); int scored=0; bus.Subscribe<ChainScored>(e=>scored++);
  var ch=new ChainId(ids.Next()); bus.Publish(new ChainBodyLeft(ids.Next(),ch,true,0f,-1000f,0f,-1f)); bus.Publish(new ChainClosed(ch,20,0));
  Check(scored==0 && st.Score==0 && st.LongestChain==0 && tr.OpenChainCount==0,"F2 chain end: plays the moment only; no score, no record, no open chain"); tr.Dispose();
 }
 var m=FountainMath.Launch(0f,1f,3.5f,2f,12f); FountainMath.At(m,12f,m.Seconds/2f,out float ax,out float ay); FountainMath.At(m,12f,m.Seconds,out _,out float endY);
 Check(Near(ay,3.5f) && Near(ax,0f) && Near(endY,0f),"fountain: the middle piece rises straight to Height and falls back to the edge");
 var side=FountainMath.Launch(1f,1f,3.5f,2f,12f); FountainMath.At(side,12f,side.Seconds,out float sx,out _); FountainMath.At(side,12f,side.Seconds/2f,out _,out float sy);
 Check(Near(sx,2f) && Near(sy,1.75f),"fountain: the outermost piece lands Spread away and goes half as high (a fountain, not a ring)");
 bool safe=true; for(float s=-1.5f;s<=1.5f;s+=0.25f) foreach(float h in new[]{0f,1f,5f}) foreach(float g in new[]{0f,9f}){ var f=FountainMath.Launch(s,0.8f,h,2f,g); if(float.IsNaN(f.VelocityX)||float.IsInfinity(f.VelocityX)||float.IsNaN(f.Seconds)||f.VelocityY<0f) safe=false; }
 Check(safe,"fountain: no bad numbers at zero height or gravity");
 FountainMath.Swallow(0f,0.14f,0.35f,out float w0,out float g0); FountainMath.Swallow(0.1399f,0.14f,0.35f,out float w1,out float g1); FountainMath.Swallow(0.1401f,0.14f,0.35f,out float w2,out float g2); FountainMath.Swallow(0.3f,0.14f,0.35f,out float w3,out float g3); FountainMath.Swallow(0.6f,0.14f,0.35f,out _,out float g4);
 Check(g0==0f && w1<w0 && g1>0.95f && Math.Abs(w2-w1)<0.02f && Math.Abs(g2-g1)<0.02f && w3>w2 && g3<g2 && g4==0f,"fountain: the glow closes in as it lights up, then opens and fades, with no jump between");
 bool shapes=true; foreach(FountainShape sh in Enum.GetValues(typeof(FountainShape))){ int full=0; for(int y=0;y<64;y++) for(int x=0;x<64;x++){ FountainMath.Paint(sh,(x+0.5f)/32f-1f,(y+0.5f)/32f-1f,3f/64f,out float al,out float tone); if(!(al>=0f&&al<=1f)||!(tone>0f&&tone<=1f)) shapes=false; if((x==0||y==0||x==63||y==63)&&al>0.02f) shapes=false; if(al>0.5f) full++; } if(full<100) shapes=false; }
 Check(shapes,"fountain: every shape is drawn, and none reaches its square's border (neighbours in the strip never bleed in)");
 Check(NightLightBlend.ChainEndStrength(1f,0f,1f,0.25f,true)==0.75f && NightLightBlend.ChainEndStrength(1f,0f,0f,0.25f,true)==1f && NightLightBlend.ChainEndStrength(1f,0f,1f,1f,true)==0f,"chain end: a full danger warning dims it by Danger Dimming only (1 = the old rule: hides it)");
 Check(NightLightBlend.ChainEndStrength(0f,0f,0f,0.25f,true)==1f && NightLightBlend.ChainEndStrength(0f,0f,0f,0.25f,false)==0f && NightLightBlend.ChainEndStrength(0f,1f,0f,0.25f,true)==0f,"chain end: the chain that wins the night shows at dawn (if allowed); never by day");
}
}
