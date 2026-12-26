using System;
using System.Collections.Generic;
using Piglings.Definitions; using Piglings.Presentation; using Piglings.Simulation;

// The night's board, stars and camera (#139).
partial class P{
static void NightBoardChecks(){
 bool Is(float a,float b,float by=0.006f)=>MathF.Abs(a-b)<by;

 // --- The night camera before #168, for "back to before": from the first floor's foot, 15% of the picture free over the roof ---
 CameraPose Frame(int floors)=>CameraFraming.Night(3f,3f+1.6f*floors+3.3f,0.15f);
 var f2=Frame(2); var f3=Frame(3); var f4=Frame(4);
 Check(Is(f2.Size,3.82f)&&Is(f2.Y,6.82f)&&Is(f3.Size,4.76f)&&Is(f3.Y,7.76f)&&Is(f4.Size,5.71f)&&Is(f4.Y,8.71f),$"night camera: the approved sizes and centres for 2, 3 and 4 floors (got {f2}; {f3}; {f4})");
 bool bottom=true, sky=true;
 for(int n=2;n<=5;n++){ var f=Frame(n); bottom&=Is(f.Y-f.Size,3f,1e-3f); sky&=Is((f.Y+f.Size-(3f+1.6f*n+3.3f))/(2f*f.Size),0.15f,1e-3f); }
 Check(bottom&&sky,"night camera: the bottom never moves, and the sky over the roof is 15% of the picture on 2 to 5 floors");
 Check(CameraFraming.Night(3f,10f).Size==CameraFraming.Night(3f,10f,0f).Size && CameraFraming.Night(3f,10f,5f).Size<100f,"night camera: no sky asked = the frame as before; a wrong share can't send it away");

 // --- The stars: the line over the barn (before #168), then the column ---
 float setX=1802f,setY=880f,bendX=1866f,bendY=500f,moon=46f;
 for(int h=1;h<=9;h++){ var s=StarPlaces.For(h); bool rising=true; for(int i=1;i<h;i++) rising&=s[i*2]-s[i*2-2]>100f; if(s.Length!=h*2||!rising) Check(false,$"stars: {h} hours = {h} stars, left to right"); }
 { bool joined=true; for(int h=3;h<=7;h++){ var s=StarPlaces.For(h);
   for(int i=1;i<h;i++){ var a=NightSkyLayout.Way(s,i,1f,bendX,bendY,setX,setY); var b=NightSkyLayout.Way(s,i+1,0f,bendX,bendY,setX,setY); joined&=Is(a.x,b.x)&&Is(a.y,b.y); }
   var end=NightSkyLayout.Way(s,h,1f,bendX,bendY,setX,setY); joined&=Is(end.x,setX)&&Is(end.y,setY); }
   Check(joined,"stars: 3 to 7 hours, a star each; every hour ends where the next begins, the last one where the moon sets"); }

 setX=StarPlaces.SetsX; setY=StarPlaces.SetsY; bendX=StarPlaces.BendX; bendY=StarPlaces.BendY;
 { bool inside=true, down=true, joined=true;
   for(int h=1;h<=9;h++){ var s=StarPlaces.Column(h); float last=-1f; joined&=s.Length==h*2;
    for(int hour=1;hour<=h;hour++) for(int k=0;k<=40;k++){ var m=NightSkyLayout.Way(s,hour,k/40f,bendX,bendY,setX,setY);
     inside&=m.x+moon<1920f-20f&&m.x-moon>0.9f*1920f-20f&&m.y-moon>20f&&m.y+moon<1080f-20f; down&=m.y>=last-0.01f; last=m.y; }
    joined&=Is(last,setY); }
   Check(inside,"moon's column: the whole moon is inside the picture at the right edge all the way, 1 to 9 hours");
   Check(down&&joined,"moon's column: a star an hour, and the moon only ever goes down, to where it sets"); }

 // Everything apart, on every barn of the campaign and every fill. In picture points (1920x1080): the roof's outline, the board, the chain's
 // result, against the moon's whole way.
 float roofGap=1e9f,resultGap=1e9f,letters=1e9f,roofBoard=1e9f; bool under=true; string tight="";
 // The font's widest digit is 0.64 of its size, its comma 0.31, × 0.61, H 0.65, = 0.58, a space 0.19, a point 0.23 (read from Lilita One).
 float Wide(string t){ float w=0f; foreach(char ch in t) w+=ch==','?0.31f:ch=='.'?0.23f:ch==' '?0.19f:ch=='×'?0.61f:ch=='='?0.58f:0.65f; return w; }
 foreach(var (floors,extra) in new[]{(2,0),(3,0),(3,1),(4,1),(4,2),(5,2)}) foreach(float share in new[]{0f,0.5f,1f}) for(int most=0;most<=4;most++){
  float grow=new BarnWidth(extra,1.1f).Grow, topY=3f+1.6f*floors, aspect=16f/9f;
  var f=CameraFraming.Night(3f,topY+3.3f,0.015f,new BarnWidth(extra,1.1f).Eaves,new PictureFill(HillPlaces.FreeFrom,HillPlaces.FreeTo,share,most),floors,1.6f,aspect); float ppu=1080f/(2f*f.Size);
  (float x,float y) Pic(float x,float y)=>(960f+(x-f.X)*ppu,(f.Y+f.Size-y)*ppu);
  var eaveL=Pic(-NightSkyLayout.EaveX-grow,topY+NightSkyLayout.EaveY); var eaveR=Pic(NightSkyLayout.EaveX+grow,topY+NightSkyLayout.EaveY);
  roofBoard=MathF.Min(roofBoard,eaveL.x-(HillPlaces.BoardX+HillPlaces.BoardWide)); if(1920f*0.9f-20f-eaveR.x<roofGap) roofGap=1920f*0.9f-20f-eaveR.x;
  // The result as ScorePopupSpawner places it (chainScale 1.7, rise 0.5, 3 pt = 0.3 units tall).
  float half=0.15f*1.7f, endY=f.Y+f.Size-0.06f*2f*f.Size, right=f.X-f.Size*aspect+0.885f*2f*f.Size*aspect;
  var (left,width,y0)=NightSkyLayout.Result(0f,topY,grow,endY,0.5f,half,0.2f,right);
  under&=endY+half<f.Y+f.Size;
  resultGap=MathF.Min(resultGap,1920f*0.9f-20f-Pic(left+width,0f).x);
  string longest=floors<=2?"8,888 ×28.5 ×H5 = 88,888":"88,888 ×88.5 ×H5 = 888,888"; float need=width/(Wide(longest)*0.1f*1.7f);
  if(need<letters){ letters=need; tight=$"{floors} floors, {extra} wider, fill {share}, {most} cut"; }
 }
 Check(roofGap>10f&&roofBoard>10f,$"filled picture: the roof is clear of the moon's column ({roofGap:0} of 1920) and of the board ({roofBoard:0}), on every barn and fill");
 Check(resultGap>0f&&under,$"a chain's result: under the picture's top and left of the moon's column ({resultGap:0})");
 Check(letters>0.6f,$"a chain's result: a long one fits between the roof and the moon's column at its smallest letters (0.6 allowed, it needs {letters:0.00}: {tight})");

 // --- The ladder ---
 for(int n=1;n<=7;n++){ bool good=true; float last=0f;
  for(int hour=1;hour<=n;hour++) for(int t=0;t<=10;t++){
   float F(int i)=>LadderLayout.Foot(i,n,hour,t/10f,118f,762f,240f,120f);
   good&=Is(F(1),762f,0.01f)&&Is(F(n+1),118f,0.01f);
   for(int i=1;i<=n;i++) good&=F(i)-F(i+1)>=(n>1?60f:600f);
   if(t==0){ good&=F(hour)-F(hour+1)>=239.9f; if(hour>1) good&=Is(F(hour),last,0.01f); }   // the turn ends where the next hour starts
   if(t==10&&hour<n) last=F(hour+1); }
  Check(good,$"ladder: {n} hours fit from foot to sun, the played one is tall, and a turn ends where the next hour begins"); }

 // --- One clock for the board and the moon ---
 { var c=new HourClock(); float dt=1f/60f; void Run(float s,int hour,float p,bool dawn=false){ for(float t=0;t<s;t+=dt) c.Step(dt,hour,3,p,dawn,0.35f,1f); }
  Run(2f,1,0.4f); Check(c.Hour==1&&Is(c.Fill,0.4f,0.01f)&&!c.Turning,"hour clock: it glides to the score's place");
  Run(3f,1,1.3f); Check(c.Hour==1&&c.Fill==1f&&!c.Turning,"hour clock: a crossed target fills the hour and waits for the night to turn it");
  Run(0.2f,2,1.3f); Check(c.Turning&&c.Hour==1,"hour clock: the night's hour moves on, the turn plays");
  Run(1.5f,2,0.2f); Check(c.Hour==2&&c.Fill>0.05f&&c.Fill<0.25f&&!c.Turning,"hour clock: the next hour starts from empty");
  float was=c.Fill; Run(1f,2,0f); Check(c.Fill>=was,"hour clock: it never runs backwards");
  float before=0f; bool forward=true; var d=new HourClock(); for(int i=0;i<900;i++){ d.Step(dt,3,3,0f,true,0.35f,1f); float at=d.Hour-1+d.Fill; forward&=at>=before-1e-4f; before=at; }
  Check(forward&&d.Dawn&&d.Hour==3&&d.DawnSeconds>1f,"hour clock: a throw that crosses everything plays each hour in order, then dawn");
  var e=new HourClock(); float dawnAt=0f; while(!e.Dawn&&dawnAt<20f){ e.Step(dt,1,7,0f,true,0.35f,1.1f); dawnAt+=dt; }
  Check(e.Dawn&&dawnAt+2.4f<6f,$"hour clock: even dawn from the first of 7 hours is quick ({dawnAt:0.0} s), so the sunrise ends well before the post-run stops waiting (8 s)");
  d.Reset(); Check(!d.Dawn&&d.Hour==1&&d.Fill==0f,"hour clock: another night starts from the first hour"); }
}
static float ToLine((float x,float y) p,(float x,float y) a,(float x,float y) b){
 float dx=b.x-a.x,dy=b.y-a.y,t=Math.Clamp(((p.x-a.x)*dx+(p.y-a.y)*dy)/(dx*dx+dy*dy),0f,1f); float ex=p.x-a.x-t*dx,ey=p.y-a.y-t*dy; return MathF.Sqrt(ex*ex+ey*ey); }
}
