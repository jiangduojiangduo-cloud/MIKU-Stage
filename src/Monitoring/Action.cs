using System;
using System.Drawing;
using System.Drawing.Drawing2D;
partial class MonitoringStage {
 static readonly float[,] sunset={
  {132.09f,134.98f,33,16,165,89,38},{134.05f,137.08f,236,17,163,90,39},
  {134.86f,138.55f,34,98,151,82,38},{136.54f,140.21f,418,101,165,91,41},
  {138.40f,141.88f,236,97,163,91,40},{139.23f,142.26f,433,178,150,83,41},
  {140.19f,143.89f,430,14,156,81,42},{142.09f,145.77f,230,184,158,88,40},
  {143.06f,145.77f,34,183,157,88,38}};
 static readonly float[,] cutins={
  {133.03f,133.52f,47,390,151,139,93},{133.52f,133.94f,48,390,151,139,93},
  {133.94f,134.91f,44,352,134,208,198},{136.56f,137.31f,43,352,152,135,91},
  {137.31f,138.39f,47,352,152,135,91},{140.22f,141.11f,47,377,152,135,91},
  {141.11f,141.69f,49,193,129,205,200},{141.69f,142.22f,45,193,129,205,200},
  {143.87f,144.39f,47,350,154,135,90},{144.39f,144.82f,50,368,151,135,90},
  {144.82f,145.35f,44,198,128,204,198},{145.35f,145.68f,45,198,128,204,198}};
 void Apartments(Graphics g,int w,int h,double t){
  var st=g.Save();float a=Fit(w,h);g.TranslateTransform(w*.5f-320*a,h*.5f-180*a);g.ScaleTransform(a,a);
  for(int i=0;i<sunset.GetLength(0);i++){
   if(t<sunset[i,0]||t>=sunset[i,1])continue;
   int id=(int)sunset[i,6];var f=sunsetCams[id-38];
   f.x=sunset[i,2]/640;f.y=sunset[i,3]/360;f.w=sunset[i,4]/640;f.h=sunset[i,5]/360;
   DrawSunsetCrtMonitor(g,f,640,360,t,.96f);
  }
  for(int i=0;i<cutins.GetLength(0);i++){
   if(t<cutins[i,0]||t>=cutins[i,1])continue;
   bool large=cutins[i,5]>150;
   DrawPopupCrt(g,cutins[i,3],cutins[i,4],cutins[i,5],cutins[i,6],(int)cutins[i,2],large?"FOUND":"SIGNAL",large?Color.HotPink:Color.MediumPurple,1,large);
  }
  g.Restore(st);
 }
 void Passage(Graphics g,int w,int h,double t,float beat,Bitmap snap,PointF mouse){
  var p=LivePlan(w,h,t);float x=p.CenterX,y=p.CenterY,a=Fit(w,h);
  if(t<77.7){
   float radius=a*(66+26*Sat((t-73.5)/.84)+Math.Max(315f,(float)Math.Sqrt(Math.Pow(Math.Max(x,w-x),2)+Math.Pow(Math.Max(y,h-y),2))/a-60f)*(float)Math.Pow(Sat((t-74.25)/3.16),1.65));
   if(t<73.75)DrawPeepholeAt(g,x,y,radius,t,null,t<73.1?29:30,false,false,beat);
   else Iris(g,x,y,radius,t,.44f+.54f*Sat((t-74.05)/1.06));
   return;
  }
  double zoomTime=75.2+10.3*Sat((t-77.7)/6.94);
  DrawAct4EyeTunnel(g,w,h,ToCueSec(zoomTime),beat,snap,mouse);
 }
 void DrawReference(Graphics g,int w,int h,double t,Bitmap snapshot,bool shy,float pulse,PointF mouse){
  var q=At(t);var p=LivePlan(w,h,t);float a=Fit(w,h),x=p.CenterX,y=p.CenterY;
  if(q.pose==-3){Apartments(g,w,h,t);return;}
  if(q.pose==-2){Passage(g,w,h,t,pulse,snapshot,mouse);return;}
  if(q.pose<0)return;
  if(p.IsPeephole){Lens(g,p,q,t,pulse);return;}
  int pose=shy&&t>=84.7&&t<99.5?22:q.pose;
  DrawSpriteCentered(g,pose,x,p.BottomY,p.TargetH,0);
  if(t>2.55&&t<3.85){
   for(int i=0;i<3;i++){
    float u=Sat((t-2.55-i*.36)/.57);if(u<=0||u>=1)continue;
    float radius=(9+32*u)*a;
    using(var pen=new Pen(Color.FromArgb((int)(225*(1-u)),175,250,255),2*a))
     g.DrawEllipse(pen,x-25*a-radius,y-32*a-radius,2*radius,2*radius);
   }
  }
  if(pose==23)KneelingEyes(g,p,t,mouse);
  if(t>=113.86&&t<130.55||t>=172.2&&t<174.55){
   for(int i=0;i<9;i++){
    double angle=t*.49+i*3.8;float u=x+(float)Math.Cos(angle)*a*(47+i*3),v=y+(float)Math.Sin(angle)*a*84;
    int alpha=(int)(119+112*Math.Sin(4*t+i*27));
    DrawSparkleStar(g,u,v,a*(2+2*pulse),Color.FromArgb(alpha,255,226,134));
   }
  }
 }
}
