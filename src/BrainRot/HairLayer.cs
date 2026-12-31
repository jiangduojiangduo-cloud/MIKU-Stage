using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
partial class Pet {
 // Each curve joins two traced tips in native cel coordinates beneath sleeves and cuffs.
 static void Strand(Graphics g,float x,float y,float u,float v){
  float dx=u-x,dy=v-y;
  float bow=(x<512?-1f:1f)*Math.Min(2.4f,dy*.022f);
  PointF a=new PointF(x-3*dx/dy,y-3),b=new PointF(x+.32f*dx+bow,y+.32f*dy),
         c=new PointF(u-.32f*dx+bow,v-.32f*dy),d=new PointF(u+4*dx/dy,v+4);
  using(var path=new GraphicsPath())
  using(var edge=new Pen(Color.FromArgb(20,42,54),dy<45?5.4f:6.3f))
  using(var hair=new Pen(Color.FromArgb(54,144,163),dy<45?1.9f:2.7f)){
   path.AddBezier(a,b,c,d);
   edge.StartCap=edge.EndCap=hair.StartCap=hair.EndCap=LineCap.Round;
   g.DrawPath(edge,path);g.DrawPath(hair,path);
  }
 }
 static void CelWithLocks(int key,Bitmap image,Bitmap dst){
  switch(key){
   case 23: case 26: case 28: case 54: case 55: case 56: case 58: case 67: case 73: case 74: case 75: case 76: case 83: case 84: case 112: case 113: case 114: case 225: case 233: case 251: case 255: case 256: case 259: case 260: case 262: case 263: case 264: case 266: case 272: case 273: case 274: case 275: case 276: case 277: case 281: case 282: case 283: case 288: case 298: case 299: case 300: case 301: case 305: case 307: case 308:
   break;
   default:SampleCel(image,dst);return;
  }
  using(var layer=new Bitmap(image.Width,image.Height,PixelFormat.Format32bppPArgb)){
   using(var g=Graphics.FromImage(layer)){
    g.SmoothingMode=SmoothingMode.AntiAlias;
    switch(key){
     case 23:Strand(g,892,495,916,556);break;
     case 26:Strand(g,902,505,919,553);break;
     case 28:Strand(g,899,511,909,539);break;
     case 54:Strand(g,187,489,170,528);break;
     case 55:Strand(g,190,485,178,510);break;
     case 56:Strand(g,822,517,845,587);Strand(g,245,489,237,520);break;
     case 58:Strand(g,815,513,838,574);Strand(g,245,490,230,536);break;
     case 67:Strand(g,812,536,826,554);break;
     case 73:Strand(g,712,477,735,544);break;
     case 74:Strand(g,696,443,730,533);break;
     case 75:Strand(g,690,443,724,527);break;
     case 76:Strand(g,685,442,722,536);break;
     case 83:Strand(g,192,509,181,538);break;
     case 84:Strand(g,191,511,180,541);break;
     case 112:Strand(g,791,556,805,580);break;
     case 113:Strand(g,777,539,798,580);break;
     case 114:Strand(g,775,539,794,577);break;
     case 225:Strand(g,206,537,194,566);break;
     case 233:Strand(g,246,486,235,515);break;
     case 251:Strand(g,239,521,230,551);break;
     case 255:Strand(g,235,542,227,573);break;
     case 256:Strand(g,241,586,233,617);break;
     case 259:Strand(g,263,521,253,551);break;
     case 260:Strand(g,245,535,238,566);break;
     case 262:Strand(g,279,516,270,546);break;
     case 263:Strand(g,225,535,218,566);break;
     case 264:Strand(g,223,525,215,556);break;
     case 266:Strand(g,221,508,211,538);break;
     case 272:Strand(g,210,492,198,521);break;
     case 273:Strand(g,241,511,231,541);break;
     case 274:Strand(g,245,525,237,556);break;
     case 275:Strand(g,251,530,243,561);break;
     case 276:Strand(g,251,535,244,566);break;
     case 277:Strand(g,247,525,239,556);break;
     case 281:Strand(g,192,496,181,525);break;
     case 282:Strand(g,200,491,186,519);break;
     case 283:Strand(g,206,491,192,518);break;
     case 288:Strand(g,216,571,202,599);break;
     case 298:Strand(g,203,486,188,514);break;
     case 299:Strand(g,265,520,255,550);break;
     case 300:Strand(g,214,498,203,527);break;
     case 301:Strand(g,184,477,170,505);break;
     case 305:Strand(g,290,544,284,575);break;
     case 307:Strand(g,253,481,240,510);break;
     case 308:Strand(g,242,467,226,495);break;
    }
    g.PageUnit=GraphicsUnit.Pixel;
    g.PixelOffsetMode=PixelOffsetMode.Half;
    g.InterpolationMode=InterpolationMode.NearestNeighbor;
    g.DrawImage(image,new Rectangle(0,0,image.Width,image.Height),0,0,image.Width,image.Height,GraphicsUnit.Pixel);
   }
   SampleCel(layer,dst);
  }
 }
}
