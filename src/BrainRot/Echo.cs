using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using System.Threading.Tasks;
partial class Pet {
 int strength=1;
 byte[] swings;
 int stride;
 Dictionary<long,int> slot=new Dictionary<long,int>();
 void LoadEcho(long[] ids){
  using(var r=new BinaryReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("timing"))){
   stride=r.ReadInt32();if(stride!=ids.Length)throw new InvalidDataException("动作数不匹配");
   for(int j=0;j<stride;j++){
    int n=r.ReadInt32();ids[j]=ids[n];slot[ids[j]]=n;
   }
   swings=r.ReadBytes(stride*stride);
   if(swings.Length!=stride*stride)throw new EndOfStreamException();
  }
 }
 void AddEchoMenu(){
  var root=new ToolStripMenuItem("脑蚀 · 动作残影");
  string[] labels={"关闭","自然 · 快动作留影","加强 · 更长留影"};
  for(int i=0;i<labels.Length;i++){
   int n=i;
   var entry=new ToolStripMenuItem(labels[i]){Checked=strength==n};
   entry.Click+=delegate{
    strength=n;
    for(int q=0;q<labels.Length;q++)((ToolStripMenuItem)root.DropDownItems[q]).Checked=q==strength;
    if(clip>=6 && clip<=11+pieces.Length && last>=0 && last<offsets[clip].Length)DrawFrame(clip,last);
   };
   root.DropDownItems.Add(entry);
  }
  menu.Items.Insert(15,root);
 }
 static readonly int[][] fades={new int[0],new int[]{100,40,10},new int[]{148,78,30,9}};
 int Echo(int k,int frame,out long prior){
  prior=0;
  if(strength==0)return 0;
  var row=offsets[k];var opacity=fades[strength];
  bool upcoming=frame+1<row.Length && row[frame]!=row[frame+1] && (k!=10 || stage.keys[frame].room==stage.keys[frame+1].room);
  // Drop the faintest outgoing exposure when a second pose follows close behind.
  for(int age=0;age<opacity.Length&&frame>age;age++){
   int i=frame-age;
   if(k==10 && stage.keys[i-1].room!=stage.keys[i].room)break;
   if(row[i-1]==row[i])continue;
   int v=swings[slot[row[i-1]]*stride+slot[row[frame]]];
   if(v<29)continue;
   if(age>=2&&upcoming)break;
   prior=row[i-1];
   int amount=(opacity[age]*v+127)/255;
   if(i>1 && row[i-2]!=row[i-1])amount=amount*3/4;
   return amount;
  }
  if(strength==2 && upcoming && frame>0 && row[frame]==row[frame-1]){
   int v=swings[slot[row[frame]]*stride+slot[row[frame+1]]];
   if(v>=84){
    prior=row[frame+1];return -(v*42/255);
   }
  }
  return 0;
 }
 bool EchoActive(int k,int frame){long prior;return Echo(k,frame,out prior)!=0;}
 // Composite a transient cel behind the clean ink. Suppress eyes on the
 // ghost. Never mix through opaque foreground pixels.
 static unsafe void DrawEcho(Graphics g,Bitmap cel,Bitmap actor,Rectangle target,int amount){

  int opacity=Math.Abs(amount),w=actor.Width,h=actor.Height;
  var area=new Rectangle(0,0,w,h);var format=PixelFormat.Format32bppPArgb;
  using(var mix=new Bitmap(w,h,format)){
   var front=actor.LockBits(area,ImageLockMode.ReadOnly,format);
   var back=cel.LockBits(area,ImageLockMode.ReadOnly,format);
   var dst=mix.LockBits(area,ImageLockMode.WriteOnly,format);
   try{
    for(int y=0;y<h;y++){
     byte* a=(byte*)front.Scan0+y*front.Stride;
     byte* b=(byte*)back.Scan0+y*back.Stride;
     byte* d=(byte*)dst.Scan0+y*dst.Stride;
     int body=Math.Max(0,Math.Min(256,(y*256/h-80)*6));
     int outside=opacity*(105+151*body/256)/255;

     for(int x=0;x<w;x++,a+=4,b+=4,d+=4){
      int aa=a[3],ba=b[3];
      if(aa==255||ba==0){*(uint*)d=*(uint*)a;continue;}
      int fade=outside;
      if(y*100<h*40 && x*100>w*31 && x*100<w*69){
       int side=Math.Min(256,Math.Abs(x*512/w-256)*3);
       fade=fade*(40+side*215/256)/255;
      }
      int contribution=(fade*(255-aa)+127)/255;


      int alpha=aa+(ba*contribution+127)/255;
      d[3]=(byte)alpha;
      for(int c=0;c<3;c++){
       int v=a[c]+(b[c]*contribution+127)/255;
       d[c]=(byte)(v>alpha?alpha:v);
      }
     }
    }
   }finally{actor.UnlockBits(front);cel.UnlockBits(back);mix.UnlockBits(dst);}
   g.DrawImageUnscaled(mix,target.Location);
  }
 }

}
