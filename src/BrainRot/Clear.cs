using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Runtime.InteropServices;
partial class Pet {
 void PaintBrain(Bitmap output,int k,int frame,bool onStage,bool full){
  var size=output.Size;
  var target=onStage?stage.Actor(frame,size.Width,size.Height):new Rectangle(Point.Empty,size);
  long prior; int amount=Echo(k,frame,out prior);
  Bitmap ghost=amount==0?null:Art(prior,target.Size);
  var actor=Art(offsets[k][frame],target.Size);
  using(var g=Graphics.FromImage(output)){
   g.CompositingMode=CompositingMode.SourceCopy;
   if(onStage){
    stage.SetStage(size,frame,full);
    g.DrawImageUnscaled(stage.Surface,0,0);
    g.CompositingMode=CompositingMode.SourceOver;
    stage.Shadow(g,frame,size.Width,size.Height);
   }
   if(ghost!=null){
    if(!onStage)g.Clear(Color.Transparent);
    g.CompositingMode=CompositingMode.SourceOver;
    DrawEcho(g,ghost,actor,target,amount);
   }
   else g.DrawImageUnscaled(actor,target.Location);
   if(!testing || warming)Warm(k,frame,target.Size);
  }
 }
 void DrawBrain(int k,int frame,Rectangle bounds,bool onStage){
  using(var output=new Bitmap(bounds.Width,bounds.Height,PixelFormat.Format32bppPArgb)){
   PaintBrain(output,k,frame,onStage,style>=2);
   BlitLayered(output,k!=10 && now-land<600 ? Location:bounds.Location);
  }
 }
 bool warming;
 void StageFrames(string dest,bool all){
  warming=all;
  int width=2560,height=all?1440:1600;
  using(var output=new Bitmap(width,height,PixelFormat.Format32bppPArgb)){
   string[] pick=all?null:File.ReadAllLines(Path.Combine(dest,"shots.txt"));
   if(!all){
    foreach(string s in pick){
     int t=int.Parse(s);
     PaintBrain(output,10,t,true,true);
     output.Save(Path.Combine(dest,"new"+t+".png"),ImageFormat.Png);
    }
    using(var small=new Bitmap(1075,604,PixelFormat.Format32bppPArgb)){
     foreach(string s in pick){
      int t=int.Parse(s);
      PaintBrain(small,10,t,true,false);
      small.Save(Path.Combine(dest,"small"+t+".png"),ImageFormat.Png);
     }
    }
    using(var pet=new Bitmap(256,312,PixelFormat.Format32bppPArgb)){
     PaintBrain(pet,10,56,false,false);
     pet.Save(Path.Combine(dest,"pet.png"),ImageFormat.Png);
    }
    return;
   }
   var rect=new Rectangle(0,0,width,height);
   var bytes=new byte[width*height*4];
   using(var sink=Console.OpenStandardOutput()){
    for(int i=0;i<expanded.Length;i++){
     if(i==0||expanded[i]!=expanded[i-1]||EchoActive(10,i)||EchoActive(10,i-1)||!stage.Same(i,i-1,width,height)){
      PaintBrain(output,10,i,true,true);
      var bits=output.LockBits(rect,ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
      try{Marshal.Copy(bits.Scan0,bytes,0,bytes.Length);}finally{output.UnlockBits(bits);}
     }
     sink.Write(bytes,0,bytes.Length);
    }
   }
  }
 }
}
