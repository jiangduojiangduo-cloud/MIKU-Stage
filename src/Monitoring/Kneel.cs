using System;
using System.Drawing;
using System.Drawing.Drawing2D;

partial class MonitoringStage {
 // Each row gives the source frame followed by five eye centres in a
 // 560x540 crop. Keep this layer out of the hair matte and hitbox.
 static readonly float[,] Orbit={
  {11,194,59, 383,58, 474,227, 173,366, 91,211},
  {17,205,26, 401,45, 466,240, 165,370, 83,190},
  {21,219,17, 409,59, 451,251, 151,368, 87,177},
  {29,238,14, 416,77, 446,275, 127,366, 93,152},
  {37,262,12, 423,96, 446,300, 116,348, 108,133},
  {45,285,17, 443,121,445,339, 114,310, 126,105},
  {50,297,22, 450,138,435,351, 118,289, 135,93},
  {57,326,18, 470,164,413,365, 102,263, 136,61},
  {64,345,21, 468,183,394,363, 86,249, 149,52},
  {73,366,33, 458,204,374,374, 77,228, 175,47},
  {79,376,42, 457,214,166,400, 82,212, 192,45},
  {89,396,63, 461,251,153,380, 99,185, 221,30}
 };
 static float KneelTime(double t){return (float)(t<150?(t-95.44)*30+.5:11+(t-166.16)*30);}
 static float Dip(float f){
  // Measured head descent. Translate slightly on the beat, never deform the face.
  float d=0;
  foreach(float peak in new float[]{12,25.5f,39.8f,52.8f,67,80.5f}){
   float u=(f-peak)/(f<peak?1.8f:3.3f);
   if(Math.Abs(u)<1)d=Math.Max(d,1-u*u);
  }
  return d;
 }
 static float Flight(float f,int col){
  int j=1;
  while(j<Orbit.GetLength(0)-1 && f>Orbit[j,0])j++;
  float u=Sat((f-Orbit[j-1,0])/(Orbit[j,0]-Orbit[j-1,0]));
  return Orbit[j-1,col]+(Orbit[j,col]-Orbit[j-1,col])*u;
 }
 void KneelingEyes(Graphics g,ForegroundPlan p,double t,PointF mouse){
  PointF local=new PointF(280+(mouse.X-p.CenterX)*488/p.TargetH,274+(mouse.Y-p.CenterY)*488/p.TargetH);
  float f=KneelTime(t);
  var st=g.Save();
  g.TranslateTransform(p.CenterX,p.CenterY);g.ScaleTransform(p.TargetH/488f,p.TargetH/488f);g.TranslateTransform(-280,-274);
  if(t>150){
   float u=Sat((t-166.15)/.32),r=125+102*u;
   using(var rim=new Pen(Color.FromArgb((int)(202*(1-u)),255,231,245),5-3*u))g.DrawEllipse(rim,280-r,154-r,r*2,r*2);
  }
  for(int i=0;i<5;i++){
   int c=1+2*i;
   float offset=0,r=31+3.8f*(float)Math.Sin(i*1.8+f*.023);
   if(i==2&&f>73&&f<79){
    // Exit and re-enter below the knees, not across the body.
    r*=Math.Abs(f-76)/3;offset=f<76?73-f:79-f;
   }
   float x=Flight(f+offset,c),y=Flight(f+offset,c+1)+9*Dip(f);
   SmallEye(g,x,y,r*1.22f,r*.86f,MouseLook(local,x,y,75),0,1,false);
  }
  for(int i=0;i<3;i++){
   double ang=f*.12+i*2.19;
   float r=3+6*Sat(Math.Sin(ang*2.6));
   float x=280+213*(float)Math.Cos(ang),y=226+202*(float)Math.Sin(ang);
   DrawSparkleStar(g,x,y,r,i==0?Color.LightGoldenrodYellow:Color.Azure);
  }
  g.Restore(st);
 }
}
