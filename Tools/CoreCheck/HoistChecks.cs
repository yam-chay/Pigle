using System;
using Piglings.Definitions;
using Piglings.Simulation;

partial class P{
// The wall choice's hoist (#153): on every tower and barn width it hangs in the picture, off the barn, its slices apart.
static void HoistChecks(){
 bool inside=true, clear=true, apart=true, smaller=true, reads=true; float least=9f;
 for(int floors=1;floors<=5;floors++) for(int extra=0;extra<=3;extra++) for(int count=1;count<=6;count++){
  var width=new BarnWidth(extra,1.1f); float top=3f+1.6f*floors, wall=width.Wall/2f;
  // The scene's Tower frame: the ground to 3.3 over the top, 16:9.
  var pose=CameraFraming.Tower(0f,top+3.3f,3f+width.Grow,0f,16f/9f); float bottom=pose.Y-pose.Size, half=pose.Size*16f/9f;
  var h=HoistLayout.Fit(top,wall,bottom,half,pose.Size,count); float k=h.Scale;
  float pw=2.2f*HoistLayout.PieceSize*k, ph=0.8f*HoistLayout.PieceSize*k, off=(HoistLayout.PieceSway+HoistLayout.SideStep)*k;
  if(h.HangX+off+pw+0.06f*k>half || h.HangX+(HoistLayout.CrateSway+1.36f)*k>half || h.PieceY(count-1)-ph-0.35f*k<bottom || h.CrateY-0.5f*k<bottom) inside=false;
  if(h.HangX-off-pw<=wall || h.HangX-(HoistLayout.CrateSway+1.23f)*k<=wall) clear=false;
  for(int i=1;i<count;i++) if(h.PieceY(i-1)-h.PieceY(i)-2f*ph<0.6f*ph) apart=false;
  if(HoistLayout.PieceSize*k>0.7f) smaller=false;
  if(count==4) least=Math.Min(least,HoistLayout.PieceSize*1.6f*k/(2f*pose.Size));
 }
 Check(inside,"hoist: slices, ropes and crate stay in the 16:9 picture, 1 to 5 floors, every width, 1 to 6 slices, widest sway");
 Check(clear,"hoist: nothing that hangs covers the barn, even swayed toward it");
 Check(apart,"hoist: there is always air between two hanging slices");
 Check(smaller,"hoist: a hanging slice is always clearly smaller than a floor");
 Check(least>0.065f,$"hoist: four slices are never too small to grab (smallest is {least:P1} of the picture's height)");
 var narrow=HoistLayout.Fit(6.2f,2.2f,0f,4.2f,7.5f,4);
 Check(narrow.Scale>0f && narrow.HangX-1.55f*narrow.Scale>2.2f,"hoist: a narrow picture makes it smaller, never negative and never over the barn");
 for(int i=0;i<4;i++) if(Math.Abs(HoistLayout.Tilt(i))<1f || HoistLayout.Tilt(i)*HoistLayout.Tilt(i+1)>=0f) reads=false;
 Check(reads,"hoist: neighbours tilt to opposite sides and none is level: loose pieces, not a second barn");
}
}
