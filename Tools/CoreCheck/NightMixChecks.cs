using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Piglings.Events;
using Piglings.Rules;
using Piglings.Runtime;
using Piglings.Simulation;

// Who comes tonight, and how the first three special wolfbots move (#163).
partial class P{
static void NightMixChecks(){
 const string plain="wolfbot_basic", jump="wolfbot_jumper", dish="wolfbot_dish", grip="wolfbot_plungers";
 // --- The mix ---
 { bool share=true,lead=true,guests=true,first=true,two=false,three=false,count=true; var seen=new HashSet<string>();
   for(int seed=0;seed<300;seed++){
     var m=new NightMix(grip,new[]{plain,jump,dish,grip,jump},0.8f,2,3,seed); var got=new Dictionary<string,int>();
     for(int i=0;i<90;i++){ var k=m.Next(); if(i==0) first&=k==grip; got[k]=got.TryGetValue(k,out int x)?x+1:1; }
     share&=got[grip]>=68 && got[grip]<=76; count&=m.Guests.Count>=2 && m.Guests.Count<=3 && !m.Guests.Contains(grip) && m.Guests.Distinct().Count()==m.Guests.Count && got.Count==1+m.Guests.Count;
     two|=m.Guests.Count==2; three|=m.Guests.Count==3;
     foreach(var g in m.Guests){ seen.Add(g); guests&=got.TryGetValue(g,out int x) && x>=(m.Guests.Count==2?8:5) && x<=(m.Guests.Count==2?10:7); }
     // 15 in a row touch three packs of ten at most, so at most six guests. Any two packs: every guest.
     var n=new NightMix(grip,new[]{plain,jump,dish},0.8f,2,3,seed); var run=new List<string>(); for(int i=0;i<60;i++) run.Add(n.Next());
     for(int i=0;i+15<=60;i++) lead&=run.Skip(i).Take(15).Count(k=>k==grip)>=9;
     foreach(var g in n.Guests) for(int i=0;i+30<=60;i++) guests&=run.Skip(i).Take(30).Contains(g); }
   Check(share && first,"night mix: the lead is about 80% of the swarm, every night, and the first one in");
   Check(lead,"night mix: the lead is never missing: at least 9 of any 15 in a row");
   Check(guests && count,"night mix: every guest comes, about evenly, and only once on the list");
   Check(two && three && seen.Count==3,"night mix: two guests or three, and every kind gets its turn from night to night"); }
 { List<string> Run(int seed){ var m=new NightMix(jump,new[]{plain,dish,grip},0.8f,2,3,seed); var l=new List<string>(m.Guests); for(int i=0;i<40;i++) l.Add(m.Next()); return l; }
   Check(Run(7).SequenceEqual(Run(7)) && Enumerable.Range(0,20).Select(s=>string.Join(",",Run(s))).Distinct().Count()>10,"night mix: the same seed is the same night, another seed another"); }
 // Looking ahead (#170, the hill shows who comes): the kinds, their order and the guests stay exactly those without a look.
 { bool same=true,told=true; for(int seed=0;seed<300;seed++){ var a=new NightMix(grip,new[]{plain,jump,dish},0.8f,2,3,seed); var b=new NightMix(grip,new[]{plain,jump,dish},0.8f,2,3,seed); var look=new Random(seed);
     same&=a.Guests.SequenceEqual(b.Guests); for(int i=0;i<120;i++){ string next=null; for(int k=look.Next(4);k>0;k--){ int far=look.Next(20); b.Peek(far); next=b.Peek(0); } var kind=b.Next(); same&=a.Next()==kind; told&=next==null||next==kind; } }
   Check(same&&told,"night mix: looking up to 20 ahead, any number of times, changes neither who comes nor the order (300 seeds)"); }
 { var one=new NightMix(jump,new[]{plain,jump},0.8f,2,3,1); int j=0; for(int i=0;i<50;i++) if(one.Next()==jump) j++;
   Check(one.Guests.Count==1 && j==40,"night mix: the first jumpers' night has one guest kind, the plain one, and still 80% jumpers");
   var alone=new NightMix(plain,new[]{plain},0.8f,2,3,1); bool all=alone.Guests.Count==0; for(int i=0;i<50;i++) all&=alone.Next()==plain;
   Check(all,"night mix: before any kind is met, every wolfbot is plain");
   Check(new NightMix(jump,new[]{plain,dish},1f,2,3,1).Guests.Count==0 && new NightMix(jump,new[]{plain,dish},0.8f,0,0,1).Guests.Count==0
      && new NightMix(jump,null,0.8f,2,3,1).Next()==jump && new NightMix(null,new[]{plain},0.8f,3,1,1).Guests.Count==1,"night mix: no guests, no list, no lead and a wrong range all still give a night"); }

 // --- The nights the editor tool sets (#173: the dish rests) ---
 { var dir=new DirectoryInfo(AppContext.BaseDirectory);
   while(dir!=null && !Directory.Exists(Path.Combine(dir.FullName,"Assets","_Piglings"))) dir=dir.Parent;
   string Read(string f)=>File.ReadAllText(Path.Combine(dir.FullName,"Assets","_Piglings","Editor",f));
   var nights=Regex.Matches(Read("LinearNightsTool.cs"),"new Row\\(\"(\\w+)\"").Select(m=>m.Groups[1].Value).ToList();
   var leads=Regex.Matches(Read("WolfbotKindsTool.cs"),"\\(\"(Night_\\w+)\", \"(Robot_\\w+)\"\\)").Select(m=>(at:nights.IndexOf(m.Groups[1].Value)+1,kind:m.Groups[2].Value)).ToList();
   int First(string k)=>leads.Where(l=>l.kind==k).Select(l=>l.at).DefaultIfEmpty(0).Min();
   Check(leads.Count>0 && leads.All(l=>l.at==3||l.at>=6) && leads.Select(l=>l.at).Distinct().Count()==leads.Count,"wolfbot nights: only plain ones before night 6 but for the jumpers' night 3 (#190), and one lead a night");
   Check(First("Robot_Jumper")==3 && First("Robot_Dodger")==9 && First("Robot_Plungers")==12 && First("Robot_Pathfinder")==14 && First("Robot_Dish")==0,"wolfbot nights: springs from 3, dodgers from 9, plungers from 12, pathfinders on 14, and the dish leads none"); }

 // --- The jumper ---
 { const float dt=0.02f; var c=new JumpClock(1.9f,0.7f,0.5f,0.35f,5f); float height=0f,t=0f; bool tell=true,still=true; var was=c.Part; float crouched=0f; int leaps=0;
   while(t<27.5f){ var part=c.Part; float s=c.Step(dt); height+=s*dt; t+=dt;
     if(part==JumpPart.Crouch){ crouched+=dt; still&=s==0f; }
     if(part==JumpPart.Leap && was!=JumpPart.Leap){ leaps++; tell&=was==JumpPart.Crouch && crouched>0.45f; crouched=0f; }
     tell&=c.Progress>=0f && c.Progress<=1f; was=part; }
   Check(tell && still && leaps>=9,"jumper: every leap comes after a crouch, and it stands still in the crouch");
   Check(Math.Abs(height/t-c.Average)<0.05f && c.Average>1f && c.Average<1.25f,$"jumper: over a whole round it climbs only a little faster than a plain one (x{c.Average:0.00})");
   Check(new JumpClock(0f,1f,0f,0f,5f).Part==JumpPart.Crouch,"jumper: no numbers make a leap without its crouch"); }

 // --- The plungers ---
 { const float dt=0.02f; var g=new PlungerGrip(0.45f,0.3f,0.2f);
   Check(!g.Slipped && g.Step(dt)==0f,"plungers: nothing slides before a hit");
   bool first=g.Holds(false), again=g.Holds(false); float down=0f; bool forward=true; for(int i=0;i<30;i++){ float d=g.Step(dt); forward&=d>=0f; down+=d; }
   Check(first && again && g.Slipped,"plungers: the first hit holds, and the same stone a moment later doesn't count");
   Check(forward && Math.Abs(down-0.45f)<1e-3f && !g.Sliding,"plungers: it slides down once, all the way, then climbs on");
   Check(!g.Holds(false),"plungers: the second hit drops it");
   Check(!new PlungerGrip(0.45f,0.3f,0.2f).Holds(true),"plungers: a bomb tears both hands off at once");
   var h=new PlungerGrip(0.45f,0.3f,0.2f); h.Holds(false); Check(!h.Holds(true),"plungers: a bomb counts right after the first hit too"); }

 // --- The dish ---
 { const float dt=0.02f; var e=new DishEar(0.35f); int way=0; float heard=0f;
   Check(e.Step(dt,0)==0 && e.Side==0,"dish: nobody near, no sideways");
   while(way==0 && heard<2f){ way=e.Step(dt,1); heard+=dt; }
   Check(way==-1 && heard>0.33f && heard<0.42f && e.Side==1,"dish: it turns to the sound first, then goes the other way");
   Check(e.Step(dt,-1)==0 && e.Side==-1,"dish: a sound from the other side makes it listen again");
   bool stays=true; for(int i=0;i<200;i++) stays&=e.Step(dt,i%10<5?1:-1)==0;
   Check(stays,"dish: between two of them it doesn't shake from side to side"); }

 // --- The save counts each kind on its own ---
 { var n=new Night(Hours(100000),new ScoreCurve()); var tally=new MasteryTally(n.Bus,n.St); var c=new ChainId(n.Ids.Next()); var s=n.Ids.Next(); n.Bus.Publish(new ThrowReleased(c,s,"stone"));
   foreach(var kind in new[]{plain,jump,jump,dish}){ var r=n.Ids.Next(); n.Bus.Publish(new RobotSpawned(r,kind)); n.Bus.Publish(new RobotLostGrip(r,c,Attribution.FromThrowable(s))); }
   Check(n.St.Dropped[plain]==1 && n.St.Dropped[jump]==2 && n.St.Dropped[dish]==1,"kinds: each one's falls are counted under its own id"); }
}
}
