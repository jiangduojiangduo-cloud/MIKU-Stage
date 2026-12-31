using System;
using System.Drawing;
partial class MonitoringStage {
 // Foreground is painted after the wallpaper. Read the same plan, never a previous hitbox.
 internal PointF ActorFocus(int w,int h,double t){
  int i=Index(t);
  // A blank flash between two cuts holds the previous eyeline, even when seeking.
  if(frames[i].pose==-1){
   while(i>0 && frames[i].pose==-1)i--;
   t=i/15.0;
  }
  var p=LivePlan(w,h,t);
  int pose=frames[i].pose;
  if(p.IsPeephole || pose<0)return new PointF(p.CenterX,p.CenterY);
  // Face landmarks relative to the cel height. Seated and leaning poses have
  // different head positions. Keep the same anchor through mouth changes.
  float x=-.018f,y=.23f;
  switch(pose){
   case 14:case 22:x=-.051f; y=.237f;break;
   case 18:x=.075f;y=.266f;break;
   case 19:x=.010f;y=.282f;break;
   case 23:x=-.008f;y=.362f;break;
  }
  return new PointF(p.CenterX+x*p.TargetH,p.BottomY-(1-y)*p.TargetH);
 }
 internal PointF StandaloneLens(int w,int h){
  return new PointF(w*.5f+ManualShift.X,h*.52f+ManualShift.Y);
 }
 // Project into an ellipse. The soft limit avoids a snap at zero distance
 // and leaves some travel at the corners. All lengths scale with the stage.
 internal static PointF LookAt(PointF target,float eyeX,float eyeY,float scale){
  float dx=(target.X-eyeX)/(112*scale),dy=(target.Y-eyeY)/(86*scale);
  float norm=(float)Math.Sqrt(1+dx*dx+dy*dy);
  return new PointF(dx/norm,dy/norm);
 }
}
