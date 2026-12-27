using System;
using Piglings.Presentation;

// The audio foundation (#109): sound follows the physics (strength → volume and pitch), chains and levels rise but are
// capped, variations never repeat back to back, and the voice limiter keeps a big chain inside the budget while the
// danger cue and the big boom always get through.
partial class P{
static void AudioChecks(){
 bool Near(float a,float b,float e=1e-4f)=>Math.Abs(a-b)<e;

 { var e=new Piglings.Events.BodyImpact(new Piglings.Events.GameId(3),Piglings.Events.ChainId.None,Piglings.Events.ImpactBody.Ball,Piglings.Events.ImpactSurface.Hold,2.5f,1f,-2f);
   Check(e.Body.Value==3 && e.Kind==Piglings.Events.ImpactBody.Ball && e.Surface==Piglings.Events.ImpactSurface.Hold && e.Strength==2.5f && e.X==1f && e.Y==-2f,"audio: BodyImpact carries the body, what it hit, how hard and where"); }

 // --- strength → volume and pitch (P-audio-002)
 Check(AudioMath.StrengthShare(0.2f,0.4f,6f)==0f && !AudioMath.Audible(0.2f,0.4f) && AudioMath.Audible(0.4f,0.4f),"audio: a touch below Silent Below is silent; at it, audible");
 Check(Near(AudioMath.StrengthShare(3.2f,0.4f,6f),0.5f) && AudioMath.StrengthShare(50f,0.4f,6f)==1f,"audio: strength share is linear between silent and full, held at 1 above");
 Check(AudioMath.StrengthShare(float.NaN,0.4f,6f)==0f && !AudioMath.Audible(float.NaN,0.4f),"audio: a NaN strength is silent, never a full-volume blast");
 Check(AudioMath.StrengthShare(5f,6f,6f)==0f && AudioMath.StrengthShare(6f,6f,6f)==1f,"audio: Full At ≤ Silent Below = a switch at Full At (no divide by zero)");
 Check(Near(AudioMath.StrengthVolume(0f,0.25f),0.25f) && Near(AudioMath.StrengthVolume(1f,0.25f),1f) && Near(AudioMath.StrengthVolume(0.5f,0.25f),0.625f),"audio: weakest hit at Quietest, strongest at 1");
 float weakV=AudioMath.StrengthVolume(AudioMath.StrengthShare(1f,0.4f,6f),0.25f), strongV=AudioMath.StrengthVolume(AudioMath.StrengthShare(5.5f,0.4f,6f),0.25f);
 float weakP=AudioMath.Pitch(AudioMath.StrengthSemitones(AudioMath.StrengthShare(1f,0.4f,6f),1.5f,-2f),0.5f,1.9f);
 float strongP=AudioMath.Pitch(AudioMath.StrengthSemitones(AudioMath.StrengthShare(5.5f,0.4f,6f),1.5f,-2f),0.5f,1.9f);
 Check(strongV-weakV>0.5f && weakP/strongP>1.1f,$"audio: a weak and a strong hit sound clearly different (volume {weakV:0.00} vs {strongV:0.00}, pitch {weakP:0.00} vs {strongP:0.00})");

 // --- chain and level steps, capped (P-audio-003)
 Check(AudioMath.StepSemitones(0,1.5f,7f)==0f && AudioMath.StepSemitones(-3,1.5f,7f)==0f,"audio: the chain's first knock (step 0) plays at its own pitch");
 Check(Near(AudioMath.StepSemitones(2,1.5f,7f),3f) && AudioMath.StepSemitones(4,1.5f,7f)==6f,"audio: each chain step adds Chain Semitones (1.5 → 3 at depth 2)");
 Check(AudioMath.StepSemitones(5,1.5f,7f)==7f && AudioMath.StepSemitones(500,1.5f,7f)==7f,"audio: the rise stops at the cap — a 500-deep chain is no higher than depth 5");
 Check(AudioMath.StepSemitones(4,-1.5f,3f)==-3f && AudioMath.StepSemitones(4,1.5f,-3f)==3f,"audio: a negative step (bigger bomb = deeper) is capped the same way; a negative cap counts as its size");
 bool rising=true; float prev=-1f; for(int d=0;d<12;d++){ float p=AudioMath.Pitch(AudioMath.StepSemitones(d,1.5f,7f),0.5f,1.9f); if(p<prev) rising=false; prev=p; }
 Check(rising && prev<=1.9f,"audio: deeper never plays lower, and the deepest stays under Max Pitch");
 { var P=PitchLadder.Pentatonic; var W=PitchLadder.WholeTone;
   float Step(int d,PitchLadder l,float per,float cap)=>AudioMath.LadderSemitones(d,l,per,cap);
   Check(Step(0,P,1f,7f)==0f && Step(1,P,1f,7f)==2f && Step(2,P,1f,7f)==4f && Step(3,P,1f,7f)==7f,"audio: the pentatonic ladder: step 0, 1, 2, 3 = 0, 2, 4, 7 semitones (notes, not clonks)");
   Check(Step(4,P,1f,7f)==7f && Step(50,P,1f,7f)==7f && Step(4,P,1f,24f)==9f && Step(5,P,1f,24f)==12f && Step(6,P,1f,24f)==14f,"audio: a note above the cap plays the cap; with room the ladder carries on into the next octave (9, 12, 14)");
   Check(AudioMath.LadderNote(-1,P,1f)==-3f && AudioMath.LadderNote(-2,P,1f)==-5f && AudioMath.LadderNote(-5,P,1f)==-12f && AudioMath.LadderNote(-6,P,1f)==-15f,"audio: below 0 the ladder goes down through the same notes (-3, -5 … -12)");
   Check(Step(3,W,1f,7f)==6f && Step(4,W,1f,7f)==7f && AudioMath.LadderNote(-2,W,1f)==-4f,"audio: the whole-tone ladder moves 2 per step, capped");
   Check(Step(3,PitchLadder.Free,1.5f,7f)==4.5f && Step(9,PitchLadder.Free,1.5f,7f)==7f,"audio: Free = Chain Semitones per step");
   Check(Step(-2,P,0f,7f)==0f && Step(2,P,-1f,7f)==-4f && Step(-1,P,1f,7f)==-3f,"audio: a cue's 0 turns the climb off, its start note too; a negative value climbs down");
   var c=new[]{0,2,1,2,3};
   Check(AudioMath.ChainRung(0,-1,c,3,25)==-1 && AudioMath.ChainRung(1,-1,c,3,25)==1 && AudioMath.ChainRung(4,-1,c,3,25)==2 && AudioMath.ChainRung(-3,-1,c,3,25)==-1,"chain tune: the first robots sing the contour from the chain's own start rung");
   Check(AudioMath.ChainRung(5,-1,c,3,25)==0 && AudioMath.ChainRung(10,-1,c,3,25)==1 && AudioMath.ChainRung(20,-1,c,3,25)==3,"chain tune: then again from higher rungs, the top one in the phrase that reaches 25 robots");
   Check(AudioMath.ChainRung(20,-2,c,3,25)==AudioMath.ChainRung(20,0,c,3,25) && AudioMath.ChainRung(40,0,c,3,25)==3 && AudioMath.ChainRung(41,0,c,3,25)==5,"chain tune: every start arrives at the same height, and past 25 the last phrase goes round (never one note hammered)");
   Check(AudioMath.ChainRung(0,-2,null,3,25)==-2 && AudioMath.ChainRung(24,-2,null,3,25)==3 && AudioMath.ChainRung(2,0,c,3,3)==1,"chain tune: no contour = a steady climb; a full size smaller than one phrase still starts at the start"); }
 // The chain's end (Yam, 2026-12-24): one moment, at ChainClosed, only for a big enough chain, growing with its size.
 { var ms=new[]{6,10};
   Check(AudioMath.ChainEndTier(5,ms)==-1 && AudioMath.ChainEndTier(0,ms)==-1,"chain end: below the first milestone (6) = nothing special");
   Check(AudioMath.ChainEndTier(6,ms)==0 && AudioMath.ChainEndTier(9,ms)==0,"chain end: 6..9 robots = the sting");
   Check(AudioMath.ChainEndTier(10,ms)==1 && AudioMath.ChainEndTier(40,ms)==1,"chain end: 10 and more = the big boom (once: a chain closes once, no repeat every +5)");
   Check(AudioMath.ChainEndTier(8,null)==-1 && AudioMath.ChainEndTier(8,new int[0])==-1,"chain end: no milestones = nothing");
   Check(AudioMath.ChainEndIntensity(10,10,25)==0f && Near(AudioMath.ChainEndIntensity(16,10,25),0.4f) && AudioMath.ChainEndIntensity(25,10,25)==1f && AudioMath.ChainEndIntensity(60,10,25)==1f,
     "chain end: the boom grows straight from the top milestone (0) to the cap (1), then holds — like the chain-close shake");
   bool grows=true; float pi=-1f; for(int n=0;n<60;n++){ float x=AudioMath.ChainEndIntensity(n,10,25); if(x<pi||x<0f||x>1f) grows=false; pi=x; }
   Check(grows && AudioMath.ChainEndIntensity(12,10,5)==1f,"chain end: a bigger chain is never a smaller boom; a cap at or below the milestone = full at once");
   Check(Near(AudioMath.Lerp(0.75f,1f,0.4f),0.85f) && Near(AudioMath.Lerp(0.6f,0.35f,1f),0.35f) && AudioMath.Lerp(0.6f,0.35f,2f)==0.35f,"chain end: volume 0.75 → 1 and duck 0.6 → 0.35 follow the intensity, clamped"); }
 // --- the mix: who steps back for whom (#123)
 { var steps=new[]{0.7f,0.5f,0.35f}; MixTiers M(){ return new MixTiers(); }
   var m=M(); m.Play(0,1f,0.4f,0f,steps); m.Step(0.01f,1f,0.25f);
   Check(m.Gain(0)==1f && Near(m.Gain(1),0.7f) && Near(m.Gain(2),0.5f) && Near(m.Gain(3),0.35f) && Near(m.Gain(4),0.35f),"tiers: under a Moment every tier after it steps back, further for a less important one; the last step holds for the rest");
   m.Step(0.5f,0.1f,0.25f); float back=m.Gain(3); m.Step(0.8f,1f,0.25f);
   Check(back>0.35f && back<1f && m.Gain(3)==1f,"tiers: after the hold they come back over the release, to full");
   m=M(); m.Play(2,1f,0.08f,0f,steps); m.Step(0.01f,1f,0.25f);
   Check(m.Gain(0)==1f && m.Gain(1)==1f && m.Gain(2)==1f && Near(m.Gain(3),0.7f),"tiers: a hit never lowers other hits (the chain's melody) nor anything more important");
   m=M(); m.Play(2,0.5f,0.08f,0f,steps); m.Step(0.01f,1f,0.25f); Check(Near(m.Gain(3),0.85f),"tiers: a soft hit asks for half the room");
   m=M(); m.Play(0,1f,0.4f,0f,steps,0.6f); m.Play(2,1f,0.08f,0.1f,steps); m.Step(0.2f,1f,0.25f);
   Check(Near(m.Gain(3),0.21f) && Near(m.Gain(1),0.42f),"tiers: a big boom's deeper room isn't made shallower by a knock inside it");
   m=M(); m.Play(4,1f,1f,0f,steps); m.Play(9,1f,1f,0f,steps); m.Play(0,1f,1f,0f,null); m.Step(0.1f,1f,0.25f); bool all=true; for(int t=0;t<MixTiers.Count;t++) if(m.Gain(t)!=1f) all=false;
   Check(all && m.Gain(99)==1f,"tiers: the last tier lowers nobody; no steps = nobody steps back; a tier out of range is held in range"); }
 // --- round 4 (#182): the frame's sounds, the room there is, the player's levels, the music after a Retry
 { var steps=new[]{0.7f,0.5f,0.35f}; var m=new MixTiers(); m.Play(0,1f,0.4f,0f,steps);
   Check(Near(m.Gain(2),0.5f) && Near(m.Gain(4),0.35f),"tiers: they step back at once, so what starts in the same frame is already lower");
   m.Step(0.5f,0.1f,0.25f); float on=m.Gain(3); m.Play(2,0.1f,0.08f,0.5f,steps); Check(m.Gain(3)<=on,"tiers: a new sound never lifts what is still coming back");
   var l=new System.Collections.Generic.List<(int tier,int n)>{(3,0),(2,1),(0,2),(3,3),(2,4),(0,5),(1,6)}; MixTiers.MostImportantFirst(l,x=>x.tier);
   Check(string.Join(",",l.ConvertAll(x=>x.n))=="2,5,6,1,4,0,3","a frame's sounds: the most important first, those of one tier as they came"); }
 { var h=new Headroom(); float a=h.Ask(0.5f,0f,0.7f,0.04f,0.35f), b=h.Ask(0.5f,0f,0.7f,0.04f,0.35f), c=h.Ask(0.5f,0f,0.7f,0.04f,0.35f);
   Check(a==1f && Near(b,0.4f) && c==0.35f,"headroom: the first has the room, the next takes what is left, and nobody goes under Least");
   Check(h.Ask(0.5f,0.5f,0.7f,0.04f,0.35f)==1f,"headroom: half a second later the room is free");
   h=new Headroom(); Check(h.Ask(0.9f,0f,0f,0.04f,0.35f)==1f && h.Ask(0f,0f,0.7f,0.04f,0.35f)==1f && h.Ask(0.3f,0f,0.7f,0f,0.35f)==1f && h.Ask(0.3f,1f,0.7f,0f,0.35f)==1f,"headroom: no room set = off; no sound and no seconds do no harm");
   h=new Headroom(); bool alone=true; for(int i=0;i<200;i++) alone&=h.Ask(0.46f,i*0.15f,0.7f,0.04f,0.35f)==1f; Check(alone,"headroom: knocks one after another, 0.15 s apart, are never touched"); }
 Check(AudioMath.LevelVolume(100)==1f && AudioMath.LevelVolume(0)==0f && Near(AudioMath.LevelVolume(50),0.25f) && AudioMath.LevelVolume(900)==1f && AudioMath.LevelVolume(-5)==0f,"levels: 100 is the mix as made, 0 is silence, never more or less");
 Check(MusicDecks.GoesOnAt(29f,107f,1f)==29f && MusicDecks.GoesOnAt(104.5f,107f,1f)==0f && MusicDecks.GoesOnAt(500f,107f,1f)==0f && MusicDecks.GoesOnAt(-1f,107f,1f)==0f && MusicDecks.GoesOnAt(float.NaN,107f,1f)==0f,"music: after a Retry it goes on from its second; near the clip's end, or past it, from the start");
 { var p=new Piglings.Meta.PlayerProfile(); string New()=>Piglings.Meta.ProfileJson.Write(p); Piglings.Meta.PlayerProfile Back(string j){ Piglings.Meta.ProfileJson.Read(j,out var q,out _); return q; }
   Check(p.SoundLevel==100 && p.MusicLevel==100 && !New().Contains("sound") && !New().Contains("musicAt"),"levels: a new save is at full, and says nothing of it");
   Check(Back(New()).SoundLevel==100 && Back(New()).MusicMilliseconds==0,"levels: a save from before them is at full, its music from the start");
   p.SoundLevel=0; p.MusicLevel=45; p.MusicPass=3; p.MusicMilliseconds=29417; var q=Back(New());
   Check(q!=null && q.SoundLevel==0 && q.MusicLevel==45 && q.MusicPass==3 && q.MusicMilliseconds==29417 && !q.HasProgress,"levels: silence is kept, and so is the music's place; neither is progress to lose");
   var odd=Back(New().Replace("\"all\": 0","\"all\": \"loud\"").Replace("\"music\": 45","\"music\": 4500").Replace("29417","-3"));
   Check(odd!=null && odd.SoundLevel==100 && odd.MusicLevel==100 && odd.MusicMilliseconds==0,"levels: what can't be read is full, and never costs the save");
   var g=new Piglings.Meta.Progression(new Piglings.Events.EventBus(),new Piglings.Meta.PlayerProfile()); g.SetSound(140,-3); g.SetMusicAt(-1,-1); Check(g.Profile.SoundLevel==100 && g.Profile.MusicLevel==0 && g.Profile.MusicPass==0 && g.Profile.MusicMilliseconds==0,"levels: held between 0 and 100"); }
 // --- the line (#123, Yam 2026-12-25): a mood, and one warning
 { Check(LineTension.Weight(5f,3f,1.5f)==1f && LineTension.Weight(3f,3f,1.5f)==1f && Near(LineTension.Weight(2.25f,3f,1.5f),0.5f) && LineTension.Weight(1f,3f,1.5f)==0f,"line: a wolfbot counts more as it nears the line, all of it from the line up");
   Check(LineTension.Weight(2.9f,3f,0f)==0f && LineTension.Weight(float.NegativeInfinity,3f,1.5f)==0f && LineTension.Weight(1f,float.PositiveInfinity,1.5f)==0f,"line: no reach = only above it; nobody climbing or no line in the scene = nothing");
   var l=new LineTension(); for(int i=0;i<60;i++) l.Step(4f,4f,3f,4f,1f/60f); float one=l.Level; for(int i=0;i<600;i++) l.Step(9f,4f,3f,4f,1f/60f);
   Check(one>0.3f && one<0.35f && l.Level==1f,"line: the layer swells slowly (a third after 1 s of 3) and never past full");
   for(int i=0;i<600;i++) l.Step(2f,4f,3f,4f,1f/60f); Check(Near(l.Level,0.5f,1e-3f),"line: half the wolfbots, half the layer");
   // Nobody knocked off: each climber is near for its last 1.1 s, then breaches. Late = a breach with no warning in the 15 s before it.
   (int warned,int late) Spawn(float every){ var w=new LineTension(); int n=0,miss=0; float last=-99f; for(int f=0;f<3600;f++){ float t=f/60f; float since=(t%every)-(every-1.1f);
       bool near=every<=1.1f || since>=0f; if(w.Warn(near,t,15f)){ n++; last=t; } if(f%(int)(every*60)==(int)(every*60)-1 && t-last>15f) miss++; } return (n,miss); }
   var slow=Spawn(8f); var mid=Spawn(5f); var steady=Spawn(1.6f); var crowd=Spawn(1f);
   Check(slow.warned>=3 && slow.warned<=4 && mid.warned>=3 && mid.warned<=4,"line: slow nights (a breach every 5 or 8 s) = 3 or 4 warnings a minute, not one for each");
   Check(steady.warned==4 && crowd.warned==4,"line: steady nights (a breach every 1.6 s, or somebody always near) = still 4 a minute, it never falls silent");
   Check(slow.late==0 && mid.late==0 && steady.late==0 && crowd.late==0,"line: no breach comes without a warning in the 15 s before it, slow or steady");
   l=new LineTension(); Check(!l.Warn(false,70f,15f) && l.Warn(true,71f,15f) && !l.Warn(true,71.1f,15f) && !l.Warn(true,85.9f,15f) && l.Warn(true,86f,15f),"line: a lone climber after a quiet spell warns at once; the next no sooner than the gap"); }
 Check(Near(AudioMath.Ratio(12f),2f) && Near(AudioMath.Ratio(-12f),0.5f) && Near(AudioMath.Ratio(0f),1f),"audio: +12 semitones = an octave up (×2)");
 Check(AudioMath.Pitch(40f,0.5f,1.9f)==1.9f && AudioMath.Pitch(-40f,0.5f,1.9f)==0.5f,"audio: the final pitch is clamped to Min / Max Pitch");
 Check(AudioMath.Pitch(-40f,-1f,1.9f)>0f && AudioMath.Pitch(0f,2f,1f)==2f,"audio: the pitch is always positive (the Web plays no negative pitch), and a max below min can't invert it");

 // --- mixer volume, pan, fades
 Check(AudioMath.ToDecibels(1f)==0f && Near(AudioMath.ToDecibels(0.5f),-6.0206f,1e-3f) && AudioMath.ToDecibels(0f)==-80f,"audio: volume 1 = 0 dB, 0.5 ≈ −6 dB, 0 = −80 dB (silent)");
 Check(AudioMath.ToDecibels(3f)==0f,"audio: a volume above 1 is never a boost");
 Check(Near(AudioMath.Pan(5f,0f,5f,0.3f),0.3f) && Near(AudioMath.Pan(-20f,0f,5f,0.3f),-0.3f) && AudioMath.Pan(0f,0f,5f,0.3f)==0f && AudioMath.Pan(2f,0f,0f,0.3f)==0f,"audio: pan follows the screen side, held at ±Pan Amount, centre = 0");
 Check(Near(AudioMath.Approach(0f,1f,2f,0.5f),0.25f) && AudioMath.Approach(0.9f,1f,2f,0.5f)==1f && AudioMath.Approach(1f,0.35f,1.5f,10f)==0.35f && AudioMath.Approach(0f,1f,0f,0.01f)==1f,"audio: music fades linearly, never overshoots; 0 s = at once");

 // --- round robin: every variation once before any repeats, and never close together (P-audio-006)
 { bool each=true, far=true, orders=false;
   for(int n=2;n<=13;n++){ var r=new Random(n); var bag=new ShuffleBag(); var lastAt=new int[n]; for(int i=0;i<n;i++) lastAt[i]=-1000; string first=null;
     for(int b=0;b<200;b++){ var seen=new bool[n]; string order="";
       for(int i=0;i<n;i++){ int k=bag.Next(n,r), at=b*n+i; if(k<0||k>=n||seen[k]){ each=false; break; } seen[k]=true; order+=k+","; if(at-lastAt[k]<=n/2) far=false; lastAt[k]=at; }
       if(first==null) first=order; else if(n>2 && order!=first) orders=true; } }
   Check(each,"round robin: 2..13 variations, 200 bags each: every variation plays exactly once per bag");
   Check(far,"round robin: between two plays of the same variation there are always at least half the others, across bags too");
   Check(orders,"round robin: the order changes from bag to bag");
   var rr=new Random(3); var p=new ShuffleBag(); int first1=p.Peek(6,rr);
   Check(p.Peek(6,rr)==first1 && p.Next(6,rr)==first1 && p.Peek(6,rr)!=first1,"round robin: a sound the voice limiter refused (Peek without Take) keeps its variation next in line");
   Check(new ShuffleBag().Next(0,rr)==-1 && new ShuffleBag().Next(1,rr)==0,"round robin: no clips = nothing to pick; one clip = always it");
   p.Next(6,rr); int a=p.Next(2,rr), z=p.Next(2,rr); Check(a+z==1,"round robin: the list changing while playing starts a new bag, never past its end"); }

 // --- the music never stops (#123: Yam heard it stop for some seconds in the middle of the night)
 { Check(MusicDecks.Tune(0,0,2,2)==0 && MusicDecks.Tune(1,0,2,2)==1 && MusicDecks.Tune(2,0,2,2)==0,"music: each night opens with its own tune, round again when there are more nights than tunes");
   Check(MusicDecks.Tune(0,1,2,2)==0 && MusicDecks.Tune(0,2,2,2)==1 && MusicDecks.Tune(0,4,2,2)==0 && MusicDecks.Tune(5,3,0,1)==0,"music: after Passes Per Tune the next tune takes over; one tune simply plays again");
   Check(MusicDecks.Tune(0,0,2,0)==-1,"music: no clips = no tune");
   Check(!MusicDecks.ReachedTail(104.9f,106.9f,1f) && MusicDecks.ReachedTail(105.91f,106.9f,1f) && MusicDecks.ReachedTail(0.6f,1f,5f) && !MusicDecks.ReachedTail(0.4f,1f,5f),"music: the next pass starts at the tail; a clip shorter than its tail hands over halfway, never at once");

   // A campaign evening on simulated sources, one frame at a time: 60 s in the barn, 12 min of night, frames of 16 ms with a 400 ms hitch
   // now and then. A started clip is only heard 0.08 s later, as compressed clips on the Web. What reaches the ear is the
   // sum of the decks that are sounding. The hitch is simulated as the game's thread stuck while the sound carries on.
   var d=new MusicDecks(); var r=new Random(11); var length=new float[]{106.9f,106.9f}; const float dayLength=133.4f, late=0.08f;
   var at=new float[MusicDecks.Count]; var len=new float[MusicDecks.Count]; var on=new bool[MusicDecks.Count];
   float t=0f, quietest=9f, gap=0f, longest=0f, loudest=0f; int pass=0, seams=0; bool night=false; var heard=new System.Collections.Generic.HashSet<int>();
   void Go(float fadeIn,float fadeOut){ int tune=MusicDecks.Tune(0,pass,2,2); if(night) heard.Add(tune); int k=d.Start(fadeIn,fadeOut); at[k]=-late; len[k]=night?length[tune]:dayLength; on[k]=true; }
   Go(1.5f,2f);
   while(t<780f){
     float dt=r.Next(400)==0?0.4f:0.016f; t+=dt;
     for(int k=0;k<at.Length;k++) if(on[k]){ at[k]+=dt; if(at[k]>=len[k]) on[k]=false; }
     if(!night && t>60f){ night=true; pass=0; Go(2f,2f); }
     else if(!on[d.Current] || MusicDecks.ReachedTail(Math.Max(0f,at[d.Current]),len[d.Current],1f)){ pass++; seams++; Go(0.25f,0.25f); }
     d.Step(Math.Min(dt,0.1f));
     float sum=0f; for(int k=0;k<at.Length;k++){ if(d.Silent(k)) on[k]=false; if(on[k]&&at[k]>=0f) sum+=d.Gain(k); }
     if(t>2f){ quietest=Math.Min(quietest,sum); loudest=Math.Max(loudest,sum); gap=sum<0.05f?gap+dt:0f; longest=Math.Max(longest,gap); }
   }
   Check(seams>=6 && heard.Count==2 && longest==0f && quietest>0.6f && loudest<=1.35f,$"music: a 13-minute evening, {seams} seams, both night tunes: never silent (quietest moment {quietest:0.00} of full, longest silence {longest:0.00} s)");
   bool falls=true; float was=1f; for(int i=0;i<=100;i++){ float v=MusicDecks.DescentShare(i/100f,0.65f); if(v>was||v<0f) falls=false; was=v; }
   Check(falls && MusicDecks.DescentShare(0.65f,0.65f)==1f && Math.Abs(MusicDecks.DescentShare(0.8f,0.65f)-0.5f)<1e-4f && MusicDecks.DescentShare(0.95f,0.65f)==0f && MusicDecks.DescentShare(1f,0.65f)==0f,"music: on the way to the doors it stays full for most of the move and is silent before the reload, whatever the move takes");
   var one=new MusicDecks(); int a=one.Start(1f,1f); one.Step(0.5f); int b=one.Start(1f,1f); one.Step(0.25f); int c=one.Start(0.1f,1f);
   Check(a!=b && b!=c && c!=a && one.Current==c && one.Gain(a)>0f,"music: a change in the middle of a hand-over takes the third deck, it doesn't cut one that is sounding");
   one.StopAll(1f); one.Step(5f); Check(one.Current==-1 && one.Silent(a) && one.Silent(b) && one.Silent(c),"music: leaving the night fades every deck to silence"); }

 // --- the voice limiter
 { var v=new AudioVoiceLimiter(4);
   Check(v.Request(1,5,0f,1f,3,0f).Ok && v.Request(1,5,0f,1f,3,0f).Ok && v.Request(1,5,0f,1f,3,0f).Ok,"voices: a cue starts up to its Max Voices");
   Check(!v.Request(1,5,0f,1f,3,0f).Ok && v.ActiveFor(1,0f)==3,"voices: the next copy of a full cue is dropped (a 20-knock chain can't stack 20 knocks)");
   Check(v.Request(1,5,1.01f,1f,3,0f).Ok,"voices: once a copy ends, the cue may start again");
   var c=new AudioVoiceLimiter(8);
   Check(c.Request(2,5,0f,1f,0,0.05f).Ok && !c.Request(2,5,0.02f,1f,0,0.05f).Ok && c.Request(2,5,0.06f,1f,0,0.05f).Ok,"voices: Cooldown — a cue doesn't restart within it, does after");
   Check(c.Request(3,5,0.02f,1f,0,0.05f).Ok,"voices: one cue's cooldown never blocks another cue");
   var g=new AudioVoiceLimiter(3);
   g.Request(10,2,0f,5f,0,0f); g.Request(11,2,0.1f,5f,0,0f); g.Request(12,6,0.2f,5f,0,0f);
   Check(g.ActiveCount(0.3f)==3 && !g.Request(13,2,0.3f,1f,0,0f).Ok,"voices: all busy — an equally unimportant sound is dropped");
   var steal=g.Request(20,10,0.3f,1f,1,0f);
   Check(steal.Ok && steal.Stole && steal.Slot==0,"voices: all busy — the danger cue (10) takes the oldest least important voice");
   var steal2=g.Request(21,9,0.3f,1f,1,0f);
   Check(steal2.Ok && steal2.Slot==1,"voices: the next important sound takes the next least important voice (the knock at 6 is kept)");
   Check(!g.Request(22,6,0.3f,1f,0,0f).Ok,"voices: nothing below or equal to every playing sound can cut in");
   g.Release(2); Check(g.Request(22,6,0.3f,1f,0,0f).Slot==2,"voices: a released voice is free at once");
   var budget=new AudioVoiceLimiter(24); int started=0;
   for(int f=0;f<60;f++) for(int k=0;k<30;k++) if(budget.Request(k%6,k%6,f/60f,0.4f,4,0.03f).Ok) started++;
   Check(budget.ActiveCount(1f)<=24 && started>0,$"voices: a 60-frame storm of 30 sounds per frame never passes the 24-voice budget ({started} started)");
   Check(new AudioVoiceLimiter(0).Slots==1,"voices: at least one voice"); }

 // --- every SoundId has its cue field and its case in AudioDefinition (a missing one would be silently silent)
 { var dir=new System.IO.DirectoryInfo(AppContext.BaseDirectory);
   while(dir!=null && !System.IO.Directory.Exists(System.IO.Path.Combine(dir.FullName,"Assets"))) dir=dir.Parent;
   var path=dir==null?null:System.IO.Path.Combine(dir.FullName,"Assets","_Piglings","Scripts","Definitions","AudioDefinition.cs");
   if(path==null||!System.IO.File.Exists(path)){ Check(false,"audio: couldn't find AudioDefinition.cs"); return; }
   var src=System.IO.File.ReadAllText(path);
   // The music files are built with a tail, and the game must hand over exactly that long before their end.
   { string Num(string text,string pattern)=>System.Text.RegularExpressions.Regex.Match(text,pattern).Groups[1].Value;
     var music=System.IO.File.ReadAllText(System.IO.Path.Combine(dir.FullName,"Tools","Audio","build_music.py"));
     float tail=float.Parse(Num(music,@"TAIL = \d+, ([\d.]+)"),System.Globalization.CultureInfo.InvariantCulture), used=float.Parse(Num(src,@"musicTailSeconds = ([\d.]+)f"),System.Globalization.CultureInfo.InvariantCulture);
     float seam=float.Parse(Num(src,@"musicSeamSeconds = ([\d.]+)f"),System.Globalization.CultureInfo.InvariantCulture);
     Check(tail==used && seam<tail,$"music: the files' tail ({tail} s) is the asset's Music Tail Seconds ({used} s), longer than the crossfade ({seam} s)");
     var flow=System.IO.File.ReadAllText(System.IO.Path.Combine(dir.FullName,"Assets","_Piglings","Scripts","Simulation","NightFlow.cs"));
     float retry=float.Parse(Num(flow,@"retrySeconds = ([\d.]+)f"),System.Globalization.CultureInfo.InvariantCulture), leave=float.Parse(Num(src,@"musicLeaveSeconds = ([\d.]+)f"),System.Globalization.CultureInfo.InvariantCulture), back=float.Parse(Num(src,@"musicFadeInSeconds = ([\d.]+)f"),System.Globalization.CultureInfo.InvariantCulture);
     Check(leave<retry && back<=0.3f,$"music: Retry fades it out ({leave} s) before the reload ({retry} s), and it is back within {back} s of the load"); }
   var m=System.Text.RegularExpressions.Regex.Match(src,@"enum SoundId\s*\{([^}]*)\}");
   var ids=m.Groups[1].Value.Split(new[]{',',' ','\n','\r','\t'},StringSplitOptions.RemoveEmptyEntries);
   var missing=new System.Collections.Generic.List<string>();
   foreach(var id in ids){
     string n=id=="Throw"?"throwRelease":char.ToLowerInvariant(id[0])+id.Substring(1);
     if(!src.Contains("private AudioCue "+n+" ")) missing.Add(id+" (field "+n+")");
     if(!src.Contains("case SoundId."+id+": return "+n+";")) missing.Add(id+" (case)");
   }
   // The seeded chain tunes, from every seeded start: the chain keeps growing in the ear up to the size the boom is full at.
   int Int(string field)=>int.Parse(System.Text.RegularExpressions.Regex.Match(src,field+@" = (\d+)").Groups[1].Value);
   int full=Int("chainEndCapRobots"), topRung=Int("chainTopDegree"), cap=Int("chainPitchCapSemitones");
   var starts=Array.ConvertAll(System.Text.RegularExpressions.Regex.Match(src,@"chainStartDegrees = \{ ([-\d, ]+) \}").Groups[1].Value.Split(','),int.Parse);
   int tunes=0; bool climbs=true, capped=true, small=true; float lowTop=99f, highTop=-99f;
   foreach(System.Text.RegularExpressions.Match t in System.Text.RegularExpressions.Regex.Matches(src,@"new ChainContour\(([\d, ]+)\),")) foreach(int start in starts){
     tunes++; var d=Array.ConvertAll(t.Groups[1].Value.Split(','),int.Parse);
     float Avg(int from,int to){ float sum=0f; for(int robot=from;robot<=to;robot++){ float n=AudioMath.LadderSemitones(AudioMath.ChainRung(robot-1,start,d,topRung,full),PitchLadder.Pentatonic,1f,cap); if(n>cap) capped=false; sum+=n; } return sum/(to-from+1); }
     float a=Avg(1,4), b=Avg(5,8), c=Avg(9,13), e=Avg(15,19), f=Avg(20,25);
     if(!(a+1f<b && b+0.5f<c && c+1f<e && e+1f<f)) { climbs=false; Console.WriteLine($"  tune {t.Groups[1].Value} from {start}: {a:0.0} {b:0.0} {c:0.0} {e:0.0} {f:0.0}"); }
     if(Avg(4,5)<=Avg(1,2)) small=false;
     lowTop=Math.Min(lowTop,f); highTop=Math.Max(highTop,f); }
   Check(tunes>=15 && climbs,$"chain tune: in all {tunes} tunes robots 1-4, 5-8, 9-13, 15-19 and 20-25 average higher each time");
   Check(capped && small && highTop-lowTop<2.5f,$"chain tune: never above the cap, a five-robot chain already climbs, and all tunes end at about the same height ({lowTop:0.0} to {highTop:0.0} semitones)");
   // The slots (#182): each is an AudioCue of its own with a word on when it plays, and the director plays it.
   { var director=System.IO.File.ReadAllText(System.IO.Path.Combine(dir.FullName,"Assets","_Piglings","Scripts","Presentation","AudioDirector.cs"));
     int from=Array.IndexOf(ids,"WolfPress"); var deaf=new System.Collections.Generic.List<string>(); for(int i=Math.Max(0,from);i<ids.Length;i++) if(!director.Contains("SoundId."+ids[i])) deaf.Add(ids[i]);
     Check(from>0 && ids.Length-from>=30 && deaf.Count==0,$"slots: all {ids.Length-from} have something that plays them"+(deaf.Count>0?": not "+string.Join(", ",deaf):""));
     // Piglings ▸ Audio ▸ 6 must lead back to the seeds.
     var taste=System.IO.File.ReadAllText(System.IO.Path.Combine(dir.FullName,"Assets","_Piglings","Editor","AudioTaste.cs")); int rows=0; bool same=true; var inv=System.Globalization.CultureInfo.InvariantCulture;
     foreach(System.Text.RegularExpressions.Match t in System.Text.RegularExpressions.Regex.Matches(taste,@"\(""([\w.]+)"", ([\d.]+)f, ([\d.]+)f\)")){ rows++; var at=t.Groups[1].Value.Split('.');
       var line=System.Text.RegularExpressions.Regex.Match(src,@"private \w+ "+at[0]+@" = [^\n]*").Value; var seed=System.Text.RegularExpressions.Regex.Match(line,at[at.Length-1]+@" = ([\d.]+)");
       same&=seed.Success && float.Parse(seed.Groups[1].Value,inv)==float.Parse(t.Groups[2].Value,inv) && t.Groups[2].Value!=t.Groups[3].Value; }
     Check(rows==4 && same,"balance: today's side of the four values is what AudioDefinition is made with"); }
   Check(ids.Length>=30 && missing.Count==0,$"audio: all {ids.Length} sounds have a cue field and a case in AudioDefinition"+(missing.Count>0?": missing "+string.Join(", ",missing):"")); }
}
}
