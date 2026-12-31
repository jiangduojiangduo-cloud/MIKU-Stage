using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
partial class Pet{
 void TestDress(){
  if(Song.DetectSong("Miku")!=2||Song.DetectSong("Anamanaguchi - Miku (feat. Hatsune Miku)")!=2||
    Song.DetectSong("Miku - Anamanaguchi / 初音ミク")!=2||Song.DetectSong("恭喜发财（J-Dillon remix）")!=3||
    Song.DetectSong("恭喜發財")!=3||Song.DetectSong("World is Mine - Hatsune Miku")!=-1||
    Song.DetectSong("Hatsune Miku")!=-1||Song.DetectSong("MikuMikuDance")!=-1||
    Song.DetectSong("Monitoring ft. Hatsune Miku")!=1)throw new Exception("Dress titles");
  if(ThawDay(new DateTime(2026,12,28))!=new DateTime(2027,2,5))throw new Exception("Thaw day");
  LoadCostumes();
  for(int k=Teal;k<=Ice;k++)using(var pic=new Bitmap(256,312,PixelFormat.Format32bppPArgb)){
   for(int j=0;j<=44;j++){
    PaintDress(pic,k,j*34,640,1,j*34,520,true);
    int total=0;
    for(int y=0;y<312;y+=5)for(int x=0;x<256;x+=5)if(pic.GetPixel(x,y).A>140)total++;
    if(total<550||total>2300||pic.GetPixel(0,0).A!=0||pic.GetPixel(255,311).A!=0)throw new Exception("Outfit alpha "+total);
   }
  }
  Play(0);ignoreSong=manual=active=paused=false;song.MatchTime=-1;song.Title=true;song.TitleSong=2;
  Point point=anchor; SyncMusic();
  if(!active||clip!=Teal||lookLead!=640)throw new Exception("Miku detection");
  song.TitleSong=3;SyncMusic();
  if(clip!=Ice||previousLook!=Teal||lookLead!=0||anchor!=point)throw new Exception("Song switch");
  song.Title=false;song.TitleSong=-1;lastSignal=-10000;SyncMusic();
  if(active||clip!=0||anchor!=point)throw new Exception("Outfit restoration");
  song.MatchTime=Environment.TickCount;song.MatchSong=2;SyncMusic();
  if(clip!=Teal||!audioDress)throw new Exception("Fingerprint route");
  song.Reset();EndShow(false);
  dressAuto.Checked=false;song.Title=true;song.TitleSong=3;SyncMusic();
  if(clip==Ice)throw new Exception("Dress disable");
  dressAuto.Checked=true;song.Reset();BeginDress(Teal,false);BeginDress(Ice,false);EndShow(false);
  if(clip!=0)throw new Exception("Manual dressing");
  Console.WriteLine("Music outfits: metadata, detection, switch, restore, calendar, transparency and 90 frames passed.");
 }
 static int MatchExcerpt(){
  using(var f=new BinaryReader(Console.OpenStandardInput())){
   var matcher=new Matcher();
   try{while(true){matcher.Add(f.ReadSingle(),48000);if(matcher.Position>=0){Console.WriteLine("Match "+matcher.SongIndex+" "+matcher.Score);return matcher.SongIndex;}}}
   catch(EndOfStreamException){return 9;}
  }
 }
 void DressMovie(){
  LoadCostumes();
  int w=720,h=900;
  using(var output=new Bitmap(w,h,PixelFormat.Format32bppPArgb))
  using(var actor=new Bitmap(640,780,PixelFormat.Format32bppPArgb))
  using(var stage=new Bitmap(w,h))
  using(var sink=Console.OpenStandardOutput()){
   using(var g=Graphics.FromImage(stage))
   using(var gradient=new LinearGradientBrush(new Point(0,0),new Point(0,h),Color.FromArgb(7,11,22),Color.FromArgb(16,25,40)))
   using(var halo=new LinearGradientBrush(new Point(0,700),new Point(0,822),Color.FromArgb(0,30,105,117),Color.FromArgb(75,40,154,172)))
   using(var pen=new Pen(Color.FromArgb(162,97,237,231),2)){
    g.FillRectangle(gradient,0,0,w,h);g.FillRectangle(halo,0,700,w,122);g.DrawLine(pen,0,822,w,822);
   }
   var raw=new byte[w*h*4];
   for(int n=0;n<402;n++){
    bool ice=n>=153;
    long ms=(n-(ice?153:0))*1000L/30;
    PaintDress(actor,ice?Ice:Teal,ms,ice?0:640,ice?TealIndex(4180,520):1,Math.Max(0,ms-(ice?280:920)),520,true);
    using(var g=Graphics.FromImage(output)){
     g.DrawImageUnscaled(stage,0,0);
     g.DrawImageUnscaled(actor,40,55);
    }
    var data=output.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
    Marshal.Copy(data.Scan0,raw,0,raw.Length);output.UnlockBits(data);
    sink.Write(raw,0,raw.Length);
   }
  }
 }
}
