using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.IO;
using System.Runtime.InteropServices;
partial class Pet{
 const int Duet=49;
 readonly Shrine ritual=new Shrine();
 int act,duetStyle;
 long duetMs,duetEpoch;
 bool holdDuo;
 readonly ToolStripMenuItem desktopDuo=new ToolStripMenuItem("优先用桌面壁纸层演出"){Checked=true,CheckOnClick=true};
 readonly bool[] hits=new bool[160];
 readonly ToolStripMenuItem autoDuo=new ToolStripMenuItem("跟随播放器切换双人演出和雨夜"){Checked=true,CheckOnClick=true};
 void DuetMenu(){
  var root=new ToolStripMenuItem("初音 × 重音 · T氏整曲与雨夜");
  root.Font=new Font(menu.Font,FontStyle.Bold);
  AddScore(root);
  root.DropDownItems.Add("两段连播 · 17.5 秒",null,delegate{EnterDuo(0,false,0);});

  root.DropDownItems.Add("雑踏、僕らの街 · 雨夜",null,delegate{EnterDuo(2,false,0);});
  var shots=new ToolStripMenuItem("选段预览");
  int[] points={1500,3220,4510,8200,11120,14600};
  string[] names={"交叉手势","双人合掌","螺旋眼与钟摆","第二次分屏","重音抱臂","切歌变装"};
  for(int i=0;i<points.Length;i++){
   int p=points[i];shots.DropDownItems.Add(names[i],null,delegate{EnterDuo(0,false,p);});
  }
  root.DropDownItems.Add(shots);
  root.DropDownItems.Add("角色回中",null,delegate{ritual.Dx=ritual.Dy=0;last=-1;Render();});
  root.DropDownItems.Add(desktopDuo);root.DropDownItems.Add(autoDuo);
  desktopDuo.Click+=delegate{
   if(clip!=Duet)return;
   duetStyle=DuoMode();if(duetStyle!=3)wallpaperWin.DetachAndRestoreWallpaper();last=-1;Render();
  };
  autoDuo.Click+=delegate{
   if(autoDuo.Checked){song.Enabled=true;listen.Checked=true;ignoreSong=false;}
   else if(clip==Duet&&active)EndShow(false);
  };
  root.DropDownItems.Add("结束并恢复桌宠",null,delegate{if(clip==Duet)EndShow(true);});
  menu.Items.Insert(1,root);
 }
 int DuoMode(){return desktopDuo.Checked&&style==1?3:style;}
 void EnterDuo(int which,bool auto,int ms){
  if(!IsShowClip(clip)&&!IsOverlayMode(clip)){savedClip=clip;savedFrame=Math.Max(0,last);wasPaused=paused;wasLoop=loop;}
  if(clip!=Duet){
   ResetPlacement();StopSample();soundFx.StopLoop();ClearTunnelSnapshot();
   wallpaperWin.DetachAndRestoreWallpaper();stage.DisposeSurface();
   if(!testing&&desktopIcons.Enabled)desktopIcons.Restore();
   ritual.Dx=ritual.Dy=0;
  }
  ritual.Load();ritual.Touch=-10000;
  act=which;duetStyle=DuoMode();holdDuo=false;clip=Duet;
  paused=false;pause.Text="暂停";loop=!auto&&which==2;repeat.Checked=loop;
  active=auto;manual=!auto;lastSignal=lastSync=now;ignoreSong=false;audioDress=false;
  duetMs=Math.Max(0,ms);start=now-duetMs;
  duetEpoch=song.Catalog>=0?song.Catalog-duetMs:-1;last=-1;land=-1000;
  Render();
 }
 void FollowDuo(int id){
  if(id==4){FollowT();return;}
  lastSignal=now;if(ignoreSong&&(!active&&lastDuoId==id))return;
  lastDuoId=id;
  bool exact=song.Age<850&&song.MatchSong==id;
  int pos=exact?song.MatchPosition+song.Age:0;
  if(clip!=Duet||!active||act!=id-3)EnterDuo(id-3,true,pos);
  if(holdDuo){holdDuo=false;start=now-duetMs;last=-1;}
  if(exact){
   if(Math.Abs((now-start)-pos)>130){start=now-pos;last=-1;}
   duetEpoch=song.Catalog>=0?song.Catalog-pos:-1;
  }else if(song.Title&&song.Catalog>=0&&now-lastSync>=380){
   if(duetEpoch==-1)duetEpoch=song.Catalog-(now-start);
   long t=song.Catalog-duetEpoch;
   if(t<0){duetEpoch=song.Catalog;t=0;}
   if(Math.Abs(t-(now-start))>860){start=now-t;last=-1;}
   lastSync=now;
  }
  audioDress=!song.Title&&exact;
 }
 int lastDuoId=-1;
 Rectangle DuetBox(){
  if(duetStyle==0)return new Rectangle(anchor.X-side/2,anchor.Y-side*390/320,side,side*390/320);
  if(testing)return new Rectangle(-7500,-7500,640,360);
  if(duetStyle==3||duetStyle==2)return Screen.FromPoint(anchor).WorkingArea;
  return ShowBounds();
 }
 float initialDx,initialDy;
 void DuoDown(MouseEventArgs e){
  down=Cursor.Position;drag=false;held=true;Capture=true;
  var r=DuetBox();
  dragStageWin=duetStyle==1&&(e.Y<r.Height*.14||e.Y>r.Height*.84||e.X<r.Width*.1||e.X>r.Width*.9);
  initialDx=ritual.Dx;initialDy=ritual.Dy;origin=duetStyle==0?anchor:r.Location;
 }
 void DuoMove(Point p){
  int x=p.X-down.X,y=p.Y-down.Y;
  if(Math.Abs(x)+Math.Abs(y)>4)drag=true;
  if(!drag)return;
  var r=DuetBox();
  if(duetStyle==0)anchor=new Point(origin.X+x,origin.Y+y);
  else if(dragStageWin)stageWinPos=new Point(origin.X+x,origin.Y+y);
  else{
   float limit=Math.Max(0,.5f*r.Width/r.Height-.18f);
   ritual.Dx=BoundShift(initialDx+x/(float)r.Height,-limit,limit);
   ritual.Dy=BoundShift(initialDy+y/(float)r.Height,-.28f,.16f);
  }
  last=-1;Render();
 }
 void DuoUp(){
  if(!drag)ritual.Touch=SceneAt(duetMs);
  if(duetStyle==0&&!testing)Clamp();
  held=drag=dragStageWin=false;Capture=false;last=-1;Render();
 }
 long SceneAt(long pos){
  if(act==2)return Shrine.Cut+pos;
  if(act==1)return loop&&!active?pos%Shrine.Duration:Math.Min(pos,Shrine.Duration-1);
  return pos%Shrine.End;
 }
 void RenderDuo(){
  if(!paused&&!holdDuo)duetMs=Math.Max(0,now-start);
  if(act==1&&duetMs>=Shrine.Duration&&(active||!loop)){finishedT=active;EndShow(active);return;}
  if(!active&&!loop&&duetMs>=(act==0?Shrine.End:act==1?Shrine.Duration:Shrine.End-Shrine.Cut)){EndShow(true);return;}
  int f=(int)(duetMs*30/1000);
  if(last==f&&!typingInline&&now>=dissolveUntil)return;
  long ms=SceneAt(duetMs);
  last=f;var r=DuetBox();
  var a=song.Analyzer;
  ritual.Signal=a.HasSignal;
  ritual.Hit=a.BeatPulse;
  if(ritual.Signal){
   a.CopyScope(ritual.wave,hits);
   ritual.Level=(float)((60+a.LevelL)/60);ritual.Peak=(float)((60+a.LevelR)/60);
   song.ReadSpectrum(ritual.bands);
  }
  bool wall=duetStyle==3&&!testing;
  if(wall){
   if(!wallpaperWin.IsAttached)wallpaperWin.AttachToDesktopWallpaper(r);
   wall=wallpaperWin.IsAttached;
   if(wall){
    if(now-lastWallKeepMs>1200){wallpaperWin.KeepBehindIcons();lastWallKeepMs=now;}
    wallpaperWin.RenderFrame(delegate(Graphics g,int w,int h){if(act==1)ritual.Full(g,w,h,ms,true,false);else ritual.Back(g,w,h,ms);});
   }
  }
  Rectangle layer=r;
  if(wall&&act!=1&&Shrine.Pair(ms)<0){
   if(ms>=Shrine.Cut||ms<850){
    int cx=(int)(r.Width*.5+ritual.Dx*r.Height),rr=(int)(r.Height*.23);
    layer=Rectangle.Intersect(r,new Rectangle(r.X+cx-rr,r.Y,rr*2,r.Height));
   }else{
    int half=(int)(r.Height*Math.Max(.72,Math.Abs(ritual.Dx)+.24));
    layer=Rectangle.Intersect(r,new Rectangle(r.X+r.Width/2-half,r.Y,half*2,r.Height));
   }
  }
  using(var bmp=new Bitmap(layer.Width,layer.Height,PixelFormat.Format32bppPArgb)){
   using(var g=Graphics.FromImage(bmp)){
    g.TranslateTransform(r.X-layer.X,r.Y-layer.Y);
    if(act==1)ritual.Full(g,r.Width,r.Height,ms,!wall&&duetStyle!=0,true,duetStyle==0);
    else{
     if(!wall&&duetStyle!=0)ritual.Back(g,r.Width,r.Height,ms);
     ritual.Front(g,r.Width,r.Height,ms,duetStyle==0);
    }
    DrawInlineTypingOverlay(g,layer.X-r.X+layer.Width*.8f,r.Height*.18f);
   }
   BlitLayered(bmp,layer.Location);
  }
 }
 void TestDuo(){
  if(Song.DetectSong("T氏の話を信じるな (feat. 初音ミク & 重音テト)")!=4||Song.DetectSong("雑踏、僕らの街")!=5||Song.DetectSong("照耀劇場，我們的城市")!=5||Song.DetectSong("テト")!=-1)throw new Exception("duet tag");
  style=1;Play(0);manual=ignoreSong=active=paused=false;song.Reset();song.Title=true;song.TitleSong=4;song.Catalog=61600;
  SyncMusic();if(clip!=Duet||act!=1||!active||Math.Abs(duetMs-61600)>500)throw new Exception("auto start");
  lastSync=-10000;song.Catalog+=5100;SyncMusic();Render();if(Math.Abs(duetMs-66700)>550)throw new Exception("position");
  song.Title=false;song.PausedStage=4;SyncMusic();if(!holdDuo)throw new Exception("hold");
  song.PausedStage=-1;song.Title=true;SyncMusic();if(holdDuo)throw new Exception("resume");
  down=Point.Empty;initialDx=initialDy=0;held=true;DuoMove(new Point(55,-16));DuoUp();
  float dx=ritual.Dx;song.TitleSong=5;SyncMusic();if(act!=2||dx<.1||dx!=ritual.Dx)throw new Exception("drag switch");
  song.Reset();lastSignal=-3000;SyncMusic();if(active||clip!=0)throw new Exception("restore");
  EnterDuo(0,false,0);foreach(int i in new[]{35,1450,2330,3560,5500,8970,10666,13444,14700,15465,15601,17111}){
   paused=true;duetMs=i;last=-1;Render();
  }
  paused=false;start=now-17600;Render();if(clip==Duet)throw new Exception("finish");
  using(var bmp=new Bitmap(256,312))using(var g=Graphics.FromImage(bmp)){
   foreach(int i in new[]{40,320,1800,4720,12300,14900,15500,16200}){
    g.Clear(Color.Transparent);ritual.Front(g,256,312,i,true);
    int count=0;for(int y=0;y<312;y+=4)for(int x=0;x<256;x+=4)if(bmp.GetPixel(x,y).A>180)count++;
    if(count<645||bmp.GetPixel(0,0).A!=0)throw new Exception("alpha "+i);
   }
  }
  using(var layer=new Bitmap(768,432,PixelFormat.Format32bppPArgb))using(var g=Graphics.FromImage(layer)){
   ritual.Dx=ritual.Dy=0;
   ritual.Front(g,768,432,1800);
   if(layer.GetPixel(198,239).A<160||layer.GetPixel(702,350).A<160||layer.GetPixel(384,419).A>0)throw new Exception("pair crop");
   g.Clear(Color.Transparent);ritual.Front(g,768,432,5130);
   if(layer.GetPixel(378,331).A<150||layer.GetPixel(401,331).A<150||layer.GetPixel(418,210).A<150)throw new Exception("hand or feet missing");
  }
  Console.WriteLine("Duet: player, seek, pause, drag, rain switch, restoration, transparency and cue tests passed.");
 }
 void DuetVideo(){
  const int w=1536,h=864;
  using(var bmp=new Bitmap(w,h,PixelFormat.Format32bppPArgb))
  using(var dst=Console.OpenStandardOutput())
  using(var meters=new BinaryReader(Console.OpenStandardInput())){
   var raw=new byte[w*h*4];ritual.Signal=true;
   for(int j=0;j<525;j++){
    long ms=j*1000L/30;
    ritual.Level=meters.ReadSingle();ritual.Peak=meters.ReadSingle();
    for(int k=0;k<32;k++)ritual.bands[k]=meters.ReadSingle();
    for(int k=0;k<160;k++)ritual.wave[k]=meters.ReadSingle();
    using(var g=Graphics.FromImage(bmp)){
     if(act==1)ritual.Full(g,w,h,ms,true,false);else ritual.Back(g,w,h,ms);ritual.Front(g,w,h,ms);
    }
    var bits=bmp.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
    Marshal.Copy(bits.Scan0,raw,0,raw.Length);bmp.UnlockBits(bits);
    dst.Write(raw,0,raw.Length);
   }
  }
 }
}
