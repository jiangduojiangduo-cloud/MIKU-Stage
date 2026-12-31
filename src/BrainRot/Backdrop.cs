using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.IO;
using System.Reflection;
class Backdrop:IDisposable{
 public Bitmap Surface;
 Bitmap[] rooms=new Bitmap[8];
 public struct Key{public byte room,prev,blend;public short pan,zoom;}
 public Key[] keys; public byte[] lift;
 Key previous;bool valid;bool wasFull;
 Bitmap[] plates=new Bitmap[8];
 Bitmap Plate(int index,int w,int h){
  if(plates[index]!=null)return plates[index];
  var b=rooms[index];
  float zoom=Math.Max(w/(float)b.Width,h/(float)b.Height);
  int dw=(int)Math.Ceiling(b.Width*zoom),dh=(int)Math.Ceiling(b.Height*zoom);
  var dst=new Rectangle((w-dw)/2,(h-dh)/2,dw,dh);
  var scaled=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
  using(var g=Graphics.FromImage(scaled))
  using(var ia=new ImageAttributes()){
   g.CompositingMode=CompositingMode.SourceCopy;
   g.InterpolationMode=InterpolationMode.HighQualityBicubic;
   g.PixelOffsetMode=PixelOffsetMode.Half;
   ia.SetWrapMode(WrapMode.TileFlipXY);
   g.DrawImage(b,dst,0,0,b.Width,b.Height,GraphicsUnit.Pixel,ia);
  }
  return plates[index]=scaled;
 }
 public Backdrop(BinaryReader reader,int n){
  for(int i=0;i<8;i++)using(var stream=new MemoryStream(reader.ReadBytes(reader.ReadInt32())))using(var b=new Bitmap(stream))rooms[i]=new Bitmap(b);
  keys=new Key[n];for(int i=0;i<n;i++)keys[i]=new Key{room=reader.ReadByte(),prev=reader.ReadByte(),blend=reader.ReadByte(),pan=reader.ReadInt16(),zoom=reader.ReadInt16()};
 }
 public Rectangle Actor(int i,int w,int h){
  int px=(int)Math.Round(h*.586);
  return new Rectangle((w-px)/2,(int)Math.Round(h*.851)-px*606/512,px,px*624/512);
 }
 public bool Same(int i,int j,int w,int h){
  return (lift==null||lift[i]==lift[j])&&keys[i].room==keys[j].room&&(keys[i].blend==255||keys[i].prev==keys[j].prev)&&keys[i].blend==keys[j].blend&&Actor(i,w,h)==Actor(j,w,h);
 }
 public void SetStage(Size size,int i,bool full){
  Key k=keys[i];int w=size.Width,h=size.Height;
  if(Surface==null||Surface.Size!=size){DisposeSurface();Surface=new Bitmap(w,h,PixelFormat.Format32bppPArgb);}
  if(valid&&full==wasFull&&k.room==previous.room&&k.prev==previous.prev&&k.blend==previous.blend)return;
  for(int j=0;j<8;j++)if(plates[j]!=null&&j!=k.room&&j!=k.prev){plates[j].Dispose();plates[j]=null;}
  using(var g=Graphics.FromImage(Surface)){
   g.Clear(Color.Transparent);
   if(!full)using(var path=new GraphicsPath()){
    int d=34;path.AddArc(0,0,d,d,180,90);path.AddArc(w-d,0,d,d,270,90);path.AddArc(w-d,h-d,d,d,0,90);path.AddArc(0,h-d,d,d,90,90);path.CloseFigure();g.SetClip(path);
   }
   g.DrawImageUnscaled(Plate(k.blend<255?k.prev:k.room,w,h),0,0);
   if(k.blend>0&&k.blend<255)using(var ia=new ImageAttributes()){
    ia.SetColorMatrix(new ColorMatrix{Matrix33=k.blend/255f});
    g.DrawImage(Plate(k.room,w,h),new Rectangle(0,0,w,h),0,0,w,h,GraphicsUnit.Pixel,ia);
   }
  }
  valid=true;previous=k;wasFull=full;
 }
 public void Shadow(Graphics g,int i,int w,int h){
  var a=Actor(i,w,h);
  g.SmoothingMode=SmoothingMode.AntiAlias;
  float altitude=lift==null?0:Math.Min(1f,lift[i]/155f);
  for(int j=1;j<=10;j++){
   float half=h*(.052f+.012f*j)*(1-altitude*.30f);
   using(var b=new SolidBrush(Color.FromArgb(12-(int)(altitude*7),0,0,12)))g.FillEllipse(b,a.X+a.Width*.5f-half,h*.849f-half*.15f,half*2,half*.30f);
  }
 }
 public void DisposeSurface(){if(Surface!=null){Surface.Dispose();Surface=null;}for(int i=0;i<8;i++)if(plates[i]!=null){plates[i].Dispose();plates[i]=null;}valid=false;}
 public void Dispose(){DisposeSurface();foreach(var b in rooms)b.Dispose();}
}
