using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
sealed partial class Shrine{
 // Cache distance in half-pixel units for the two possible centers.
 // Animation only changes the palette. No frames or screens are recorded.
 class Radial:IDisposable{
  Bitmap image;
  int[] palette;
  ushort[] dist;
  int cols,rows;
  float w;
  public void Dispose(){if(image!=null)image.Dispose();image=null;}
  void Prepare(float width,int pixels,int height){
   if(image!=null&&width==w&&cols==pixels&&rows==height)return;
   Dispose();w=width;cols=pixels;rows=height;
   image=new Bitmap(cols,rows,PixelFormat.Format32bppPArgb);dist=new ushort[cols*rows];
   int max=0;
   for(int j=0;j<rows;j++){
    double dy=(j+.5)*745/rows-397;
    for(int i=0;i<cols;i++){
     double dx=(i+.5)*w/cols-w*.5;int n=(int)Math.Round(2*Math.Sqrt(dx*dx+dy*dy));
     dist[i+cols*j]=(ushort)n;if(n>max)max=n;
    }
   }
   palette=new int[max+1];
  }
  public unsafe void Paint(Graphics g,float x,float width,int hue,double time){
   float scale;using(var m=g.Transform)scale=m.Elements[0];Prepare(width,(int)Math.Ceiling(width*scale),(int)Math.Ceiling(745*scale));
   Color inner=C(hue==2?0xffffff:hue==3?0x25a0c8:hue==4?0xc21438:0x161720);
   Color outer=C(hue==2?0xd8d8dc:hue==3?0x0d445c:hue==4?0x4e0514:0x080910);
   Color tint=hue==2?C(0x535565):Color.White;
   float period=hue==0?190:hue==2?138:112;
   float start=(float)((time*111)%period)+3,rad=Math.Max(640,w*.75f);
   for(int i=0;i<palette.Length;i++){
    float r=i*.5f,u=Sat((r/rad-.05f)/.95f);
    float d=Math.Abs((r-start+1.5f*period)%period-.5f*period);
    float a=(hue==0?.035f:hue==2?.10f:.13f)*Sat(r/175)*Sat((rad-r)/250);
    float e=a*(.3f*Sat((9-d)*.6f)+Sat((hue==2?2.5f:5)-d));
    int red=(int)Lerp(Lerp(inner.R,outer.R,u),tint.R,e);
    int green=(int)Lerp(Lerp(inner.G,outer.G,u),tint.G,e);
    int blue=(int)Lerp(Lerp(inner.B,outer.B,u),tint.B,e);
    palette[i]=unchecked((int)0xff000000)|(red<<16)|(green<<8)|blue;
   }
   var pixels=image.LockBits(new Rectangle(0,0,cols,rows),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
   try{
    fixed(int* table=palette)fixed(ushort* src=dist){
     for(int y=0;y<rows;y++){
      int* dst=(int*)((byte*)pixels.Scan0+y*pixels.Stride);ushort* row=src+cols*y;
      for(int n=0;n<cols;n++)dst[n]=table[row[n]];
     }
    }
   }finally{image.UnlockBits(pixels);}
   var s=g.Save();
   g.CompositingMode=CompositingMode.SourceCopy;
   g.ResetTransform();g.SmoothingMode=SmoothingMode.None;g.PixelOffsetMode=PixelOffsetMode.Default;g.DrawImageUnscaled(image,(int)(x*scale),0);
   g.Restore(s);
  }
 }
 readonly Radial single=new Radial(),halfPane=new Radial();
 public bool Realtime=true;
 void Wash(Graphics g,float x,float w,float center,int hue,double time,bool split=false){
  if(!Realtime){Rings(g,x,w,center,hue,time);return;}
  (split?halfPane:single).Paint(g,x,w,hue,time);
 }
}
