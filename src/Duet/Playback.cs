using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
partial class Pet{
 int tOffset;
 bool tAnchored,finishedT;
 readonly ToolStripMenuItem tStatus=new ToolStripMenuItem("等待播放器"){Enabled=false};
 static string Stamp(long ms){return String.Format("{0:00}:{1:00}",ms/60000,ms/1000%60);}
 void AddScore(ToolStripMenuItem root){
  root.DropDownItems.Add("T氏 · 从头演出  02:43",null,delegate{EnterDuo(1,false,0);});
  var jump=new ToolStripMenuItem("T氏 · 整曲选段");
  for(int i=0;i<Shrine.Sections.Length;i++){
   int ms=Shrine.AtBeat(Shrine.Sections[i]);
   jump.DropDownItems.Add(Stamp(ms)+"   "+Shrine.Titles[i],null,delegate{EnterDuo(1,false,ms);});
  }
  root.DropDownItems.Add(jump);
  root.DropDownItems.Add("跟随正在播放的 T氏",null,delegate{
   song.Enabled=listen.Checked=autoDuo.Checked=true;ignoreSong=finishedT=false;manual=false;
   if(song.Title&&song.TitleSong==4||song.Age<850&&song.MatchSong==4)FollowT();
   else {if(clip==Duet)EndShow(false);EnterDuo(1,false,0);manual=false;}
  });
  var shift=new ToolStripMenuItem("T氏 · 画面同步");
  shift.DropDownItems.Add("提前 0.10 秒",null,delegate{SetOffset(tOffset+100);});
  shift.DropDownItems.Add("延后 0.10 秒",null,delegate{SetOffset(tOffset-100);});
  shift.DropDownItems.Add("恢复默认",null,delegate{SetOffset(0);});
  root.DropDownItems.Add(shift);root.DropDownItems.Add(tStatus);
  root.DropDownOpening+=delegate{
   tStatus.Text=(clip==Duet&&act==1?Stamp(duetMs)+" "+Shrine.Titles[Shrine.Section(duetMs)]+(holdDuo||paused?" · 暂停":active?" · 联动":" · 预览"):"T氏 02:43")+"   "+(tOffset*.001).ToString("+0.00;-0.00;0.00")+" s";
  };
  root.DropDownItems.Add(new ToolStripSeparator());
 }
 void SetOffset(int value){
  int old=tOffset;tOffset=Math.Max(-10000,Math.Min(10000,value));
  if(clip==Duet&&act==1){
   duetMs=Math.Max(0,Math.Min(Shrine.Duration-1,duetMs+tOffset-old));start=now-duetMs;last=-1;Render();
  }
 }
 void FollowT(){
  lastSignal=now;
  bool named=song.Title&&song.TitleSong==4,position=named&&song.Catalog>=0;
  if(finishedT&&position&&song.Catalog<5000){ignoreSong=false;finishedT=false;}
  if(ignoreSong&&!active&&lastDuoId==4)return;
  lastDuoId=4;
  bool fp=song.MatchSong==4&&song.Age<850;
  // Only the excerpt has a fingerprint. A matching motif in a later chorus
  // must never rewind a valid player clock to the first chorus.
  int first=Shrine.AtBeat(96)-1367;
  int fallback=fp?first+song.MatchPosition+song.Age:(song.CloudLive?105:0);
  bool entering=clip!=Duet||act!=1||!active;
  if(entering){
   if(position&&song.Catalog>=Shrine.Duration)return;
   EnterDuo(1,true,Math.Max(0,(position?song.Catalog:fallback)+tOffset));
   tAnchored=position||fp;finishedT=false;
  }
  long clock=now;
  if(holdDuo){holdDuo=false;start=clock-duetMs;last=-1;lastSync=-5000;}
  if(position){
   long desired=Math.Max(0,song.Catalog+tOffset);
   long err=desired-(clock-start);
   if(clock-lastSync>=270){
    if(Math.Abs(err)>510){start=clock-desired;last=-1;}
    else if(Math.Abs(err)>60)start-=Math.Sign(err)*Math.Min(38,Math.Abs(err));
    lastSync=clock;
   }
   tAnchored=true;
  }else if(!tAnchored&&fp){
   if(clock-start<65000){start=clock-Math.Max(0,fallback+tOffset);last=-1;}
   tAnchored=true;
  }
  audioDress=!named;
 }
 void ScoreVideo(){
  const int w=1152,h=648;ritual.Realtime=false;
  using(var bmp=new Bitmap(w,h,PixelFormat.Format32bppPArgb))
  using(var dst=Console.OpenStandardOutput()){
   byte[] bytes=new byte[w*h*4];
   for(int j=0;j<Shrine.Duration*30/1000;j++){
    using(var g=Graphics.FromImage(bmp))ritual.Full(g,w,h,j*1000L/30,true,true);
    var b=bmp.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
    Marshal.Copy(b.Scan0,bytes,0,bytes.Length);bmp.UnlockBits(b);dst.Write(bytes,0,bytes.Length);
   }
  }
 }
 void TestScore(){
  if(Song.DetectSong("Don't Believe in T (feat. Hatsune Miku & Kasane Teto)")!=4)throw new Exception("English track");
  style=1;Play(2);manual=active=ignoreSong=paused=false;song.Reset();
  song.Title=true;song.TitleSong=4;song.Catalog=126500;SyncMusic();
  if(Math.Abs(duetMs-126500)>320||SceneAt(duetMs)!=duetMs)throw new Exception("absolute start");
  song.MatchSong=4;song.MatchPosition=4300;song.MatchTime=Environment.TickCount;
  lastSync=-9999;SyncMusic();Render();if(duetMs<126400)throw new Exception("fingerprint rewind");
  song.Title=false;song.PausedStage=4;SyncMusic();if(!holdDuo)throw new Exception("pause with stale fingerprint");
  song.PausedStage=-1;song.Title=true;song.Catalog=40500;SyncMusic();Render();
  if(holdDuo||Math.Abs(duetMs-40500)>380)throw new Exception("rewind while paused");
  song.Reset();lastSignal=-9999;SyncMusic();if(clip!=2)throw new Exception("restore after switch");
  song.MatchSong=4;song.MatchTime=Environment.TickCount;song.MatchPosition=2610;SyncMusic();
  if(duetMs<42000||duetMs>42500||!active)throw new Exception("excerpt anchor");
  song.Reset();EndShow(false);EnterDuo(1,false,0);
  if(loop||SceneAt(110000)!=110000||SceneAt(155000)!=155000)throw new Exception("full length");
  start=now-163200;Render();if(clip!=2||active)throw new Exception("manual end");
  using(var bmp=new Bitmap(384,216,PixelFormat.Format32bppPArgb))using(var g=Graphics.FromImage(bmp)){
   int prev=-1;
   for(int j=0;j<Shrine.CueCount;j++){
    int ms=Shrine.CueTime(j);
    if(ms<=prev||Shrine.ShotAt(ms)!=j)throw new Exception("bad cue "+j);
    prev=ms;
    g.Clear(Color.Transparent);ritual.Full(g,384,216,ms+70,false,true);
    int n=0;for(int y=0;y<216;y+=4)for(int x=0;x<384;x+=4)if(bmp.GetPixel(x,y).A>160)n++;
    if(n<90||bmp.GetPixel(383,0).A>0)throw new Exception("empty cel "+j);
    ritual.Full(g,384,216,ms+71,true,true);
    if(bmp.GetPixel(3,3).A<245)throw new Exception("missing stage "+j);
   }
  }
  Console.WriteLine("T full: "+Shrine.CueCount+" cues, 15 chapters, foreground, sync, pause, seek, anchor, outro passed.");
 }
}
