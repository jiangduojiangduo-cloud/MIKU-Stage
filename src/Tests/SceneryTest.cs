using System;
using System.Drawing;
using System.Drawing.Imaging;
partial class Pet{
 void TestScenery(){
  int checks=0;
  foreach(int ms in new[]{10700,41400,56000,97000,104500,124000,137000,149000,165000}){
   monStage.Decorated=false;
   using(var plain=DrawEyes(ms,0,Point.Empty,false)){
    monStage.Decorated=true;
    using(var lit=DrawEyes(ms,0,Point.Empty,false))
    using(var again=DrawEyes(ms,0,Point.Empty,false)){
     int changed=0;
     for(int y=0;y<540;y+=7)for(int x=1;x<960;x+=7){
      CheckDrag(lit.GetPixel(x,y)==again.GetPixel(x,y),"unstable background "+ms);
      if(plain.GetPixel(x,y)!=lit.GetPixel(x,y)){
       CheckDrag(y<540-MonitoringStage.CalcHudHeight(540),"decor in mixer "+ms+" "+x+","+y+" "+plain.GetPixel(x,y)+" "+lit.GetPixel(x,y));
       changed++;
      }
     }
     CheckDrag(changed>160,"missing decor "+ms);
    }
   }
   checks++;
  }
  monStage.ReleaseScenery();
  Console.WriteLine("Scenery: {0} time samples, deterministic redraw and mixer isolation passed.",checks);
 }
}
