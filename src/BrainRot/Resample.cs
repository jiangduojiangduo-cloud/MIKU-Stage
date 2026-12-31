using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Concurrent;
partial class Pet {
 // Fixed point filter plans are immutable and shared by the prefetch workers.
 sealed class AxisFilter {
  public readonly int[] from,count,coeff;
  public readonly int step;
  static double Sinc(double x){return Math.Abs(x)<1e-7?1:Math.Sin(Math.PI*x)/(Math.PI*x);}
  public AxisFilter(int src,int dst){
   double scale=(double)src/dst,foot=Math.Max(1,scale),radius=2.5*foot;
   step=1+(int)Math.Ceiling(2*radius);
   from=new int[dst];count=new int[dst];coeff=new int[dst*step];
   double[] k=new double[step];
   for(int i=0;i<dst;i++){
    double pos=(i+.5)*scale-.5;
    int lo=from[i]=Math.Max(0,(int)Math.Ceiling(pos-radius));
    int n=count[i]=Math.Min(src-1,(int)Math.Floor(pos+radius))-lo+1;
    double sum=0;
    for(int j=0;j<n;j++){
     double x=(lo+j-pos)/foot;
     double a=Sinc(x)*Sinc(x/2.5);
     k[j]=a<0?a*.70:a;sum+=k[j];
    }
    int remain=4096;
    for(int j=0;j<n;j++)remain-=(coeff[i*step+j]=(int)Math.Round(k[j]*4096/sum));
    coeff[i*step+(int)Math.Round(pos)-lo]+=remain;
   }
  }
 }
 static readonly ConcurrentDictionary<long,AxisFilter> plans=new ConcurrentDictionary<long,AxisFilter>();
 static AxisFilter PlanAxis(int src,int dst){
  return plans.GetOrAdd(((long)src<<32)|((uint)dst),v=>new AxisFilter(src,dst));
 }
 static unsafe void SampleCel(Bitmap original,Bitmap output){
  int sw=original.Width,sh=original.Height,w=output.Width,h=output.Height,row=w*4;
  var ax=PlanAxis(sw,w);var ay=PlanAxis(sh,h);
  var fmt=PixelFormat.Format32bppPArgb;
  var input=original.LockBits(new Rectangle(0,0,sw,sh),ImageLockMode.ReadOnly,fmt);
  var result=output.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,fmt);
  try{
   fixed(short* tmp=new short[sh*row])
   fixed(int* wx=ax.coeff,wy=ay.coeff){
    for(int y=0;y<sh;y++){
     byte* src=(byte*)input.Scan0+y*input.Stride;
     int left=0,right=sw-1;
     while(left<sw && src[left*4+3]==0)left++;
     if(left==sw)continue;
     while(right>left && src[right*4+3]==0)right--;
     short* line=tmp+y*row;
     for(int x=0;x<w;x++){
      int start=ax.from[x],n=ax.count[x];
      if(start>right)break;
      if(start+n<=left)continue;
      byte* p=src+4*start; int* k=wx+x*ax.step;
      int b=128,g=128,r=128,a=128;
      for(int j=0;j<n;j++,p+=4){
       int m=k[j];b+=m*p[0];g+=m*p[1];r+=m*p[2];a+=m*p[3];
      }
      short* q=line+4*x;q[0]=(short)(b>>8);q[1]=(short)(g>>8);q[2]=(short)(r>>8);q[3]=(short)(a>>8);
     }
    }
    for(int y=0;y<h;y++){
     int* k=wy+y*ay.step;int n=ay.count[y];
     byte* dst=(byte*)result.Scan0+y*result.Stride;
     short* line=tmp+ay.from[y]*row;
     for(int x=0;x<row;x+=4){
      short* p=line+x;
      int b=32768,g=32768,r=32768,a=32768;
      for(int j=0;j<n;j++,p+=row){
       int m=k[j];b+=m*p[0];g+=m*p[1];r+=m*p[2];a+=m*p[3];
      }
      a>>=16;
      if(a<=0){*(int*)(dst+x)=0;continue;}
      a=Math.Min(255,a);
      dst[x]=(byte)Math.Min(a,Math.Max(0,b>>16));
      dst[x+1]=(byte)Math.Min(a,Math.Max(0,g>>16));
      dst[x+2]=(byte)Math.Min(a,Math.Max(0,r>>16));
      dst[x+3]=(byte)a;
     }
    }
   }
   InkDetail(result,w,h);
  }finally{original.UnlockBits(input);output.UnlockBits(result);}
 }
 // Luminance-only detail. The silhouette keeps exactly the integrated coverage.
 static unsafe void InkDetail(BitmapData data,int w,int h){
  fixed(short* tone=new short[w*h]){
   for(int y=0;y<h;y++){
    byte* p=(byte*)data.Scan0+y*data.Stride;
    for(int x=0;x<w;x++,p+=4)tone[y*w+x]=(short)(p[3]<254?-1:(p[0]*29+p[1]*150+p[2]*77+128)>>8);
   }
   int step=w>670?2:1;
   for(int y=step;y<h-step;y++){
    byte* p=(byte*)data.Scan0+y*data.Stride+4*step;
    for(int x=step;x<w-step;x++,p+=4){
     short* t=tone+y*w+x;
     int v=*t;if(v<6)continue;
     int l=t[-step],r=t[step],u=t[-w*step],d=t[w*step];
     if((l|r|u|d)<0)continue;
     int edge=4*v-l-r-u-d;
     int line=Math.Max(0,Math.Max(Math.Min(l,r),Math.Min(u,d))-v);
     int detail=(edge*(step==1?22:16)-line*24)/256;
     if(detail==0)continue;
     detail=Math.Max(-15,Math.Min(6,detail));
     detail=Math.Max(-Math.Min(p[0],Math.Min(p[1],p[2])),Math.Min(p[3]-Math.Max(p[0],Math.Max(p[1],p[2])),detail));
     for(int c=0;c<3;c++)p[c]=(byte)(p[c]+detail);
    }
   }
  }
 }
}
