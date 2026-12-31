using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Runtime.InteropServices;
using Windows.Media.Control;
using System.Diagnostics;
using System.Text.RegularExpressions;

class AudioAnalyzer {
 public const int ScopeBins=160; // 8.0s @ 20 Hz
 readonly object sync=new object();

 // 50ms scope accumulator
 double winSqL,winSqR,winPeakSigned;
 int winCount;
 bool winBeatFlag;

 // 20ms bass/kick onset detector
 double lpStateL,lpStateR,bassSqSum,midSqSum;
 int bassCount;
 double[] bassHist=new double[60]; // 1.2s rolling history
 int bassHistPos,bassHistFill;
 long lastBeatMs=-10000;
 long[] beatTimes=new long[12];
 int beatTimePos,beatTimeFill;

 // Scope ring buffer (160 bins = 8s)
 float[] scopeAmp=new float[ScopeBins];
 bool[] scopeBeat=new bool[ScopeBins];
 int scopePos;

 // Public smoothed state
 double levelL=-60.0,levelR=-60.0,rmsDb=-60.0;
 float peakHoldL=0f,peakHoldR=0f;
 float beatPulse=0f;
 int beatCount=0;
 double detectedBpm=132.0;
 int manualBpmOffset=0;
 long lastSignalTick=-10000;
 long totalSamples=0;
 long clockMs=0;
 double sampleRemMs=0;

 public int BeatCount {get{lock(sync)return beatCount;}}
 public float BeatPulse {get{lock(sync)return beatPulse;}}
 public double LevelL {get{lock(sync)return levelL;}}
 public double LevelR {get{lock(sync)return levelR;}}
 public double RmsDb {get{lock(sync)return rmsDb;}}
 public float PeakHoldL {get{lock(sync)return peakHoldL;}}
 public float PeakHoldR {get{lock(sync)return peakHoldR;}}
 public double DetectedBpm {get{lock(sync)return detectedBpm;}}
 public int ManualBpmOffset {get{lock(sync)return manualBpmOffset;}}
 public int DisplayBpm {
  get{
   lock(sync){
    int b=(int)Math.Round(detectedBpm)+manualBpmOffset;
    if(b<60)b=60;if(b>220)b=220;
    return b;
   }
  }
 }
 public bool HasSignal {
  get{
   lock(sync){
    return unchecked(Environment.TickCount-(int)lastSignalTick)<1500 && rmsDb>-52.0;
   }
  }
 }

 public void AdjustBpm(int delta){
  lock(sync){
   manualBpmOffset+=delta;
   if(manualBpmOffset<-60)manualBpmOffset=-60;
   if(manualBpmOffset>60)manualBpmOffset=60;
  }
 }

 public void DecayVisuals(double dtSec){
  lock(sync){
   if(dtSec<=0||dtSec>0.5)dtSec=0.033;
   beatPulse*=(float)Math.Exp(-dtSec*7.5);
   if(beatPulse<0.005f)beatPulse=0f;
   peakHoldL=Math.Max(0f,peakHoldL-(float)(dtSec*0.45));
   peakHoldR=Math.Max(0f,peakHoldR-(float)(dtSec*0.45));
   if(unchecked(Environment.TickCount-(int)lastSignalTick)>350){
    levelL=Math.Max(-60.0,levelL-dtSec*42.0);
    levelR=Math.Max(-60.0,levelR-dtSec*42.0);
    rmsDb=Math.Max(-60.0,rmsDb-dtSec*42.0);
   }
  }
 }

 public void CopyScope(float[] dstAmp,bool[] dstBeat){
  lock(sync){
   int n=Math.Min(ScopeBins,Math.Min(dstAmp.Length,dstBeat.Length));
   for(int i=0;i<n;i++){
    int idx=(scopePos+i)%ScopeBins;
    dstAmp[i]=scopeAmp[idx];
    dstBeat[i]=scopeBeat[idx];
   }
  }
 }

