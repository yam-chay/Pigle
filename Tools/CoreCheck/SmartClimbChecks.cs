using System;
using System.Collections.Generic;
using System.Linq;
using Piglings.Presentation;
using Piglings.Simulation;

// The wolfbots that choose their way up (#173): the pathfinder and the dodger, with the numbers the tool gives them.
partial class P{
// A barn's holds as the game has them: 3 and 4 a floor, and as many more as it is wider. special: every so-manyth has a special peg.
static PegMap Holds(int floors,int wider,int special=0){ var at=new List<(float x,float y)>(); for(int f=0;f<floors;f++) for(int q=0;q<2;q++){ int n=(q==1?4:3)+wider; for(int i=0;i<n;i++) at.Add(((i-(n-1)/2f)*1.1f,3f+1.6f*f+(q==1?0.54f:1.12f))); }
 var m=new PegMap(); m.Resize(at.Count); for(int i=0;i<at.Count;i++) m.Set(i,at[i].x,at[i].y,special>0&&i%special==2); return m; }
static void SmartClimbChecks(){
 const float dt=0.02f; PathClimb Path()=>new PathClimb(5f,0.4f,0.3f,0.5f,0.15f);
 // --- The pathfinder ---
 { var rnd=new Random(3); bool tell=true,near=true,steps=true,there=true,up=true; float slow=9f,fast=0f; int runs=0;
   foreach(var (floors,wider,climb) in new[]{(3,1,0.4f),(4,2,0.3575f),(5,2,0.374f)}) for(int k=0;k<40;k++){ var m=Holds(floors,wider,k%2==0?7:0); var p=Path(); float half=1.9f+0.55f*wider,x=(float)rnd.NextDouble()*2f*half-half,y=2.4f,t=0f,shown=0f,fromX=x,fromY=y,top=3f+1.6f*floors+0.77f; float toX=0f,toY=0f; bool ran=false;
     while(y<top&&t<120f){ bool had=p.HasWay; p.Step(dt,x,y,climb,m,out float mx,out float my); t+=dt; steps&=Math.Sqrt(mx*mx+my*my)<=5f*dt+1e-4f&&Math.Abs(x+mx)<=half+0.35f; up&=my>=-1e-4f; x+=mx; y+=my;
       if(p.HasWay&&!p.Runs){ if(!had||toX!=p.ToX||toY!=p.ToY) shown=0f; shown+=dt; toX=p.ToX; toY=p.ToY; fromX=x; fromY=y; }
       if(p.Runs&&!ran){ runs++; tell&=shown>=0.39f&&toX==p.ToX&&toY==p.ToY; near&=m.InTheWay(fromX,fromY,toX,toY,0.5f)<0; }
       if(ran&&!p.Runs&&!p.HasWay) there&=Math.Abs(x-toX)<1e-3f&&Math.Abs(y-toY)<1e-3f; ran=p.Runs; }
     up&=y>=top; if(k%2==1){ float share=(top-2.4f)/t/climb; slow=Math.Min(slow,share); fast=Math.Max(fast,share); } }
   Check(runs>400&&tell,"pathfinder: he never runs before he has shown exactly that way for 0.4 seconds");
   Check(near,"pathfinder: no way of his passes within half a unit of a special peg above him");
   Check(steps&&up&&there,"pathfinder: he runs straight there, stops right under the hold, stays on the wall and always gets to the roof");
   Check(slow>0.85f&&fast<1.05f,$"pathfinder: over the whole wall as fast as a plain one ({slow:0.00} to {fast:0.00})"); }
 { var m=new PegMap(); m.Resize(3); m.Set(0,0f,4f,false); m.Set(1,1f,4.2f,false); m.Set(2,0f,5f,false); var p=Path(); p.Step(dt,0f,3f,0.4f,m,out _,out _); bool straight=p.HasWay&&p.ToX==0f&&p.ShyFor>100f;
   m.Set(0,0f,4f,true); for(int i=0;i<200&&p.ToX==0f;i++) p.Step(dt,0f,3f,0.4f,m,out _,out _); bool turned=!p.Runs&&p.HasWay&&p.ToX==1f&&p.GoesIn>=0.3f&&p.ShyFor<0.1f&&p.ShyX==0f&&p.ShyY==4f;
   Check(straight&&turned,"pathfinder: a special peg put on his way while he rests sends him another way, with its tell, and he shows which peg it was");
   m.Set(1,1f,4.2f,true); var q=Path(); float y=3f; bool climbs=true; int rings=0; float before=99f; for(int i=0;i<100;i++){ q.Step(dt,0f,y,0.4f,m,out float mx,out float my); climbs&=mx==0f&&Math.Abs(my-0.4f*dt)<1e-6f&&!q.HasWay; if(q.ShyFor<before) rings++; before=q.ShyFor; y+=my; }
   Check(climbs&&rings==1,"pathfinder: with no way he would take he climbs straight up like a plain one, and the peg isn't marked over and over"); }
 // How many lines there are on a full night 14: 80% of about 14 on the wall (simulated), shown for the last 0.4 s before a run and in it.
 { var rnd=new Random(5); var m=Holds(4,2,6); var all=Enumerable.Range(0,11).Select(_=>(p:Path(),x:(float)rnd.NextDouble()*6f-3f,y:2.4f+(float)rnd.NextDouble()*6f)).ToArray(); double sum=0; int most=0,n=0;
   for(int f=0;f<6000;f++){ int lines=0; for(int i=0;i<all.Length;i++){ var a=all[i]; a.p.Step(dt,a.x,a.y,0.3575f,m,out float mx,out float my); a.x+=mx; a.y+=my; if(a.y>10.1f){ a.p=Path(); a.y=2.4f; a.x=(float)rnd.NextDouble()*6f-3f; } if(a.p.HasWay&&(a.p.Runs||a.p.GoesIn<=0.4f)&&a.y>3f) lines++; all[i]=a; } if(f>500){ sum+=lines; n++; most=Math.Max(most,lines); } }
   Check(sum/n<5.5,$"pathfinder: {sum/n:0.0} lines at once on a full night 14 for 11 of them, {most} at the very most"); }

 // A wolfbot falls at him again and again: he goes to a hold beside him after a flash of that way, and is no faster up for it.
 { var rnd=new Random(8); bool aside=true,shown=true,holds=true,up=true; int saves=0,right=0; float fast=0f;
   for(int k=0;k<60;k++){ var m=Holds(4,2,k%2==0?7:0); var p=Path(); float x=(float)rnd.NextDouble()*5f-2.5f,y=2.4f,t=0f,sx=0f,flash=0f; int side=1; bool saving=false; while(y<10.17f&&t<200f){
       if(p.CanSave&&rnd.Next(300)==0){ side=rnd.Next(2)*2-1; p.Save(x,y,side,m); if(!p.CanSave){ saves++; saving=true; sx=x; flash=0f; if((p.ToX-x)*side>0f) right++; aside&=Math.Abs(p.ToX-x)>=0.4f&&Math.Abs(p.ToX-x)<=1.3f; holds&=m.InTheWay(x,y,p.ToX,p.ToY,0.5f)<0; } }
       p.Step(dt,x,y,0.3575f,m,out float mx,out float my); if(saving){ flash+=dt; if(mx!=0f){ shown&=flash>0.14f&&flash<0.2f; saving=false; } } x+=mx; y+=my; t+=dt; }
     up&=y>=10.17f; if(k%2==1) fast=Math.Max(fast,7.77f/t/0.3575f); }
   Check(saves>200&&aside&&holds&&up,"pathfinder: from under a falling wolfbot he goes to a hold beside him, by a way he would take, and still gets to the roof"); Check(right>saves*7/10,$"pathfinder: mostly to the side away from it ({right} of {saves})");
   Check(shown,"pathfinder: also then he shows the way first, for 0.15 s"); Check(fast<1.08f,$"pathfinder: he is not faster up for it ({fast:0.00} x a plain one)"); }

 // --- The dodger ---
 { bool once=true,wall=true,other=true,off=true,far=true,crouch=true; var rnd=new Random(1); var none=new Crowd();
   foreach(float half in new[]{1.9f,2.45f,3f}) for(int k=0;k<200;k++){ float x=((float)rnd.NextDouble()*2f-1f)*half; var d=new HopDodge(k%2==0?1:-1,x,1.6f,2.4f,0.12f,0.3f,1f,-half,half);
     for(int h=0;h<6;h++){ int side=d.Side; float was=x; for(int i=0;i<20;i++) once&=d.Step(dt,x)==0f&&d.Part==DodgePart.Leans; d.Go(x,3f,none); int low=0,steps=0; while(d.Part==DodgePart.Crouches){ crouch&=d.Step(dt,x)==0f; low++; } crouch&=low==6; while(d.Part==DodgePart.Leaps){ d.Go(x,3f,none); x+=d.Step(dt,x); steps++; }
       float room=side<0?was+half:half-was,want=Math.Min(2.4f,room); far&=want>=1.599f&&Math.Abs(x-was-side*want)<1e-3f&&steps==15; wall&=Math.Abs(x)<=half+1e-3f; float t=0f; while(d.Part==DodgePart.OffBalance){ d.Go(x,3f,none); off&=d.Step(dt,x)==0f; t+=dt; } off&=Math.Abs(t-1f)<0.03f;
       other&=d.Side==-side||Math.Abs(x-side*1.6f)>half-1e-3f; } }
   Check(far&&once,"dodger: he only leaps when something comes, once, to the side he leans to, and at least 1.6 far"); Check(crouch,"dodger: he crouches before every leap"); Check(wall,"dodger: never off the wall, on every width");
   Check(off,"dodger: a second off balance after it, and nothing moves him then"); Check(other,"dodger: then he leans the other way, but for a wall there"); }
 { var some=new Crowd(); some.Add(2.4f,3f); var d=new HopDodge(1,0f,1.6f,2.4f,0.12f,0.3f,1f,-2.45f,2.45f); float x=0f; d.Go(0f,3f,some); while(d.Part!=DodgePart.OffBalance) x+=d.Step(dt,x); bool free=Math.Abs(x-1.8f)<1e-3f;
   some.Clear(); some.Add(2.3f,4.2f); d=new HopDodge(1,0f,1.6f,2.4f,0.12f,0.3f,1f,-2.45f,2.45f); x=0f; d.Go(0f,3f,some); while(d.Part!=DodgePart.OffBalance) x+=d.Step(dt,x); bool under=Math.Abs(x-1.8f)<1e-3f;
   for(int i=0;i<50;i++) some.Add(1.6f+0.02f*i,3f); d=new HopDodge(1,0f,1.6f,2.4f,0.12f,0.3f,1f,-2.45f,2.45f); d.Go(0f,3f,some); x=0f; while(d.Part!=DodgePart.OffBalance) x+=d.Step(dt,x);
   Check(free&&under&&x>=1.599f,"dodger: he lands where nobody is and nobody hangs right above, and leaps all the same when it is full everywhere"); }
 { // A wolfbot falls at him from two units up, straight and a little to the side: does the leap get him out before it is there?
   bool clear=true; foreach(float beside in new[]{-0.3f,0f,0.3f}) foreach(float speed in new[]{0f,2f,4f}){ float bx=beside,by=2f,v=-speed,x=0f; var d=new HopDodge(1,0f,1.6f,2.4f,0.12f,0.3f,1f,-2.45f,2.45f); var none=new Crowd(); while(by>-1f){ if(d.Part==DodgePart.Leans&&by>0f&&HopDodge.Comes(x-bx,-by,0f,v,0.4f,0.42f)) d.Go(x,0f,none); x+=d.Step(dt,x); v-=9.81f*dt; by+=v*dt; clear&=(bx-x)*(bx-x)+by*by>0.348f*0.348f; } clear&=d.Part!=DodgePart.Leans; }
   Check(clear,"dodger: a wolfbot falling at him misses him"); }
 { // A real throw: from the pig to him, and to the side he leans to. How long before it is there does he see it?
   float See(float aimX,float y,out bool seen){ ThrowSolver.TrySolve(aimX,y-9.1f,8f,9.81f,out float vx,out float vy); float sx=0f,sy=9.1f; seen=false; for(float t=0f;t<2f&&sy>y-1f;t+=dt){ if(HopDodge.Comes(1f-sx,y-sy,vx,vy,0.4f,0.42f)){ seen=true; float left=0f; float ax=sx,ay=sy,bx=vx,by=vy; while(ay>y&&left<1f){ by-=9.81f*dt; ax+=bx*dt; ay+=by*dt; left+=dt; } return left; } vy-=9.81f*dt; sx+=vx*dt; sy+=vy*dt; } return 0f; }
   float a=See(1f,5f,out bool at),b=See(1f,7.4f,out bool high); See(2.2f,5f,out bool wide);
   Check(at&&high&&a>0.18f&&a<0.5f&&b>0.18f&&b<0.5f,$"dodger: a stone thrown at him is seen in time for the leap ({a:0.00} and {b:0.00} s before)"); Check(!wide,"dodger: one that passes well beside him doesn't move him");
   Check(!HopDodge.Comes(0f,1f,0f,-5f,0.4f,0.42f)&&!HopDodge.Comes(1f,0f,0f,0f,0.4f,0.42f),"dodger: nor one that has passed, or hangs still"); }
 Check(WolfbotWalk.RowOf("wolfbot_pathfinder")==4&&WolfbotWalk.RowOf("wolfbot_dodger")==5&&WolfbotWalk.Rows==6,"the path: the pathfinder and the dodger walk down the hill as themselves");
}
}
