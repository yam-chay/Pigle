using System;
using System.Collections.Generic;
using System.Linq;
using Piglings.Definitions; using Piglings.Simulation;

// The wide barn (#129): one hold column more per floor, and the space around the holds never changes.
partial class P{
static void WideBarnChecks(){
 // The slices' own layout (WallSliceDefinition).
 float[] xs={-1.1f,0f,1.1f,-1.7f,-0.55f,0.55f,1.7f}, ys={1.12f,1.12f,1.12f,0.54f,0.54f,0.54f,0.54f};
 (float[] x,float[] y) Holds(BarnWidth w){ var ox=new List<float>(); var oy=new List<float>(); w.Holds(xs,ys,ox,oy); return (ox.ToArray(),oy.ToArray()); }
 Check(BarnWidth.ExtraFor(1,2,3)==0 && BarnWidth.ExtraFor(2,2,3)==0 && BarnWidth.ExtraFor(3,2,3)==1 && BarnWidth.ExtraFor(4,2,3)==2 && BarnWidth.ExtraFor(5,2,3)==3 && BarnWidth.ExtraFor(9,2,3)==3,
   "wide barn: 2 floors stay narrow, one column more per floor, no wider after 5 floors");
 var off=default(BarnWidth); var h0=Holds(off);
 Check(h0.x.SequenceEqual(xs) && h0.y.SequenceEqual(ys) && off.Grow==0f && off.Wall==BarnWidth.Narrow && off.Roof(-2.6f)==-2.6f && off.Roof(0.7f)==0.7f,"switched off: the holds, the walls and the roof are exactly the narrow barn's");
 for(int k=1;k<=3;k++){
  var w=new BarnWidth(k,1.1f); var (x,y)=Holds(w);
  int up=y.Count(v=>v==1.12f), low=y.Count(v=>v==0.54f);
  Check(up==3+k && low==4+k && Near(w.Wall,4.4f+1.1f*k),$"{k} wider: {up} + {low} holds a floor, {w.Wall:0.0} units from wall to wall");
  var top=x.Take(up).ToArray(); var bottom=x.Skip(up).ToArray();
  bool gaps=true; for(int i=1;i<up;i++) gaps&=Near(top[i]-top[i-1],1.1f);
  for(int i=1;i<low;i++) gaps&=MathF.Abs(bottom[i]-bottom[i-1]-1.1f)<0.051f;   // the row's ends stand 0.05 further out, as today
  Check(gaps,$"{k} wider: neighbours as far apart as today");
  Check(Near(w.Wall/2-bottom[low-1],BarnWidth.Narrow/2-1.7f) && Near(w.Wall/2-top[up-1],BarnWidth.Narrow/2-1.1f) && Near(bottom[0],-bottom[low-1]) && Near(top[0],-top[up-1]),$"{k} wider: the walls as close to the last holds as today, both sides alike");
  bool between=true; for(int i=0;i<up;i++) between&=Near(top[i],(i==0?bottom[1]-0.55f:i==up-1?bottom[low-2]+0.55f:(bottom[i]+bottom[i+1])/2f));
  Check(between,$"{k} wider: every upper hold still stands between two lower ones");
  Check(Near(w.Roof(2.6f),2.6f+w.Grow) && Near(w.Roof(-2.6f),-2.6f-w.Grow) && Near(w.Roof(0f),0f) && MathF.Abs(w.Roof(BarnWidth.RoofKnee-0.0001f)-w.Roof(BarnWidth.RoofKnee))<0.001f,$"{k} wider: the roof's ends move out with the walls, its middle gets longer without a step");
 }
 // The camera: a wide barn fits the Tower frame at 16:9 without zooming out more than its height already does.
 for(int floors=3;floors<=5;floors++){
  var w=new BarnWidth(BarnWidth.ExtraFor(floors,2,3),1.1f); float topY=3f+1.6f*floors;
  Check(CameraFraming.Tower(0f,topY+1.5f,3f+w.Grow,0.3f,16f/9f).Size==CameraFraming.Tower(0f,topY+1.5f,3f,0.3f,16f/9f).Size
        && CameraFraming.Night(2.5f,topY+1.5f).Size*16f/9f>3f+w.Grow,$"{floors} floors: the wide barn, roof and all, fits both frames as they are");
 }
}
}
