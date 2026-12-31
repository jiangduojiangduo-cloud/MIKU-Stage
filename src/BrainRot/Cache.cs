using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using System.Threading.Tasks;
partial class Pet {
 // Futures are only accessed by the UI thread. Each worker opens an independent embedded resource stream.
 readonly Dictionary<long,Task<Bitmap>> art=new Dictionary<long,Task<Bitmap>>();
 readonly LinkedList<long> lru=new LinkedList<long>();
 Size cacheSize;
 int capacity;
 static void Retire(Task<Bitmap> future){
  if(future.Status==TaskStatus.RanToCompletion)future.Result.Dispose();
  else future.ContinueWith(t=>{if(t.Status==TaskStatus.RanToCompletion)t.Result.Dispose();else GC.KeepAlive(t.Exception);});
 }
 void ReleaseArt(){
  foreach(var entry in art.Values)Retire(entry);
  art.Clear();lru.Clear();
 }
 Bitmap LoadCel(long pos,Size size){
  var layer=new Bitmap(size.Width,size.Height,PixelFormat.Format32bppPArgb);
  try{
   using(var source=new BinaryReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("dance"))){
    source.BaseStream.Position=pos;
    using(var stream=new MemoryStream(source.ReadBytes(source.ReadInt32())))
    using(var image=new Bitmap(stream))
     CelWithLocks(slot[pos],image,layer);
   }
   return layer;
  }catch{layer.Dispose();throw;}
 }
 Task<Bitmap> Schedule(long pos,Size size,bool asyncLoad){
  if(size!=cacheSize){
   ReleaseArt();cacheSize=size;
   capacity=Math.Min(200,Math.Max(5,150000000/(size.Width*size.Height*4)));
  }
  Task<Bitmap> cel;
  if(art.TryGetValue(pos,out cel)){
   lru.Remove(pos);lru.AddLast(pos);return cel;
  }
  if(art.Count>=capacity){
   long first=lru.First.Value;lru.RemoveFirst();Retire(art[first]);art.Remove(first);
  }
  cel=asyncLoad?Task.Run(()=>LoadCel(pos,size)):Task.FromResult(LoadCel(pos,size));
  art.Add(pos,cel);lru.AddLast(pos);
  return cel;
 }
 Bitmap Art(long pos,Size size){return Schedule(pos,size,false).GetAwaiter().GetResult();}
 void Warm(int k,int frame,Size size){
  var row=offsets[k];
  int count=0;
  for(int j=frame+1;j<row.Length&&j<=frame+15;j++){
   if(row[j]==row[j-1])continue;
   if(row[j]!=row[frame])Schedule(row[j],size,true);
   if(++count>=Math.Min(3,capacity-2))break;
  }
 }
}
