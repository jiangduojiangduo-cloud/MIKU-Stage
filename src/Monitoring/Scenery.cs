using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
partial class MonitoringStage {
 public bool Decorated=true;
 enum Set { Midnight, Rack, Blush, Chapel, Sunset, Scarlet, Alarm }
 static readonly double[] changes={0,41.24,83.85,99.49,113.86,131.9,146.47,159.27,168.32,169.2};
 static readonly Set[] looks={Set.Midnight,Set.Rack,Set.Midnight,Set.Blush,Set.Chapel,Set.Sunset,Set.Scarlet,Set.Alarm,Set.Scarlet,Set.Midnight};
 static readonly Color[] lamps={Rgb(0x74e4ec),Rgb(0xa694ff),Rgb(0xff90c8),Rgb(0xffdf98),Rgb(0xffbc88),Rgb(0xff608b),Rgb(0xff587d)};
 static Color Rgb(int n){return Color.FromArgb(255,(n>>16)&255,(n>>8)&255,n&255);}
 static Color WithA(int a,Color col){return Color.FromArgb(Math.Max(0,Math.Min(255,a)),col);}
 class Plate:IDisposable {
  public Bitmap ink;public Set look;
  public void Dispose(){if(ink!=null){ink.Dispose();ink=null;}}
 }
 Plate primary=new Plate(),next=new Plate();
 public void ReleaseScenery(){primary.Dispose();next.Dispose();}
 // Only two plates are needed, including while dissolving into the next act.
 Bitmap PlateFor(Set style,int w,int ht){
  if(primary.ink!=null&&primary.look==style&&primary.ink.Width==w&&primary.ink.Height==ht)return primary.ink;
  var swap=primary;primary=next;next=swap;
  if(primary.ink!=null&&primary.look==style&&primary.ink.Width==w&&primary.ink.Height==ht)return primary.ink;
  primary.Dispose();primary.look=style;
  primary.ink=new Bitmap(w,ht,PixelFormat.Format32bppPArgb);
  using(var p=Graphics.FromImage(primary.ink)){
   p.SmoothingMode=SmoothingMode.AntiAlias;p.PixelOffsetMode=PixelOffsetMode.HighQuality;
   p.ScaleTransform(w/640f,ht/280f);
   if(style==Set.Chapel)Chapel(p);
   else if(style==Set.Rack||style==Set.Alarm)PatchBay(p,style);
   else NightView(p,style);
  }
  return primary.ink;
 }
 static void Glow(Graphics g,float x,float y,float rx,float ry,Color c){
  using(var p=new GraphicsPath()){
   p.AddEllipse(x-rx,y-ry,rx*2,ry*2);
   using(var b=new PathGradientBrush(p)){
    b.CenterColor=c;b.SurroundColors=new Color[]{WithA(0,c)};
    b.Blend=new Blend(){Positions=new float[]{0,.35f,.68f,1},Factors=new float[]{0,.08f,.38f,1}};
    g.FillPath(b,p);
   }
  }
 }
 static void Sky(Graphics g,int top,int mid,int horizon,int baseInk){
  using(var b=new LinearGradientBrush(new PointF(0,-1),new PointF(0,281),Color.Black,Color.Black)){
   b.InterpolationColors=new ColorBlend(){Colors=new[]{Rgb(top),Rgb(mid),Rgb(horizon),Rgb(baseInk)},Positions=new float[]{0,.47f,.82f,1}};
   g.FillRectangle(b,-1,-1,642,282);
  }
 }
 static void Line(Graphics g,Color c,float width,float x,float y,float u,float v){
  using(var p=new Pen(c,width))g.DrawLine(p,x,y,u,v);
 }
 static void Block(Graphics g,Color c,float x,float y,float w,float h){
  using(var b=new SolidBrush(c))g.FillRectangle(b,x,y,w,h);
 }
 static void Disc(Graphics g,Color c,float x,float y,float r){
  using(var b=new SolidBrush(c))g.FillEllipse(b,x-r,y-r,2*r,2*r);
 }
 static void Ring(Graphics g,Color c,float x,float y,float r,float stroke){
  using(var p=new Pen(c,stroke))g.DrawEllipse(p,x-r,y-r,2*r,2*r);
 }
 static void StarField(Graphics g,Color ink,int count){
  Random dice=new Random(451);
  for(int i=0;i<count;i++){
   float x=dice.Next(640),y=dice.Next(173);
   Disc(g,WithA(dice.Next(38,136),ink),x,y,i%7==0?.71f:.38f);
  }
 }
 static void Skyline(Graphics g,Set k,Color neon,int depth){
  Random r=new Random(517+depth*273);
  bool warm=k==Set.Sunset;
  int[] cool={0x244267,0x142941,0x0c172a},rose={0x613253,0x3a1f42,0x1e142b},amber={0x774254,0x452741,0x22182d};
  Color baseCol=Rgb((k==Set.Midnight?cool:warm?amber:rose)[depth]);
  int w=0;
  for(int x=-8;x<640;x+=w+1){
   w=r.Next(7+depth*5,21+depth*10);
   int y=174+depth*17+r.Next(-32,31)+(int)(19*Math.Sin(x*.027+depth));
   if(depth==2&&Math.Abs(x-320)>200)y-=22;
   if(depth==1&&x>230&&x<410)y+=15;
   Color body=WithA(depth==0?132:245,baseCol);
   Block(g,body,x,y,w,282-y);
   Block(g,WithA(45,Rgb(0x040417)),x,y,w*.25f,282-y);
   if(r.Next(4)!=0)Block(g,body,x+w*.34f,y-5,w*.48f,6);
   if(r.Next(3)==0){
    int antenna=r.Next(8,30);
    Line(g,baseCol,1,x+w*.52f,y,x+w*.52f,y-antenna);
    Disc(g,WithA(180,Rgb(0xff719b)),x+w*.52f,y-antenna,.82f);
   }
   if(depth==0)continue;
   bool strip=r.Next(4)==0;
   for(int dy=y+5;dy<253;dy+=5){
    if(strip){if(r.Next(4)>0)Block(g,WithA(r.Next(20,64),neon),x+2,dy,w-4,1.3f);continue;}
    for(int dx=x+3;dx<x+w-3;dx+=5)if(r.Next(100)<37){
     Color light=r.Next(5)==0?Rgb(0xffc994):neon;
     Block(g,WithA(r.Next(28,123),light),dx,dy,2.3f,1.6f);
    }
   }
   if(depth==2&&r.Next(4)==0)Line(g,WithA(114,neon),.85f,x,y,x+w,y);
  }
 }
 static void NeonSign(Graphics g,float x,float y,Color color,bool heart){
  Glow(g,x,y,43,40,WithA(76,color));
  Block(g,Rgb(0x0d1224),x-16,y-22,32,44);
  using(var border=new Pen(WithA(143,color),.75f))g.DrawRectangle(border,x-15,y-21,30,42);
  using(var glyph=new GraphicsPath()){
   if(heart){using(var p=HeartPath(x,y-4,14))glyph.AddPath(p,false);}
   else{
    glyph.AddBezier(x-11,y-2,x-5,y-12,x+5,y-12,x+11,y-2);
    glyph.AddBezier(x+11,y-2,x+6,y+6,x-5,y+6,x-11,y-2);
    glyph.CloseFigure();glyph.AddEllipse(x-3.8f,y-6,7.6f,7.6f);
    for(int i=-1;i<=1;i++){glyph.StartFigure();glyph.AddLine(x+i*5,y-11+Math.Abs(i),x+i*6,y-14+Math.Abs(i));}
   }
   for(int i=3;i>0;i--)using(var pen=new Pen(WithA(i==1?198:i==2?40:14,color),i==1?1.15f:i==2?3:6)){pen.LineJoin=LineJoin.Round;g.DrawPath(pen,glyph);}
  }
  for(int i=-2;i<=2;i++)Block(g,WithA(135,color),x+i*4-1,y+12,2,1);
 }
 static void NightView(Graphics g,Set k){
  bool blue=k==Set.Midnight, sunset=k==Set.Sunset, red=k==Set.Scarlet;
  Color ink=lamps[(int)k];
  if(blue)Sky(g,0x070e20,0x142845,0x286178,0x152b47);
  else if(sunset)Sky(g,0x23172f,0x96475b,0xe9906d,0x6b344a);
  else if(red)Sky(g,0x130c21,0x37142e,0x8e234a,0x341631);
  else Sky(g,0x1b102c,0x39234e,0x954472,0x442548);
  Glow(g,120,92,174,130,WithA(58,ink));
  Glow(g,562,192,167,132,WithA(58,blue?Rgb(0xa676ec):Rgb(0xff7c92)));
  StarField(g,ink,117);
  float mx=sunset?441:blue?125:103,my=sunset?143:blue?86:96,r=sunset?50:blue?23:31;
  Color moon=blue?Rgb(0xa9eafb):sunset?Rgb(0xffca8a):red?Rgb(0xf64c72):Rgb(0xffb2cf);
  Glow(g,mx,my,86,80,WithA(90,moon));
  if(sunset||red){
   Disc(g,WithA(132,moon),mx,my,r);
   for(int j=0;j<5;j++)Block(g,WithA(90,Rgb(0x4e193f)),mx-r,my+j*5,2*r,.7f+j*.37f);
  }else{
   using(var mask=new GraphicsPath()){
    mask.AddBezier(mx+r*.25f,my-r,mx-r*1.56f,my-r*.82f,mx-r*.97f,my+r*1.64f,mx+r*.84f,my+r*.48f);
    mask.AddBezier(mx+r*.84f,my+r*.48f,mx-r*.12f,my+r*.81f,mx-r*.64f,my-r*.42f,mx+r*.25f,my-r);
    using(var b=new SolidBrush(WithA(204,moon)))g.FillPath(b,mask);
   }
   DrawSparkleStar(g,mx+6,my-6,6,WithA(207,moon));
  }
  Ring(g,WithA(61,moon),mx,my,r+8,.56f);
  Ring(g,WithA(45,moon),mx,my,r+13,.45f);
  Random clouds=new Random(10);
  for(int i=0;i<23;i++){
   float y=clouds.Next(83,185),x=clouds.Next(-48,640),l=clouds.Next(26,124);
   using(var b=new SolidBrush(WithA(clouds.Next(9,27),ink)))
    g.FillPolygon(b,new[]{new PointF(x,y),new PointF(x+l*.4f,y-1),new PointF(x+l*.53f,y-3),new PointF(x+l,y-1)});
  }
  for(int i=0;i<3;i++)Skyline(g,k,ink,i);
  // Hand-placed rooftop lightboxes and catwalk.
  NeonSign(g,45,187,blue?Rgb(0x58d9db):ink,!blue);
  Line(g,Rgb(0x101327),2,551,109,551,153);
  NeonSign(g,551,103,blue?Rgb(0xc59af4):Rgb(0xf693bb),blue);
  Color rail=Rgb(0x0a101e);
  Block(g,rail,-2,258,644,24);
  Line(g,rail,3,0,232,640,232);Line(g,WithA(106,ink),.7f,0,230.5f,640,230.5f);
  Line(g,rail,1.3f,0,244,640,244);
  for(int x=11;x<640;x+=37)Block(g,rail,x,232,2.8f,28);
  for(int y=260;y<280;y+=6)Line(g,WithA(38,ink),.55f,0,y,640,y);
  for(int i=-9;i<=9;i++)Line(g,WithA(30,ink),.6f,320+32*i,258,320+53*i,280);
  Glow(g,320,141,189,202,Color.FromArgb(135,8,10,27));
  Garlands(g,ink,red||k==Set.Blush,false);
 }

