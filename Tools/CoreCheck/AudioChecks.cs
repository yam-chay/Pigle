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
 Check(Near(AudioMath.Ratio(12f),2f) && Near(AudioMath.Ratio(-12f),0.5f) && Near(AudioMath.Ratio(0f),1f),"audio: +12 semitones = an octave up (×2)");
 Check(AudioMath.Pitch(40f,0.5f,1.9f)==1.9f && AudioMath.Pitch(-40f,0.5f,1.9f)==0.5f,"audio: the final pitch is clamped to Min / Max Pitch");
 Check(AudioMath.Pitch(-40f,-1f,1.9f)>0f && AudioMath.Pitch(0f,2f,1f)==2f,"audio: the pitch is always positive (the Web plays no negative pitch), and a max below min can't invert it");

 // --- mixer volume, pan, fades
 Check(AudioMath.ToDecibels(1f)==0f && Near(AudioMath.ToDecibels(0.5f),-6.0206f,1e-3f) && AudioMath.ToDecibels(0f)==-80f,"audio: volume 1 = 0 dB, 0.5 ≈ −6 dB, 0 = −80 dB (silent)");
 Check(AudioMath.ToDecibels(3f)==0f,"audio: a volume above 1 is never a boost");
 Check(Near(AudioMath.Pan(5f,0f,5f,0.3f),0.3f) && Near(AudioMath.Pan(-20f,0f,5f,0.3f),-0.3f) && AudioMath.Pan(0f,0f,5f,0.3f)==0f && AudioMath.Pan(2f,0f,0f,0.3f)==0f,"audio: pan follows the screen side, held at ±Pan Amount, centre = 0");
 Check(Near(AudioMath.Approach(0f,1f,2f,0.5f),0.25f) && AudioMath.Approach(0.9f,1f,2f,0.5f)==1f && AudioMath.Approach(1f,0.35f,1.5f,10f)==0.35f && AudioMath.Approach(0f,1f,0f,0.01f)==1f,"audio: music fades linearly, never overshoots; 0 s = at once");

 // --- variations never repeat back to back (P-audio-006)
 { var r=new Random(7); var pick=new NoRepeatPicker(); int last=-1; bool repeat=false; var seen=new bool[4];
   for(int i=0;i<400;i++){ int k=pick.Next(4,r); if(k==last) repeat=true; if(k<0||k>=4) repeat=true; else seen[k]=true; last=k; }
   Check(!repeat && seen[0]&&seen[1]&&seen[2]&&seen[3],"audio: 400 picks from 4 variations: never the same twice in a row, every one used");
   Check(new NoRepeatPicker().Next(0,r)==-1 && new NoRepeatPicker().Next(1,r)==0,"audio: no clips = nothing to pick; one clip = always it");
   var p2=new NoRepeatPicker(); p2.Next(5,r); p2.Next(5,r); int a=p2.Next(2,r); Check(a==0||a==1,"audio: the list getting shorter while playing never picks past its end"); }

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
   var m=System.Text.RegularExpressions.Regex.Match(src,@"enum SoundId\s*\{([^}]*)\}");
   var ids=m.Groups[1].Value.Split(new[]{',',' ','\n','\r','\t'},StringSplitOptions.RemoveEmptyEntries);
   var missing=new System.Collections.Generic.List<string>();
   foreach(var id in ids){
     string n=id=="Throw"?"throwRelease":char.ToLowerInvariant(id[0])+id.Substring(1);
     if(!src.Contains("private AudioCue "+n+" ")) missing.Add(id+" (field "+n+")");
     if(!src.Contains("case SoundId."+id+": return "+n+";")) missing.Add(id+" (case)");
   }
   Check(ids.Length>=30 && missing.Count==0,$"audio: all {ids.Length} sounds have a cue field and a case in AudioDefinition"+(missing.Count>0?": missing "+string.Join(", ",missing):"")); }
}
}
