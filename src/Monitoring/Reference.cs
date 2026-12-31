using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
partial class MonitoringStage {
 // Only isolated moving elements are stored. User controls, desktop and cameras are live.
 public bool ShowPanel=true;
 public bool HasRecordedPanel {get{return Array.Exists(frames, f=>f.screen!=null);}}
 class CueFrame {
  public int pose; public float x,y,height,rms; public RectangleF panel;
  public byte[] face,screen;
 }
 class Texture:IDisposable {
  byte[] current;MemoryStream stream;Bitmap bmp;
  public Bitmap Get(byte[] key){
   if(current!=key){
    Dispose();current=key;
    if(key!=null){stream=new MemoryStream(key,false);bmp=new Bitmap(stream);}
   }
   return bmp;
  }
  public void Dispose(){if(bmp!=null)bmp.Dispose(); if(stream!=null)stream.Dispose();bmp=null;current=null;stream=null;}
 }
 Texture disc=new Texture(),panelImage=new Texture();
 CueFrame[] frames=ReadCues();
 static byte[] Part(BinaryReader r){int n=r.ReadInt32();return n>0?r.ReadBytes(n):null;}
 static CueFrame[] ReadCues(){
  using(var f=new BinaryReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("focus"))){
   var v=new CueFrame[f.ReadInt32()];
   for(int i=0;i<v.Length;i++){
    f.ReadInt32();
    var q=v[i]=new CueFrame();q.pose=f.ReadInt32();
    q.x=f.ReadInt32()/3f;q.y=f.ReadInt32()/3f;q.height=f.ReadInt32()/3f;
    q.panel=new RectangleF(f.ReadInt32(),f.ReadInt32(),f.ReadInt32(),f.ReadInt32());
    if(q.pose==23){
     q.height=488/3.9f;q.x=314f;q.y=216f;
     if(i>2400){
      float[] xs={434,433,424,426,419,418},ys={248,249,250,246,246,246};
      int key=Math.Max(0,Math.Min(5,i-2492));
      q.x=xs[key];q.y=ys[key];q.height=124;
     }
    }
    q.rms=f.ReadInt32()/10000f;q.face=Part(f);q.screen=Part(f);
    if(q.screen==null && i>0 && q.panel==v[i-1].panel)q.screen=v[i-1].screen;
   }
   return v;
  }
 }
 int Index(double t){return Math.Max(0,Math.Min(frames.Length-1,(int)(15*t+.5)));}
 public static bool HeartSection(double t){
  return t>=99.49&&t<113.86||t>=146.47&&t<159.27||t>=168.32&&t<169.2;
 }
 CueFrame At(double t){
  int k=Index(t);
  // Nearest frame rounding may put an embedded heart close-up on the wrong
  // side of a cut. Do not reuse its face or picture-in-picture texture.
  if(frames[k].pose==34&&!HeartSection(t)){
   int step=t<99.49||t>=131.9&&t<146.47||t>=159.27&&t<168.32?-1:1;
   while(k>0&&k+1<frames.Length&&frames[k].pose==34)k+=step;
  }
  return frames[k];
 }
 static float Fit(int w,int h){return Math.Min(w/640f,h/360f);}
 static float Sat(double d){return (float)Math.Max(0,Math.Min(1,d));}
 ForegroundPlan LivePlan(int w,int h,double t){
  CueFrame q=At(t);
  float a=Fit(w,h),x=w*.5f+(q.x-320)*a,y=h*.5f+(q.y-180)*a;
  int j=(int)Math.Floor(t*15);
  // Only the final montage supplies screen coordinates. Keep the kneel planted.
  if(Index(t)<FirstFinaleCue){
   x=w*.5f+ManualShift.X;y=h*.5f+ManualShift.Y;
   if(q.pose==23)y+=(187f-q.height)*.5f*a;
  }
  if(q.pose==23){
   if(t>150&&j>=2492&&j<2497){
    float u=Sat(t*15-j);var l=frames[j];var n=frames[j+1];
    x=w*.5f+(l.x+(n.x-l.x)*u-320)*a;y=h*.5f+(l.y+(n.y-l.y)*u-180)*a;
   }
   y+=1.7f*a*Dip(KneelTime(t));
  }
  int r=(int)Math.Ceiling(Math.Max(147*a,165));
  bool all=q.pose==-2||q.pose==-3;
  var rect=all?new Rectangle(0,0,w,h):Rectangle.Intersect(new Rectangle(0,0,w,h),new Rectangle((int)x-r,(int)y-r-58,2*r,2*r+58));
  return new ForegroundPlan{CenterX=x,CenterY=y,TargetH=q.height*a,BottomY=y+q.height*a/2,IsPeephole=q.pose>=27&&q.pose<=35,FullScreen=all,TightBounds=rect};
 }
 void Panel(Graphics g,int w,int h,double t,bool hasMainEye){
  var q=At(t);
  if(!ShowPanel||q.screen==null)return;
  var b=panelImage.Get(q.screen);float a=Fit(w,h);
  var box=new RectangleF(w*.5f+(q.panel.X-320)*a,h*.5f+(q.panel.Y-180)*a,q.panel.Width*a,q.panel.Height*a);
  if(hasMainEye && EyeCentre.X>w*.5f){
   float extent=(t>=146.47 && t<169.2?81:t>=99.49 && t<113.86?69:36)*a;
   extent*=FitEye(EyeCentre.Y,w,h,extent);
   float upper=Math.Max(6*a,EyeCentre.Y-1.15f*extent-9*a-box.Height);
   float lower=Math.Min(h-CalcHudHeight(h)-box.Height-5*a,EyeCentre.Y+.90f*extent+8*a);
   float move=Sat((EyeCentre.X-w*.5f)/(90*a));
   float flip=Sat((EyeCentre.Y-h*.32f)/(h*.16f));
   float dock=Math.Max(box.Y,lower)*(1-flip)+Math.Min(box.Y,upper)*flip;
   box.Y+=(dock-box.Y)*move;
  }
  using(var shadow=new SolidBrush(Color.FromArgb(140,1,3,9)))g.FillRectangle(shadow,box.X-2*a,box.Y-3*a,box.Width+4*a,box.Height+6*a);
  g.DrawImage(b,box);
  using(var edge=new Pen(Color.FromArgb(100,117,190,194),a*.6f))g.DrawRectangle(edge,box.X,box.Y,box.Width,box.Height);
 }
 static RectangleF Rescale(RectangleF r,float x,float y){return new RectangleF(x*r.X,y*r.Y,x*r.Width,y*r.Height);}
 bool onTrack;
 void LiveHud(Graphics g,int w,int h,double t,AudioAnalyzer audio,Color accent){
  var state=g.Save();float x=w/1280f,y=h/720f;
  g.ScaleTransform(x,y);
  DrawViewfinderChrome(g,1280,720,t,Color.FromArgb(190,201,210),t>=1.52);
  onTrack=true;
  try{DrawMikuWorldHudThemed(g,1280,720,t,audio,1f,accent,false);}
  finally{onTrack=false;g.Restore(state);}
  BtnBpmDown=Rescale(BtnBpmDown,x,y);BtnBpmUp=Rescale(BtnBpmUp,x,y);BtnCmd=Rescale(BtnCmd,x,y);BtnExitShow=Rescale(BtnExitShow,x,y);
  MasterFaderTrackRect=Rescale(MasterFaderTrackRect,x,y);MasterFaderKnobY*=y;
  ScopeBoxRect=Rescale(ScopeBoxRect,x,y);TempoBoxRect=Rescale(TempoBoxRect,x,y);
 }
 static readonly int[,] camCoords={
  {15,50,102,62},{152,43,79,49},{220,66,73,44},{304,69,78,48},{414,57,66,40},{514,68,83,48},
  {67,120,69,43},{159,111,71,42},{228,116,72,43},{319,113,102,55},{409,138,69,38},{497,119,68,40},
  {37,191,91,56},{136,187,75,47},{217,186,94,58},{320,184,90,53},{409,189,89,57},{510,185,80,51}};
 void LiveWall(Graphics g,int w,int h,double t,PointF mouse,float pulse){
  bool red=t>=159;int beat=BeatIndex(t);
  for(int i=0;i<18;i++){
   CamBox q=cams[i];q.x=camCoords[i,0]/640f;q.y=camCoords[i,1]/360f;q.w=camCoords[i,2]/640f;q.h=camCoords[i,3]/360f;
   float fade=red?.57f+.27f*(float)Math.Cos(i*3.5+t*5):.9f;
   DrawCamMonitor(g,q,w,h,mouse,t,fade,pulse,beat,false);
  }
  if(red||t>46)DrawTargetReticle(g,mouse,w,h,pulse*.5f);
 }
 void GiantEye(Graphics g,int w,int h,double t,PointF target,PointF mouse,float pulse){
  bool red=t>145;
  float a=Fit(w,h);
  var eye=PositionEye(w,h,BodyCentre(w,h,t),(red?121:101)*a,(red?81:69)*a);
  float x=eye.X,y=eye.Y;
  DrawFloatingHearts(g,w,(int)(h*.78),t,red?22:17,red?.43f:.68f);
  if(red){
   using(var pen=new Pen(Color.FromArgb(134,220,40,97),a*.74f)){
    for(int i=0;i<84;i++){
     double theta=i*Math.PI/42;float dx=(float)Math.Cos(theta)*a,dy=(float)Math.Sin(theta)*a;
     g.DrawLine(pen,x+dx*150,y+dy*150,x+dx*(i%7==0?164:154),y+dy*(i%7==0?164:154));
    }
    g.DrawEllipse(pen,x-165*a,y-165*a,330*a,330*a);
   }
   for(int i=0;i<7;i++){
    double theta=t*.49+i*2.8;
    float sx=x+(float)Math.Cos(theta)*193*a,sy=y+(float)Math.Sin(theta)*134*a;
    PointF direction=MouseLook(mouse,sx,sy,45*a);
    SmallEye(g,sx,sy,16*a,11*a,direction,0,.94f,true);
   }
  }
  float blink=Math.Max(BlinkEnvelope(t,red?153:106.8,.14),red?BlinkEnvelope(t,157.53,.22):0);
  Panel(g,w,h,t,true);
  float size=a*FitEye(y,w,h,a*(red?81:69));
  Eyelids(g,x,y,size*(red?121:101),size*(red?81:69),LookAt(target,x,y,a),blink,red,true);
 }
 void StageBack(Graphics g,int w,int h,double t,PointF mouse,float pulse){
  float a=Fit(w,h);
  bool mainEye=false;
  PointF target=ActorFocus(w,h,t);
  if(t>=41.24&&t<70.16||t>=159.27&&t<168.32)LiveWall(g,w,h,t,mouse,pulse);
  else if(HeartSection(t)){mainEye=true;GiantEye(g,w,h,t,target,mouse,pulse);}
  else if(t>=113.86&&t<131.9){
   if(t<130.65)DrawGoldenRays(g,w,.78f*h,t,pulse);
   DrawPetals(g,w,.78f*h,t,36);
  }else if(t>=1.6&&t<41.24||t>=84.68&&t<99.49||t>=169.2&&t<172.2){
   mainEye=true;
   float open=Sat((t-4.9)/2.2)*.39f+Sat((t-33.3)*.47)*.57f;
   if(t>=84)open=.43f;
   float blink=Math.Max(1-open,Math.Max(BlinkEnvelope(t,12,.5),BlinkEnvelope(t,29.2,.3)));
   var eye=PositionEye(w,h,BodyCentre(w,h,t),114*a,36*a);
   float x=eye.X,y=eye.Y;
   if(t>=22&&t<41.24||t>85&&t<99)foreach(int i in new[]{1,5,6,12})DrawCamMonitor(g,cams[i],w,h,mouse,t,.66f,pulse,BeatIndex(t),false);
   Panel(g,w,h,t,true);
   Eyelids(g,x,y,(59+open*55)*a,36*a,LookAt(target,x,y,a),blink,false,false);

  }
  foreach(double strike in new[]{41.25,55.67,99.49,146.47,168.32}){
   if(t<strike||t>=strike+.34)continue;
   int opacity=(int)((1-Sat((t-strike)/.34))*95);
   using(var b=new SolidBrush(Color.FromArgb(opacity,t>168?Color.White:Color.FromArgb(195,36,93))))g.FillRectangle(b,0,0,w,h*.78f);
  }
  if(!mainEye)Panel(g,w,h,t,false);
 }
 void Lens(Graphics g,ForegroundPlan p,CueFrame f,double t,float pulse){
  float x=p.CenterX,y=p.CenterY,r=p.TargetH*.5f,a=r/66f;
  bool heart=f.pose==34;
  Bitmap b=disc.Get(f.face);
  if(b==null)b=GetSprite(f.pose);
  using(var path=new GraphicsPath()){
   path.AddEllipse(x-r,y-r,2*r,2*r);var state=g.Save();
   g.SetClip(path,CombineMode.Intersect);g.DrawImage(b,x-r,y-r,2*r,2*r);g.Restore(state);
   using(var pen=new Pen(Color.FromArgb(246,32,24,38),4*a))g.DrawPath(pen,path);
   using(var pen=new Pen(Color.FromArgb(165,189,171,189),.8f*a))g.DrawEllipse(pen,x-r-a,y-r-a,2*(r+a),2*(r+a));
  }
  if(heart){
   var colors=new[]{Color.FromArgb(238,74,229,247),Color.FromArgb(238,255,105,184),Color.FromArgb(245,255,219,94),Color.FromArgb(204,250,107,44)};
   for(int j=0;j<4;j++){
    var pts=new PointF[64];
    for(int i=0;i<64;i++){
     double u=i*Math.PI/32;
     float q=a*(70+j*1.9f+(float)(Math.Cos(4*u+2*t+j)*4+Math.Sin(3*u-4*t+j)*3)+pulse*1.6f);
     pts[i]=new PointF(x+q*(float)Math.Cos(u),y+q*(float)Math.Sin(u));
    }
    using(var pen=new Pen(colors[j],a*(j==3?1:1.9f)))g.DrawClosedCurve(pen,pts);
   }
   for(int j=0;j<6;j++){
    double u=t*(1.6+j*.09)+j*2.4;float xx=x+78*a*(float)Math.Cos(u),yy=y+78*a*(float)Math.Sin(u);
    using(var brush=new SolidBrush(colors[j%4]))g.FillEllipse(brush,xx-3*a,yy-3*a,6*a,6*a);
    if(j<2)using(var brush=new SolidBrush(Color.White))for(int l=-1;l<=1;l++)g.FillEllipse(brush,xx+a*(l*6-6),yy+a*(Math.Abs(l)*4-8),12*a,12*a);
   }
  }else if(f.pose==27)DrawSparkleStar(g,x-.68f*r,y-.51f*r,a*(5+4*pulse),Color.LightYellow);
  CharacterHitbox=new RectangleF(x-r,y-r,r*2,r*2);
 }

}