 public void AddSample(double l,double r,int hz){
  if(hz<8000)hz=48000;
  totalSamples++;
  sampleRemMs+=1000.0/hz;
  if(sampleRemMs>=1.0){
   long step=(long)sampleRemMs;
   clockMs+=step;
   sampleRemMs-=step;
  }

  // 1-pole low-pass at ~155 Hz to isolate kick drum & sub-bass
  double alpha=2.0*Math.PI*155.0/(2.0*Math.PI*155.0+hz);
  lpStateL+=alpha*(l-lpStateL);
  lpStateR+=alpha*(r-lpStateR);
  double monoLp=0.5*(lpStateL+lpStateR);
  double mono=0.5*(l+r);
  double mid=mono-monoLp;

  bassSqSum+=monoLp*monoLp;
  midSqSum+=mid*mid;
  bassCount++;

  winSqL+=l*l;
  winSqR+=r*r;
  if(Math.Abs(mono)>Math.Abs(winPeakSigned))winPeakSigned=mono;
  winCount++;

  // 20ms onset analysis frame
  int bassWin=Math.Max(160,hz/50);
  if(bassCount>=bassWin){
   double bassRms=Math.Sqrt(bassSqSum/bassCount);
   double midRms=Math.Sqrt(midSqSum/bassCount);
   double onsetEnergy=bassRms*0.82+midRms*0.18;
   bassSqSum=0;midSqSum=0;bassCount=0;

   double avg=0;
   if(bassHistFill>0){
    for(int i=0;i<bassHistFill;i++)avg+=bassHist[i];
    avg/=bassHistFill;
   }
   bassHist[bassHistPos]=onsetEnergy;
   bassHistPos=(bassHistPos+1)%bassHist.Length;
   if(bassHistFill<bassHist.Length)bassHistFill++;

   double thresh=Math.Max(0.018,avg*1.45);
   if(bassHistFill>=8 && onsetEnergy>thresh && (clockMs-lastBeatMs)>=245){
    long dt=clockMs-lastBeatMs;
    lastBeatMs=clockMs;
    lock(sync){
     beatPulse=1.0f;
     beatCount++;
     winBeatFlag=true;
     if(dt>=300&&dt<=900){
      beatTimes[beatTimePos]=dt;
      beatTimePos=(beatTimePos+1)%beatTimes.Length;
      if(beatTimeFill<beatTimes.Length)beatTimeFill++;
      if(beatTimeFill>=3){
       long[] tmp=new long[beatTimeFill];
       Array.Copy(beatTimes,tmp,beatTimeFill);
       Array.Sort(tmp);
       long med=tmp[beatTimeFill/2];
       if(med>=300&&med<=900){
        double bpm=60000.0/med;
        while(bpm<75.0)bpm*=2.0;
        while(bpm>175.0)bpm*=0.5;
        detectedBpm=detectedBpm*0.72+bpm*0.28;
       }
      }
     }
    }
   }
  }

  // 50ms scope & meter update (20 Hz -> 160 bins = 8.0s)
  int scopeWin=Math.Max(400,hz/20);
  if(winCount>=scopeWin){
   double rL=Math.Sqrt(winSqL/winCount);
   double rR=Math.Sqrt(winSqR/winCount);
   double rM=Math.Sqrt(0.5*(winSqL+winSqR)/winCount);
   double dbL=rL>1e-5?20.0*Math.Log10(rL):-60.0;
   double dbR=rR>1e-5?20.0*Math.Log10(rR):-60.0;
   double dbM=rM>1e-5?20.0*Math.Log10(rM):-60.0;
   if(dbL<-60.0)dbL=-60.0;if(dbL>0.0)dbL=0.0;
   if(dbR<-60.0)dbR=-60.0;if(dbR>0.0)dbR=0.0;
   if(dbM<-60.0)dbM=-60.0;if(dbM>0.0)dbM=0.0;

   float normL=(float)((dbL+60.0)/60.0);
   float normR=(float)((dbR+60.0)/60.0);
   float amp=(float)Math.Max(-1.0,Math.Min(1.0,winPeakSigned));

   lock(sync){
    levelL=dbL>levelL?levelL*0.35+dbL*0.65:levelL*0.72+dbL*0.28;
    levelR=dbR>levelR?levelR*0.35+dbR*0.65:levelR*0.72+dbR*0.28;
    rmsDb=dbM>rmsDb?rmsDb*0.40+dbM*0.60:rmsDb*0.75+dbM*0.25;
    if(normL>peakHoldL)peakHoldL=normL;
    if(normR>peakHoldR)peakHoldR=normR;
    scopeAmp[scopePos]=amp;
    scopeBeat[scopePos]=winBeatFlag;
    scopePos=(scopePos+1)%ScopeBins;
    winBeatFlag=false;
    if(dbM>-54.0)lastSignalTick=Environment.TickCount;
   }
   winSqL=0;winSqR=0;winPeakSigned=0;winCount=0;
  }
 }

