using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

class Track : IDisposable {
 [StructLayout(LayoutKind.Sequential,Pack=2)]
 struct Fmt { public ushort tag,ch;public uint rate,bps;public ushort align,bits,extra; }
 [StructLayout(LayoutKind.Sequential)]
 struct Header {public IntPtr data;public uint length,rec;public IntPtr user;public uint flags,loops;public IntPtr next,reserved;}
 [StructLayout(LayoutKind.Sequential)]
 struct Time {public uint type,value,a,b;}
 [DllImport("winmm.dll")]static extern int waveOutOpen(out IntPtr h,uint id,ref Fmt fmt,IntPtr cb,IntPtr user,int flags);
 [DllImport("winmm.dll")]static extern int waveOutPrepareHeader(IntPtr h,IntPtr hdr,int n);
 [DllImport("winmm.dll")]static extern int waveOutUnprepareHeader(IntPtr h,IntPtr hdr,int n);
 [DllImport("winmm.dll")]static extern int waveOutWrite(IntPtr h,IntPtr hdr,int n);
 [DllImport("winmm.dll")]static extern int waveOutGetPosition(IntPtr h,ref Time t,int bytes);
 [DllImport("winmm.dll")]static extern int waveOutPause(IntPtr h);
 [DllImport("winmm.dll")]static extern int waveOutRestart(IntPtr h);
 [DllImport("winmm.dll")]static extern int waveOutReset(IntPtr h);
 [DllImport("winmm.dll")]static extern int waveOutClose(IntPtr h);

 IntPtr device,header;GCHandle pin;bool prepared;
 int offset,size=Marshal.SizeOf(typeof(Header));
 public readonly int TrackDuration;
 public const int Duration=122889;
 public const int MonitoringDuration=176866;

 static void Check(int r){if(r!=0)throw new IOException("无法打开音频设备，错误码 "+r);}

 public Track(int ms) : this("pcm", ms, Duration) {}

 public Track(string resourceName, int ms, int durationMs){
  TrackDuration=durationMs;
  try{
   offset=Math.Max(0,Math.Min(durationMs-1,ms));
   using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName))
   using(var br=new BinaryReader(s)){
    long pos=(long)offset*192L;
    pos-=pos%4L;
    if(pos>=s.Length)pos=Math.Max(0,s.Length-4);
    s.Position=pos;
    byte[] data=br.ReadBytes((int)(s.Length-s.Position));
    pin=GCHandle.Alloc(data,GCHandleType.Pinned);
    header=Marshal.AllocHGlobal(size);
    Marshal.StructureToPtr(new Header{data=pin.AddrOfPinnedObject(),length=(uint)data.Length},header,false);
   }
   var fmt=new Fmt{tag=1,ch=2,rate=48000,bps=192000,align=4,bits=16};
   Check(waveOutOpen(out device,0xffffffff,ref fmt,IntPtr.Zero,IntPtr.Zero,0));
   Check(waveOutPrepareHeader(device,header,size));prepared=true;
   Check(waveOutWrite(device,header,size));
  }catch{Dispose();throw;}
 }

 public void Pause(bool paused){if(paused)waveOutPause(device);else waveOutRestart(device);}

 public long Position{
  get{
   if((Marshal.ReadInt32(header,IntPtr.Size*2+8)&1)!=0)return TrackDuration;
   Time t=new Time{type=2};
   if(waveOutGetPosition(device,ref t,16)!=0)return -1;
   return offset+(t.type==2?t.value/48L:t.type==4?t.value/192L:(long)t.value);
  }
 }

 public void Dispose(){
  if(device!=IntPtr.Zero){waveOutReset(device);if(prepared)waveOutUnprepareHeader(device,header,size);waveOutClose(device);device=IntPtr.Zero;}
  if(header!=IntPtr.Zero){Marshal.FreeHGlobal(header);header=IntPtr.Zero;}
  if(pin.IsAllocated)pin.Free();
 }
}
