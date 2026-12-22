using System;
using Piglings.Presentation;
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
}
}
