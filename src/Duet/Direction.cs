using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
sealed partial class Shrine{
 readonly Color gold=C(0xffdb95),cool=C(0x68ebfb),warm=C(0xff667a),ink=C(0x130f23),ivory=C(0xfff9e6);
 readonly Font heading=new Font("Yu Gothic UI",72,FontStyle.Bold,GraphicsUnit.Pixel);
 readonly Font caption=new Font("Consolas",26,FontStyle.Bold,GraphicsUnit.Pixel);
 static void Dot(Graphics g,Color c,float x,float y,float r){
  if(r<.1f)return;using(var b=new SolidBrush(c))g.FillEllipse(b,x-r,y-r,2*r,2*r);
 }
 static void Star(Graphics g,float x,float y,float s,Color color){
  if(s<.3f)return;
  using(var brush=new SolidBrush(color))g.FillPolygon(brush,new[]{new PointF(x,y-s),new PointF(x+s*.17f,y-s*.16f),new PointF(x+s*.77f,y),new PointF(x+s*.17f,y+s*.16f),new PointF(x,y+s),new PointF(x-s*.17f,y+s*.16f),new PointF(x-s*.77f,y),new PointF(x-s*.17f,y-s*.16f)});
 }
 static float Lerp(float a,float b,float s){return a+(b-a)*s;}
 static void Center(Graphics g,string txt,Font f,float x,float y,Color c){
  using(var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap|StringFormatFlags.NoClip})
  using(var brush=new SolidBrush(c))g.DrawString(txt,f,brush,x,y,format);
 }
 void Wheel(Graphics g,float x,float y,float r,double a,Color c){
  Circle(g,A(c,.42),2,x,y,r);Circle(g,A(c,.6),1,x,y,r-12);
  Circle(g,A(c,.26),3,x,y,r*.81f);
  using(var p=new Pen(A(c,.65),2.2f)){
   for(int i=0;i<60;i++){
    double k=a+i*Math.PI/30;
    float tx=Cos(k),ty=Sin(k),q=i%5==0?37:19;
    g.DrawLine(p,x+(r-13)*tx,y+(r-13)*ty,x+(r-q)*tx,y+(r-q)*ty);
    if(i%10==0)Star(g,x+tx*r,y+ty*r,19,c);
    if(i%10==0)g.DrawLine(p,x+tx*r*.81f,y+ty*r*.81f,x+Cos(k+2.094)*r*.81f,y+Sin(k+2.094)*r*.81f);
   }
  }
 }
 void Gems(Graphics g,float w,double t,float beat,bool fall,bool front){
  int max=fall?92:43;
  for(int i=front?max-12:0;i<(front?max:max-12);i++){
   float x=R(i+77)*(w-30)+15+36*Sin(t*1.4+i),y=(float)((R(i+27)*841+t*(58+R(i)*116))%841)-42;
   if(!fall)y=741-y;
   if(front&&x>w*.09f&&x<w*.91f&&y>92&&y<570)continue;
   float r=3+R(i*7)*12;
   Color c=i%4==0?cool:i%4==1?warm:i%4==2?gold:ivory;
   if(!fall||i%3==0)Star(g,x,y,r*(.76f+.41f*Sin(t*3+i)+.37f*beat),A(c,.84));
   else Line(g,c,4+4*Math.Abs(Cos(t*3+i)),x,y,x+Cos(i+t*2)*r*1.5f,y+Sin(i+t*2)*r*1.5f);
  }
 }
 void Caption(Graphics g,float x,float y,float w,float opacity){
  if(opacity<=0)return;
  float s=Math.Min(1,w/1200);
  var v=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(s,s);
  Line(g,A(gold,.75*opacity),2,-391,-76,391,-76);
  Line(g,A(gold,.75*opacity),2,-391,91,391,91);
  Star(g,-390,0,20,A(gold,opacity));Star(g,390,0,20,A(gold,opacity));
  Center(g,"T氏の話を信じるな",heading,3,-19,A(ink,opacity));
  Center(g,"T氏の話を信じるな",heading,0,-23,A(ivory,opacity));
  Center(g,"PINOCCHIOP    /    MIKU   ×   TETO",caption,0,50,A(gold,opacity));
  g.Restore(v);
 }
 static bool Split(Cue c){return c.View==Shot.Cross||c.View==Shot.Prayer;}
 static bool Swing(Cue c){return (c.Beat>=88&&c.Beat<160)||(c.Beat>=268&&c.Beat<364)||c.Beat==28||c.Beat==52||c.Beat==72||c.Beat==208;}
 void Spectrum(Graphics g,float w,double t,float amp){
  for(int j=0;j<32;j++){
   float v=Signal?bands[j]:.51f+.46f*Sin(j*1.36+7*t)*Sin(j*4.4+t*13);
   float n=6+Math.Min(.085f*w,86)*(.85f*v+.23f*amp);
   Fill(g,j%2==0?C(0xc41940):C(0x28b6d8),w*.5f-(j%2==0?n:0),j*23.3f,n,21);
  }
 }
 void StageLight(Graphics g,float w,Cue c,long ms,float hit){
  double t=ms*.001;int hue=(int)c.Shade;
  if(hue==1){
   Wash(g,0,w/2,w*.25f,3,t,true);Wash(g,w/2,w*.5f,w*.75f,4,t,true);
   Spectrum(g,w,t,hit);
  }else if(c.Shade==Light.Night){
   using(var grad=new LinearGradientBrush(new PointF(0,0),new PointF(0,746),C(0x080d21),C(0x272153)))g.FillRectangle(grad,0,0,w,745);
  }else Wash(g,0,w,w*.5f,hue,t);
  var clip=g.Save();g.SetClip(new RectangleF(0,0,w,742),CombineMode.Intersect);
  float x=w*.5f;
  Color c1=hue==2?C(0xa47d4f):gold;
  if(c.Deco==Fx.Moon){
   float m=Ease((ms-AtBeat(248))/6500.0);
   if(c.Beat>360)m=Ease((ms-AtBeat(372))/2800.0);
   Dot(g,A(gold,.08),x,303,240);Dot(g,A(gold,.19),x,303,222);
   Dot(g,ivory,x,303,207);Dot(g,C(0x181631),x-355+710*m,303,201);
   Circle(g,A(gold,.74),1.8f,x,303,212);
   for(int j=0;j<18;j++)Line(g,A(gold,.25*(1-j/18.0)),2,x-140-j*4+Sin(j+t)*19,526+11*j,x+140+j*4+Sin(j+t)*19,526+11*j);
  }
  if(c.Deco==Fx.Dial||c.View==Shot.Seal||c.Deco==Fx.Orbit){
   float r=296+8*hit;
   if(c.View==Shot.Two||Split(c)){
    Wheel(g,w*.256f,379,r,t*.28,c1);Wheel(g,w*.744f,379,r,-t*.28,c1);
   }else Wheel(g,x,379,r+25,t*.34,c1);
  }
  if(c.Deco==Fx.Fault){
   for(int j=0;j<24;j++){
    int seed=(int)(t*9)+j*67;
    Fill(g,A(j%2==0?warm:cool,.32),w*R(seed)-190,733*R(seed+33),81+411*R(seed+76),1+11*R(seed+10));
   }
   for(int j=1;j<149;j++)Fill(g,A(ink,.17),0,5*j,w,1);
  }
  if(c.Deco==Fx.Coins||c.Deco==Fx.Orbit){
   for(int i=0;i<9;i++){
    double a=t*(c.Deco==Fx.Orbit?.95:.5)+i*2*Math.PI/9;
    float rx=x+Cos(a)*Math.Min(w*.43f,620),ry=370+Sin(a)*276;
    float size=56+Sin(a)*20+5*hit;
    var st=g.Save();g.TranslateTransform(rx,ry);g.RotateTransform(20*Sin(a*3));Draw(g,10,0,size/2,size);g.Restore(st);
   }
  }
  if(c.Shade==Light.Night||c.Deco==Fx.Glass||c.Deco==Fx.Fall||c.View==Shot.Opening)Gems(g,w,t,hit,c.Deco==Fx.Fall,false);
  if(c.View==Shot.Opening||c.View==Shot.Bow)Caption(g,x,301,w,c.View==Shot.Opening?Ease(t*3):Ease((ms-c.Ms)/460.0));
  g.Restore(clip);
  Dashboard(g,w,t,143);
  Line(g,A(ink,.7),5,0,743,w,743);Line(g,ms>=AtBeat(268)?gold:cool,3,0,743,w*ms/Duration,743);
 }
 void Ball(Graphics g,float w,long ms,int which,float strength){
  float len=Math.Min(740,w*.42f);
  float amp=which==0?46:24;
  var a=g.Save();
  if(which!=0){g.TranslateTransform(w*(.5f+which*.22f),0);g.ScaleTransform(.8f,.8f);g.TranslateTransform(-w/2,0);}
  double phase=(ms-AtBeat(96)+271)*Math.PI/Step;
  float angle=amp*(float)Math.Tanh(Sin(phase)*1.85)/.952f*(which<0?-1:1);
  Pendulum(g,w,strength,angle,len);g.Restore(a);
 }
 void Person(Graphics g,int id,float x,float foot,float height,float lean,float lift,double beat,float hit){
  // Pivot around the soles. The cel's horizontal and vertical scales are identical.
  int top=id==4?17:id==5?29:id==6?32:id==7?45:40;
  int baseY=id==4?517:id==5?531:id==6?531:id==7?779:866;
  float s=height/(baseY-top);
  var a=g.Save();g.TranslateTransform(x,foot-lift);g.RotateTransform(lean);
  Draw(g,id,0,(cs[id].Height-baseY)*s,cs[id].Height*s);
  if(id==8){
   float y=(482-baseY)*s;
   Dot(g,A(ivory,.24*hit),-3*s,y,62*s);
   Circle(g,A(gold,.55*(1-hit)),2,-3*s,y,(67+19*hit)*s);
   Star(g,-25*s,y-29*s,(14+10*hit)*s,ivory);
  }
  if(id==5){
   float px=(309-cs[id].Width*.5f)*s,py=(210-baseY)*s;
   for(int i=0;i<3;i++){double f=beat*.45+i*2.094;Star(g,px+(21+16*Cos(f))*s,py+(25*Sin(f))*s,(4+6*hit)*s,gold);}
  }
  g.Restore(a);
 }
 void Bubble(Graphics g,float x,float y,int id,float z){
  if(z<.05f)return;
  var q=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(z,z);g.RotateTransform(id==0?-9:9);
  Color c=id==0?cool:warm;
  Dot(g,ink,0,0,52);Dot(g,ivory,0,0,47);Circle(g,c,3,0,0,41);
  Center(g,id==0?"?":"!",big,0,0,ink);
  Dot(g,ivory,id==0?-29:29,64,8);Dot(g,ivory,id==0?-40:40,79,4);
  g.Restore(q);
 }
 readonly Bitmap[] closeCache=new Bitmap[4];
 void Portrait(Graphics g,int id,float x,float bottom,float h){
  if(!Realtime){Draw(g,id,x,bottom,h);return;}
  var b=cs[id];var image=closeCache[id];
  float scale,dx,dy;using(var m=g.Transform){var e=m.Elements;scale=e[0];dx=e[4];dy=e[5];}
  int height=Math.Max(1,(int)Math.Round(h*scale)),width=Math.Max(1,(int)Math.Round(h*scale*b.Width/b.Height));
  if(image==null||image.Width!=width||image.Height!=height){
   if(image!=null)image.Dispose();
   image=closeCache[id]=new Bitmap(width,height,PixelFormat.Format32bppPArgb);
   using(var painter=Graphics.FromImage(image)){
    painter.CompositingMode=CompositingMode.SourceCopy;painter.PixelOffsetMode=PixelOffsetMode.Half;
    painter.InterpolationMode=InterpolationMode.HighQualityBicubic;
    painter.DrawImage(b,new Rectangle(0,0,width,height),0,0,b.Width,b.Height,GraphicsUnit.Pixel);
   }
  }
  var saved=g.Save();g.ResetTransform();g.PixelOffsetMode=PixelOffsetMode.Default;
  g.DrawImageUnscaled(image,(int)Math.Round(x*scale+dx-width*.5f),(int)Math.Round(bottom*scale+dy)-height);g.Restore(saved);
 }
 void FreeScore(){
  foreach(var b in closeCache)if(b!=null)b.Dispose();
  heading.Dispose();caption.Dispose();single.Dispose();halfPane.Dispose();
 }

 void Players(Graphics g,float w,Cue c,long ms,double b,float hit,bool solo){
  double t=ms*.001,l=(ms-c.Ms)/Step;
  float enter=1-Ease(l*1.43),tap=ms<Touch?0:Sat(1-(ms-Touch)/580.0);
  float shift=solo?0:Dx*972;float offsetY=solo?0:Dy*972;
  float hop=16*Sin(tap*Math.PI);
  float mid=w/2;
  if(solo){
   int id=c.Right>0&&l%4>2?c.Right:c.Left;
   Person(g,id,mid,936,Math.Min(862,w*1.27f),1.3f*Sin(b*Math.PI/2),hop+5*hit,b,hit);return;
  }
  if(Swing(c)){
   float strength=Ease(l*2);
   if(c.Beat>=96&&c.Beat<128)strength=1;
   if(c.Beat>=300&&c.Beat<332){Ball(g,w,ms,-1,1);Ball(g,w,ms,1,1);}
   else Ball(g,w,ms,0,strength);
  }
  if(Split(c)){
   int id=c.View==Shot.Cross?0:2;
   float z=Math.Min(1,w/1660)*(Realtime?1f:1+.025f*enter+.004f*hit);
   float foot=976+3*Sin(b*Math.PI)+enter*18;
   float pan=Math.Max(-44,Math.Min(44,shift*.14f));
   Portrait(g,id,cs[id].Width*z/2+Math.Min(0,pan),foot,974*z);
   Portrait(g,id+1,w-(1728-(id==0?950:1038)-cs[id+1].Width/2)*z+pan,foot,974*z);
  }else{
   bool duo=c.Right>0;
   bool wide=c.View==Shot.Opening||c.View==Shot.Bow;
   float size=wide?435:c.View==Shot.Near?807:c.View==Shot.Seal?625:duo?529:500;
   float separation=duo?(wide?w*.343f:w*(c.Deco==Fx.Moon?.155f:.228f)):0;
   float frameMargin=.39f*size;
   if(wide)frameMargin=.31f*size;
   float space=Math.Max(0,mid-separation-frameMargin);
   float focus=mid+Math.Min(space,Math.Max(-space,shift));
   float floor=Math.Max(size+20,Math.Min(946,(c.View==Shot.Near?902:763)+offsetY));
   float rise=hop+3*hit+2*Sin(b*Math.PI);
   float pose=Sin(b*Math.PI*.5)*1.24f;
   if(c.View==Shot.Mirror){
    for(int j=0;j<6;j++){
     float x=(j+.5f)*w/6;
     Person(g,j%2==0?c.Left:c.Right,x,437+56*Sin(t+j*1.1),248,6*Sin(t+j),rise,b,hit);
    }
    separation=Math.Min(w*.146f,261);floor=819;
   }
   if(wide){pose*=.65f;rise+=9*enter;}
   for(int k=0;k<(duo?2:1);k++){
    int id=k==0?c.Left:c.Right;
    bool speaks=duo&&(l%4<2)==(k==0);
    float x=focus+(k==0?-separation:separation);
    float h=size+(speaks?8:0);
    float lean=pose*(k==0?1:-1);
    if(c.View==Shot.Bow)lean+=(k==0?1:-1)*7*Sin(Math.PI*Sat((l-.7)/3.7));
    float accent=speaks?8*(1-Ease(l%2)):0;
    Person(g,id,x,floor,h,lean,rise+accent,b,hit);
    if(c.Deco==Fx.Ask&&(!duo||speaks)){
     float dir=k==0?1:-1;
     Bubble(g,x+dir*h*.29f,Math.Max(93,floor-h+18)+7*Sin(t*4),k,.8f+.18f*hit);
    }
   }
  }
  if(c.Deco==Fx.Fall)Gems(g,w,t,hit,true,true);
  if(tap>0)Circle(g,A(ivory,tap),3,mid+shift,408+offsetY,30+(1-tap)*241);
 }
 public void Full(Graphics g,int w,int h,long ms,bool background,bool front,bool solo=false){
  Load();ms=Math.Max(0,Math.Min(Duration-1,ms));var st=Set(g,w,h);
  float width=972f*w/h;double beat=(ms-620)/Step;
  float hit=Math.Max(Hit,1-Ease((beat-Math.Floor(beat))*1.54));var c=Score[ShotAt(ms)];
  if(background)StageLight(g,width,c,ms,hit);
  if(Realtime&&h>=620)g.InterpolationMode=InterpolationMode.Bilinear;
  if(front)Players(g,width,c,ms,beat,hit,solo);
  g.Restore(st);
 }
}