 public void ResetSilence(){
  lock(sync){
   scopeAmp[scopePos]=0f;
   scopeBeat[scopePos]=false;
   scopePos=(scopePos+1)%ScopeBins;
  }
 }
}

partial class Song {
 public volatile bool Enabled=true, Closed, Title, Ready, MediaReady;
 public volatile int MatchTime=-1, MatchPosition, Score, MatchSong=-1;
 public volatile int Catalog=-1, TitleSong=-1;
 public readonly AudioAnalyzer Analyzer=new AudioAnalyzer();

 readonly float[] spectrum=new float[32];
 public void ReadSpectrum(float[] dst){lock(spectrum)Array.Copy(spectrum,dst,32);}
 public void Start(){
  new Thread(Monitor){IsBackground=true}.Start();
  new Thread(Audio){IsBackground=true}.Start();
 }
 public int Age {get{return MatchTime==-1?999999:unchecked(Environment.TickCount-MatchTime);}}
 void Audio(){
  while(!Closed){
   try{using(var capture=new Loop()){Ready=true;
    Matcher m=new Matcher();m.Meter=spectrum;int epoch=generation;
    int last=Environment.TickCount,check=last,silentTick=last;
    while(!Closed){
     if(unchecked(Environment.TickCount-check)>3200){if(!capture.Current()){lock(Gate)ForgetAudio();break;}check=Environment.TickCount;}
     if(epoch!=generation){m.Clear();epoch=generation;}
     if(capture.Drain(Enabled&&allowAudio?m:null,Analyzer)){
      last=Environment.TickCount;silentTick=last;
      if(Enabled&&m.Position>=0){
       Publish(epoch,m.SongIndex,m.Position,(int)(100*m.Score));
       m.Position=-1;
      }
     }else{
      if(unchecked(Environment.TickCount-silentTick)>=50){
       Analyzer.ResetSilence();
       silentTick=Environment.TickCount;
      }
      if(unchecked(Environment.TickCount-last)>350){m.Clear();last=Environment.TickCount;if(!capture.Current()){lock(Gate)ForgetAudio();break;}}
     }
     Thread.Sleep(16);
    }
   }}catch{Ready=false;lock(Gate)ForgetAudio();Thread.Sleep(2500);}
  }
 }
}

class Matcher{
 public float[] Meter;
 const int N=1024,B=40,W=36;
 double[] real=new double[N],im=new double[N],win=new double[N],block=new double[N];
 int[] edge=new int[B+1]; int count,phase,fill,frames;
 double sum;
 float[][][] libraries;
 double[][] hist=new double[Span][];
 public double Score;public int Position=-1;public int SongIndex=-1;

