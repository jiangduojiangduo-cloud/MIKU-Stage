using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
partial class Pet{
 void MonitorMovie(bool proof,bool demo,bool gaze){
  const int w=1280,h=720;
  var rect=new Rectangle(0,0,w,h);
  var bytes=new byte[w*h*4];
  int[] ms={10700,37200,50800,94500,105100,120200,134800,150200,161500,38333,42000,53733,62133,62800,64800,69200,92667,97000,100866,101600,105400,107933,150000,153400,154933,156933,166333};
  using(var snap=new Bitmap(w,h,PixelFormat.Format32bppPArgb))
  using(var output=Console.OpenStandardOutput())
  using(var b=new Bitmap(w,h,PixelFormat.Format32bppPArgb)){
   using(var bg=Graphics.FromImage(snap))monStage.RenderBackground(bg,w,h,71600,new PointF(830,330),0,song.Analyzer,true);
   for(int i=0;i<(proof?ms.Length:gaze?480:demo?360:5306);i++){
    using(var g=Graphics.FromImage(b)){
     g.Clear(Color.Black);
     if(gaze)GazeDemoFrame(g,i,rect,snap); else if(demo)DemoFrame(g,i,rect,snap);
     else monStage.RenderComposite(g,w,h,proof?ms[i]:i*1000/30,new PointF(830,330),0,song.Analyzer,"",0f,snap);
    }
    if(proof){b.Save("work/scenery4911/q"+ms[i]+".png",ImageFormat.Png);continue;}
    var data=b.LockBits(rect,ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
    Marshal.Copy(data.Scan0,bytes,0,bytes.Length);b.UnlockBits(data);
    output.Write(bytes,0,bytes.Length);
   }
  }
 }
}
