using System;
using System.Linq;
using Piglings.Presentation; using Piglings.Simulation;

// The loop without buttons (#148).
partial class P{
static void LoopChecks(){
 const float dt=1f/60f;
 // --- Hold the moon ---
 { var h=new HoldFill(); int fired=0; float at=0f, was=0f; bool rises=true;
   for(int i=1;i<=180;i++){ if(h.Step(dt,true,2f,0.7f)){ fired++; at=i*dt; } rises&=h.Fill>=was; was=h.Fill; }
   Check(fired==1&&MathF.Abs(at-2f)<0.03f&&rises&&h.Fill==1f,$"hold: the moon fills in 2 seconds and starts the night once (at {at:0.00})");
   h.Step(1f,false,2f,0.7f); Check(h.Fill==1f&&!h.Step(5f,true,2f,0.7f),"hold: full stays full, a second hold can't start it again");
   h.Reset(); Check(h.Fill==0f&&h.Shown==0f,"hold: back in the barn it's empty again"); }
 { var h=new HoldFill(); bool fired=false; for(int i=0;i<114;i++) fired|=h.Step(dt,true,2f,0.7f);   // 1.9 s
   float high=h.Fill, biggest=0f, was=high; int frames=0; while(h.Fill>0f&&frames<600){ fired|=h.Step(dt,false,2f,0.7f); biggest=MathF.Max(biggest,was-h.Fill); was=h.Fill; frames++; }
   Check(!fired&&high>0.9f&&frames*dt>0.5f&&frames*dt<0.75f&&biggest<0.03f,$"hold: let go at 1.9 s it starts nothing and empties gently ({frames*dt:0.00} s)");
   for(int i=0;i<60;i++) fired|=h.Step(dt,true,2f,0.7f); for(int i=0;i<60;i++) fired|=h.Step(dt,false,2f,0.7f); for(int i=0;i<90;i++) fired|=h.Step(dt,true,2f,0.7f);
   Check(!fired,"hold: two short holds don't add up to one"); }
 { var h=new HoldFill(); h.Step(dt,true,2f,0.7f); h.Tease(); float top=0f; bool fired=false; for(int i=0;i<90;i++){ fired|=h.Step(dt,false,2f,0.7f); top=MathF.Max(top,h.Shown); }
   Check(!fired&&top>0.2f&&top<0.5f&&!h.Teasing&&h.Shown==0f,"hold: a tap starts nothing, it shows a little of the filling and is quiet again");
   h.Tease(); h.Step(dt,true,2f,0.7f); Check(!h.Teasing,"hold: holding it for real ends the hint"); }
 // --- The flow without buttons ---
 { var all=(FlowState[])Enum.GetValues(typeof(FlowState));
   Check(all.Where(FlowSteps.CanStartNight).SequenceEqual(new[]{FlowState.NightMap}),"flow: a night starts from the sky only");
   Check(FlowSteps.Forward(FlowState.BarnRoom)==ForwardStep.ToTheSky&&FlowSteps.Forward(FlowState.NightMap)==ForwardStep.HoldTheMoon,"flow: Enter pulls the cord in the barn and holds the moon in the sky");
   Check(all.Where(FlowSteps.CanGoToBarn).OrderBy(s=>s).SequenceEqual(new[]{FlowState.Tower,FlowState.PegPicker,FlowState.WeaponPicker,FlowState.NightMap}.OrderBy(s=>s)),"flow: Esc and the barn lead home from every close-up and from the sky");
   Check(all.All(s=>(FlowSteps.Arrow(s)==ArrowWhen.Always)==FlowSteps.IsCloseUp(s)),"arrow: it's always there in the close-ups, and only there");
   Check(FlowSteps.Arrow(FlowState.Night)==ArrowWhen.Never&&!FlowSteps.ArrowShows(ArrowWhen.Never,99f,5f)&&!FlowSteps.ArrowShows(ArrowWhen.AfterWait,4.9f,5f)&&FlowSteps.ArrowShows(ArrowWhen.AfterWait,5f,5f)&&FlowSteps.ArrowShows(ArrowWhen.Always,0f,5f),"arrow: elsewhere it waits for a quiet hand, and never comes in the night"); }
 // --- The arrow's picture: whole inside its square, outline included ---
 { float edge=9f; for(int i=0;i<=200;i++){ float t=i/100f-1f; edge=MathF.Min(edge,MathF.Min(MathF.Min(LoopShapes.Arrow(t,1f),LoopShapes.Arrow(t,-1f)),MathF.Min(LoopShapes.Arrow(1f,t),LoopShapes.Arrow(-1f,t)))); }
   Check(edge>0.16f&&LoopShapes.Arrow(0f,0f)<0f&&LoopShapes.Arrow(0.6f,0.5f)>0f&&MathF.Abs(LoopShapes.Arrow(0.4f,-0.1f)-LoopShapes.Arrow(-0.4f,-0.1f))<1e-4f,$"arrow: it fits its picture with its outline ({edge:0.00}) and both sides are the same"); }
}
}
