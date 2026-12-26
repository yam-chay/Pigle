using System;
using System.Collections.Generic;
using System.Linq;
using Piglings.Meta;
using Piglings.Simulation;

partial class P{
// The stone choice (#159): the trough's numbers, the piles, the row under the hand, the stage and the camera's way in.
static StoneProgression StoneRule(int start,int times,params int[] refill)=>new StoneProgression(new[]{0,20,40,60,80,100,125,150,175,200,250,300,350,400,450,500,600,700,800,900,1000}.Select(t=>t*times).ToArray(),start,
 new[]{1,5,10,15}.Select((at,i)=>new StoneEvolution(at,refill[i],10*(i+1))).ToArray());
static StoneFacts StoneAt(int hits)=>new StoneFacts(StoneRule(6,1,1,2,3,4),hits,new[]{1,1,1,1},new[]{.08f,.096f,.104f,.112f},1f);
static StoneFacts GravelAt(int hits)=>new StoneFacts(StoneRule(10,2,2,2,2,2),hits,new[]{3,4,5,6},new[]{.055f,.055f,.055f,.055f},.25f);

static void StoneChoiceChecks(){
 // ---------- the numbers ----------
 var s=StoneAt(130); var g=GravelAt(30);
 Check(s.Evolution==1 && s.Done==70 && s.Needed==115 && s.Stones==13,$"stones: 130 hits fill 70 of 115 toward the third stone (got {s.Done}/{s.Needed}, evolution {s.Evolution}, {s.Stones} on the pile)");
 Check(g.Evolution==0 && g.Done==30 && g.Needed==120 && g.Stones==11,$"stones: 30 hits fill gravel's trough 30 of 120 (got {g.Done}/{g.Needed}, {g.Stones})");
 Check(s.Next==150 && s.Notches.SequenceEqual(new[]{80,100,125,150,175}),"stones: a notch for every stone the pile gets on the way, the last one is the next evolution");
 Check(s.Gain(StoneStat.Points,2)==10f && s.Gain(StoneStat.PerHour,2)==1f && s.Gain(StoneStat.Pieces,2)==0f && s.Gain(StoneStat.Size,3)==1.6f && s.Gain(StoneStat.Weight,3)==0f,"stones: the next evolution's gains, and only what it changes");
 Check(g.Gain(StoneStat.Pieces,1)==1f && g.Gain(StoneStat.PerHour,1)==0f && g.Value(StoneStat.Size,0)==5.5f,"stones: gravel gains a piece, not a bigger one");
 Check(StoneAt(620).Gain(StoneStat.Pile,3)==0f && s.Gain(StoneStat.Pile,2)==2f,"stones: the pile never shrinks in a comparison");
 var both=new[]{s,g};
 Check(StoneFacts.MostOf(StoneStat.Pieces,both)==6f && StoneFacts.MostOf(StoneStat.Pile,both)==31f && StoneFacts.MostOf(StoneStat.Size,both)==11.2f,"stones: one scale for every kind, up to the most any of them reaches");
 bool agrees=true, inside=true, fits=true;
 for(int hits=0;hits<=2200;hits+=7) foreach(var f in new[]{StoneAt(hits),GravelAt(hits)}){
  if(f.Fill<0f||f.Fill>1f||f.Done<0||f.Done>f.Needed||f.Needed<1) inside=false;
  if(!f.Last && hits>=f.To) agrees=false; if(f.Evolution>0 && hits<f.HitsFor(f.Evolution)) agrees=false;
  foreach(StoneStat stat in Enum.GetValues(typeof(StoneStat))) for(int e=f.Evolution;e<4;e++) if(f.Value(stat,e)>StoneFacts.MostOf(stat,new[]{f})+.001f || f.Gain(stat,e)<0f) fits=false;
 }
 Check(agrees,"stones: the trough is always between the evolution the save has and the next one");
 Check(inside,"stones: the trough is never over its ends, past the last level too");
 Check(fits,"stones: no bar is ever longer than its board");
 Check(StoneAt(1000).Last && StoneAt(1000).Fill==1f && StoneAt(1000).Next==-1 && StoneAt(0).Fill==0f,"stones: full at the last level, empty on the first night");
 var alone=new StoneFacts(new StoneProgression(new int[0],5,new StoneEvolution[0]),3,new[]{1},new[]{.08f},1f);
 Check(alone.Last && alone.Fill<=1f && alone.Stones==5,"stones: a weapon with no levels and one evolution still draws");

 // ---------- the piles ----------
 bool all=true, narrow=true, standing=true, still=true;
 for(int n=1;n<=40;n++) foreach(int pieces in new[]{1,3,4,5,6}){
  float d=(pieces==1?.224f:.11f)*StoneStage.Unit, half=StoneHeap.Width(pieces)*d/2f; var p=StoneHeap.Places(n,pieces,d,StoneStage.Unit);
  if(p.Count!=n) all=false; if(p.Any(q=>Math.Abs(q.X)+half>StoneStage.Unit*.53f)) narrow=false; if(p.Any(q=>q.Up<d*.45f)||p.Any(q=>q.Up>StoneStage.Unit*.62f+d)) standing=false;
  var again=StoneHeap.Places(n,pieces,d,StoneStage.Unit); for(int i=0;i<n;i++) if(again[i].X!=p[i].X||again[i].Turn!=p[i].Turn) still=false;
 }
 Check(all,"pile: every throw has its place, 1 to 40 of them");
 Check(narrow,"pile: it never hangs over its cloth");
 Check(standing,"pile: it stands on the ground and never grows out of the picture");
 Check(still,"pile: the same pile lies the same way every time");
 Check(StoneHeap.Places(0,1,1f,1f).Count==0,"pile: an empty pile is only its cloth");
 bool apart=true; for(int pieces=2;pieces<=6;pieces++) for(int i=0;i<pieces;i++) for(int k=0;k<i;k++){ StoneHeap.InHand(pieces,i,out float x,out float y); StoneHeap.InHand(pieces,k,out float a,out float b); if((x-a)*(x-a)+(y-b)*(y-b)<.6f) apart=false; }
 Check(apart,"pile: the stones of a handful can be told apart");

 // ---------- the row ----------
 StoneRow Row(int count,int owned){ var r=new StoneRow(); r.Set(count,owned,0); return r; }
 void Run(StoneRow r,float seconds){ for(float t=0;t<seconds;t+=.0085f) r.Step(.0085f); }
 void Drag(StoneRow r,float to,float seconds){ r.Grab(); int n=(int)(seconds/.0085f); for(int i=1;i<=n;i++){ r.DragTo(to*i/n); r.Step(.0085f); } }
 var row=Row(2,2); Drag(row,.9f,.6f); Check(row.Rattle(0)>.2f && !row.Settled,"row: the piles rattle while they are dragged"); row.LetGo(); Run(row,1.5f);
 Check(row.Goal==1 && row.Settled && Math.Abs(row.At-1f)<.01f,"row: dragged most of the way it settles on the next pile");
 row=Row(2,2); Drag(row,.3f,.08f); row.LetGo(); Check(row.Goal==1,"row: a short flick is enough"); Run(row,1.5f); Check(Math.Abs(row.At-1f)<.01f,"row: and it stops there");
 row=Row(2,2); Drag(row,.3f,1.2f); row.LetGo(); Run(row,1.5f); Check(row.Goal==0 && Math.Abs(row.At)<.01f,"row: a small slow drag goes back");
 row=Row(6,2); Drag(row,3f,.5f); float pulled=row.At; row.LetGo(); Run(row,2f);
 Check(pulled>1.5f && row.Goal==1 && Math.Abs(row.At-1f)<.01f,$"row: a locked sack can be pulled in ({pulled:0.0}) and springs back");
 row=Row(6,2); row.Go(5); Check(row.Goal==1,"row: it never settles on a locked sack"); row.Refuse(3); Check(row.Rattle(3)==1f,"row: a tapped sack rattles");
 row=Row(1,1); Drag(row,2f,.2f); row.LetGo(); Run(row,2f); Check(row.Goal==0 && Math.Abs(row.At)<.01f,"row: with one kind it only gives a little");
 row=Row(2,2); Drag(row,-3f,.3f); Check(row.At>-1.1f,"row: past the first pile it is on a rubber band");

 // ---------- the stage and the camera ----------
 row=Row(6,2);
 Check(StoneStage.At(655,380,row,s,false).Equals(new StoneSpot(StoneThing.Pile,0)) && StoneStage.At(1060,400,row,s,false).Equals(new StoneSpot(StoneThing.OtherPile,1)),"stage: the pile in the light and the one beside it");
 Check(StoneStage.At(100,66,row,s,false).Thing==StoneThing.Back && StoneStage.At(100,66,row,s,true).Thing==StoneThing.Back && StoneStage.At(300,600,row,s,false).Thing==StoneThing.None,"stage: the arrow is always there, the bare floor is nothing");
 bool found=true, ordered=true;
 for(int e=0;e<4;e++){ var f=StoneAt(new[]{0,130,200,620}[e]); var line=new StoneStage.Line(e,4);
  for(int i=0;i<4;i++) if(!StoneStage.At(line.X(i),StoneStage.TroughY,row,f,i%2==0).Equals(new StoneSpot(StoneThing.Evolution,i))) found=false;
  if(StoneStage.At((line.From+line.To)/2f,StoneStage.TroughY,row,f,true).Thing!=StoneThing.Trough) found=false;
  for(int i=1;i<4;i++) if(line.X(i)<line.X(i-1)+60f) ordered=false; if(line.X(e)+60f>line.From || line.To-line.From<450f || (e<3 && line.X(e+1)-60f<line.To) || line.X(0)<100f) ordered=false; }
 Check(found,"stage: every evolution and the trough can be tapped, at every evolution");
 Check(ordered,"stage: the evolutions stand in order round a trough that is always long enough");
 bool bars=true; for(int i=0;i<6;i++) if(!StoneStage.At(900,StoneStage.BoardY+i*StoneStage.BoardStep,row,s,true).Equals(new StoneSpot(StoneThing.Stat,i))) bars=false;
 Check(bars,"stage: every bar says which one it is (tooltips, #162)");
 bool points=true; foreach(var spot in new[]{new StoneSpot(StoneThing.Pile,0),new StoneSpot(StoneThing.OtherPile,1),new StoneSpot(StoneThing.Evolution,2),new StoneSpot(StoneThing.Trough),new StoneSpot(StoneThing.Back)}){
  StoneStage.MiddleOf(spot,row,s,0f,out float x,out float y); if(!StoneStage.At(x,y,row,s,false).Equals(spot)) points=false; }
 Check(points,"stage: where a tooltip points is on the thing itself");
 var room=new CameraPose(1.16f,1.15f); var stage=StoneStage.Frame(.06f,.35f,.7f/440f,16f/9f,0f);
 Check(Math.Abs((.35f-stage.Y)/stage.Size-(1f-StoneStage.FloorY/406f))<.001f && Math.Abs(stage.X-.06f)<.001f,"stage: the camera puts the rug's pile exactly on the middle pile's place");
 Check(StoneStage.Frame(0,0,1f,1f,0f).Size>=StoneStage.Width/2f,"stage: a narrow picture still has all of it");
 bool steady=true, straight=true; float was=0f; (double x,double y) Seen(CameraPose c)=>((.06f-c.X)/c.Size,(.35f-c.Y)/c.Size); var a0=Seen(room); var a1=Seen(stage);
 for(int i=1;i<=20;i++){ var c=CameraFraming.Dive(room,stage,i/20f); float z=StoneStage.Zoom(c.Size,room.Size,stage.Size); if(Math.Abs(z-i/20f)>.002f||z<=was) steady=false; was=z;
  var p=Seen(c); if(Math.Abs((p.x-a0.x)*(a1.y-a0.y)-(p.y-a0.y)*(a1.x-a0.x))>.002) straight=false; }
 Check(steady,"camera: going in, everything grows at an even pace, and the piles know how far it is");
 Check(straight,"camera: the pile goes straight to its place in the picture");
 var end=CameraFraming.Dive(room,stage,1f); Check(Math.Abs(end.Size-stage.Size)<1e-4f && Math.Abs(end.Y-stage.Y)<1e-4f && Math.Abs(CameraFraming.Dive(room,stage,0f).Y-room.Y)<1e-4f,"camera: it starts and ends on its frames");
 Check(CameraFraming.Dive(room,new CameraPose(2f,1.15f),.5f).Y>1.5f,"camera: two frames of one size are a plain move");
}
}
