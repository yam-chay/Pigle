using System;
using System.Collections.Generic;
using Piglings.Definitions; using Piglings.Presentation; using Piglings.Simulation;

// The wolf's hill (#170): everything beside the barn stands apart on every barn, and the wolf only does what the night gives him a reason for.
partial class P{
static void WolfHillChecks(){
 const float aspect=16f/9f;
 var barns=new[]{(2,0),(3,0),(3,1),(4,1),(4,2),(5,2)};
 CameraPose Frame(int floors,int extra)=>CameraFraming.Night(3f,3f+1.6f*floors+3.3f,0.015f,new BarnWidth(extra,1.1f).Eaves,new PictureFill(HillPlaces.FreeFrom,HillPlaces.FreeTo,0f,1),floors,1.6f,aspect);
 HillLayout Hill(int floors,int extra)=>HillLayout.For(Frame(floors,extra),0f,aspect,new BarnWidth(extra,1.1f).Wall/2f,HillPlaces.For(floors,HillPlaces.CrestFewest,HillPlaces.CrestMost));

 // --- The board, the barn and the hill wrap it evenly ---
 { float board=1e9f,least=1e9f,most=0f; foreach(var (floors,extra) in barns){ var f=Frame(floors,extra); float half=new BarnWidth(extra,1.1f).Eaves/2f;
    float left=HillLayout.PointX(f,0f,aspect,-half)-(HillPlaces.BoardX+HillPlaces.BoardWide); board=MathF.Min(board,left);
    float wide=1920f-HillLayout.PointX(f,0f,aspect,new BarnWidth(extra,1.1f).Wall/2f); least=MathF.Min(least,wide); most=MathF.Max(most,wide); }
   Check(board>100f,$"wolf's hill: the board (at {HillPlaces.BoardX:0}) is {board:0} points clear of the widest roof, on every barn of nights 1 to 15");
   Check(least>480f,$"wolf's hill: {least:0} to {most:0} points of ground right of the barn's wall"); }

 // --- The hill meets the barn and the picture's edges ---
 { bool foot=true,ground=true,path=true; foreach(var (floors,extra) in barns){ var h=Hill(floors,extra);
    foot&=MathF.Abs(h.X(HillLayout.DrawnWide)-(h.Wall-HillLayout.BehindWall))<0.01f&&MathF.Abs(h.X(0f)-1920f)<0.01f;
    float last=h.Ground(519f); for(float d=519f;d>=192f;d-=3f){ float y=h.Ground(d); ground&=y<=last+0.01f&&y>=h.Crest-0.01f&&y<=1080f; last=y; }
    var a=h.Path(0f); var b=h.Path(1f); path&=MathF.Abs(a.x-h.X(HillPlaces.TreeFromRight))<60f&&b.x<h.Wall&&b.y<1080f;
    for(float t=0.1f;t<0.95f;t+=0.1f){ var p=h.Path(t); float r=(1920f-p.x)/h.StretchX; path&=p.y>h.Ground(r); } }
   Check(foot,"wolf's hill: from behind the barn's wall to the picture's edge, on every barn");
   Check(ground,"wolf's hill: its ground only rises from the barn to its top");
   Check(path,"wolf's hill: the way down starts at the tree, stays on the hill and ends behind the barn's wall"); }

 // --- Every mood, on every barn: he stays beside the wall and under the place of a chain's result ---
 { float wall=1e9f,eave=1e9f; string who=""; bool count=true;
   foreach(WolfMood mood in Enum.GetValues(typeof(WolfMood))){ var a=new WolfActor(); var rig=new WolfRig(); a.Show(mood);
    float left=0f,top=0f; for(float t=0f;t<5f;t+=1f/60f){ a.Step(1f/60f,false,false); if(a.Gone) break; rig.Lay(a); count&=rig.Pieces[WolfRig.Count-1].Part==WolfPart.Wave&&rig.Pieces[0].Part==WolfPart.Leg;
     foreach(var p in rig.Pieces){ if(p.Alpha<0.05f||p.Part==WolfPart.Wave) continue; if(!a.Holds&&p.Part==WolfPart.RemoteOff){ left=MathF.Min(left,p.X-40f); continue; } var box=WolfParts.Of(p.Part); float wd=p.Long>0f?WolfRig.LimbWidth(p):box.Width, l=p.Long>0f?-wd/2f:box.Left;
      double r=p.Degrees*Math.PI/180; foreach(float bx in new[]{l,l+wd}) foreach(float by in new[]{-box.Top,-box.Top-box.Height}){
       float x=bx*p.ScaleX,y=by*p.ScaleY, px=p.X+(float)(x*Math.Cos(r)-y*Math.Sin(r)), py=p.Y+(float)(x*Math.Sin(r)+y*Math.Cos(r))-a.Now.Y; left=MathF.Min(left,px); top=MathF.Max(top,py); } } }
    foreach(var (floors,extra) in barns){ var f=Frame(floors,extra); var h=Hill(floors,extra); float s=HillPlaces.For(floors,HillPlaces.WolfFewest,HillPlaces.WolfMost)*1.12f, x=h.X(HillPlaces.WolfFromRight);
     float gap=x+left*s-h.Wall; if(gap<wall){ wall=gap; who=$"{mood}, {floors} floors"; }
     // The result ends at 0.06 of the picture's height, and starts half a unit lower; its letters are 0.51 of a unit tall (ScorePopupSpawner).
     float text=0.06f*1080f+(0.5f+0.255f)/(2f*f.Size)*1080f; eave=MathF.Min(eave,h.Ground(HillPlaces.WolfFromRight)-top*s-text); } }
   Check(wall>-10f,$"the wolf: whatever he does, he stays beside the wall, or a hair behind it ({wall:0} points at the nearest: {who})");
   Check(eave>0f,$"the wolf: under a chain's result, even with the remote over his head ({eave:0} points)");
   Check(count,"the wolf: always the same pieces, in the same order"); }

 // --- The moon's way, closed up to end behind the hill ---
 { bool joined=true,down=true,clear=true,side=true; foreach(var (floors,extra) in barns) for(int hours=3;hours<=7;hours++){ var h=Hill(floors,extra); var s=StarPlaces.Column(hours); float top=s[1];
    float footX=h.X(HillPlaces.MoonFromRight),footY=h.Crest+HillPlaces.MoonUnder; (float x,float y) Over(float x,float y)=>NightSkyLayout.OverHill(x,y,top,StarPlaces.SetsX,StarPlaces.SetsY,footX,footY);
    for(int i=0;i<hours;i++) (s[i*2],s[i*2+1])=Over(s[i*2],s[i*2+1]); var bend=Over(StarPlaces.BendX,StarPlaces.BendY);
    float last=0f; for(int hour=1;hour<=hours;hour++) for(int k=0;k<=20;k++){ var m=NightSkyLayout.Way(s,hour,k/20f,bend.x,bend.y,footX,footY); down&=m.y>=last-0.01f; last=m.y; float r=46f*(hour<hours?1f:1f+(HillPlaces.MoonGrows-1f)*k*k/400f);
     side&=m.x-r>h.Wall+80f&&m.x+r<1920f; }
    joined&=MathF.Abs(last-footY)<0.01f; clear&=s[hours*2-1]<h.Crest-60f; }
   Check(joined&&down,"moon over the hill: it only goes down, and ends behind the hill's top on every barn, 3 to 7 hours");
   Check(clear,"moon over the hill: the last hour's star still stands over the hill");
   Check(side,"moon over the hill: right of the barn all the way, also when it is big"); }

 // --- The land comes and goes with the camera ---
 { float s=0f; s=HillLayout.Shown(s,false,1f); Check(s==0f,"the land: not there in the barn"); bool even=true; for(int i=0;i<=10;i++){ float n=HillLayout.Shown(s,true,i/10f); even&=MathF.Abs(n-i/10f)<1e-5f; s=n; }
   Check(even&&s==1f,"the land: it comes as the night map's sky goes, the same share"); s=HillLayout.Shown(s,false,0.3f); float t=HillLayout.Shown(s,false,0f);
   Check(MathF.Abs(s-0.7f)<1e-5f&&t==s,"the land: it goes with the camera, and a second move never brings it back"); }

 // --- His mind ---
 WolfTemper temper=new WolfTemper{PressEvery=10f,FirstPress=4f,RageGap=12f,GleeGap=6f,WinceAt=3,WorryAt=5,RageAt=7};
 void Run(WolfMind w,float s,bool playing=true,bool groups=false){ for(float t=0f;t<s;t+=1f/60f) w.Step(1f/60f,playing,groups); }
 { var w=new WolfMind(temper); Run(w,3.9f); bool early=w.Actor.Mood==WolfMood.Idle; Run(w,0.3f); Check(early&&w.Actor.Mood==WolfMood.Presses,"his mind: he presses on his own time");
   Run(w,2f); w.Thrown(1); Run(w,12f); Check(w.Actor.Mood==WolfMood.Watches,"his mind: while a stone is in the air he only looks, and never presses");
   w.ChainEnded(1,0); Run(w,0.1f); Check(w.Actor.Mood==WolfMood.Presses,"his mind: the press that waited comes when the air is clear"); }
 { var w=new WolfMind(temper); Run(w,30f,false); Check(w.Actor.SincePress>90f,"his mind: no press while the wall stands still (the pegs' round)"); Run(w,30f,true,true); Check(w.Actor.SincePress>90f,"his mind: on a night of groups never on his own");
   w.Thrown(1); w.Sent(); Run(w,0.5f,true,true); Check(w.Actor.Mood==WolfMood.Presses&&w.Actor.SincePress<0.1f,"his mind: and always for a group that comes, a stone in the air or not"); }
 { var w=new WolfMind(temper); w.Thrown(1); w.Knocked(4); Run(w,0.1f); bool calm=w.Actor.Mood==WolfMood.Watches; w.Knocked(5); Run(w,0.1f); Check(calm&&w.Actor.Mood==WolfMood.Worried,"his mind: he worries from the fifth wolfbot of a chain");
   w.ChainEnded(1,8); bool rage=w.Actor.Mood==WolfMood.Rages; Run(w,1f,false); bool threw=!w.Actor.Holds; Run(w,3f,false); Check(rage&&threw&&w.Actor.Holds&&w.Actor.Mood==WolfMood.Idle,"his mind: a big chain, he throws the remote, picks it up and calms down");
   w.Thrown(2); w.ChainEnded(2,9); Check(w.Actor.Mood==WolfMood.Winces,"his mind: another big one right after it: he only winces");
   Run(w,12f,false); w.Thrown(3); w.ChainEnded(3,9); Check(w.Actor.Mood==WolfMood.Rages,"his mind: later he throws it again"); }
 { var w=new WolfMind(temper); w.Thrown(1); w.Line(); Run(w,0.5f); bool waits=w.Actor.Mood==WolfMood.Watches; w.ChainEnded(1,0); Run(w,0.1f); Check(waits&&w.Actor.Mood==WolfMood.Hops,"his mind: over the golden line he hops, once the air is clear");
   Run(w,2.2f); w.Line(); Run(w,0.2f); Check(w.Actor.Mood==WolfMood.Idle,"his mind: not again for each one that follows"); }
 { var w=new WolfMind(temper); w.NightOver(true); w.Thrown(5); w.ChainEnded(5,9); w.Sent(); Run(w,WolfActor.RunSeconds+0.1f); Check(w.Actor.Gone,"his mind: dawn, he runs and is gone, whatever still falls");
   w.Reset(); Check(!w.Actor.Gone&&w.Actor.Mood==WolfMood.Idle,"his mind: another night, he is back"); var l=new WolfMind(temper); l.NightOver(false); Run(l,20f); Check(l.Actor.Mood==WolfMood.Howls,"his mind: a lost night, he howls until it is left"); }

 // --- The sheet ---
 { bool inside=true,apart=true; for(int i=0;i<WolfParts.Count;i++){ var a=WolfParts.Of((WolfPart)i); inside&=a.SheetX>=1f&&a.SheetY>=1f&&(a.SheetX+a.Width)*WolfParts.Pixels<=WolfParts.SheetWidth&&(a.SheetY+a.Height)*WolfParts.Pixels<=WolfParts.SheetHeight;
    for(int k=0;k<i;k++){ var b=WolfParts.Of((WolfPart)k); apart&=a.SheetX>=b.SheetX+b.Width+1f||b.SheetX>=a.SheetX+a.Width+1f||a.SheetY>=b.SheetY+b.Height+1f||b.SheetY>=a.SheetY+a.Height+1f; } }
   Check(inside&&apart&&WolfParts.Count==Enum.GetValues(typeof(WolfPart)).Length,"the wolf's sheet: every part has its own place on it"); }
}
}
