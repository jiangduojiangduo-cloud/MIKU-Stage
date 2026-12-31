using System;
using System.Drawing;
using System.Drawing.Drawing2D;
partial class MonitoringStage{
 void Iris(Graphics g,float x,float y,float r,double t,float pupil){
  var st=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(r/100,r/100);
  using(var dark=new SolidBrush(Color.FromArgb(12,10,20)))g.FillEllipse(dark,-100,-100,200,200);
  using(var ring=new LinearGradientBrush(new PointF(0,-100),new PointF(0,100),Color.FromArgb(88,69,94),Color.FromArgb(175,135,133)))g.FillEllipse(ring,-98,-98,196,196);
  using(var inner=new SolidBrush(Color.FromArgb(20,18,32)))g.FillEllipse(inner,-88,-88,176,176);
  using(var rim=new Pen(Color.FromArgb(174,155,163),3))g.DrawEllipse(rim,-81,-81,162,162);
  using(var iris=new LinearGradientBrush(new PointF(-34,-60),new PointF(18,75),Color.FromArgb(25,56,75),Color.FromArgb(47,124,142)))g.FillEllipse(iris,-74,-74,148,148);
  using(var edge=new Pen(Color.FromArgb(136,8,12,20),2.2f))g.DrawEllipse(edge,-70,-70,140,140);
  float d=100*pupil;
  g.FillEllipse(Brushes.Black,-d,-d,2*d,2*d);
  using(var b=new SolidBrush(Color.FromArgb((int)(175*Sat((.86-pupil)*4)),220,244,255)))g.FillEllipse(b,-32,-31,11,11);
  g.Restore(st);
 }
 // Dim the whole cel coherently, including the eyelid and opaque pupil.
 static Color EyeInk(Color c,float light){
  if(light>=1)return c;
  return Color.FromArgb(c.A,(int)(10+(c.R-10)*light),(int)(12+(c.G-12)*light),(int)(20+(c.B-20)*light));
 }
 void Eyelids(Graphics g,float x,float y,float width,float height,PointF gaze,float shut,bool red,bool heart,float light=1){
  var st=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(width/100,height/70);
  float v=1-Sat(shut);
  using(var shape=new GraphicsPath()){
   shape.AddBezier(-99,0,-81,-95*v,24,-104*v,94,-39*v);
   shape.AddBezier(94,-39*v,99,-22*v,102,14*v,96,38*v);
   shape.AddBezier(96,38*v,67,67*v,-12,70*v,-81,36*v);
   shape.AddBezier(-81,36*v,-92,30*v,-96,21*v,-99,0);
   shape.CloseFigure();
   var clip=g.Save();g.SetClip(shape,CombineMode.Intersect);
   using(var white=new LinearGradientBrush(new PointF(0,-90),new PointF(0,72),EyeInk(Color.FromArgb(158,132,157),light),EyeInk(Color.FromArgb(227,218,222),light)))
    g.FillRectangle(white,-101,-88,205,174);
   float xx=gaze.X*42f, yy=gaze.Y*(heart?19f:26f)*(.44f+.56f*v);
   Color[] palette=heart?(red?new[]{Color.FromArgb(54,26,47),Color.FromArgb(120,91,122),Color.FromArgb(149,45,88),Color.FromArgb(189,42,99),Color.FromArgb(143,36,80)}:new[]{Color.FromArgb(55,37,59),Color.FromArgb(126,102,137),Color.FromArgb(152,68,138),Color.FromArgb(194,101,170),Color.FromArgb(146,79,143)}):new[]{Color.FromArgb(41,27,47),Color.FromArgb(84,64,79),Color.FromArgb(43,90,107),Color.FromArgb(39,68,82),Color.FromArgb(23,48,59)};
   float[] rr={56,53,45,40,34};
   for(int j=0;j<rr.Length;j++){
    float a=rr[j];
    using(var brush=new SolidBrush(EyeInk(palette[j],light)))g.FillEllipse(brush,xx-a,yy-a*1.15f,2*a,2.3f*a);
   }
   using(var pupil=new SolidBrush(EyeInk(Color.FromArgb(25,14,32),light))){
    if(heart){using(var p=HeartPath(xx,yy+2,28))g.FillPath(pupil,p);}
    else g.FillEllipse(pupil,xx-30,yy-31,60,64);
   }
   g.Restore(clip);
   // Keep lashes legible even on the smallest orbiting eyes.
   float line=6+3*Sat((56-width)/34);
   using(var lid=new Pen(EyeInk(Color.FromArgb(63,29,54),light),line)){lid.StartCap=LineCap.Round;lid.EndCap=LineCap.Round;
    g.DrawBezier(lid,-100,0,-81,-98*v,24,-107*v,95,-39*v);
    if(v>.25)for(int i=0;i<3;i++)g.DrawLine(lid,49+15*i,(-66+6*i)*v,58+15*i,(-71+6*i)*v);
   }
   using(var gl=new Pen(EyeInk(Color.FromArgb(96,201,126,166),light),2))g.DrawBezier(gl,-100,0,-81,-98*v,24,-107*v,95,-39*v);
  }
  g.Restore(st);
 }
}
