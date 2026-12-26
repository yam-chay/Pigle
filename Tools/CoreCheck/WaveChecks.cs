using System;
using System.Linq;
using Piglings.Definitions;
using Piglings.EditorTools;
using Piglings.Rules;
using Piglings.Simulation;

// Wolfbots in groups, and the climb by the barn's floors (#167).
partial class P{
static void WaveChecks(){
 // --- When, and how many ---
 Check(GroupSchedule.Size(6f,0.8f,0)==8 && Math.Abs(GroupSchedule.Seconds(6f,0.8f,0)-6.4f)<1e-4f,"groups: night 9 sends 8 every 6.4 seconds");
 Check(new[]{1f,0.8f,0.6f}.All(i=>new[]{3f,6f,8f}.All(s=>Math.Abs(GroupSchedule.Size(s,i,0)*i-GroupSchedule.Seconds(s,i,0))<1e-4f)),"groups: left to the night, as many a minute as one by one");
 Check(GroupSchedule.Size(6f,0.8f,5)==5 && GroupSchedule.Seconds(6f,0.8f,5)==6f && GroupSchedule.Size(60f,0.1f,0)==GroupSchedule.Most && GroupSchedule.Size(0f,1f,0)>=2 && GroupSchedule.Seconds(0f,0.1f,3)>=1f,"groups: a size by hand keeps the seconds, and nothing gives a group of none or a hundred");

 // --- The bunch ---
 { bool apart=true,middle=true,narrow=true;
   for(int n=2;n<=GroupSchedule.Most;n++){ var p=Enumerable.Range(0,n).Select(i=>{ GroupShape.Place(i,n,out float x,out float y); return (x,y); }).ToArray();
     for(int i=0;i<n;i++) for(int j=0;j<i;j++) apart&=Math.Sqrt(Math.Pow(p[i].x-p[j].x,2)+Math.Pow(p[i].y-p[j].y,2))>0.35;
     middle&=Math.Abs(p.Sum(q=>q.x))<1e-3f && p.All(q=>Math.Abs(q.x)<=GroupShape.HalfWidth(n)+1e-5f && q.y>=0f); narrow&=GroupShape.HalfWidth(n)<0.7f; }
   Check(apart && middle && narrow,"groups: a bunch around its middle, close, and nobody on top of another"); }

 // --- Where ---
 { bool inside=true,far=true,both=true;
   foreach(float wall in new[]{1.9f,2.45f,3f}) for(int seed=0;seed<100;seed++){ var g=new GroupPlaces(seed); float half=GroupShape.HalfWidth(8),last=float.NaN,min=9f,max=-9f;
     float need=Math.Min(GroupPlaces.Apart,0.4f*2f*(wall-half));
     for(int i=0;i<60;i++){ float x=g.Next(-wall,wall,half); inside&=x-half>=-wall-1e-4f && x+half<=wall+1e-4f; if(i>0) far&=Math.Abs(x-last)>=need-1e-3f; last=x; min=Math.Min(min,x); max=Math.Max(max,x); }
     both&=min<-0.5f*(wall-half) && max>0.5f*(wall-half); }
   Check(inside && far && both,"groups: each comes up well away from the last one, all of it on the wall, and in time everywhere");
   var a=new GroupPlaces(5); var b=new GroupPlaces(5); Check(Enumerable.Range(0,20).All(_=>a.Next(-2f,2f,0.4f)==b.Next(-2f,2f,0.4f)),"groups: the same seed is the same places");
   Check(new GroupPlaces(1).Next(-0.3f,0.3f,0.6f)==0f,"groups: one wider than the wall comes up in the middle"); }
 Check(GroupShape.Middle(1.4f,1f,-1.9f,1.9f)==0.9f && GroupShape.Middle(0.2f,1f,-1.9f,1.9f)==0.2f && GroupShape.Middle(1f,5f,-1.9f,1.9f)==0f,"groups: one that opens beside a wall opens away from it");

 // --- The dishes' fan ---
 { const float dt=0.02f; var f=new GroupFan(0.25f,0.3f,1.2f,1f); for(int i=0;i<50;i++) f.Step(dt,0);
   Check(f.Open==0f && f.Side==0,"fan: closed while it's quiet");
   float t=0f; while(f.Open==0f && t<2f){ f.Step(dt,1); t+=dt; }
   Check(t>0.2f && t<0.3f && f.Side==1,"fan: the dishes turn to the stone first, then it opens");
   for(int i=0;i<20;i++) f.Step(dt,1); bool open=f.Open==1f; for(int i=0;i<50;i++) f.Step(dt,0); open&=f.Open==1f && f.Side==1;
   for(int i=0;i<70;i++) f.Step(dt,0);
   Check(open && f.Open==0f && f.Side==0,"fan: it stays open a little after the stone, then the group is a bunch again");
   var g=new GroupFan(0.25f,0.3f,1.2f,1f); for(int i=0;i<8;i++) g.Step(dt,-1); for(int i=0;i<8;i++) g.Step(dt,0); for(int i=0;i<8;i++) g.Step(dt,-1);
   Check(g.Open==0f,"fan: a stone that only just passes doesn't open it"); }

 // --- The climb by floors, and what the tool writes ---
 { var c=new ClimbByFloors(); Check(Enumerable.Range(0,8).All(n=>c.For(n)==1f),"climb by floors: not set = as usual");
   c.twoFloors=1f; c.threeFloors=2f; c.fourFloors=3f; c.fiveFloors=4f;
   Check(c.For(1)==1f && c.For(2)==1f && c.For(3)==2f && c.For(4)==3f && c.For(5)==4f && c.For(9)==4f,"climb by floors: each barn its own, past the ends the nearest");
   var w=BaselineTable.ClimbByFloors; Check(w.Length==4 && w[0]==1f && w.Zip(w.Skip(1),(a,b)=>b>=a).All(x=>x),"climb by floors: never slower on a taller barn");
   var row=BaselineTable.Nights[8]; var goals=BaselineTable.GroupGoals;
   Check(row.File==BaselineTable.GroupNight && goals.Length==row.After.Length && goals.Zip(goals.Skip(1),(a,b)=>b>a).All(x=>x) && goals.Zip(row.After,(a,b)=>a>b).All(x=>x),"groups' goals: night 9's, as many hours, rising, each higher than one by one");
   Check(BaselineTable.IsGroupGoals(row.File,goals) && !BaselineTable.IsGroupGoals("Night_01",goals) && !BaselineTable.IsGroupGoals(row.File,row.After)
      && BaselineTable.StepFor(goals.Select((g,i)=>i==2?g+1:g).ToArray(),row.After,goals)==BaselineStep.HandTuned,"groups' goals: known as a tool's, and one changed by hand stays"); }
}
}
