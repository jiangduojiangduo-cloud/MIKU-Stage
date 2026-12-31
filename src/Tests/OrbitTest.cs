using System;
using System.Drawing;
using System.Drawing.Imaging;
partial class Pet{
 Bitmap DrawEyes(int ms,int mode,Point mouse,bool front){
  var canvas=new Bitmap(960,540,PixelFormat.Format32bppPArgb);
  using(var g=Graphics.FromImage(canvas)){
   if(front)monStage.RenderForeground(g,new Rectangle(0,0,960,540),new Rectangle(0,0,960,540),ms,mouse,mode,song.Analyzer,"",0,null,0,PointF.Empty,false);
   else monStage.RenderBackground(g,960,540,ms,mouse,mode,song.Analyzer,true);
  }
  return canvas;
 }
 void TestOrbit(){
  bool panel=monStage.ShowPanel;monStage.ShowPanel=false;
  foreach(int ms in new[]{38000,62000,79800,97000,150000,3300}){
   monStage.ManualShift=new Point(-210,62);
   int mode=ms==3300?1:0;
   bool front=ms==97000||ms==79800;
   using(var a=DrawEyes(ms,mode,new Point(-100,-100),front))
   using(var b=DrawEyes(ms,mode,new Point(1100,700),front)){
    int delta=0;
    for(int y=1;y<416;y+=2)for(int x=2;x<950;x+=2){
     if(ms==62000&&y>355)continue;
     if(a.GetPixel(x,y)!=b.GetPixel(x,y))delta++;
    }
    Console.WriteLine("Small-eye render {0}ms, changed sample pixels {1}",ms,delta);
    CheckDrag(delta>15,"small eyes at "+ms);
   }
  }
  foreach(int mode in new[]{0,6}){
   foreach(int ms in new[]{38000,97000,105000,150000}){
    foreach(int sx in new[]{-1,1})foreach(int sy in new[]{-1,1}){
     monStage.ManualShift=new Point(sx*280,sy*120);
     using(var img=DrawEyes(ms,mode,Point.Empty,false)){
      var pos=monStage.EyeCentre;
      CheckDrag((pos.X-480)*sx<0 && (pos.Y-270)*sy<0 && pos.Y<421 && pos.Y>0,"diagonal "+ms+" "+pos);
     }
    }
   }
  }
  foreach(int width in new[]{720,960,1280,1920,2560}){
   int h=width==2560?1080:width*9/16;
   float a=Math.Min(width/640f,h/360f),cx=width*.5f,cy=(h-MonitoringStage.CalcHudHeight(h))*.5f;
   foreach(float ry in new[]{36*a,69*a,81*a}){
    float rx=114*a;
    PointF lastPt=PointF.Empty;
    int edge=(int)Math.Ceiling(85*a);
    for(int i=edge;i<=width-edge;i++){
     PointF pt=MonitoringStage.Opposite(width,h,new PointF(i,h*.5f),rx,ry);
     CheckDrag(pt.X>rx && pt.X<width-rx && (pt.X-cx)*(i-cx)<=0,"horizontal extent");
     if(i>edge)CheckDrag(pt.X<lastPt.X && lastPt.X-pt.X<1.6 && pt.Y==lastPt.Y,"horizontal sweep "+i);
     lastPt=pt;
    }
    edge=(int)Math.Ceiling(95*a);
    for(int i=edge;i<=h-edge;i++){
     PointF pt=MonitoringStage.Opposite(width,h,new PointF(cx-58*a,i),rx,ry);
     float r=ry*MonitoringStage.FitEye(pt.Y,width,h,ry);
     CheckDrag(pt.Y>r*1.13f && pt.Y<2*cy-r*.89f && (pt.Y-cy)*(i-cy)<=0,"vertical extent");
     if(i>edge)CheckDrag(pt.Y<lastPt.Y && lastPt.Y-pt.Y<3.0 && pt.X==lastPt.X,"vertical sweep "+i);
     lastPt=pt;
    }
   }
  }
  float previous=0;
  foreach(int dx in new[]{-288,-280,-271,-180,-20,-1,0,1,20,180,271}){
   monStage.ManualShift=new Point(dx,80);
   using(var img=DrawEyes(38000,0,Point.Empty,false)){
    float x=monStage.EyeCentre.X;
    if(dx!=-288)CheckDrag(x<previous,"instant movement");
    previous=x;
   }
  }
  Console.WriteLine("Mirror: per-pixel sweeps on five displays and paused same-side movement passed.");

  monStage.ShowPanel=panel;ResetPlacement();
  Console.WriteLine("Diagonal placement, crossing and small-eye mouse tracking passed.");
 }
}
