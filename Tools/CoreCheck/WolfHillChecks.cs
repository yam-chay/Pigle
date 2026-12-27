using System;
using System.Collections.Generic;
using Piglings.Definitions; using Piglings.Events;
using Piglings.Presentation; using Piglings.Simulation;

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

 // --- The stars end over the tree (#183): all of them stand clear of its ears, still apart, and the line is gone where the tree begins ---
 { float over=1e9f,apart=1e9f; bool joined=true,line=true; const float gap=60f; foreach(var (floors,extra) in barns) for(int hours=3;hours<=7;hours++){ var h=Hill(floors,extra); var s=StarPlaces.Column(hours); float top=s[1];
    float footX=h.X(HillPlaces.MoonFromRight),footY=h.Crest+HillPlaces.MoonUnder,tree=h.Ground(HillPlaces.TreeFromRight)+8f-HillPlaces.TreeTall*HillPlaces.TreeScale;
    (float x,float y) Over(float x,float y)=>NightSkyLayout.OverHill(x,y,top,StarPlaces.SetsX,StarPlaces.SetsY,footX,footY);
    float close=NightSkyLayout.AboveTree(top,Over(0f,s[hours*2-1]).y,tree-gap); for(int i=0;i<hours;i++) (s[i*2],s[i*2+1])=Over(s[i*2],top+(s[i*2+1]-top)*close);
    joined&=s[1]==top; for(int i=1;i<hours;i++) apart=MathF.Min(apart,s[i*2+1]-s[i*2-1]); over=MathF.Min(over,tree-s[hours*2-1]);
    line&=NightSkyLayout.LineAt(s[hours*2-1],tree,gap)>0.99f&&NightSkyLayout.LineAt(tree,tree,gap)==0f; }
   Check(joined&&over>gap-0.1f,$"stars over the tree: every hour's star is over its top, 3 to 7 hours on every barn ({over:0} points at the nearest), and the first stays");
   Check(apart>43f,$"stars over the tree: they close up but don't touch ({apart:0} points between two; the biggest is 42 wide)");
   Check(line&&NightSkyLayout.AboveTree(100f,300f,400f)==1f,"stars over the tree: the line fades out right over it, and with room enough nothing moves"); }

 // --- The robotic tree: everyone who hangs is in the picture, clear of the wolf's tail and of each other, under the stars but the last two (the moon goes down behind its head) ---
 { float right=1e9f,tail=1e9f,star=1e9f; string who=""; var k=HillPlaces.Hooks; int hooks=k.Length/3; const float s=HillPlaces.TreeScale;
   (float l,float r,float t,float b) Box(int i,float size){ float half=30f*size,y=k[i*3+1]-k[i*3+2]; return (k[i*3]-half,k[i*3]+half,y-6f*size,y-90f*size); }
   foreach(var (floors,extra) in barns){ var h=Hill(floors,extra); float x=h.X(HillPlaces.TreeFromRight), foot=h.Ground(HillPlaces.TreeFromRight)+8f, w=HillPlaces.For(floors,HillPlaces.WolfFewest,HillPlaces.WolfMost), wx=h.X(HillPlaces.WolfFromRight), wy=h.Ground(HillPlaces.WolfFromRight)+5f;
     for(int i=0;i<hooks;i++){ var b=Box(i,i==0?0.9f:0.58f); right=MathF.Min(right,1920f-(x+b.r*s)); // the tail at rest: 38 to 167 to his right, up to 153
       float over=wy-153f*w-(foot-b.b*s), beside=x+b.l*s-(wx+167f*w), gap=MathF.Max(over,beside); if(gap<tail){ tail=gap; who=$"hook {i}, {floors} floors"; } }
     for(int hours=3;hours<=7;hours++){ var c=StarPlaces.Column(hours); float top=c[1]; var p=NightSkyLayout.OverHill(c[hours*2-6],c[hours*2-5],top,StarPlaces.SetsX,StarPlaces.SetsY,h.X(HillPlaces.MoonFromRight),h.Crest+HillPlaces.MoonUnder);
       star=MathF.Min(star,foot-HillPlaces.TreeTall*s-p.y); } }
   bool apart=true; for(int i=0;i<hooks;i++) for(int j=0;j<i;j++){ var a=Box(i,i==0?0.9f:0.58f); var b=Box(j,j==0?0.9f:0.58f); apart&=a.l>=b.r||b.l>=a.r||a.b>=b.t||b.b>=a.t; }
   Check(right>4f,$"his tree: every wolfbot on it is inside the picture ({right:0} points from the edge at the nearest)");
   Check(tail>0f,$"his tree: the wolf's tail is over no wolfbot ({tail:0} points: {who})"); Check(apart,"his tree: five kinds, and none hangs over another"); Check(star>0f,$"his tree: every star but the last two is over it ({star:0} points)"); }
 { bool still=HillTreeMoves.Give(0f)==0f&&HillTreeMoves.Give(5f)==0f, up=HillTreeMoves.Give(0.1f)>5f; float most=0f,jump=0f,last=0f; for(float t=0f;t<2f;t+=1f/60f){ float g=HillTreeMoves.Give(t); most=MathF.Max(most,MathF.Abs(g)); jump=MathF.Max(jump,MathF.Abs(g-last)); last=g; }
   Check(still&&up&&most<12f&&jump<4f,$"his tree: an arm springs up as one drops ({most:0} degrees), and comes to rest");
   bool lay=true; foreach(float hx in new[]{84f,-84f}) for(float g=-30f;g<30f;g+=5f){ var (x,y)=HillTreeMoves.Hand(10f,100f,hx,160f,g); var (size,turn,left)=HillTreeMoves.Lay(10f,100f,x,y); double r=turn*Math.PI/180, d=size*HillTreeMoves.ArmLong*(left?-1f:1f);
     lay&=Math.Abs(10+d*Math.Cos(r)-x)<0.01&&Math.Abs(100+d*Math.Sin(r)-y)<0.01&&(g<=0f||y>160f); }
   Check(lay,"his tree: an arm's picture ends at its hand, to the right and to the left"); }

 // --- The land comes and goes with the camera ---
 { float s=0f; s=HillLayout.Shown(s,false,1f); Check(s==0f,"the land: not there in the barn"); bool even=true; for(int i=0;i<=10;i++){ float n=HillLayout.Shown(s,true,i/10f); even&=MathF.Abs(n-i/10f)<1e-5f; s=n; }
   Check(even&&s==1f,"the land: it comes as the night map's sky goes, the same share"); s=HillLayout.Shown(s,false,0.3f); float t=HillLayout.Shown(s,false,0f);
   Check(MathF.Abs(s-0.7f)<1e-5f&&t==s,"the land: it goes with the camera, and a second move never brings it back"); }

 // --- His mind ---
 WolfTemper temper=new WolfTemper{RageGap=12f,GleeGap=6f};
 void Run(WolfMind w,float s){ for(float t=0f;t<s;t+=1f/60f) w.Step(1f/60f); }
 { var w=new WolfMind(temper); Run(w,30f); Check(w.Actor.SincePress>90f&&w.Clear,"his mind: he never presses for nothing"); w.Thrown(1); Run(w,1f); Check(w.Actor.Mood==WolfMood.Watches&&!w.Clear,"his mind: while a stone is in the air he only looks: no good moment to press");
   w.Sent(); Run(w,0.5f); Check(w.Actor.Mood==WolfMood.Presses&&w.Actor.SincePress<0.1f,"his mind: when he really sends some he presses, a stone in the air or not"); }
 { var w=new WolfMind(temper); w.Thrown(1); w.Knocked(ChainStep.Ordinary); Run(w,0.1f); bool calm=w.Actor.Mood==WolfMood.Watches; w.Knocked(ChainStep.Good); Run(w,0.1f); Check(calm&&w.Actor.Mood==WolfMood.Worried,"his mind: he worries once a falling chain is a good one for this night");
   w.ChainEnded(1,ChainStep.Big); bool rage=w.Actor.Mood==WolfMood.Rages; Run(w,1f); bool threw=!w.Actor.Holds; Run(w,3f); Check(rage&&threw&&w.Actor.Holds&&w.Actor.Mood==WolfMood.Idle,"his mind: a big chain, he throws the remote, picks it up and calms down");
   w.Thrown(2); w.ChainEnded(2,ChainStep.Record); Check(w.Actor.Mood==WolfMood.Winces,"his mind: another big one right after it: he only winces");
   Run(w,12f); w.Thrown(3); w.ChainEnded(3,ChainStep.Big); Check(w.Actor.Mood==WolfMood.Rages,"his mind: later he throws it again"); }
 // What the sound hears (#182): once each, at its moment.
 { var a=new WolfActor(); var heard=new List<WolfBeat>(); a.Beat+=heard.Add; void Play(WolfMood m,float s){ a.Set(m); for(float t=0f;t<s;t+=1f/60f) a.Step(1f/60f,false,false); }
   Play(WolfMood.Presses,WolfActor.PressAt-0.05f); bool notYet=heard.Count==0; Play(WolfMood.Presses,2f); Play(WolfMood.Rages,0.8f); bool holds=heard.Count==1; Play(WolfMood.Rages,4f); Play(WolfMood.Winces,1f); Play(WolfMood.Hops,2.5f); Play(WolfMood.Howls,3f); Play(WolfMood.Runs,4f);
   Check(notYet&&holds&&string.Join(" ",heard)=="Presses ThrowsRemote Hops Howls Runs","his sounds: the press as the thumb goes down, the remote as it leaves his hand, a hop, a howl, a run, once each"); }
 { var w=new WolfMind(temper); w.Thrown(1); w.Line(); Run(w,0.5f); bool waits=w.Actor.Mood==WolfMood.Watches; w.ChainEnded(1,ChainStep.Ordinary); Run(w,0.1f); Check(waits&&w.Actor.Mood==WolfMood.Hops,"his mind: over the golden line he hops, once the air is clear");
   Run(w,2.2f); w.Line(); Run(w,0.2f); Check(w.Actor.Mood==WolfMood.Idle,"his mind: not again for each one that follows"); }
 { var w=new WolfMind(temper); w.NightOver(true); w.Thrown(5); w.ChainEnded(5,ChainStep.Big); w.Sent(); Run(w,WolfActor.RunSeconds+0.1f); Check(w.Actor.Gone,"his mind: dawn, he runs and is gone, whatever still falls");
   w.Reset(); Check(!w.Actor.Gone&&w.Actor.Mood==WolfMood.Idle,"his mind: another night, he is back"); var l=new WolfMind(temper); l.NightOver(false); Run(l,20f); Check(l.Actor.Mood==WolfMood.Howls,"his mind: a lost night, he howls until it is left"); }

 // --- His wolfbots on the path: each one is a real one that is coming (WolfbotWalk) ---
 foreach(var (night,floors,extra,every) in new[]{(1,2,0,1f),(9,3,1,0.8f),(15,5,2,0.6f)}){ const float dt=1f/60f; var w=new WolfbotWalk(); var h=Hill(floors,extra); var rnd=new Random(night); float next=0f,rise=2.5f,longest=0f,pressed=0f,least=99f; int came=0,most=0,had=0,presses=0,pause=0; bool order=true,there=true,held=true,sizes=true; var ways=new Dictionary<int,float>();
   float full=1080f/(2f*Frame(floors,extra).Size)*WolfbotWalk.RigUnit;
   for(int f=0;f<60*180;f++){ bool stop=pause>0; if(stop) pause--; else if(f>1200&&rnd.Next(1500)==0) pause=240; bool dusk=rise>0f; if(dusk) rise-=dt;
     if(!stop&&!dusk){ next=MathF.Min(next-dt,every); if(next<=0f){ next=every; if(came>0||f>0){ if(ways.TryGetValue(came,out float way)){ had++; there&=way>0.98f; } } came++; } }
     int sent=w.Step(stop?0f:dt,came,MathF.Max(0f,rise)+MathF.Max(0f,next),every,rnd.Next(3)==0); if(sent>0){ presses++; least=MathF.Min(least,sent); if(pressed>0f) longest=MathF.Max(longest,f*dt-pressed); pressed=f*dt; }
     most=Math.Max(most,w.Count); float ahead=2f; for(int i=0;i<w.Count;i++){ order&=w.Way(i)<ahead&&w.Way(i)>=0f&&w.Way(i)<=1f&&w.Number(i)>=came&&(i==0||w.Number(i)==w.Number(i-1)+1); ahead=w.Way(i)+(w.Way(i)==0f?1f:0f);
       if(stop&&ways.TryGetValue(w.Number(i),out float was)) held&=was==w.Way(i); ways[w.Number(i)]=w.Way(i);
       if(w.Place(i,h,1800f,800f,full,full*0.42f,full,out var look)) sizes&=look.Size>=full*0.41f&&look.Size<=full*1.001f&&look.X>h.Wall-40f&&look.X<1920f&&look.Y<1090f; } }
   Check(had>=came-1&&there,$"the path, night {night}: every wolfbot that comes up the wall walked there first, and is at the barn as it comes ({had} of {came})");
   Check(order&&sizes,$"the path, night {night}: one after another, nobody passes, in the picture and behind the barn's wall"); Check(held,$"the path, night {night}: they stand while the wall stands");
   Check(most<=WolfbotWalk.Most&&presses>15&&least>=2,$"the path, night {night}: {most} at once at most, never fewer than {least:0} for a press, a press about every {180f/presses:0.0} seconds"); }
 { var w=new WolfbotWalk(); w.Step(0f,0,2.5f,0.8f,false); float first=w.Way(0); int n=w.Count; Check(n>=4&&first>0.5f&&first<0.65f,$"the path: {n} are on their way as the camera leaves the barn, and the first one gets there with it");
   for(float t=0f;t<3f;t+=1f/60f) w.Step(1f/60f,0,2.5f,0.8f,false); w.NightOver(true); float a=w.Way(0); for(int i=0;i<60;i++) w.Step(1f/60f,0,0f,0.8f,false); float b=w.Count>0?w.Way(0):0f; for(int i=0;i<180;i++) w.Step(1f/60f,0,0f,0.8f,false); Check(b<a&&w.Count==0,"the path: at dawn they turn and run back up, and are gone");
   w.Reset(); w.Step(0f,0,0f,0.8f,false); w.NightOver(false); a=w.Way(1); for(int i=0;i<30;i++) w.Step(1f/60f,0,0f,0.8f,false); b=w.Way(0); for(int i=0;i<420;i++) w.Step(1f/60f,0,0f,0.8f,false); Check(b>a&&w.Count==0,"the path: a lost night, they go on to the barn"); }
 { var w=new WolfbotWalk(); int hung=0,sent=0,fell=0,came=0; float next=0.8f; for(int f=0;f<3600;f++){ next-=1f/60f; if(next<=0f){ next=0.8f; came++; } sent+=w.Step(1f/60f,came,next,0.8f,true); fell+=w.LetGo; } for(int i=0;i<w.Count;i++) if(w.Age(i)<0f) hung++;
   Check(sent>20&&fell==sent-hung,$"the path: each one he sends lets go of the tree once ({fell} of {sent}, {hung} still hang)"); w.NightOver(true); w.Step(1f/60f,came,1f,0.8f,true); Check(w.LetGo==0,"the path: at dawn nobody lets go any more"); }
 { var w=new WolfbotWalk(); int came=0; float next=0f; bool fine=true; for(int f=0;f<6000;f++){ float every=f<2000?0.1f:f<4000?3f:0.3f; next=MathF.Min(next-1f/60f,every); if(next<=0f){ next=every; came++; } w.Step(1f/60f,came,MathF.Max(0f,next),every,true); fine&=w.Count<=WolfbotWalk.Most; for(int i=0;i<w.Count;i++) fine&=w.Way(i)>=0f&&w.Way(i)<=1f&&w.Number(i)>=came; }
   Check(fine,"the path: any rate, also one changed in the middle, stays within the most there can be"); }
 Check(WolfbotWalk.RowOf("wolfbot_jumper")==1&&WolfbotWalk.RowOf("a new kind")==0&&WolfbotWalk.RowOf("wolfbot_dish")==3,"the path: a row on the sheet for each kind, the plain one for a kind without");

 // --- The sheet ---
 { bool inside=true,apart=true; for(int i=0;i<WolfParts.Count;i++){ var a=WolfParts.Of((WolfPart)i); inside&=a.SheetX>=1f&&a.SheetY>=1f&&(a.SheetX+a.Width)*WolfParts.Pixels<=WolfParts.SheetWidth&&(a.SheetY+a.Height)*WolfParts.Pixels<=WolfParts.SheetHeight;
    for(int k=0;k<i;k++){ var b=WolfParts.Of((WolfPart)k); apart&=a.SheetX>=b.SheetX+b.Width+1f||b.SheetX>=a.SheetX+a.Width+1f||a.SheetY>=b.SheetY+b.Height+1f||b.SheetY>=a.SheetY+a.Height+1f; } }
   Check(inside&&apart&&WolfParts.Count==Enum.GetValues(typeof(WolfPart)).Length,"the wolf's sheet: every part has its own place on it"); }
}
}
