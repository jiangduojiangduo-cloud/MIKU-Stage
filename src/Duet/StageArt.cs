using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
sealed partial class Shrine:IDisposable{
 public const int Cut=14600,End=17500;
 public float Dx,Dy,Level,Peak,Hit;
 public float[] wave=new float[160];
 public float[] bands=new float[32];
 public bool Signal;
 public long Touch=-10000;
 Bitmap[] cs; readonly Bitmap[] glow=new Bitmap[5];
 Font font=new Font("Consolas",12,FontStyle.Regular,GraphicsUnit.Pixel),big=new Font("Consolas",36,FontStyle.Bold,GraphicsUnit.Pixel);
 static Color C(int v){return Color.FromArgb(255,(v>>16)&255,(v>>8)&255,v&255);}
 static Color A(Color c,double f){return Color.FromArgb((int)(255*Sat(f)),c);}
 static float Sin(double x){return (float)Math.Sin(x);}
 static float Cos(double x){return (float)Math.Cos(x);}
 static float Sat(double x){return (float)Math.Min(1,Math.Max(0,x));}
 static float Ease(double x){float a=Sat(x);return a*a*(3-2*a);}
 static float R(int i){double x=Math.Sin(i*3.519+28.7)*55708.95;return (float)(x-Math.Floor(x));}
 static void Fill(Graphics g,Color color,float x,float y,float w,float h){using(var b=new SolidBrush(color))g.FillRectangle(b,x,y,w,h);}
 static void Line(Graphics g,Color color,float thick,float x,float y,float u,float v){using(var p=new Pen(color,thick))g.DrawLine(p,x,y,u,v);}
 static void Circle(Graphics g,Color color,float thick,float x,float y,float r){using(var p=new Pen(color,thick))g.DrawEllipse(p,x-r,y-r,2*r,2*r);}
 void Label(Graphics g,string str,float x,float y,Color c,bool large=false){using(var b=new SolidBrush(c))g.DrawString(str,large?big:font,b,x,y);}
 public void Load(){
  if(cs!=null)return;
  using(var br=new BinaryReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("shrine"))){
   cs=new Bitmap[br.ReadInt32()];
   for(int i=0;i<cs.Length;i++)using(var s=new MemoryStream(br.ReadBytes(br.ReadInt32())))using(var a=new Bitmap(s)){
    cs[i]=new Bitmap(a.Width,a.Height,PixelFormat.Format32bppPArgb);
    using(var g=Graphics.FromImage(cs[i]))g.DrawImage(a,new Rectangle(0,0,a.Width,a.Height),0,0,a.Width,a.Height,GraphicsUnit.Pixel);
   }
  }
 }
 public void Dispose(){foreach(var grad in glow)if(grad!=null)grad.Dispose();if(cs!=null)foreach(var b in cs)b.Dispose();cs=null;big.Dispose();font.Dispose();FreeScore();}
 static GraphicsState Set(Graphics g,int w,int h){
  var st=g.Save();g.ScaleTransform(h/972f,h/972f);
  g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.Half;
  g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
  return st;
 }
 public static int Pair(long ms){
  if(ms>=1367&&ms<2433||ms>=8033&&ms<8980)return 0;
  if(ms>=3033&&ms<4100||ms>=9610&&ms<10777)return 2;
  return -1;
 }
 static int Hue(long ms){
  if(ms>=Cut)return 5;
  if(Pair(ms)>=0)return 1;
  if(ms>=767&&ms<1367||ms>=6267&&ms<7800||ms>=12944&&ms<Cut)return 2;
  if(ms>=4500&&ms<6267)return 3;
  if(ms>=11110&&ms<12944)return 4;
  return 0;
 }
 public static int Body(long ms){
  if(ms<96)return 8;
  if(ms>=Cut+1080)return 9;
  if(ms>=Cut||ms>=4030&&ms<4150||ms>=7750&&ms<7930)return 6;
  if(ms>=11110)return 7;
  if(ms>=4500&&ms<7750)return 5;
  return 4;
 }
 void Rings(Graphics g,float x,float w,float center,int hue,double time){
  var st=g.Save();g.SetClip(new RectangleF(x,-1,w+1,746),CombineMode.Intersect);
  Color inner=C(hue==2?0xffffff:hue==3?0x25a0c8:hue==4?0xc21438:0x161720);
  Color outer=C(hue==2?0xd8d8dc:hue==3?0x0d445c:hue==4?0x4e0514:0x080910);
  Fill(g,outer,x,0,w+1,745);
  float rad=Math.Max(640,w*.75f);
  if(glow[hue]==null){
   glow[hue]=new Bitmap(512,512,PixelFormat.Format32bppPArgb);
   using(var z=Graphics.FromImage(glow[hue]))using(var path=new GraphicsPath()){
    z.Clear(outer);path.AddEllipse(0,0,512,512);
    using(var grad=new PathGradientBrush(path){CenterColor=inner,SurroundColors=new[]{outer},FocusScales=new PointF(.05f,.05f)})z.FillEllipse(grad,0,0,512,512);
   }
  }
  g.InterpolationMode=InterpolationMode.Bilinear;
  g.DrawImage(glow[hue],new RectangleF(x,0,w+1,745),new RectangleF(256+(x-center)*256/rad,256-397*256/rad,(w+1)*256/rad,745*256/rad),GraphicsUnit.Pixel);
  float period=hue==0?190:hue==2?138:112;
  float start=(float)((time*111)%period)+3;
  for(float r=start;r<rad+100;r+=period){
   double amount=(hue==0?.035:hue==2?.10:.13)*Sat(r/175)*Sat((rad-r)/250);
   Color a=hue==2?C(0x535565):Color.White;
   Circle(g,A(a,amount*.3),16,center,397,r);Circle(g,A(a,amount),hue==2?3:8,center,397,r);
  }
  g.Restore(st);
 }
 void Storm(Graphics g,float w,double t){
  double tick=t%2.77;float charge=(float)(Math.Exp(-7*Math.Abs(tick-1.03))+Math.Exp(-14*Math.Abs(tick-1.39)));
  using(var b=new LinearGradientBrush(new Point(0,0),new Point(0,744),C(0x080d22),C(0x212e65)))g.FillRectangle(b,0,0,w,744);
  var crop=g.Save();g.SetClip(new RectangleF(0,0,w,743),CombineMode.Intersect);
  for(int j=0;j<19;j++){
   float cx=(float)((j*493+t*29)%(w+800))-400,cy=100+R(j)*520;
   using(var p=new GraphicsPath()){
    p.AddEllipse(cx-330,cy-68,660,136);
    using(var b=new PathGradientBrush(p){CenterColor=A(C(0x7681ac),.08+charge*.09),SurroundColors=new[]{Color.Transparent}})g.FillPath(b,p);
   }
  }
  for(int j=0;j<86;j++){
   float cx=R(j+45)*w,cy=(float)((R(j+746)*1000+t*(180+R(j)*845))%1000)-170;
   Line(g,A(C(0x9bb3ff),.06+R(j+28)*.2),.8f+R(j)*2.2f,cx,cy,cx-1,cy+19+116*R(49+j));
  }
  if(charge>.03){
   int seed=(int)(t/2.77)*347+(tick>1.26?77:8);
   float cx=w*(.25f+R(seed)*.5f);PointF[] arc=new PointF[30];
   for(int j=0;j<arc.Length;j++){cx+=(R(seed+j*5)-.55f)*92;arc[j]=new PointF(cx,138+j*21+R(j+seed)*28);}
   for(int k=4;k>=0;k--)using(var p=new Pen(A(k==0?Color.White:C(0xff917b),charge*(k==0?.92:.34/k)),2+5*k){LineJoin=LineJoin.Round})g.DrawLines(p,arc);
   Fill(g,A(C(0xf9dcff),charge*.08),0,0,w,745);
  }
  g.Restore(crop);
 }
 void Dashboard(Graphics g,float w,double t,int bpm){
  var cyan=C(0x65e9d7);var edge=C(0x22334d);var hud=C(0x8297ac);
  Fill(g,C(0x101728),0,741,w,231);Line(g,A(cyan,.67),3,0,741,w,741);
  float left=w*.163f,right=w*.824f;
  using(var p=new Pen(edge,2))foreach(var r in new[]{new RectangleF(10,760,left-23,177),new RectangleF(left,760,right-left,177),new RectangleF(right+14,760,w-right-23,177)}){
   Fill(g,C(0x070f1d),r.X,r.Y,r.Width,r.Height);g.DrawRectangle(p,r.X,r.Y,r.Width,r.Height);
  }
  Label(g,"MASTER",19,771,hud);Label(g,"SCOPE   ·   8 s",left+13,771,hud);Label(g,"TEMPO",right+32,776,hud);Label(g,bpm>0?bpm.ToString():"--",right+30,795,cyan,true);
  for(int i=0;i<=8;i++){
   float x=left+12+(right-left-24)*i/8;
   Line(g,edge,1,x,799,x,911);Label(g,i==8?"0":(i-8).ToString(),x-6,915,hud);
  }
  for(int j=0;j<5;j++)Line(g,edge,1,left+10,798+28*j,right-10,798+28*j);
  for(int j=0;j<2;j++){
   float power=Signal?(j==0?Level:Peak):.57f+.14f*Sin(7*t+j)+.22f*Sin(17*t);
   for(int k=0;k<20;k++)Fill(g,k<19*power?(k>16?C(0xfbb951):cyan):edge,left*(.23f+.15f*j),903-k*5.3f,left*.12f,3.7f);
  }
  float length=right-left-24;
  PointF[] graph=new PointF[160];
  for(int j=0;j<graph.Length;j++){
   float v=Signal?Math.Abs(wave[j]):.68f+.066f*Sin(t*7+j*.4)+.05f*Sin(t*17+j*3);
   graph[j]=new PointF(left+12+j*length/159,891-Sat(v)*86);
   Fill(g,A(cyan,.08),graph[j].X,graph[j].Y,length/159+1,911-graph[j].Y);
  }
  using(var p=new Pen(A(cyan,.8),1.8f))g.DrawLines(p,graph);
  for(int i=0;i<4;i++)Fill(g,i==(int)(t*bpm/60)%4?cyan:edge,right+34+i*24,864,17,7);
 }
 public void Back(Graphics g,int width,int height,long ms){
  var st=Set(g,width,height);float w=972f*width/height;double t=ms*.001;int hue=Hue(ms);
  if(hue==5)Storm(g,w,t-14.6);
  else if(hue==1){
   Rings(g,0,w/2,w*.25f,3,t);Rings(g,w/2,w/2,w*.75f,4,t);
   for(int j=0;j<32;j++){
    float v=Signal?bands[j]:.55f+.38f*Sin(j*1.36+7*t)*Sin(j*4.4+t*13);
    float n=7+Math.Min(.085f*w,86)*(v+.07f*Hit);
    Fill(g,j%2==0?C(0xbe173d):C(0x28b6d8),w/2-(j%2==0?n:0),j*23.3f,n,21);
   }
  }else Rings(g,0,w,w*.5f,hue,t);
  Dashboard(g,w,t,ms>=Cut?0:143);
  g.Restore(st);
 }
 void Coin(Graphics g,float w,long ms){
  float z=Ease((ms-850)/210.0);if(z<.01f||ms>=Cut)return;
  double phase=(ms-1096)*Math.PI*2/836.6;
  float degrees=46*(float)Math.Tanh(Sin(phase)*1.85)/.952f,len=Math.Min(743,w*.425f);
  Pendulum(g,w,z,degrees,len);
 }
 void Pendulum(Graphics g,float w,float z,float degrees,float len){
  var st=g.Save();g.TranslateTransform(w/2,-60-(1-z)*(len+120));g.RotateTransform(degrees);g.ScaleTransform(len/740,len/740);
  var gold=C(0xf2d29b);var brown=C(0x2a1918);
  Line(g,brown,9,0,-20,0,555);Line(g,gold,4,0,-20,0,555);
  Circle(g,brown,10,0,599,21);Circle(g,gold,5,0,599,21);
  var pts=new[]{new PointF(-21,554),new PointF(21,554),new PointF(0,596),new PointF(-21,554)};
  using(var p=new Pen(brown,9){LineJoin=LineJoin.Round})g.DrawLines(p,pts);
  using(var p=new Pen(gold,4.5f){LineJoin=LineJoin.Round})g.DrawLines(p,pts);
  Line(g,brown,20,0,612,0,645);Line(g,gold,14,0,612,0,645);
  g.DrawImage(cs[10],new Rectangle(-111,629,222,222),0,0,222,222,GraphicsUnit.Pixel);g.Restore(st);
 }
 void Draw(Graphics g,int i,float x,float bottom,float height){
  var smooth=g.SmoothingMode;if(Realtime)g.SmoothingMode=SmoothingMode.None;Bitmap b=cs[i];float w=height*b.Width/b.Height;
  g.DrawImage(b,new RectangleF(x-w*.5f,bottom-height,w,height),new RectangleF(0,0,b.Width,b.Height),GraphicsUnit.Pixel);g.SmoothingMode=smooth;
 }
 public void Front(Graphics g,int width,int height,long ms,bool solo=false){
  Load();var st=Set(g,width,height);float w=972f*width/height;
  int pair=Pair(ms),id=Body(ms);
  float tap=ms<Touch?0:Sat(1-(ms-Touch)/580.0);
  double t=ms*.001;
  if(pair>=0&&!solo){
   Coin(g,w,ms);
   float z=Math.Min(1,w/1660),bob=(1-Cos(t*14.97))*3;
   Draw(g,pair,cs[pair].Width*z/2,975+bob,974*z);
   Draw(g,pair+1,w-(1728-(pair==0?950:1038)-cs[pair+1].Width/2)*z,975+bob,974*z);
  }else{
   bool front=ms<4500||ms>=7800&&ms<11110;
   if(!front&&!solo)Coin(g,w,ms);
   float x=w*.5f+Dx*972,foot=(solo?941:791)+Dy*972;
   float height0=solo?883:505;
   x=Math.Max(height0*.32f,Math.Min(w-height0*.32f,x));
   foot=Math.Min(953,Math.Max(height0+9,foot));
   float bounce=ms<Cut?1.7f*Sin(t*14.97):12*Sin((t-14.6)*3);
   foot+=bounce-15*Sin(tap*Math.PI);
   if(solo&&pair>=0)id=pair==0?6:4;
   if(ms>=Cut+770&&ms<Cut+1080){
    float cut=foot-height0*Ease((ms-Cut-770)/310.0);
    var q=g.Save();g.SetClip(new RectangleF(0,-30,w,cut+30),CombineMode.Intersect);
    Draw(g,6,x,foot,height0);g.Restore(q);
    q=g.Save();g.SetClip(new RectangleF(0,cut,w,980-cut),CombineMode.Intersect);
    Draw(g,9,x,foot,height0);g.Restore(q);
    float l=height0*.265f;
    Fill(g,A(C(0x64f9de),.62),x-l,cut-2,l*2,height0*.052f);Line(g,C(0xd8fff5),3,x-l,cut,x+l,cut);
   }else Draw(g,id,x,foot,height0);
   if(front&&!solo)Coin(g,w,ms);
   if(tap>0)Circle(g,A(C(0x80ecef),tap),3,x,foot-height0*.53f,(1-tap)*height0*.47f+8);
  }
  g.Restore(st);
 }
}
