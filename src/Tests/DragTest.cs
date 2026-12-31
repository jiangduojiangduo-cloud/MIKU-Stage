using System;
using System.Drawing;
using System.Windows.Forms;
partial class Pet{
 static void CheckDrag(bool ok,string reason){if(!ok)throw new Exception("Placement: "+reason);}
 MouseEventArgs AtScreen(Point pt){
  return new MouseEventArgs(MouseButtons.Left,1,pt.X-lastBlit.X,pt.Y-lastBlit.Y,0);
 }
 Point GrabTestPoint(){
  var box=monStage.CharacterHitbox;
  PointF tap=new PointF(box.X+box.Width*.5f,box.Y+box.Height*.5f);
  if(clip!=36 && clip!=43){tap.X+=monStage.ManualShift.X;tap.Y+=monStage.ManualShift.Y;}
  for(int y=0;y<box.Height*.49f;y+=3)for(int x=0;x<box.Width*.45f;x+=3){
   var pt=new PointF((float)Math.Round(tap.X+x),(float)Math.Round(tap.Y-y));
   if(monStage.HitActor(pt,clip,shownMs))return new Point(shownStage.X+(int)pt.X,shownStage.Y+(int)pt.Y);
  }
  throw new Exception("No grab target: "+clip+" "+shownMs);
 }
 void TestPlacement(){
  int oldClip=clip,oldStyle=style,oldLast=last;
  bool oldPause=paused;
  clip=36;
  for(int i=0;i<2417;i++){
   double t=i/15.0;var plan=monStage.ComputeForegroundPlan(1280,720,t,0);
   CheckDrag(plan.CenterX==640 && (Math.Abs(plan.CenterY-360)<.01||t>=95.7 && t<=98.6),"auto drift "+t);
  }
  foreach(int mode in new[]{1,2,3,0}){
   style=mode;ResetPlacement();clip=36;
   DrawMonitoringFrame(36,33500);
   CheckDrag(!monStage.HitActor(new PointF(12,12),36,shownMs),"background");
   var p=GrabTestPoint();OnMouseDown(AtScreen(p));
   CheckDrag(placing && !dragStageWin,"body grab");
   Point end=new Point(p.X+182,p.Y-57);
   OnMouseMove(AtScreen(end));DrawMonitoringFrame(36,35700);
   OnMouseUp(AtScreen(end));
   CheckDrag(!held&&!placing&&!dragStageWin && placement.X>0,"release");
   foreach(int ms in new[]{37000,42100,63000,72200,86000,96900,107900,115000,151100,154800,160800}){
    DrawMonitoringFrame(36,ms);
    var pos=monStage.ComputeForegroundPlan(960,540,ms/1000.0,0);
    CheckDrag(Math.Abs(shownStage.X+pos.CenterX-(-7600+480+182))<.1,"carry "+ms);
    if(ms!=96900)CheckDrag(Math.Abs(shownStage.Y+pos.CenterY-(-7700+270-57))<.1,"vertical "+ms);
   }
   DrawMonitoringFrame(36,108000);
   p=GrabTestPoint();OnMouseDown(AtScreen(p));CheckDrag(placing,"lens");
   end=new Point(p.X-305,p.Y+120);
   paused=true;OnMouseMove(AtScreen(end));Render();OnMouseUp(AtScreen(end));paused=false;
   CheckDrag(shownMs==108000 && Math.Abs(placement.X*960+123)<.1,"paused drag");
   DrawMonitoringFrame(36,62500);
   p=GrabTestPoint();OnMouseDown(AtScreen(p));CheckDrag(placing,"round lens");
   OnMouseMove(AtScreen(new Point(p.X-2000,p.Y+1500)));
   CheckDrag(placement.X==minShift.X&&placement.Y==maxShift.Y,"bound");
   DrawMonitoringFrame(36,76000);CheckDrag(!held&&!placing,"tunnel release");
   DrawMonitoringFrame(36,160900);p=GrabTestPoint();OnMouseDown(AtScreen(p));CheckDrag(placing,"last lens");
   DrawMonitoringFrame(36,161300);
   CheckDrag(!held&&!placing && !StartPlacement(p),"finale");
   var final=monStage.ComputeForegroundPlan(960,540,161.3,0);
   CheckDrag(final.CenterX==648 && shownStage.X==-7600,"automatic montage");
   ResetPlacement();
  }
  style=1;
  foreach(int k in new[]{37,42,43}){
   clip=k;ResetPlacement();DrawMonitoringFrame(k,3000);
   Point p=GrabTestPoint();OnMouseDown(AtScreen(p));CheckDrag(placing,"standalone "+k);
   OnMouseUp(AtScreen(new Point(p.X+110,p.Y+5)));
   DrawMonitoringFrame(k,3200);CheckDrag(monStage.ManualShift.X==110,"standalone move");
   p=GrabTestPoint();OnMouseDown(AtScreen(p));CheckDrag(placing,"second grab");
   FinishPlacement();
  }
  ResetPlacement();clip=oldClip;style=oldStyle;last=oldLast;paused=oldPause;shownClip=-1;
  Console.WriteLine("Manual placement: 2417 cues, 4 displays, 3 standalone modes, pause, bounds and finale passed.");
 }
 // Export only. Exercise the same input path without injecting real mouse events.
 Point demoGrab;
 void DemoFrame(Graphics g,int i,Rectangle area,Bitmap snapshot){
  int part=i/90,j=i%90;
  int ms=new[]{33000,61300,152000,160600}[part]+j*1000/30;
  clip=36;style=1;
  if(part<3 && j==14){demoGrab=GrabTestPoint();OnMouseDown(AtScreen(demoGrab));CheckDrag(placing,"demo");}
  if(part<3 && j>=14 && j<=60){
   double u=(1-Math.Cos(Math.PI*(j-14)/46.0))*.5;
   Point p=new Point(demoGrab.X+(int)(new[]{-304,615,-389}[part]*u),demoGrab.Y+(int)(new[]{-107,199,-48}[part]*u-44*Math.Sin(Math.PI*u)));
   if(j==60)OnMouseUp(AtScreen(p));else OnMouseMove(AtScreen(p));
  }
  PreparePlacement(36,ms,area);lastBlit=area.Location;
  monStage.RenderComposite(g,area.Width,area.Height,ms,new PointF(830,330),0,song.Analyzer,"",0f,snapshot);
  string label=part==3?(ms<161100?"松开 · 停留":"尾声 · 自动闪现"):(j<14?"静止":j<60?"按住拖动":"松开 · 停留");
  using(var font=new Font("Microsoft YaHei UI",21,FontStyle.Bold,GraphicsUnit.Pixel))
  using(var ink=new SolidBrush(Color.FromArgb(255,144,247,235)))
  using(var bg=new SolidBrush(Color.FromArgb(222,5,13,19))){
   string text=new[]{"初音","圆猫眼","爱心猫眼","结尾"}[part]+"   /   "+label;
   g.FillRectangle(bg,26,26,g.MeasureString(text,font).Width+36,47);
   g.DrawString(text,font,ink,44,35);
  }
 }
}