 static void Garlands(Graphics g,Color gold,bool hearts,bool bridal){
  for(int side=0;side<2;side++){
   GraphicsState st=g.Save();if(side!=0){g.TranslateTransform(640,0);g.ScaleTransform(-1,1);}
   for(int row=0;row<2;row++){
    float breadth=bridal?260:238-row*63,drop=(bridal?56:28)+row*13+side*6;
    using(var p=new Pen(WithA(row==0?109:64,gold),row==0?.74f:.53f)){
     PointF prev=PointF.Empty;
     for(int i=0;i<=70;i++){
      float a=i/70f;
      var pt=new PointF(-21+breadth*a,-6+drop*4*a*(1-a)-12*a);
      if(i>0)g.DrawLine(p,prev,pt);
      if(i%4==0||bridal&&i%2==0)Disc(g,WithA(140,gold),pt.X,pt.Y,i%8==0?1.28f:.76f);
      prev=pt;
     }
    }
   }
   for(int i=0;i<4;i++){
    float x=new[]{19,80,166,197}[i],y=new[]{77,51,60,36}[i]+(side==1?i*9:0);
    if(bridal)y+=26;
    Line(g,WithA(102,gold),.55f,x,0,x,y-6);
    Disc(g,WithA(160,gold),x,y-13,1);
    Glow(g,x,y,14,17,WithA(66,gold));
    using(var p=new Pen(WithA(175,gold),.81f)){
     if(hearts&&i%2==0){using(var h=HeartPath(x,y-2,10))g.DrawPath(p,h);}
     else{
      g.DrawPolygon(p,new[]{new PointF(x,y-9),new PointF(x+4.8f,y),new PointF(x,y+9),new PointF(x-4.8f,y)});
      DrawSparkleStar(g,x,y,3.8f,WithA(177,gold));
     }
    }
   }
   g.Restore(st);
  }
 }
 static GraphicsPath Lancet(float x,float y,float r){
  var p=new GraphicsPath();
  p.AddLine(x-r,277,x-r,y+r*1.45f);
  p.AddBezier(x-r,y+r*1.45f,x-r,y+r*.68f,x-r*.42f,y+r*.24f,x,y);
  p.AddBezier(x,y,x+r*.42f,y+r*.24f,x+r,y+r*.68f,x+r,y+r*1.45f);
  p.AddLine(x+r,y+r*1.45f,x+r,277);p.CloseFigure();return p;
 }
 static void Chapel(Graphics g){
  Sky(g,0x1e172d,0x3a2941,0x725056,0x422c41);
  Color gold=Rgb(0xffcf8f),rim=Rgb(0x171327);
  for(int i=-2;i<=2;i++){
   float x=320+132*i,y=12+Math.Abs(i)*18,r=55;
   using(var window=Lancet(x,y,r)){
    var gs=g.Save();g.SetClip(window,CombineMode.Intersect);
    using(var glass=new LinearGradientBrush(new PointF(0,0),new PointF(0,279),Rgb(0x482f60),Rgb(0xc08370)))g.FillPath(glass,window);
    Glow(g,x,125,80,150,WithA(122,gold));
    for(int j=-3;j<=3;j++)for(int n=0;n<11;n++){
     float px=x+18*j,py=y+32*n+(Math.Abs(j)%2)*16;
     var pts=new[]{new PointF(px,py-16),new PointF(px+18,py),new PointF(px,py+16),new PointF(px-18,py)};
     using(var b=new SolidBrush(WithA(35,(j+n)%2==0?Rgb(0xffc293):Rgb(0x6d7cdd))))g.FillPolygon(b,pts);
     using(var p=new Pen(WithA(109,rim),.95f))g.DrawPolygon(p,pts);
     DrawSparkleStar(g,px,py-16,2,WithA(149,gold));
    }
    g.Restore(gs);
    using(var p=new Pen(rim,8))g.DrawPath(p,window);
    using(var p=new Pen(WithA(190,gold),1.1f))g.DrawPath(p,window);
    using(var a=Lancet(x,y+7,r-5))using(var p=new Pen(WithA(98,gold),.75f))g.DrawPath(p,a);
   }
   float cy=y+72;
   for(int j=-1;j<=1;j++)Line(g,WithA(175,rim),2.4f,x+j*27,cy+17,x+j*27,280);
   Disc(g,WithA(194,rim),x,cy,34);Ring(g,gold,x,cy,33,.8f);
   for(int j=0;j<10;j++){
    var st=g.Save();g.TranslateTransform(x,cy);g.RotateTransform(j*36);
    using(var b=new SolidBrush(WithA(120,j%2==0?Rgb(0xff9caa):Rgb(0xa88de6))))g.FillEllipse(b,-5,6,10,23);
    using(var p=new Pen(WithA(171,gold),.74f))g.DrawEllipse(p,-5,6,10,23);
    g.Restore(st);
   }
   Disc(g,gold,x,cy,7);DrawSparkleStar(g,x,cy,10,Color.White);
  }
  Glow(g,320,149,194,194,WithA(164,rim));
  using(var shade=new LinearGradientBrush(new PointF(0,101),new PointF(0,281),WithA(0,rim),WithA(250,rim)))g.FillRectangle(shade,0,101,640,179);
  for(int i=0;i<5;i++){
   float y=244+i*8;
   Block(g,WithA(130,rim),0,y,640,8);
   Line(g,WithA(108,gold),.6f,0,y,640,y);
  }
  for(int j=0;j<2;j++)for(int i=0;i<7;i++){
   float x=20+21*i;if(j>0)x=640-x;
   float y=235-i%3*12-(float)Math.Cos(i*3.8)*9;
   Block(g,Rgb(0x714b54),x-3,y,6,252-y);Block(g,WithA(170,gold),x-3,y,1.6f,252-y);
   Glow(g,x,y-3,19,25,WithA(130,gold));Disc(g,Rgb(0xffdfa4),x,y-3,2.1f);
  }
  Garlands(g,gold,false,true);
 }
 static void PatchBay(Graphics g,Set k){
  bool red=k==Set.Alarm;Color line=lamps[(int)k];
  if(red)Sky(g,0x130b18,0x401227,0x461327,0x140f22);
  else Sky(g,0x0a0b1f,0x231842,0x302854,0x0e1224);
  for(int x=0;x<642;x+=16)Line(g,WithA(24,line),.42f,x,0,x,280);
  for(int y=0;y<282;y+=16)Line(g,WithA(23,line),.42f,0,y,640,y);
  for(int i=0;i<18;i++){
   float x=camCoords[i,0]+camCoords[i,2]*.29f,y=camCoords[i,1]+3,u=x+(i%2==0?27:-37);
   float rail=i<6?22:i<12?101:173;
   using(var p=new Pen(WithA(139,Rgb(0x070817)),3.6f))g.DrawBezier(p,x,y,x,y-27,u,y+5,u,rail);
   using(var p=new Pen(WithA(83,line),.7f))g.DrawBezier(p,x+1,y,x+1,y-27,u+1,y+5,u+1,rail);
   Disc(g,WithA(166,line),u,rail,1.5f);
  }
  foreach(int y in new[]{22,101,173,255}){
   Line(g,WithA(91,line),.62f,0,y,640,y);
   Line(g,WithA(50,line),.52f,0,y+4,640,y+4);
   for(int x=6;x<635;x+=32)for(int j=0;j<3;j++)Block(g,WithA(80,line),x+3*j,y-3,1,2);
  }
  Glow(g,320,145,172,145,WithA(154,Rgb(0x070817)));
 }
 // Phase is derived from playback time. No RNG per tick, cursor feedback or amplitude jumps.
 static void Atmosphere(Graphics g,Set k,double t,float weight){
  if(weight<=0)return;
  Color c=lamps[(int)k];
  if(k==Set.Rack||k==Set.Alarm){
   for(int j=0;j<4;j++){
    float y=new[]{22,101,173,255}[j];
    for(int i=0;i<3;i++){
     float x=(float)((t*(26+j*8)+i*231+j*73)%693)-25;
     if(j%2==1)x=640-x;
     Line(g,WithA((int)(weight*144),c),1,x,y,x+(j%2==1?11:-11),y);
     Disc(g,WithA((int)(weight*210),c),x,y,1.4f);
    }
   }
   return;
  }
  for(int i=0;i<33;i++){
   double ph=(i*.61803399+t*(.018+.003*(i%4)))%1;
   float x=(float)((i*197.3+48)%640+5*Math.Sin(t*.52+i*4));
   float y=(float)(263-241*ph);
   float lum=(float)(Math.Sin(ph*Math.PI)*(.67+.31*Math.Sin(t*1.25+i*12.5)));
   int alpha=(int)(186*weight*lum);
   if(i%4==0)DrawSparkleStar(g,x,y,2.2f+2*lum,WithA(alpha,c));
   else Disc(g,WithA(alpha,c),x,y,.45f+.65f*lum);
  }
  if(k!=Set.Chapel){
   double u=(t*.103+.24)%1;
   if(u<.28){
    float f=(float)(u/.28),x=484-236*f,y=28+78*f;
    float intensity=weight*(float)Math.Sin(Math.PI*f);
    for(int i=0;i<12;i++)Line(g,WithA((int)(intensity*(128-i*10)),c),.76f,x+4*i,y-i*1.32f,x+4*i+4,y-(i+1)*1.32f);
    DrawSparkleStar(g,x,y,3.5f,WithA((int)(215*intensity),c));
   }
  }
 }
 void DrawScenery(Graphics g,int w,int h,double t,int mode){
  int ht=Math.Max(1,h-CalcHudHeight(h));
  int index=0;
  while(index+1<changes.Length && changes[index+1]<=t)index++;
  Set k=mode==1?Set.Rack:mode==5?Set.Chapel:mode==6?Set.Scarlet:looks[index];
  float u=mode==0&&index>0?Sat((t-changes[index])/.64):1;
  if(mode==0&&!HeartSection(t)&&index>0&&
    (looks[index-1]==Set.Blush||looks[index-1]==Set.Scarlet))u=1;
  u=u*u*(3-2*u);
  Set old=u<1?looks[index-1]:k;
  var st=g.Save();g.SetClip(new Rectangle(0,0,w,ht),CombineMode.Intersect);
  g.DrawImageUnscaled(PlateFor(old,w,ht),0,0);
  if(u>0 && u<1){
   using(var ia=new ImageAttributes()){
    var mat=new ColorMatrix();mat.Matrix33=u;ia.SetColorMatrix(mat);
    g.DrawImage(PlateFor(k,w,ht),new Rectangle(0,0,w,ht),0,0,w,ht,GraphicsUnit.Pixel,ia);
   }
  }
  g.ScaleTransform(w/640f,ht/280f);
  if(u<1)Atmosphere(g,old,t,1-u);
  Atmosphere(g,k,t,u);
  g.Restore(st);
 }
}
