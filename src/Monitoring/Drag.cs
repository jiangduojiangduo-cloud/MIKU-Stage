using System;
using System.Drawing;
using System.Windows.Forms;

partial class MonitoringStage {
 const int FirstFinaleCue=2417;
 public PointF ManualShift;
 Bitmap HitSprite;
 public bool BeforeFinale(long ms){return Index(ms/1000.0)<FirstFinaleCue;}
 public bool CanPlace(long ms){
  int pose=At(ms/1000.0).pose;
  return BeforeFinale(ms) && (pose>=0 || (pose==-2 && ms<73750));
 }
 // Hit-test the last displayed cel, not the next pose predicted from the audio clock.
 public bool HitActor(PointF point,int k,long ms){
  if(CharacterHitbox.IsEmpty || (k==36 && !CanPlace(ms)))return false;
  var box=CharacterHitbox;
  if(k!=36 && k!=43) box.Offset(ManualShift);
  float x=point.X-box.X-box.Width/2, y=point.Y-box.Y-box.Height/2;
  if(HitSprite==null){
   float radius=box.Width*.5f*((k==43||k==36 && At(ms/1000.0).pose==34)?1.28f:1.06f);
   return x*x+y*y<=radius*radius;
  }
  float scale=HitSprite.Height/box.Height;
  // Include a few pixels around hair contours to make thin strands easy to grab.
  for(int j=-3;j<=3;j+=3)for(int i=-3;i<=3;i+=3){
   int sx=(int)Math.Floor((x+i)*scale+HitSprite.Width*.5f);
   int sy=(int)Math.Floor((y+j)*scale+HitSprite.Height*.5f);
   if(sx>=0 && sy>=0 && sx<HitSprite.Width && sy<HitSprite.Height && HitSprite.GetPixel(sx,sy).A>=30)return true;
  }
  return false;
 }
}
partial class Pet {
 bool placing, placementDirty;
 int shownClip=-1;
 long shownMs;
 Rectangle shownStage, travel;
 Point lastBlit, grabPoint;
 PointF placement, grabOrigin;
 static bool ManualClip(int k){return k==36||k==37||k==42||k==43;}
 Point PlacementPointer(MouseEventArgs e){
  return testing?new Point(lastBlit.X+e.X,lastBlit.Y+e.Y):Cursor.Position;
 }
 void FinishPlacement(){
  if(!placing)return;
  placing=held=drag=dragStageWin=false;
  if(!testing && Capture)Capture=false;
 }
 void ResetPlacement(){
  FinishPlacement();placement=PointF.Empty;placementDirty=true;
  if(monStage!=null){monStage.ManualShift=PointF.Empty;}
 }
 bool StartPlacement(Point screen){
  if(shownClip!=clip || placing || shownStage.IsEmpty)return false;
  if(!monStage.HitActor(new PointF(screen.X-shownStage.X,screen.Y-shownStage.Y),clip,shownMs))return false;
  grabPoint=screen;grabOrigin=placement;
  placing=held=true;drag=dragStageWin=false;
  if(!testing)Capture=true;
  return true;
 }
 static float BoundShift(float value,float lo,float hi){return Math.Max(lo,Math.Min(value,hi));}
 void MovePlacement(Point screen){
  if(!placing)return;
  int dx=screen.X-grabPoint.X,dy=screen.Y-grabPoint.Y;
  if(!drag && Math.Abs(dx)+Math.Abs(dy)<=2)return;
  drag=true;
  // Screen-space delta keeps the original grab point while the wallpaper crop moves.
  placement.X=BoundShift(grabOrigin.X+dx/(float)travel.Width,minShift.X,maxShift.X);
  placement.Y=BoundShift(grabOrigin.Y+dy/(float)travel.Height,minShift.Y,maxShift.Y);
  placementDirty=true;
 }
 PointF minShift,maxShift;
 Rectangle PreparePlacement(int k,long ms,Rectangle stageRect){
  if(placing && (shownClip!=k || k==36 && !monStage.CanPlace(ms)))FinishPlacement();
  shownClip=k;shownMs=ms;placementDirty=false;
  // Transparent-only mode can travel over the entire desktop at the small-window scale.
  travel=style==0 && !testing?Screen.FromPoint(anchor).WorkingArea:stageRect;
  int w=stageRect.Width,h=stageRect.Height;
  float a=Math.Min(w/640f,h/360f),mx=85*a,my=95*a;
  float baseY=h*.5f,playH=h-MonitoringStage.CalcHudHeight(h);
  if(k==37||k==43){mx=my=Math.Min(w,h)*(k==37?.24f:.28f);baseY=k==43?h*.52f:playH*.48f;}
  if(k==42){mx=my=playH*.37f+6;baseY=playH*.63f-8;}
  float cx=stageRect.X+w*.5f,cy=stageRect.Y+baseY;
  minShift=new PointF(Math.Min(0,(travel.Left+mx-cx)/travel.Width),Math.Min(0,(travel.Top+my-cy)/travel.Height));
  maxShift=new PointF(Math.Max(0,(travel.Right-mx-cx)/travel.Width),Math.Max(0,(travel.Bottom-my-cy)/travel.Height));
  placement.X=BoundShift(placement.X,minShift.X,maxShift.X);
  placement.Y=BoundShift(placement.Y,minShift.Y,maxShift.Y);
  PointF shift=new PointF((float)Math.Round(placement.X*travel.Width),(float)Math.Round(placement.Y*travel.Height));
  if(style==0){
   if(k!=36 || monStage.BeforeFinale(ms))stageRect.Offset((int)shift.X,(int)shift.Y);
   shift=PointF.Empty;
  }
  monStage.ManualShift=shift;
  shownStage=stageRect;
  return stageRect;
 }
}
