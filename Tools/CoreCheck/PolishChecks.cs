using System;
using Piglings.Presentation;

partial class P{
// The art polish (#128): the robot's mood by distance, and the shapes drawn at runtime.
static void PolishChecks(){
 float A(float below)=>PolishShapes.Anger(7f,7f-below,2.4f,0.4f);
 Check(A(3f)==0f && A(2.4f)==0f && A(0.4f)==1f && A(0f)==1f && A(-1f)==1f,"robot mood: cute further than Start below the danger line, angry from Full and above it");
 bool rises=true, smooth=true; float last=0f; for(float below=3f;below>=0f;below-=0.02f){ float a=A(below); if(a<last-1e-6f) rises=false; if(a-last>0.03f) smooth=false; last=a; }
 Check(rises && smooth,"robot mood: it only grows on the way up, and never jumps");
 Check(PolishShapes.Anger(7f,6.5f,0.4f,0.4f)==0f && PolishShapes.Anger(7f,6.7f,0.4f,0.4f)==1f && PolishShapes.Anger(7f,2f,0f,1f)==0f,"robot mood: Start at or under Full = a plain switch, never a bad number");
 bool In(PolishShape s,float x,float y){ PolishShapes.Paint(s,x/PolishShapes.Reach,y/PolishShapes.Reach,0.02f,out float al,out _); return al>0.5f; }
 Check(In(PolishShape.BallShadow,0f,0f) && In(PolishShape.BallShadow,0.97f,0f) && !In(PolishShape.BallShadow,1.03f,0f),"wall shadow: the ball's is exactly the ball (radius 1)");
 Check(In(PolishShape.RobotShadow,0f,-0.9f) && In(PolishShape.RobotShadow,0.55f,1.4f) && In(PolishShape.RobotShadow,-0.55f,1.4f) && In(PolishShape.RobotShadow,1.2f,0.9f) && !In(PolishShape.RobotShadow,-0.55f,-1.4f) && !In(PolishShape.RobotShadow,0f,1.4f),"wall shadow: the robot's has its ears and raised arms, the gap between the ears, and nothing dangling under it");
 Check(In(PolishShape.Brows,0.2f,0.6f) && In(PolishShape.Brows,-0.6f,0.85f) && !In(PolishShape.Brows,0f,0.6f) && !In(PolishShape.Brows,0.6f,0.5f),"angry brows: low by the nose, high outside, two separate ones");
 bool clean=true; int light=0, dark=0;
 foreach(PolishShape s in Enum.GetValues(typeof(PolishShape))) for(int i=0;i<=64;i++) for(int j=0;j<=64;j++){ float u=i/32f-1f, v=j/32f-1f; PolishShapes.Paint(s,u,v,0.03f,out float al,out float tone);
  if(float.IsNaN(al)||al<0f||al>1f||tone<0f||tone>1f) clean=false; if((i==0||j==0||i==64||j==64)&&al>0.01f) clean=false; if(s==PolishShape.Snarl&&al>0.9f){ if(tone>0.5f) light++; else dark++; } }
 Check(clean,"polish shapes: alpha and tone stay in 0..1 and nothing touches the square's edge (no cut-off shadow)");
 Check(light>3 && dark>3,"snarl: it has teeth and a dark mouth");
}
}
