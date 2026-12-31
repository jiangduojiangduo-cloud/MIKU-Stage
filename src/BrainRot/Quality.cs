using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;
partial class Pet {
 unsafe void TestBrainQuality(){
  var frames=new HashSet<long>(expanded);
  var size=new Size(256,312);
  var rect=new Rectangle(Point.Empty,size);
  var fmt=PixelFormat.Format32bppPArgb;
  foreach(long pos in frames){
   Bitmap actor=Art(pos,size);
   var a=actor.LockBits(rect,ImageLockMode.ReadOnly,fmt);
   int solid=0,soft=0,right=0,bottom=0;
   try{
    for(int y=0;y<size.Height;y++){
     byte* p=(byte*)a.Scan0+y*a.Stride;
     for(int i=0;i<size.Width;i++,p+=4){
      if(p[0]>p[3]||p[1]>p[3]||p[2]>p[3])throw new Exception("Premultiplication");
      if(p[3]>128){if(i==size.Width-1)right++;if(y==size.Height-1)bottom++;}
      if(p[3]==255)solid++;
      else if(p[3]!=0)soft++;
     }
    }
   }finally{actor.UnlockBits(a);}
   if(right>50||bottom>40)throw new Exception("Clipped at "+slot[pos]+" right "+right+" bottom "+bottom); if(solid<1500||soft<100)throw new Exception("Coverage "+pos);
  }
  int samples=0;
  for(int i=1;i<expanded.Length;i++){
   long prev;
   int amount=Echo(10,i,out prev);
   if(amount<0||amount>100||amount>0&&stage.keys[i].room!=stage.keys[i-1].room)throw new Exception("Trail at cut "+i);
   if(amount<35||samples>=15)continue;
   var actor=Art(expanded[i],size);
   using(var output=new Bitmap(size.Width,size.Height,fmt)){
    PaintBrain(output,10,i,false,false);
    for(int y=1;y<size.Height;y+=4)for(int x=1;x<size.Width;x+=4){
     Color c=actor.GetPixel(x,y);
     if(c.A==255&&c.ToArgb()!=output.GetPixel(x,y).ToArgb())throw new Exception("Echo obscures ink");
    }
   }
   samples++;
  }
  if(samples==0)throw new Exception("No trails");
  Console.WriteLine("Brainrot: {0} unique cels, {1} timeline entries, {2} foreground checks",frames.Count,expanded.Length,samples);
 }
}