 static float[][] LoadLib(string resName){
  using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream(resName)){
   if(s==null)return new float[0][];
   using(var br=new BinaryReader(s)){
    var lib=new float[s.Length/(4*B)][];
    for(int i=0;i<lib.Length;i++){
     lib[i]=new float[B];for(int j=0;j<B;j++)lib[i][j]=br.ReadSingle();
    }
    return lib;
   }
  }
 }

 readonly double[][] energy=new double[6][];
 // The live query is zero-mean per band. Its dot product with a raw
 // reference is identical to that with the centered reference.
 static double[] Energy(float[][] lib){
  double[] result=new double[Math.Max(0,lib.Length-W+1)];
  double[] sums=new double[B];double sumSq=0;
  for(int i=0;i<lib.Length;i++){
   for(int b=0;b<B;b++){
    double add=lib[i][b],drop=i>=W?lib[i-W][b]:0;
    sums[b]+=add-drop;sumSq+=add*add-drop*drop;
   }
   if(i<W-1)continue;
   double e=sumSq;for(int b=0;b<B;b++)e-=sums[b]*sums[b]/W;
   result[i-W+1]=Math.Max(1e-6,e);
  }
  return result;
 }
 public Matcher(){
  for(int i=0;i<N;i++)win[i]=.5-.5*Math.Cos(2*Math.PI*i/(N-1));
  for(int i=0;i<=B;i++)edge[i]=(int)Math.Round(7*Math.Pow(1.106,i));
  libraries=new float[6][][];libraries[4]=LoadLib("duo_fp");libraries[5]=LoadLib("rain_fp");
  libraries[0]=LoadLib("fp");
  libraries[1]=LoadLib("mon_fp");libraries[2]=LoadLib("teal_fp");libraries[3]=LoadLib("ice_fp");
  for(int i=0;i<libraries.Length;i++){energy[i]=Energy(libraries[i]);signatures[i]=Shortlist(libraries[i]);}
 }

 int candidate=-1, prior=-1, streak;
 double peak;
 void Lose(){candidate=prior=-1;streak=0;peak=0;Position=SongIndex=-1;}
 public void Clear(){Lose();count=phase=fill=frames=quiet=0;sum=0;Position=-1;SongIndex=-1;}
 public void Add(double x,int hz){
  sum+=x;count++;phase+=12000;
  if(phase<hz)return;
  phase-=hz;block[fill++]=sum/count;sum=0;count=0;
  if(fill<N)return;
  Analyze();
  Array.Copy(block,Hop,block,0,N-Hop);fill=N-Hop;
 }
 void Analyze(){
  double power=0;
  for(int i=0;i<N;i++){real[i]=block[i]*win[i];im[i]=0;power+=real[i]*real[i];}
  if(power<1e-6){if(++quiet>=16){Lose();frames=0;return;}}else quiet=0;
  for(int i=1,j=0;i<N;i++){
   int bit=N>>1;for(; (j&bit)!=0;bit>>=1)j^=bit;j^=bit;
   if(i<j){double tmp=real[i];real[i]=real[j];real[j]=tmp;}
  }
  for(int n=2;n<=N;n*=2){
   double ca=Math.Cos(2*Math.PI/n),sa=-Math.Sin(2*Math.PI/n);
   for(int off=0;off<N;off+=n){
    double c=1,s=0;
    for(int j=off;j<off+n/2;j++){
     int k=j+n/2;
     double r=c*real[k]-s*im[k],v=s*real[k]+c*im[k];
     real[k]=real[j]-r;im[k]=im[j]-v;real[j]+=r;im[j]+=v;
     double nc=c*ca-s*sa;s=s*ca+c*sa;c=nc;
    }
   }
  }
  double[] h=hist[frames%Span]??(hist[frames%Span]=new double[B]);
  for(int b=0;b<B;b++){
   double p=1e-10;
   for(int j=edge[b];j<Math.Max(edge[b]+1,edge[b+1]);j++)p+=real[j]*real[j]+im[j]*im[j];
   h[b]=Math.Log(p);
  }
  if(Meter!=null&&frames%Phases==0)lock(Meter)for(int j=0;j<32;j++){
   float v=(float)Math.Max(.02,Math.Min(1,(h[j+4]+8.0)/16.0));
   Meter[j]=Meter[j]*.39f+v*.61f;
  }
  frames++;if(frames>=Span&&frames%(5*Phases)==Phases)Find();
 }
 // Check four phases per 50 ms reference frame. Without this step a
 // later repeat can score higher merely because the capture started 25 ms late.
 const int Phases=4, Span=W*Phases, Hop=600/Phases;
 int quiet;
 readonly double[] query=new double[W*B],coarse=new double[W*4];
 readonly double[][] signatures=new double[6][];
 static double[] Shortlist(float[][] lib){
  double[] values=new double[Math.Max(0,lib.Length-W+1)*W*4];
  int[] bands={5,14,23,32};
  for(int p=0;p<=lib.Length-W;p++){
   int off=p*W*4;double norm=0;
   for(int b=0;b<4;b++){
    double avg=0;
    for(int i=0;i<W;i++)avg+=lib[p+i][bands[b]]/W;
    for(int i=0;i<W;i++){
     double v=lib[p+i][bands[b]]-avg;
     values[off+4*i+b]=v;norm+=v*v;
    }
   }
   double scale=1/Math.Sqrt(norm+1e-8);
   for(int j=off;j<off+4*W;j++)values[j]*=scale;
  }
  return values;
 }
 void Find(){
  double rival=0,best=0,detail=0;int idx=-1,bestSong=-1,lag=0;
  for(int shift=0;shift<Phases;shift++){
   int first=(frames+Phases-1-shift)%Span;
   double norm=0,small=0,common=0;
   for(int b=0;b<B;b++){
    double avg=0;
    for(int i=0;i<W;i++)avg+=hist[(first+i*Phases)%Span][b]/W;
    for(int i=0;i<W;i++){
     double v=hist[(first+i*Phases)%Span][b]-avg;
     query[i*B+b]=v;norm+=v*v;
    }
   }
   for(int i=0;i<W;i++){
    double total=0;
    for(int b=0;b<B;b++)total+=query[i*B+b];
    common+=total*total/B;
    for(int b=0;b<4;b++){
     double v=query[i*B+5+9*b];coarse[4*i+b]=v;small+=v*v;
    }
   }
   if(norm<1||small<.001||common>.94*norm)continue;
   double threshold=.46*Math.Sqrt(small);
   for(int sIdx=0;sIdx<libraries.Length;sIdx++){
    float[][] library=libraries[sIdx];double[] quick=signatures[sIdx];
    for(int p=0;p<=library.Length-W;p++){
     int off=p*W*4;double pre=0;
     for(int j=0;j<W*4;j+=4)
      pre+=quick[off+j]*coarse[j]+quick[off+j+1]*coarse[j+1]+quick[off+j+2]*coarse[j+2]+quick[off+j+3]*coarse[j+3];
     if(pre<threshold)continue;
     double dot=0;
     for(int i=0;i<W;i++){
      float[] row=library[p+i];int at=i*B;
      for(int b=0;b<B;b++)dot+=row[b]*query[at+b];
     }
     double similarity=dot/Math.Sqrt(energy[sIdx][p]*norm);
     bool distinct=bestSong!=sIdx||Math.Abs(idx-p)>8;
     if(similarity>best){
      if(distinct)rival=best;
      idx=p;best=similarity;bestSong=sIdx;lag=shift;
      // Discount broadband amplitude changes. A mute or beat by itself
      // cannot establish identity, even with a very high raw correlation.
      double signalDot=0,refPower=0,avg=0;
      for(int i=0;i<W;i++){
       double x=0,y=0;float[] row=library[p+i];
       for(int b=0;b<B;b++){x+=query[i*B+b];y+=row[b];}
       avg+=y;refPower+=y*y;signalDot+=x*y;
      }
      double clean=energy[sIdx][p]-(refPower-avg*avg/W)/B;
      detail=(dot-signalDot/B)/Math.Sqrt(Math.Max(1e-6,clean*(norm-common)));
     }else if(distinct&&similarity>rival)rival=similarity;
    }
   }
  }
  Score=best;
  if(best<.70||detail<.63||best-rival<.045){Lose();return;}
  if(candidate!=bestSong||Math.Abs(idx-prior-5)>1){streak=0;peak=0;}
  candidate=bestSong;prior=idx;peak=Math.Max(peak,best);
  if(++streak>=3&&peak>=.76){Position=(idx+W-1)*50+85+(lag*50+2)/Phases;SongIndex=bestSong;}
 }

}

[ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerator{}
[ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IDevices{void Enum(int a,int b,out object c);void Default(int flow,int role,out IDevice d);}
[ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IDevice{
 void Activate(ref Guid id,int ctx,IntPtr param,[MarshalAs(UnmanagedType.IUnknown)]out object client);
 void Store(int mode,out IntPtr store); void GetId([MarshalAs(UnmanagedType.LPWStr)]out string id);
}
[ComImport,Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudio{
 void Init(int mode,uint flags,long duration,long period,IntPtr format,IntPtr session);
 void Size(out uint n);void Latency(out long t);void Padding(out int n);void Supported(int mode,IntPtr format,out IntPtr closest);
 void Format(out IntPtr format);void Period(out long a,out long b);void Start();void Stop();void Reset();void Event(IntPtr h);
 void Service(ref Guid id,[MarshalAs(UnmanagedType.IUnknown)]out object service);
}
[ComImport,Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ICapture{void Buffer(out IntPtr data,out uint frames,out uint flags,IntPtr pos,IntPtr time);void Release(uint frames);void Packet(out uint frames);}
class Loop:IDisposable{
 IDevices devices;IDevice dev;IAudio client;ICapture cap;int hz,channels,bits;bool ieee;string deviceId;
 public Loop(){
  try{
   devices=(IDevices)new Enumerator();devices.Default(0,0,out dev);dev.GetId(out deviceId);
   Guid iid=typeof(IAudio).GUID;object obj;dev.Activate(ref iid,23,IntPtr.Zero,out obj);client=(IAudio)obj;
   IntPtr fmt;client.Format(out fmt);
   try{
    channels=Marshal.ReadInt16(fmt,2);hz=Marshal.ReadInt32(fmt,4);bits=Marshal.ReadInt16(fmt,14);
    int tag=Marshal.ReadInt16(fmt)&65535;if(tag==65534)tag=Marshal.ReadInt32(fmt,24);
    ieee=tag==3;
    if(hz<12000||channels<1||!(ieee&&bits==32||tag==1&&(bits==16||bits==32||bits==24)))throw new NotSupportedException();
    client.Init(0,0x20000,1000000,0,fmt,IntPtr.Zero);
   }finally{Marshal.FreeCoTaskMem(fmt);}
   iid=typeof(ICapture).GUID;client.Service(ref iid,out obj);cap=(ICapture)obj;client.Start();
  }catch{Dispose();throw;}
 }
 public bool Current(){IDevice d;devices.Default(0,0,out d);try{string id;d.GetId(out id);return id==deviceId;}finally{Marshal.ReleaseComObject(d);}}
 public unsafe bool Drain(Matcher m,AudioAnalyzer a){
  bool any=false;uint n;
  while(true){
   cap.Packet(out n);if(n==0)return any;
   IntPtr data;uint flags;cap.Buffer(out data,out n,out flags,IntPtr.Zero,IntPtr.Zero);
   try{
    if((flags&2)!=0||data==IntPtr.Zero){if(m!=null)m.Clear();continue;}
    any=true;byte* p=(byte*)data;
    for(int j=0;j<n;j++){
     double l=0,r=0;
     for(int c=0;c<channels;c++,p+=bits/8){
      if(c>=2)continue;
      double v=ieee?*(float*)p:bits==16?*(short*)p/32768.0:bits==32?*(int*)p/2147483648.0:((p[2]<<24)|(p[1]<<16)|(p[0]<<8))/2147483648.0;
      if(c==0)l=v;else r=v;
     }
     if(channels==1)r=l;
     if(a!=null)a.AddSample(l,r,hz);
     if(m!=null)m.Add(0.5*(l+r),hz);
    }
   }finally{cap.Release(n);}
  }
 }
 public void Dispose(){
  if(client!=null)try{client.Stop();}catch{}
  foreach(object o in new object[]{cap,client,dev,devices})if(o!=null)Marshal.ReleaseComObject(o);
 }
}
