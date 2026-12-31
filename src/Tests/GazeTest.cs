using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
partial class Pet{
 // Read rendered pupil pixels, not the input vector. Exclude the far edges
 // of the set and the foreground so moving Miku cannot affect the measurement.
 PointF ReadPupil(int ms,int cx,int cy,Point shift,Point mouse){
  monStage.ManualShift=shift;
  using(var b=new Bitmap(1280,720,PixelFormat.Format32bppPArgb)){
   using(var g=Graphics.FromImage(b))monStage.RenderBackground(g,1280,720,ms,mouse,0,song.Analyzer,true);
   PointF centre=monStage.EyeCentre;
   cx=(int)centre.X;cy=(int)centre.Y;
   int n=0,sx=0,sy=0;
   for(int y=Math.Max(0,cy-86);y<cy+86;y++)for(int x=Math.Max(0,cx-185);x<Math.Min(1280,cx+185);x++){
    var p=b.GetPixel(x,y);
    if(p.R==25 && p.G==14 && p.B==32){n++;sx+=x;sy+=y;}
   }
   CheckDrag(n>100,"missing pupil "+ms);
   return new PointF(sx/(float)n-centre.X,sy/(float)n-centre.Y);
  }
 }
 void TestGaze(){
  var a=new Point(0,0);var b=new Point(1279,719);
  bool panel=monStage.ShowPanel;monStage.ShowPanel=false;
  foreach(int ms in new[]{38000,97000,105000,150000}){
   int x=640;
   int y=360;
   var left=ReadPupil(ms,x,y,new Point(-420,0),a);
   var same=ReadPupil(ms,x,y,new Point(-420,0),b);
   var right=ReadPupil(ms,x,y,new Point(455,0),a);
   var high=ReadPupil(ms,x,y,new Point(0,-165),a);
   var low=ReadPupil(ms,x,y,new Point(0,165),a);
   Console.WriteLine("Pupil at {0}ms, L/R {1:0.0}/{2:0.0}, U/D {3:0.0}/{4:0.0}, mouse delta {5:0.0}",ms,left.X,right.X,high.Y,low.Y,Math.Abs(same.X-left.X)+Math.Abs(same.Y-left.Y));
   CheckDrag(left==same && left.X<0 && right.X>0 && low.Y>high.Y+1,"pupil travel "+ms);
  }
  foreach(int ms in new[]{161300,162400,163200,166333,168550,169400,170100,171500}){
   var plan=monStage.ComputeForegroundPlan(1280,720,ms/1000.0,0);
   var aim=monStage.ActorFocus(1280,720,ms/1000.0);
   CheckDrag(Math.Abs(aim.X-plan.CenterX)<plan.TargetH*.1f && Math.Abs(aim.Y-plan.CenterY)<plan.TargetH*.4f,"finale focus");
  }
  using(var canvas=new Bitmap(960,540))
  using(var g=Graphics.FromImage(canvas)){
   foreach(int x in new[]{-280,0,275}){
    monStage.ManualShift=new PointF(x,44);
    monStage.RenderComposite(g,960,540,3300,new PointF(40,50),6,song.Analyzer,"",0,null);
    var lens=monStage.StandaloneLens(960,540);
    var hit=monStage.CharacterHitbox;
    CheckDrag(Math.Abs(hit.Left+hit.Width*.5f-lens.X)<.01 && Math.Abs(hit.Top+hit.Height*.5f-lens.Y)<.01,"standalone lens focus");
   }
  }
  for(int i=0;i<5306;i++){
   double t=i/30.0;
   monStage.ManualShift=new PointF(-280,102);var l=monStage.ActorFocus(1280,720,t);
   monStage.ManualShift=new PointF(382,-92);var r=monStage.ActorFocus(1280,720,t);
   if(t<161.1)CheckDrag(Math.Abs(r.X-l.X-662)<.1 && Math.Abs(l.Y-r.Y-194)<.1,"target drift "+i);
   if(t>=161.2)CheckDrag(r==l,"manual motion during finale "+i);
   var v=MonitoringStage.LookAt(l,640,68,2);
   CheckDrag(v.X*v.X+v.Y*v.Y<=1.00001,"unbounded eye");
   var s=monStage.ActorFocus(640,360,t);
   monStage.ManualShift=new PointF(764,-184);var z=monStage.ActorFocus(1280,720,t);
   CheckDrag(Math.Abs(z.X-s.X*2)<.01 && Math.Abs(z.Y-s.Y*2)<.01,"dpi scaling");
  }
  monStage.ShowPanel=panel;ResetPlacement();
  Console.WriteLine("Gaze: 5306 frames, two scales, drag and finale passed.");
 }
 void GazeDemoFrame(Graphics g,int i,Rectangle area,Bitmap snapshot){
  int section=i/120,j=i%120;
  int ms=new[]{36200,100600,147700,58200}[section]+j*1000/30;
  clip=36;style=1;
  if(i==0)placement=new PointF(-.327f,-.16f);
  if(section<3 && j==14){demoGrab=GrabTestPoint();OnMouseDown(AtScreen(demoGrab));CheckDrag(placing,"gaze demo");}
  if(section<3 && j>=14 && j<=91){
   double u=(1-Math.Cos(Math.PI*(j-14)/77.0))*.5;
   int dx=new[]{260,504,-674}[section],dy=new[]{126,21,-160}[section];
   Point p=new Point(demoGrab.X+(int)(dx*u),demoGrab.Y+(int)(dy*u+(section==0?34:section==1?46:112)*Math.Sin(Math.PI*u)));
   if(j==91)OnMouseUp(AtScreen(p));else OnMouseMove(AtScreen(p));
  }
  PreparePlacement(36,ms,area);lastBlit=area.Location;
  PointF mouse=new PointF(640+476*(float)Math.Cos(i*Math.PI/60),283+193*(float)Math.Sin(i*Math.PI/60));
  monStage.RenderComposite(g,area.Width,area.Height,ms,mouse,0,song.Analyzer,"",0f,snapshot);
  using(var font=new Font("Microsoft YaHei UI",21,FontStyle.Bold,GraphicsUnit.Pixel))
  using(var ink=new SolidBrush(Color.FromArgb(255,144,247,235)))
  using(var bg=new SolidBrush(Color.FromArgb(235,5,13,19))){
   string label=section==3?"监控墙   /   猫眼停留 · 小眼睛跟随鼠标":new[]{"同侧轻拖","横跨中线","斜向拖动"}[section]+"   /   "+(j<14?"对角注视":j<91?"反向移动":"松手 · 大眼睛保持注视");
   float width=g.MeasureString(label,font).Width+36;
   g.FillRectangle(bg,24,646,width,48);g.DrawString(label,font,ink,42,655);
  }
 }
}
