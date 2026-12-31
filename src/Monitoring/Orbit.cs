using System;
using System.Drawing;

partial class MonitoringStage {
 // Use the drag anchor for translation. Only the pupil uses the facial landmark.
 // The two centres differ for a lean, a kneel, or a change in cel height.
 internal PointF BodyCentre(int w,int h,double t){
  int i=Index(t);
  if(frames[i].pose==-1){
   while(i>0 && frames[i].pose==-1)i--;
   t=i/15.0;
  }
  if(i<FirstFinaleCue)return new PointF(w*.5f+ManualShift.X,h*.5f+ManualShift.Y);
  ForegroundPlan p=LivePlan(w,h,t);
  return new PointF(p.CenterX,p.CenterY);
 }
 internal PointF EyeCentre{get;private set;}
 // The pivot is the visible stage above the audio desk. One continuous function
 // for both halves, with nonzero slope even at the drag limits.
 internal static PointF Opposite(int w,int h,PointF body,float rx,float ry){
  float a=Fit(w,h),cx=w*.5f,cy=(h-CalcHudHeight(h))*.5f;
  float xReach=Math.Max(0,cx-rx-12*a), yReach=Math.Max(0,cy-Math.Min(ry,42*a)-6*a);
  float u=(body.X-cx)/Math.Max(1,cx-80*a);
  float v=(body.Y-cy)/(33*a);
  float sx=u*(float)Math.Sqrt(1.72/(1+.72*u*u));
  float sy=v/(float)Math.Sqrt(1+v*v);
  return new PointF(cx-xReach*Math.Max(-1,Math.Min(1,sx)),cy-yReach*sy);
 }
 // No timer, delayed crossing, or history. Pausing and seeking use exactly
 // the same position as a live frame at the same coordinates.
 PointF PositionEye(int w,int h,PointF body,float rx,float ry){
  EyeCentre=Opposite(w,h,body,rx,ry);
  return EyeCentre;
 }


 // Leave a margin for the upper lashes and keep the lower rim above the mixer.
 // Uniform scaling only, so round irises retain their proportions.
 internal static float FitEye(float y,int w,int h,float ry){
  float gap=4*Fit(w,h);
  float room=Math.Min((y-gap)/1.17f,(h-CalcHudHeight(h)-y-gap)/.90f);
  return Math.Max(.01f,Math.Min(1,room/ry));
 }
 static PointF MouseLook(PointF mouse,float x,float y,float range){
  float dx=mouse.X-x,dy=mouse.Y-y;
  float d=(float)Math.Sqrt(dx*dx+dy*dy+range*range);
  return new PointF(dx/d,dy/d);
 }
}
