using System;
using System.IO;
using System.Reflection;
using System.Drawing;
using System.Globalization;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
partial class Pet {
 const int Teal=46,Ice=47;
 static bool IsDress(int k){return k==Teal||k==Ice;}
 Bitmap[] costumes;
 int previousLook=-1,lookLead,lookSource;
 long lookPulse,lookHit=-5000;
 bool audioDress;

 ToolStripMenuItem dressAuto=new ToolStripMenuItem("跟随音乐自动变装"){Checked=true,CheckOnClick=true};
 ToolStripMenuItem iceBadge=new ToolStripMenuItem("显示除夕解冻倒计时"){Checked=true,CheckOnClick=true};
 void AddDressMenu(){
  var root=new ToolStripMenuItem("音乐变装 · Miku / 恭喜发财");
  var mint=new ToolStripMenuItem("Miku · 亮青色歌姬",null,delegate {BeginDress(Teal,false);});
  var snow=new ToolStripMenuItem("恭喜发财 · 冰封唐装",null,delegate {BeginDress(Ice,false);});
  var back=new ToolStripMenuItem("恢复原造型",null,delegate {if(IsDress(clip))EndShow(true);});
  root.DropDownItems.Add(mint);root.DropDownItems.Add(snow);root.DropDownItems.Add(back);
  root.DropDownItems.Add(new ToolStripSeparator());root.DropDownItems.Add(dressAuto);root.DropDownItems.Add(iceBadge);
  root.DropDownOpening+=delegate{mint.Checked=clip==Teal;snow.Checked=clip==Ice;back.Enabled=IsDress(clip);};
  dressAuto.Click+=delegate {
   if(dressAuto.Checked){if(!song.Enabled){song.Enabled=true;listen.Checked=true;song.Reset();}ignoreSong=false;}
   else if(IsDress(clip)&&active)EndShow(false);
  };
  iceBadge.Click+=delegate {if(clip==Ice){last=-1;Render();}};
  menu.Items.Insert(1,root);
 }
 void LoadCostumes(){
  if(costumes!=null)return;
  using(var r=new BinaryReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("costumes"))){
   costumes=new Bitmap[r.ReadInt32()];
   if(costumes.Length!=13)throw new InvalidDataException("Costume count");
   for(int i=0;i<costumes.Length;i++){
    using(var stream=new MemoryStream(r.ReadBytes(r.ReadInt32())))
    using(var image=new Bitmap(stream)){
     var c=costumes[i]=new Bitmap(image.Width,image.Height,PixelFormat.Format32bppPArgb);
     using(var g=Graphics.FromImage(c)){
      g.CompositingMode=CompositingMode.SourceCopy;
      g.DrawImage(image,new Rectangle(0,0,c.Width,c.Height),0,0,c.Width,c.Height,GraphicsUnit.Pixel);
     }
    }
   }
  }
 }
 void BeginDress(int k,bool auto){
  LoadCostumes();
  int from=IsDress(clip)?clip:-1;
  if(!IsShowClip(clip)&&!IsOverlayMode(clip)){savedClip=clip;savedFrame=Math.Max(last,0);wasPaused=paused;wasLoop=loop;}
  if(!IsDress(clip)){
   ResetPlacement();StopSample();soundFx.StopLoop();ClearTunnelSnapshot();
   wallpaperWin.DetachAndRestoreWallpaper();
   if(!testing&&desktopIcons.Enabled)desktopIcons.Restore();
   stage.DisposeSurface();
  }
  active=auto;manual=!auto;ignoreSong=false;audioDress=false;lastSignal=now;
  previousLook=from;lookLead=from<0?(auto&&song.CloudLive?95:640):0;lookSource=from==Ice?12:from==Teal?TealIndex(now-start-lookLead-280,520):1;
  clip=k;start=now;last=-1;lookPulse=start+lookLead+280;lookHit=-5000;
  paused=false;pause.Text="暂停";rest=0;loop=false;repeat.Checked=false;land=-1000;
  pokeBubble="";pokeUntil=0;idleSpecialUntil=0;pending=-1;confirm=0;
  Render();
 }
 static int TealIndex(long elapsed,int period){
  int[] cells={2,2,2,2,3,4,5,6,7,8,9,10,11,10,9,7,6,5,4,3};
  int idx=(int)((Math.Max(0,elapsed)%period)*cells.Length/period);
  return cells[idx];
 }
 static DateTime ThawDay(DateTime today){
  var c=new ChineseLunisolarCalendar();
  for(int year=today.Year;year<=today.Year+1;year++){
   if(year>2100||year<1901)break;
   var day=c.ToDateTime(year,1,1,0,0,0,0).AddDays(-1);
   if(day>=today.Date)return day;
  }
  return today.Date;
 }
 static GraphicsPath Plaque(float w,float h,float d){
  var p=new GraphicsPath();float l=-w/2,t=-h/2,r=w/2-d,b=h/2-d;
  p.AddArc(l,t,d,d,180,90);p.AddArc(r,t,d,d,270,90);p.AddArc(r,b,d,d,0,90);p.AddArc(l,b,d,d,90,90);p.CloseFigure();return p;
 }
 static void DrawBadge(Graphics g,DateTime today){
  var s=g.Save();g.TranslateTransform(422,607);g.RotateTransform(-6);
  var day=ThawDay(today);int count=(int)(day-today.Date).TotalDays;
  var gold=Color.FromArgb(255,214,127);
  using(var path=Plaque(209,121,25))using(var rim=Plaque(197,109,18))
  using(var shine=new LinearGradientBrush(new Point(0,-62),new Point(0,62),Color.FromArgb(212,50,34),Color.FromArgb(127,8,17)))
  using(var edge=new Pen(gold,3.2f))using(var inner=new Pen(Color.FromArgb(225,240,163,79),1.7f))
  using(var brush=new SolidBrush(gold))using(var cream=new SolidBrush(Color.FromArgb(255,240,206)))
  using(var font=new Font("Microsoft YaHei UI",20,FontStyle.Bold,GraphicsUnit.Pixel))
  using(var small=new Font("Microsoft YaHei UI",16,FontStyle.Bold,GraphicsUnit.Pixel))
  using(var big=new Font("Microsoft YaHei UI",count>99?43:49,FontStyle.Bold,GraphicsUnit.Pixel))
  using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
   g.FillPath(shine,path);g.DrawPath(edge,path);g.DrawPath(inner,rim);
   g.FillEllipse(brush,-91,-45,5,5);g.FillEllipse(brush,86,-45,5,5);
   g.DrawString(count==0?"新春快乐":"距解冻还有",font,cream,0,-37,fmt);
   g.DrawString(count==0?"解冻啦":count+" 天",big,brush,0,0,fmt);
   g.DrawString(day.ToString("MM.dd")+" 除夕",small,cream,0,39,fmt);
  }
  g.Restore(s);
 }
 static void Outfit(Graphics g,Bitmap b,int id,int w,int h,double pulse){
  double scale=(w*1.125)/(id==12?635.0:id==0?652.0:id==1?683.0:674.0);
  double foot=h-w*.028,mid=w*.5;
  double ox=id==12?238:id==0?265:269,oy=id==12?703:id==0?696:id==1?704:701;
  if(id==12)foot-=pulse*scale*4;
  g.DrawImage(b,new RectangleF((float)(mid-ox*scale),(float)(foot-oy*scale),(float)(b.Width*scale),(float)(b.Height*scale)),new RectangleF(0,0,b.Width,b.Height),GraphicsUnit.Pixel);
 }
 // The reveal is clipped to the alpha of each cel. No beam outside the silhouette.
 static unsafe void Ribbon(Bitmap image,double line){
  int w=image.Width,h=image.Height;
  var d=image.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadWrite,PixelFormat.Format32bppPArgb);
  try{
   for(int y=0;y<h;y++){
    double u=(y-line)/h;
    if(u<-.037||u>.06)continue;
    double edge=Math.Max(0,1-Math.Abs(u)/.006);
    double glow=u<0?0.35*(1+u/.037):.76-.31*u/.06;
    double weight=Math.Max(edge,glow);
    double r=67+173*edge,green=246+9*edge,b=218+37*edge;
    byte* a=(byte*)d.Scan0+y*d.Stride;
    for(int x=0;x<w;x++,a+=4){
     if(a[3]==0)continue;
     double t=weight*a[3]/255;
     a[0]=(byte)(a[0]*(1-weight)+b*t+.5);a[1]=(byte)(a[1]*(1-weight)+green*t+.5);a[2]=(byte)(a[2]*(1-weight)+r*t+.5);
    }
   }
  }finally{image.UnlockBits(d);}
 }
 void PaintDress(Bitmap output,int k,long ms,int lead,int source,long beat,int period,bool badge){
  LoadCostumes();
  int w=output.Width,h=output.Height;
  long dt=ms-lead;
  double t=Math.Min(1,Math.Max(0,dt/280.0));
  double line=h*(1.035-1.09*t);
  int cut=Math.Max(0,Math.Min(h,(int)Math.Round(line)));
  int next=k==Ice?12:TealIndex(beat,period);
  using(var g=Graphics.FromImage(output)){
   g.Clear(Color.Transparent);g.PixelOffsetMode=PixelOffsetMode.Half;
   g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.SmoothingMode=SmoothingMode.AntiAlias;
   if(cut>0){
    int before=lead>0?(ms<lead*.57?0:1):source;
    g.SetClip(new Rectangle(0,0,w,cut));
    Outfit(g,costumes[before],before,w,h,0);
    g.ResetClip();
   }
   if(cut<h){
    g.SetClip(new Rectangle(0,cut,w,h-cut));
    Outfit(g,costumes[next],next,w,h,.5-.5*Math.Cos(beat*2*Math.PI/period));
    g.ResetClip();
   }
  }
  if(t>0&&t<1)Ribbon(output,line);
  if(k==Ice&&badge&&dt>55)using(var g=Graphics.FromImage(output)){
   g.SmoothingMode=SmoothingMode.AntiAlias;
   g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
   float s=w/600f;g.ScaleTransform(s,s);g.TranslateTransform(42,40);
   DrawBadge(g,DateTime.Today);
  }
 }
 void RenderDress(long ms,int frame){
  if(last==frame&&!typingInline&&now>=dissolveUntil)return;
  last=frame;
  long current=start+ms;
  var analyzer=song.Analyzer;
  int period=analyzer.HasSignal&&analyzer.DetectedBpm>60?Math.Max(310,Math.Min(820,(int)(60000/analyzer.DetectedBpm))):520;
  if(current>=lookPulse&&analyzer.HasSignal&&analyzer.BeatPulse>.72&&current-lookHit>period*.68){
   lookHit=current;lookPulse=current-(long)(period*.58);
  }
  int h=side*390/320;
  using(var bmp=new Bitmap(side,h,PixelFormat.Format32bppPArgb)){
   PaintDress(bmp,clip,ms,lookLead,lookSource,Math.Max(0,current-lookPulse),period,iceBadge.Checked&&!held);
   if(typingInline||now<dissolveUntil)using(var g=Graphics.FromImage(bmp))DrawInlineTypingOverlay(g,side*.9f,side*.15f);
   BlitLayered(bmp,new Point(anchor.X-side/2,anchor.Y-h));
  }
 }
}
