using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;

partial class MonitoringStage : IDisposable {
 Bitmap[] sprites;
 Font fontHud, fontCam, fontBig, fontKana, fontTiny, fontBpm, fontSpeech, fontLyricJp, fontLyricZh, fontBtn, fontOsd, fontCallig;
 float[] scopeAmp = new float[AudioAnalyzer.ScopeBins];
 bool[] scopeBeat = new bool[AudioAnalyzer.ScopeBins];

 // Exposed dynamic regions for hit-testing & DesktopIcons choreography
 public RectangleF BtnBpmDown, BtnBpmUp, BtnCmd, BtnExitShow, CharacterHitbox;
 public RectangleF MasterFaderTrackRect, ScopeBoxRect, TempoBoxRect;
 public float MasterFaderKnobY;
 public bool ShowExtraHud = false;

 public struct ForegroundPlan {
  public bool FullScreen;
  public bool IsPeephole;
  public float CenterX;
  public float CenterY;
  public float BottomY;
  public float TargetH;
  public Rectangle TightBounds;
 }

 struct CamBox {
  public float x, y, w, h, tilt;
  public string label;
  public int phase;
 }

 struct SunsetCam {
  public float x, y, w, h, tilt;
  public string label;
  public int spriteIdx;
  public int secOffset;
 }

 struct LyricCue {
  public double start, end;
  public string jp, zh;
  public LyricCue(double from,double to,string primary,string secondary){start=from;end=to;jp=primary;zh=secondary;}
 }

 // Exact 20 staggered CAM monitors for Chorus 1 (18 visible) & Climax Eye Wall (20 visible)
 static readonly CamBox[] cams = {
  new CamBox{x=0.02f,y=0.11f,w=0.155f,h=0.155f,tilt=-2.5f,label="CAM 01",phase=0},
  new CamBox{x=0.20f,y=0.09f,w=0.135f,h=0.140f,tilt=1.8f, label="CAM 02",phase=17},
  new CamBox{x=0.33f,y=0.15f,w=0.125f,h=0.130f,tilt=-1.2f,label="CAM 03",phase=33},
  new CamBox{x=0.47f,y=0.16f,w=0.125f,h=0.130f,tilt=2.1f, label="CAM 04",phase=51},
  new CamBox{x=0.64f,y=0.12f,w=0.115f,h=0.120f,tilt=-1.5f,label="CAM 05",phase=69},
  new CamBox{x=0.80f,y=0.14f,w=0.140f,h=0.145f,tilt=2.4f, label="CAM 06",phase=84},

  new CamBox{x=0.03f,y=0.30f,w=0.140f,h=0.140f,tilt=1.5f, label="CAM 07",phase=102},
  new CamBox{x=0.19f,y=0.27f,w=0.130f,h=0.130f,tilt=-2.0f,label="CAM 08",phase=119},
  new CamBox{x=0.34f,y=0.30f,w=0.115f,h=0.120f,tilt=1.2f, label="CAM 09",phase=137},
  new CamBox{x=0.55f,y=0.28f,w=0.120f,h=0.125f,tilt=-1.8f,label="CAM 10",phase=151},
  new CamBox{x=0.64f,y=0.33f,w=0.115f,h=0.120f,tilt=2.0f, label="CAM 11",phase=169},
  new CamBox{x=0.78f,y=0.31f,w=0.120f,h=0.120f,tilt=-2.2f,label="CAM 12",phase=188},

  new CamBox{x=0.04f,y=0.49f,w=0.150f,h=0.145f,tilt=-1.8f,label="CAM 13",phase=205},
  new CamBox{x=0.20f,y=0.45f,w=0.130f,h=0.135f,tilt=2.3f, label="CAM 14",phase=221},
  new CamBox{x=0.34f,y=0.48f,w=0.120f,h=0.125f,tilt=-1.0f,label="CAM 15",phase=239},
  new CamBox{x=0.53f,y=0.47f,w=0.120f,h=0.125f,tilt=1.6f, label="CAM 16",phase=257},
  new CamBox{x=0.65f,y=0.47f,w=0.145f,h=0.145f,tilt=-2.1f,label="CAM 17",phase=274},
  new CamBox{x=0.80f,y=0.45f,w=0.145f,h=0.145f,tilt=1.9f, label="CAM 18",phase=291},

  new CamBox{x=0.10f,y=0.66f,w=0.130f,h=0.125f,tilt=1.3f, label="CAM 19",phase=312},
  new CamBox{x=0.74f,y=0.64f,w=0.135f,h=0.125f,tilt=-1.6f,label="CAM 20",phase=335}
 };

 static readonly SunsetCam[] sunsetCams = {
  new SunsetCam{x=0.03f,y=0.12f,w=0.26f,h=0.26f,tilt=-2.0f,label="CAM E01",spriteIdx=38,secOffset=13},
  new SunsetCam{x=0.36f,y=0.11f,w=0.27f,h=0.25f,tilt=1.4f, label="CAM E05",spriteIdx=39,secOffset=15},
  new SunsetCam{x=0.05f,y=0.44f,w=0.26f,h=0.26f,tilt=1.8f, label="CAM E08",spriteIdx=40,secOffset=17},
  new SunsetCam{x=0.68f,y=0.43f,w=0.26f,h=0.26f,tilt=-1.9f,label="CAM E04",spriteIdx=41,secOffset=21},
  new SunsetCam{x=0.70f,y=0.10f,w=0.25f,h=0.25f,tilt=1.1f, label="CAM I01",spriteIdx=42,secOffset=22}
 };

 // The public source distribution omits the subtitle content.
 static readonly LyricCue[] lyrics = new LyricCue[0];
 static readonly string[] tunnelKana = { "M","I","K","U","·","S","T","A","G","E","·","0","1","·" };

 public MonitoringStage() {
  using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("mon_bin"))
  using (BinaryReader br = new BinaryReader(s)) {
   int n = br.ReadInt32();
   sprites = new Bitmap[n];
   for (int i = 0; i < n; i++) {
    int len = br.ReadInt32();
    using (MemoryStream ms = new MemoryStream(br.ReadBytes(len)))
    using (Bitmap raw = new Bitmap(ms))
     sprites[i] = new Bitmap(raw);
   }
  }
  fontHud = new Font("Consolas", 10f, FontStyle.Bold);
  fontCam = new Font("Consolas", 8.5f, FontStyle.Bold);
  fontBig = new Font("Consolas", 22f, FontStyle.Bold);
  fontKana = new Font("Meiryo UI", 26f, FontStyle.Bold);
  fontTiny = new Font("Consolas", 7.5f, FontStyle.Bold);
  fontBpm = new Font("Consolas", 19f, FontStyle.Bold);
  fontSpeech = new Font("Microsoft YaHei UI", 12.5f, FontStyle.Bold);
  fontLyricJp = new Font("Meiryo UI", 12f, FontStyle.Bold);
  fontLyricZh = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular);
  fontBtn = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);
  fontOsd = new Font("Consolas", 9f, FontStyle.Bold);
  fontCallig = new Font("Meiryo UI", 22f, FontStyle.Bold);
 }

 public int SpriteCount { get { return sprites.Length; } }
 public Bitmap GetSprite(int idx) { return (idx >= 0 && idx < sprites.Length) ? sprites[idx] : null; }
 public static int CalcHudHeight(int h) { return Math.Max(84, (int)Math.Round(h*.22)); }

 // The source recording is 132 BPM with its first scanned beat at 0.210s.
 // Cue coordinates remain on the legacy 138 BPM layout so existing assets and
 // desktop choreography keep their authored spacing; conversion is centralized here.
 public const double TrueDurationSec = 176.866;
 const double SourceBpm = 132.0;
 const double BeatPhaseSec = 0.210;
 static readonly double Act2Start = ToCueSec(22.00);
 static readonly double Act3Start = ToCueSec(41.24);
 static readonly double Act4Start = ToCueSec(72.16);
 static readonly double Act5Start = ToCueSec(84.68);
 static readonly double Act6Start = ToCueSec(99.49);
 static readonly double Act7Start = ToCueSec(113.86);
 static readonly double Act8Start = ToCueSec(131.90);
 static readonly double Act9Start = ToCueSec(146.47);
 static readonly double Act10Start = ToCueSec(172.2);
 public static double ToCueSec(double t) {
  if (t < 145.25) return (t + 0.07) / 0.95652;
  return 152.1 + (t - 145.25) / 0.95652;
 }
 public static int CueToTrueMs(double cueMs) {
  double c = cueMs / 1000.0;
  double t = c < 152.1 ? c * 0.95652 - 0.07 : 145.25 + (c - 152.1) * 0.95652;
  return (int)Math.Round(Math.Max(0.0, t) * 1000.0);
 }
 static double Cue(double sourceSec) { return ToCueSec(sourceSec); }
 static double SourceSecFromCue(double cueSec) { return CueToTrueMs(cueSec * 1000.0) / 1000.0; }
 static int BeatIndex(double sourceSec) { return (int)Math.Floor((sourceSec - BeatPhaseSec) * SourceBpm / 60.0); }
 static int HalfBeatIndex(double sourceSec, double startSec) { return (int)Math.Floor((sourceSec - startSec) * SourceBpm * 2.0 / 60.0); }
 static float TimelineBeatPulse(double sourceSec) {
  double beat = (sourceSec - BeatPhaseSec) * SourceBpm / 60.0;
  double phase = beat - Math.Floor(beat);
  return (float)Math.Pow(Math.Max(0.0, 1.0 - phase), 2.8);
 }

 static PointF SmoothWaypoints(double sec, double[] ts, float[] xs, float[] ys, double glideSec) {
  int n = ts.Length;
  if (n == 0) return new PointF(0.5f, 0.5f);
  if (sec <= ts[0]) return new PointF(xs[0], ys[0]);
  for (int i = 1; i < n; i++) {
   if (sec < ts[i]) return new PointF(xs[i - 1], ys[i - 1]);
   if (sec < ts[i] + glideSec) {
    float u = (float)((sec - ts[i]) / glideSec);
    u = u * u * (3f - 2f * u);
    return new PointF(xs[i - 1] + (xs[i] - xs[i - 1]) * u, ys[i - 1] + (ys[i] - ys[i - 1]) * u);
   }
  }
  return new PointF(xs[n - 1], ys[n - 1]);
 }

 static float BlinkEnvelope(double sec, double centerSec, double halfWidthSec) {
  double d = Math.Abs(sec - centerSec);
  if (d >= halfWidthSec) return 0f;
  return (float)Math.Cos((d / halfWidthSec) * Math.PI * 0.5);
 }

 public static int IconModeForTime(double tSec) {
  tSec = ToCueSec(tSec);
  if ((tSec >= Act3Start && tSec < Act4Start) || (tSec >= Act6Start && tSec < Act7Start) || (tSec >= Act9Start && tSec < Act10Start)) return 2;
  return 1;
 }

 public static Color AccentForTime(double tSec) {
  if (tSec >= Act3Start && tSec < Act5Start) return Color.FromArgb(172, 116, 250);
  if (tSec >= Act5Start && tSec < Act6Start) return Color.FromArgb(248, 114, 184);
  if (tSec >= Act6Start && tSec < Act7Start) return Color.FromArgb(255, 86, 178);
  if (tSec >= Act7Start && tSec < Act8Start) return Color.FromArgb(244, 212, 122);
  if (tSec >= Act8Start && tSec < Act9Start) return Color.FromArgb(236, 152, 92);
  if (tSec >= Act9Start && tSec < Act10Start) return Color.FromArgb(248, 66, 102);
  return Color.FromArgb(72, 228, 224);
 }

 static GraphicsPath RoundedRect(RectangleF r, float rad) {
  GraphicsPath p = new GraphicsPath();
  float d = Math.Min(rad * 2f, Math.Min(r.Width, r.Height));
  p.AddArc(r.X, r.Y, d, d, 180, 90);
  p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
  p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
  p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
  p.CloseFigure();
  return p;
 }

 static GraphicsPath HeartPath(float cx, float cy, float sz) {
  GraphicsPath p = new GraphicsPath();
  p.AddBezier(cx, cy + sz * 0.72f, cx - sz * 0.95f, cy + sz * 0.18f, cx - sz * 0.98f, cy - sz * 0.65f, cx, cy - sz * 0.20f);
  p.AddBezier(cx, cy - sz * 0.20f, cx + sz * 0.98f, cy - sz * 0.65f, cx + sz * 0.95f, cy + sz * 0.18f, cx, cy + sz * 0.72f);
  p.CloseFigure();
  return p;
 }

 static void DrawSparkleStar(Graphics g, float cx, float cy, float r, Color col) {
  PointF[] pts = {
   new PointF(cx, cy - r), new PointF(cx + r * 0.24f, cy - r * 0.24f),
   new PointF(cx + r, cy), new PointF(cx + r * 0.24f, cy + r * 0.24f),
   new PointF(cx, cy + r), new PointF(cx - r * 0.24f, cy + r * 0.24f),
   new PointF(cx - r, cy), new PointF(cx - r * 0.24f, cy - r * 0.24f)
  };
  using (SolidBrush b = new SolidBrush(col)) g.FillPolygon(b, pts);
 }

 public void DrawBorderlessGlitchSpeech(Graphics g, string text, float cx, float bottomY, float remainSec) {
  if (String.IsNullOrEmpty(text)) return;
  string[] lines = text.Split('\n');
  float maxW = 0f, totalH = 0f;
  float[] lineH = new float[lines.Length];
  for (int i = 0; i < lines.Length; i++) {
   SizeF sz = g.MeasureString(lines[i], fontSpeech);
   if (sz.Width > maxW) maxW = sz.Width;
   lineH[i] = sz.Height + 2f;
   totalH += lineH[i];
  }
  float ox = Math.Max(14f, cx - maxW * 0.5f);
  float oy = Math.Max(22f, bottomY - totalH);

  // Horizontal digital glitch-slice dissolve during the last 0.35s!
  if (remainSec >= 0f && remainSec < 0.35f) {
   float u = 1f - remainSec / 0.35f;
   int a = (int)Math.Max(0, Math.Min(255, (1f - u) * 255));
   int bw = (int)Math.Ceiling(maxW + 24f);
   int bh = (int)Math.Ceiling(totalH + 16f);
   using (Bitmap tmp = new Bitmap(Math.Max(4, bw), Math.Max(4, bh), PixelFormat.Format32bppPArgb)) {
    using (Graphics tg = Graphics.FromImage(tmp)) {
     tg.SmoothingMode = SmoothingMode.AntiAlias;
     float ly = 4f;
     for (int i = 0; i < lines.Length; i++) {
      using (SolidBrush sh = new SolidBrush(Color.FromArgb(a, 16, 20, 32)))
       tg.DrawString(lines[i], fontSpeech, sh, 10f + 1.5f, ly + 1.5f);
      using (SolidBrush wb = new SolidBrush(Color.FromArgb(a, 250, 252, 255)))
       tg.DrawString(lines[i], fontSpeech, wb, 10f, ly);
      ly += lineH[i];
     }
    }
    int slices = 5;
    float shSlice = bh / (float)slices;
    for (int s = 0; s < slices; s++) {
     float disp = (float)Math.Sin(u * 40.0 + s * 2.1) * (18f * u);
     RectangleF src = new RectangleF(0, s * shSlice, bw, shSlice);
     RectangleF dst = new RectangleF(ox - 10f + disp, oy - 4f + s * shSlice, bw, shSlice);
     g.DrawImage(tmp, dst, src, GraphicsUnit.Pixel);
    }
   }
   return;
  }

  float curY = oy;
  for (int i = 0; i < lines.Length; i++) {
   SizeF sz = g.MeasureString(lines[i], fontSpeech);
   float lx = Math.Max(14f, cx - sz.Width * 0.5f);
   using (SolidBrush sh = new SolidBrush(Color.FromArgb(220, 12, 14, 24))) {
    g.DrawString(lines[i], fontSpeech, sh, lx - 1.5f, curY);
    g.DrawString(lines[i], fontSpeech, sh, lx + 1.5f, curY);
    g.DrawString(lines[i], fontSpeech, sh, lx, curY - 1.5f);
    g.DrawString(lines[i], fontSpeech, sh, lx, curY + 1.5f);
    g.DrawString(lines[i], fontSpeech, sh, lx + 2.2f, curY + 2.2f);
   }
   using (SolidBrush wb = new SolidBrush(Color.FromArgb(252, 248, 252, 255)))
    g.DrawString(lines[i], fontSpeech, wb, lx, curY);
   curY += lineH[i];
  }
 }

 // All small eyes use the same eyelid contours and iris layers as the main eye.
 void SmallEye(Graphics g,float x,float y,float rx,float ry,PointF aim,float blink,float light,bool heart){
  if(light<=.015f || rx<=.5f)return;
  Eyelids(g,x,y,rx,ry,aim,blink,heart,heart,light);
 }

 void DrawCamMonitor(Graphics g, CamBox c, int w, int h, PointF relCursor, double tSec, float fade, float beatPulse, int beatCount, bool redTheme) {
  RectangleF r = new RectangleF(c.x * w, c.y * h, c.w * w, c.h * h);
  float cx = r.X + r.Width * 0.5f, cy = r.Y + r.Height * 0.5f;
  GraphicsState st = g.Save();
  g.TranslateTransform(cx, cy);
  g.RotateTransform(c.tilt);
  g.TranslateTransform(-cx, -cy);
  int a = (int)(fade * 238);
  using (GraphicsPath path = RoundedRect(r, Math.Max(8f, r.Height * 0.14f))) {
   using (SolidBrush fill = new SolidBrush(Color.FromArgb(a, redTheme ? 24 : 10, redTheme ? 8 : 13, redTheme ? 15 : 22)))
    g.FillPath(fill, path);
   double cyc = (tSec * 1.3 + c.phase * 0.13) % 7.5;
   bool beatGlitch = (beatPulse > 0.72f) && (((c.phase + beatCount) % 8) == 0);
   bool glitch = (cyc > 6.75 && cyc < 7.35) || beatGlitch;
   // Transform the cursor into the tilted screen's local axes.
   double theta=c.tilt*Math.PI/180;
   float ox=relCursor.X-cx,oy=relCursor.Y-cy;
   PointF aim=MouseLook(new PointF((float)(ox*Math.Cos(theta)+oy*Math.Sin(theta)),(float)(oy*Math.Cos(theta)-ox*Math.Sin(theta))),0,r.Height*.06f,56*Fit(w,h));
   if (glitch) {
    g.SetClip(path, CombineMode.Intersect);
    int seed = (int)(tSec * 24) + c.phase;
    using (SolidBrush sb = new SolidBrush(Color.FromArgb((int)(fade * 92), redTheme ? 235 : 155, redTheme ? 90 : 210, redTheme ? 115 : 225))) {
     for (int k = 0; k < 14; k++) {
      int h1 = ((seed * 31 + k * 97) & 255);
      int h2 = ((seed * 17 + k * 53) & 255);
      g.FillRectangle(sb, r.X + (h1 / 255f) * r.Width * 0.8f, r.Y + (h2 / 255f) * r.Height, r.Width * 0.18f, 2.2f);
     }
    }
    SmallEye(g, cx, cy + r.Height * 0.05f, r.Width * 0.34f, r.Height * 0.29f, aim, 0.3f, fade * 0.32f, redTheme);
    g.ResetClip();
   } else {
    double bCyc = (tSec * 0.95 + c.phase * 0.19) % 4.2;
    float blink = bCyc > 3.95f ? (float)Math.Sin((bCyc - 3.95) / 0.25 * Math.PI) : 0f;
    SmallEye(g, cx, cy + r.Height * 0.06f, r.Width * 0.34f, r.Height * 0.37f, aim, blink, fade, redTheme);
   }
   int brdR = (int)Math.Min(255, (redTheme ? 190 : 102) + beatPulse * 48);
   int brdG = (int)Math.Min(255, (redTheme ? 56 : 90) + beatPulse * (redTheme ? 30 : 105));
   int brdB = (int)Math.Min(255, (redTheme ? 82 : 158) + beatPulse * (redTheme ? 40 : 72));
   using (Pen border = new Pen(Color.FromArgb((int)(fade * 208), brdR, brdG, brdB), 1.7f + beatPulse * 0.7f))
    g.DrawPath(border, path);
  }
  using (SolidBrush tb = new SolidBrush(Color.FromArgb((int)(fade * 190), redTheme ? 240 : 185, redTheme ? 168 : 200, redTheme ? 182 : 225)))
   g.DrawString(c.label, fontCam, tb, r.X + 8, r.Y + 6);
  using (SolidBrush rb = new SolidBrush(Color.FromArgb((int)(fade * 218), 238, 45, 75)))
   g.FillEllipse(rb, r.Right - 14, r.Y + 8, 5, 5);
  g.Restore(st);
 }

 void DrawTargetReticle(Graphics g, PointF relCursor, int w, int h, float beatPulse) {
  float tx = Math.Max(48f, Math.Min(w - 48f, relCursor.X));
  float ty = Math.Max(58f, Math.Min(h - 140f, relCursor.Y));
  float sz = 28f + beatPulse * 5f;
  float bl = 9f;
  using (Pen rp = new Pen(Color.FromArgb(205, 245, 62, 82), 1.6f)) {
   g.DrawLine(rp, tx - sz, ty - sz, tx - sz + bl, ty - sz);
   g.DrawLine(rp, tx - sz, ty - sz, tx - sz, ty - sz + bl);
   g.DrawLine(rp, tx + sz, ty - sz, tx + sz - bl, ty - sz);
   g.DrawLine(rp, tx + sz, ty - sz, tx + sz, ty - sz + bl);
   g.DrawLine(rp, tx - sz, ty + sz, tx - sz + bl, ty + sz);
   g.DrawLine(rp, tx - sz, ty + sz, tx - sz, ty + sz - bl);
   g.DrawLine(rp, tx + sz, ty + sz, tx + sz - bl, ty + sz);
   g.DrawLine(rp, tx + sz, ty + sz, tx + sz, ty + sz - bl);
   g.DrawLine(rp, tx - 5, ty, tx + 5, ty);
   g.DrawLine(rp, tx, ty - 5, tx, ty + 5);
  }
  using (SolidBrush tb = new SolidBrush(Color.FromArgb(220, 250, 92, 108)))
   g.DrawString(String.Format("TARGET  X{0:0000} Y{1:0000}", (int)tx, (int)ty), fontTiny, tb, tx - sz, ty + sz + 4f);
 }

 void DrawSunsetCrtMonitor(Graphics g, SunsetCam sc, int w, int h, double tSec, float fade) {
  RectangleF r = new RectangleF(sc.x * w, sc.y * h, sc.w * w, sc.h * h);
  float cx = r.X + r.Width * 0.5f, cy = r.Y + r.Height * 0.5f;
  GraphicsState st = g.Save();
  g.TranslateTransform(cx, cy);
  g.RotateTransform(sc.tilt);
  g.TranslateTransform(-cx, -cy);
  using (GraphicsPath path = RoundedRect(r, 14f)) {
   GraphicsState clip = g.Save();
   g.SetClip(path, CombineMode.Intersect);
   Bitmap tex = GetSprite(sc.spriteIdx);
   if (tex != null) g.DrawImage(tex, r);
   else using (SolidBrush b = new SolidBrush(Color.FromArgb(230, 38, 28, 36))) g.FillRectangle(b, r);
   using (Pen scan = new Pen(Color.FromArgb(26, 0, 0, 0), 1f)) {
    for (float y = r.Y; y < r.Bottom; y += 3.5f) g.DrawLine(scan, r.X, y, r.Right, y);
   }
   g.Restore(clip);
   using (Pen rim = new Pen(Color.FromArgb((int)(fade * 225), 148, 128, 182), 2.4f)) g.DrawPath(rim, path);
  }
  int sec = 10 + ((int)(SourceSecFromCue(tSec) - 132.79) + sc.secOffset) % 49;
  using (SolidBrush tb = new SolidBrush(Color.FromArgb((int)(fade * 225), 255, 226, 200))) {
   g.DrawString(sc.label, fontOsd, tb, r.X + 10f, r.Y + 8f);
   g.DrawString(String.Format("23:42:{0:00}", sec), fontOsd, tb, r.Right - 72f, r.Bottom - 20f);
  }
  g.Restore(st);
 }

 void DrawPopupCrt(Graphics g, float cx, float cy, float pw, float ph, int spriteIdx, string tag, Color borderCol, float zoomScale, bool isFound) {
  float sw = pw * zoomScale, sh = ph * zoomScale;
  RectangleF r = new RectangleF(cx - sw * 0.5f, cy - sh * 0.5f, sw, sh);
  if (isFound) {
   using (GraphicsPath glowP = RoundedRect(RectangleF.Inflate(r, 7f, 7f), 20f))
   using (Pen gp = new Pen(Color.FromArgb(115, borderCol.R, borderCol.G, borderCol.B), 8f))
    g.DrawPath(gp, glowP);
  }
  using (GraphicsPath path = RoundedRect(r, 16f)) {
   GraphicsState clip = g.Save();
   g.SetClip(path, CombineMode.Intersect);
   Bitmap tex = GetSprite(spriteIdx);
   if (tex != null) g.DrawImage(tex, r);
   else using (SolidBrush b = new SolidBrush(Color.FromArgb(245, 28, 14, 24))) g.FillRectangle(b, r);
   using (Pen scan = new Pen(Color.FromArgb(22, 0, 0, 0), 1f)) {
    for (float y = r.Y; y < r.Bottom; y += 3.5f) g.DrawLine(scan, r.X, y, r.Right, y);
   }
   g.Restore(clip);
   using (Pen rim = new Pen(Color.FromArgb(245, borderCol.R, borderCol.G, borderCol.B), isFound ? 4.2f : 2.6f))
    g.DrawPath(rim, path);
  }
  using (SolidBrush pillBg = new SolidBrush(Color.FromArgb(225, isFound ? 140 : 28, isFound ? 18 : 22, isFound ? 42 : 44)))
   g.FillRectangle(pillBg, r.X + 12f, r.Y + 10f, 76f, 20f);
  using (SolidBrush tb = new SolidBrush(Color.FromArgb(250, 255, 242, 245)))
   g.DrawString(tag, fontOsd, tb, r.X + 18f, r.Y + 13f);
 }

 public void DrawMikuWorldHud(Graphics g, int w, int h, double tSec, AudioAnalyzer analyzer, float fade) {
  DrawMikuWorldHudThemed(g, w, h, tSec, analyzer, fade, Color.FromArgb(72, 225, 220), false);
 }

 public void DrawMikuWorldHudThemed(Graphics g, int w, int h, double tSec, AudioAnalyzer analyzer, float fade, Color accent, bool showLiveTag) {
  int a = (int)(fade * 240);
  if (a < 5) return;
  int barH = CalcHudHeight(h);
  int topY = h - barH;
  RectangleF bar = new RectangleF(0, topY, w, barH);

  using (SolidBrush bg = new SolidBrush(Color.FromArgb((int)(fade * 234), 9 + accent.R / 28, 11 + accent.G / 30, 19 + accent.B / 28)))
   g.FillRectangle(bg, bar);
  using (Pen topLine = new Pen(Color.FromArgb((int)(fade * 220), accent.R, accent.G, accent.B), 1.8f))
   g.DrawLine(topLine, 0, topY, w, topY);

  bool live = analyzer != null && analyzer.HasSignal;
  int bpm = onTrack?132:analyzer != null ? analyzer.DisplayBpm : 132;
  float beatPulse = analyzer != null ? analyzer.BeatPulse : 0f;
  int beatCount = analyzer != null ? analyzer.BeatCount : (int)(tSec * bpm / 60.0);
  double lvlL = analyzer != null ? analyzer.LevelL : -60.0;
  double lvlR = analyzer != null ? analyzer.LevelR : -60.0;
  double rmsDb = analyzer != null ? analyzer.RmsDb : -60.0;
  float pkL = analyzer != null ? analyzer.PeakHoldL : 0f;
  float pkR = analyzer != null ? analyzer.PeakHoldR : 0f;

  if(onTrack&&!live){
   float v=At(tSec).rms;
   lvlL=lvlR=rmsDb=20*Math.Log10(Math.Max(.0001,v));pkL=pkR=v;
   beatPulse=TimelineBeatPulse(tSec);beatCount=BeatIndex(tSec);
  }
  if (!live) {
   double beat = tSec * bpm / 60.0;
   float synth = (float)Math.Pow(1.0 - (beat - Math.Floor(beat)), 2.8);
   beatPulse = Math.Max(beatPulse, synth * 0.65f);
  }

  float pad = 12f;
  float leftW = Math.Max(128f, Math.Min(166f, w * 0.16f));
  float rightW = Math.Max(198f, Math.Min(250f, w * 0.24f));
  float midX = pad + leftW + 10f;
  float midW = Math.Max(120f, w - midX - rightW - pad - 10f);

  // --- LEFT: MASTER ---
  RectangleF masterBox = new RectangleF(pad, topY + 7, leftW, barH - 14);
  using (GraphicsPath mp = RoundedRect(masterBox, 6f)) {
   using (SolidBrush mb = new SolidBrush(Color.FromArgb((int)(fade * 198), 14, 18, 28))) g.FillPath(mb, mp);
   using (Pen mpen = new Pen(Color.FromArgb((int)(fade * 120), accent.R, accent.G, accent.B), 1f)) g.DrawPath(mpen, mp);
  }
  using (SolidBrush lb = new SolidBrush(Color.FromArgb(a, 185, 220, 232)))
   g.DrawString("MASTER", fontTiny, lb, masterBox.X + 8, masterBox.Y + 4);

  float meterTop = masterBox.Y + 18f;
  float meterH = masterBox.Height - 24f;
  string[] dbLabels = { "0", "-6", "-12", "-24", "-48" };
  for (int i = 0; i < dbLabels.Length; i++) {
   float ty = meterTop + (meterH - 8f) * i / (dbLabels.Length - 1);
   using (SolidBrush tb = new SolidBrush(Color.FromArgb((int)(fade * 155), 145, 165, 185)))
    g.DrawString(dbLabels[i], fontTiny, tb, masterBox.X + 6, ty - 2);
  }

  int segs = 14;
  float segGap = 1.5f;
  float segH = (meterH - (segs - 1) * segGap) / segs;
  float barLX = masterBox.X + 36f, barRX = masterBox.X + 54f, barW = 13f;
  float normL = (float)Math.Max(0.0, Math.Min(1.0, (lvlL + 54.0) / 54.0));
  float normR = (float)Math.Max(0.0, Math.Min(1.0, (lvlR + 54.0) / 54.0));
  if (!live && !onTrack && beatPulse > 0.05f) { normL = beatPulse * 0.48f; normR = beatPulse * 0.44f; }

  for (int ch = 0; ch < 2; ch++) {
   float bx = (ch == 0) ? barLX : barRX;
   float norm = (ch == 0) ? normL : normR;
   float pk = (ch == 0) ? pkL : pkR;
   int lit = (int)Math.Round(norm * segs);
   int pkSeg = (int)Math.Round(pk * (segs - 1));
   for (int s = 0; s < segs; s++) {
    float sy = meterTop + meterH - (s + 1) * segH - s * segGap;
    bool on = s < lit;
    bool isPeak = live && s == pkSeg && pk > 0.08f;
    Color col;
    if (s >= segs - 2) col = on || isPeak ? Color.FromArgb(a, 245, 78, 108) : Color.FromArgb((int)(fade * 55), 90, 32, 44);
    else if (s >= segs - 5) col = on || isPeak ? Color.FromArgb(a, 245, 205, 72) : Color.FromArgb((int)(fade * 55), 90, 78, 30);
    else col = on || isPeak ? Color.FromArgb(a, accent.R, accent.G, accent.B) : Color.FromArgb((int)(fade * 50), accent.R / 4, accent.G / 4, accent.B / 4);
    using (SolidBrush sb = new SolidBrush(col)) g.FillRectangle(sb, bx, sy, barW, Math.Max(1.8f, segH));
   }
  }

  // Fader track (Recycle Bin icon rides this knob in Chorus/Climax!)
  float fadX = masterBox.Right - 28f;
  MasterFaderTrackRect = new RectangleF(fadX - 10f, meterTop + 2f, 20f, meterH - 4f);
  float knobY = meterTop + meterH * (1f - Math.Max(0.14f, Math.Min(0.90f, (normL + normR) * 0.5f + 0.22f)));
  MasterFaderKnobY = knobY;
  using (Pen fp = new Pen(Color.FromArgb((int)(fade * 145), 68, 92, 114), 3.2f))
   g.DrawLine(fp, fadX, meterTop + 2, fadX, meterTop + meterH - 2);
  using (SolidBrush kb = new SolidBrush(Color.FromArgb(a, 205, 238, 245)))
   g.FillRectangle(kb, fadX - 9, knobY - 3, 18, 6);

  // --- CENTER: SCOPE · 8 s ---
  ScopeBoxRect = new RectangleF(midX, topY + 7, midW, barH - 14);
  using (GraphicsPath sp = RoundedRect(ScopeBoxRect, 6f)) {
   using (SolidBrush sb = new SolidBrush(Color.FromArgb((int)(fade * 212), 8, 11, 18))) g.FillPath(sb, sp);
   using (Pen spen = new Pen(Color.FromArgb((int)(fade * 130), accent.R, accent.G, accent.B), 1f)) g.DrawPath(spen, sp);
  }
  using (SolidBrush tb = new SolidBrush(Color.FromArgb(a, accent.R, accent.G, accent.B)))
   g.DrawString("SCOPE · 8 s", fontTiny, tb, ScopeBoxRect.X + 8, ScopeBoxRect.Y + 4);
  if (live && showLiveTag) {
   using (SolidBrush tb = new SolidBrush(Color.FromArgb(a, 95, 245, 180)))
    g.DrawString("● LIVE", fontTiny, tb, ScopeBoxRect.Right - 46, ScopeBoxRect.Y + 4);
  }

  float waveTop = ScopeBoxRect.Y + 18f;
  float waveH = ScopeBoxRect.Height - 30f;
  float waveBase = waveTop + waveH;
  float waveL = ScopeBoxRect.X + 8f, waveW = ScopeBoxRect.Width - 16f;
  using (Pen gridPen = new Pen(Color.FromArgb((int)(fade * 40), accent.R, accent.G, accent.B), 1f)) {
   for (int sec = 0; sec <= 7; sec++) {
    float gx = waveL + waveW * (sec / 7f);
    g.DrawLine(gridPen, gx, waveTop, gx, waveBase);
    using (SolidBrush tb = new SolidBrush(Color.FromArgb((int)(fade * 135), 135, 160, 180)))
     g.DrawString((sec - 7).ToString(), fontTiny, tb, gx - 4, ScopeBoxRect.Bottom - 12);
   }
  }

  if (analyzer != null) analyzer.CopyScope(scopeAmp, scopeBeat);
  int bins = AudioAnalyzer.ScopeBins;
  if (waveW > 30f) {
   PointF[] fillPts = new PointF[bins + 2];
   PointF[] linePts = new PointF[bins];
   fillPts[0] = new PointF(waveL, waveBase);
   for (int i = 0; i < bins; i++) {
    float u = i / (float)(bins - 1);
    float x = waveL + u * waveW;
    float env = live ? Math.Min(1f, Math.Abs(scopeAmp[i]) * 1.45f)
                     : (float)(0.22 + 0.45 * Math.Abs(Math.Sin(u * 18.0 + tSec * 6.2)) * (0.35 + 0.65 * beatPulse));
    if(onTrack){double sample=tSec-8+8*u;env=sample<0?0:Sat(Math.Pow(At(sample).rms,0.52)*1.61);}
    float y = waveBase - env * (waveH * 0.90f);
    linePts[i] = new PointF(x, y);
    fillPts[i + 1] = linePts[i];
   }
   fillPts[bins + 1] = new PointF(waveL + waveW, waveBase);
   using (SolidBrush fillB = new SolidBrush(Color.FromArgb((int)(fade * 58), accent.R, accent.G, accent.B)))
    g.FillPolygon(fillB, fillPts);
   using (Pen wp = new Pen(Color.FromArgb(a, accent.R, accent.G, accent.B), 1.6f))
    g.DrawLines(wp, linePts);
  }

  // --- RIGHT: TEMPO ---
  TempoBoxRect = new RectangleF(w - rightW - pad, topY + 7, rightW, barH - 14);
  using (GraphicsPath rp = RoundedRect(TempoBoxRect, 6f)) {
   using (SolidBrush rb = new SolidBrush(Color.FromArgb((int)(fade * 202), 14, 18, 28))) g.FillPath(rb, rp);
   using (Pen rpen = new Pen(Color.FromArgb((int)(fade * 130), accent.R, accent.G, accent.B), 1f)) g.DrawPath(rpen, rp);
  }
  using (SolidBrush tb = new SolidBrush(Color.FromArgb(a, 165, 205, 220)))
   g.DrawString("TEMPO", fontTiny, tb, TempoBoxRect.X + 8, TempoBoxRect.Y + 4);
  using (SolidBrush mb = new SolidBrush(Color.FromArgb(a, accent.R, accent.G, accent.B)))
   g.DrawString("MIKU WORLD", fontTiny, mb, TempoBoxRect.Right - 74, TempoBoxRect.Y + 4);

  float bpmY = TempoBoxRect.Y + 18f;
  BtnBpmDown = new RectangleF(TempoBoxRect.Right - 52, bpmY + 2, 20, 22);
  BtnBpmUp = new RectangleF(TempoBoxRect.Right - 28, bpmY + 2, 20, 22);
  using (SolidBrush bbg = new SolidBrush(Color.FromArgb((int)(fade * 185), 26, 34, 48)))
  using (Pen bpen = new Pen(Color.FromArgb((int)(fade * 150), accent.R, accent.G, accent.B), 1f))
  using (SolidBrush wb = new SolidBrush(Color.FromArgb(a, 225, 245, 250))) {
   g.FillRectangle(bbg, BtnBpmDown); g.DrawRectangle(bpen, BtnBpmDown.X, BtnBpmDown.Y, BtnBpmDown.Width, BtnBpmDown.Height);
   g.DrawString("<", fontHud, wb, BtnBpmDown.X + 4, BtnBpmDown.Y + 2);
   g.FillRectangle(bbg, BtnBpmUp); g.DrawRectangle(bpen, BtnBpmUp.X, BtnBpmUp.Y, BtnBpmUp.Width, BtnBpmUp.Height);
   g.DrawString(">", fontHud, wb, BtnBpmUp.X + 4, BtnBpmUp.Y + 2);
  }
  using (SolidBrush bpmBrush = new SolidBrush(Color.FromArgb(a, accent.R, accent.G, accent.B)))
   g.DrawString(bpm.ToString("000"), fontBpm, bpmBrush, TempoBoxRect.X + 10, bpmY - 2);
  using (SolidBrush sub = new SolidBrush(Color.FromArgb((int)(fade * 175), 175, 202, 218)))
   g.DrawString("BPM", fontTiny, sub, TempoBoxRect.X + 12, bpmY + 26);

  // 4 beat LEDs: LED 0 amber on downbeat, LEDs 1..3 cyan!
  int activeLed = Math.Abs(beatCount) % 4;
  float ledY = TempoBoxRect.Bottom - 20f;
  for (int i = 0; i < 4; i++) {
   float lx = TempoBoxRect.X + 12 + i * 20f;
   bool isLit = (i == activeLed) && (beatPulse > 0.12f || live);
   Color ledCol = isLit ? (i == 0 ? Color.FromArgb(a, 255, 198, 62) : Color.FromArgb(a, accent.R, accent.G, accent.B))
                        : Color.FromArgb((int)(fade * 85), 42, 56, 74);
   if (isLit) {
    using (SolidBrush glow = new SolidBrush(Color.FromArgb((int)(fade * 95), ledCol.R, ledCol.G, ledCol.B)))
     g.FillEllipse(glow, lx - 3, ledY - 3, 16, 16);
   }
   using (SolidBrush lb = new SolidBrush(ledCol)) g.FillEllipse(lb, lx, ledY, 10, 10);
  }
  string dbStr = onTrack||live ? String.Format("{0:0.0} dB", rmsDb) : "-96.0 dB";
  using (SolidBrush dbBrush = new SolidBrush(Color.FromArgb(a, 195, 222, 236)))
   g.DrawString(dbStr, fontHud, dbBrush, TempoBoxRect.Right - 78, TempoBoxRect.Bottom - 22);
 }

 void DrawViewfinderChrome(Graphics g, int w, int h, double tSec, Color accent, bool showRec) {
  int hudH = CalcHudHeight(h);
  int m = Math.Max(18,w/25);
  int topY = h/14;
  int botY = h - hudH - 12;
  int bl = Math.Max(28, w / 28);
  using (Pen bp = new Pen(Color.FromArgb(185, accent.R, accent.G, accent.B), 1.8f)) {
   g.DrawLine(bp, m, topY, m + bl, topY); g.DrawLine(bp, m, topY, m, topY + bl);
   g.DrawLine(bp, w - m, topY, w - m - bl, topY); g.DrawLine(bp, w - m, topY, w - m, topY + bl);
   g.DrawLine(bp, m, botY, m + bl, botY); g.DrawLine(bp, m, botY, m, botY - bl);
   g.DrawLine(bp, w - m, botY, w - m - bl, botY); g.DrawLine(bp, w - m, botY, w - m, botY - bl);
  }
  if (showRec) {
   bool dotOn = ((int)(tSec * 2.2)) % 2 == 0;
   if (dotOn) using (SolidBrush rb = new SolidBrush(Color.FromArgb(242, 248, 52, 80))) g.FillEllipse(rb, m + 12, topY + 12, 10, 10);
   using (SolidBrush tb = new SolidBrush(Color.FromArgb(230, 232, 242, 250)))
    g.DrawString("REC", fontHud, tb, m + 28, topY + 10);
  }
  using (SolidBrush tb = new SolidBrush(Color.FromArgb(225, 224, 236, 248))) {
   g.DrawString("CAM-01  LIVE", fontHud, tb, w - m - 122, topY + 10);
   int totalMs = (int)(tSec * 1000);
   string tc = String.Format("{0:00}:{1:00}:{2:00}", totalMs / 60000, (totalMs / 1000) % 60, (totalMs % 1000) * 30 / 1000);
   g.DrawString(tc, fontHud, tb, m + 12, botY - 22);
   g.DrawString("MONITORING", fontHud, tb, w - m - 108, botY - 22);
  }
 }

 void DrawOptionalTopBar(Graphics g, int w, double tSec, Color accent, string actTitle) {
  float barY = 12f;
  RectangleF pill = new RectangleF(108f, barY, Math.Min(295f, w * 0.38f), 28f);
  using (GraphicsPath p = RoundedRect(pill, 9f)) {
   using (SolidBrush bg = new SolidBrush(Color.FromArgb(196, 10, 14, 24))) g.FillPath(bg, p);
   using (Pen pen = new Pen(Color.FromArgb(185, accent.R, accent.G, accent.B), 1.3f)) g.DrawPath(pen, p);
  }
  using (SolidBrush wb = new SolidBrush(Color.FromArgb(238, 240, 248, 255)))
   g.DrawString(actTitle, fontBtn, wb, pill.X + 12, pill.Y + 5);

  BtnExitShow = new RectangleF(w - 208f, barY, 78f, 28f);
  BtnCmd = new RectangleF(w - 294f, barY, 78f, 28f);
  using (GraphicsPath p1 = RoundedRect(BtnCmd, 8f))
  using (GraphicsPath p2 = RoundedRect(BtnExitShow, 8f)) {
   using (SolidBrush bg1 = new SolidBrush(Color.FromArgb(200, 14, 22, 36))) g.FillPath(bg1, p1);
   using (Pen pen1 = new Pen(Color.FromArgb(195, accent.R, accent.G, accent.B), 1.3f)) g.DrawPath(pen1, p1);
   using (SolidBrush bg2 = new SolidBrush(Color.FromArgb(205, 46, 16, 26))) g.FillPath(bg2, p2);
   using (Pen pen2 = new Pen(Color.FromArgb(215, 245, 86, 112), 1.3f)) g.DrawPath(pen2, p2);
  }
  using (SolidBrush tb1 = new SolidBrush(Color.FromArgb(240, 220, 248, 252))) g.DrawString("指令 [T]", fontBtn, tb1, BtnCmd.X + 11, BtnCmd.Y + 5);
  using (SolidBrush tb2 = new SolidBrush(Color.FromArgb(245, 255, 215, 222))) g.DrawString("× 退出", fontBtn, tb2, BtnExitShow.X + 15, BtnExitShow.Y + 5);
 }

 void DrawOptionalLyrics(Graphics g, int w, int hudTopY, double tSec, float beatPulse, Color accent) {
  for (int i = 0; i < lyrics.Length; i++) {
   if (tSec >= lyrics[i].start && tSec < lyrics[i].end) {
    float alpha = Math.Min(1f, Math.Min((float)(tSec - lyrics[i].start) / 0.25f, (float)(lyrics[i].end - tSec) / 0.25f));
    int a = (int)(alpha * 240);
    if (a < 10) return;
    SizeF sJp = g.MeasureString(lyrics[i].jp, fontLyricJp);
    SizeF sZh = g.MeasureString(lyrics[i].zh, fontLyricZh);
    float boxW = Math.Max(sJp.Width, sZh.Width) + 32f;
    float boxH = sJp.Height + sZh.Height + 10f;
    RectangleF r = new RectangleF((w - boxW) * 0.5f, hudTopY - boxH - 10f - beatPulse * 3f, boxW, boxH);
    using (GraphicsPath p = RoundedRect(r, 10f)) {
     using (SolidBrush bg = new SolidBrush(Color.FromArgb((int)(a * 0.72f), 8, 11, 20))) g.FillPath(bg, p);
     using (Pen pen = new Pen(Color.FromArgb((int)(a * 0.85f), accent.R, accent.G, accent.B), 1.3f)) g.DrawPath(pen, p);
    }
    using (SolidBrush bJp = new SolidBrush(Color.FromArgb(a, 248, 252, 255)))
     g.DrawString(lyrics[i].jp, fontLyricJp, bJp, (w - sJp.Width) * 0.5f, r.Y + 4f);
    using (SolidBrush bZh = new SolidBrush(Color.FromArgb((int)(a * 0.88f), Math.Min(255, accent.R + 60), Math.Min(255, accent.G + 60), Math.Min(255, accent.B + 60))))
     g.DrawString(lyrics[i].zh, fontLyricZh, bZh, (w - sZh.Width) * 0.5f, r.Y + sJp.Height + 5f);
    return;
   }
  }
 }

 void DrawFloatingHearts(Graphics g, int w, int h, double tSec, int count, float alpha) {
  for (int i = 0; i < count; i++) {
   double seed = i * 1.6180339;
   float x = (float)(((seed * 317.0 + Math.Sin(tSec * 0.7 + i) * 24.0) % w + w) % w);
   float y = (float)(h - ((tSec * 38.0 + i * 67.0) % (h * 0.88)));
   float sz = 7f + (i % 4) * 3.8f;
   using (GraphicsPath hp = HeartPath(x, y, sz))
   using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(alpha * (110 + (i % 3) * 45)), 245, 95, 165)))
    g.FillPath(b, hp);
  }
 }

 void DrawPetals(Graphics g, int w, float stageFloor, double tSec, int count) {
  for (int i = 0; i < count; i++) {
   double ph = i * 2.17;
   float px = (float)(((i * 97.3 + Math.Sin(tSec * 1.3 + ph) * 42.0) % w + w) % w);
   float py = (float)((tSec * (42.0 + (i % 5) * 9.0) + i * 37.0) % (stageFloor + 10));
   float ang = (float)(tSec * 70.0 + i * 43.0);
   GraphicsState st = g.Save();
   g.TranslateTransform(px, py);
   g.RotateTransform(ang);
   using (SolidBrush pb = new SolidBrush(Color.FromArgb(165 + (i % 3) * 25, 252, 248, 255)))
    g.FillEllipse(pb, -6f, -2.8f, 12f, 5.6f);
   g.Restore(st);
  }
 }

 void DrawSpriteCentered(Graphics g, int idx, float cx, float bottomY, float targetH, float tiltDeg) {
  Bitmap sp = GetSprite(idx);
  if (sp == null) return;
  float scale = targetH / sp.Height;
  float dw = sp.Width * scale, dh = targetH;
  GraphicsState st = g.Save();
  g.TranslateTransform(cx, bottomY);
  if (Math.Abs(tiltDeg) > 0.05f) g.RotateTransform(tiltDeg);
  g.DrawImage(sp, -dw * 0.5f, -dh, dw, dh);
  g.Restore(st);
  HitSprite=sp;
  CharacterHitbox = new RectangleF(cx - dw * 0.45f, bottomY - dh, dw * 0.90f, dh);
 }

 void DrawTintedSprite(Graphics g, int idx, float cx, float bottomY, float targetH, float tiltDeg, bool cyan, float alpha) {
  Bitmap sp = GetSprite(idx);
  if (sp == null) return;
  float dw = sp.Width * targetH / sp.Height;
  ColorMatrix cm = new ColorMatrix();
  cm.Matrix00 = cyan ? 0f : 1f;
  cm.Matrix11 = cyan ? 1f : 0f;
  cm.Matrix22 = 1f;
  cm.Matrix33 = alpha;
  using (ImageAttributes ia = new ImageAttributes()) {
   ia.SetColorMatrix(cm);
   GraphicsState st = g.Save();
   g.TranslateTransform(cx, bottomY);
   if (Math.Abs(tiltDeg) > 0.05f) g.RotateTransform(tiltDeg);
    g.DrawImage(sp, new PointF[] { new PointF(-dw * 0.5f, -targetH), new PointF(dw * 0.5f, -targetH), new PointF(-dw * 0.5f, 0f) }, new RectangleF(0, 0, sp.Width, sp.Height), GraphicsUnit.Pixel, ia);
   g.Restore(st);
  }
 }

 void DrawSpriteRgbSplit(Graphics g, int idx, float cx, float bottomY, float targetH, float tiltDeg, float amount) {
  DrawTintedSprite(g, idx, cx - amount, bottomY + amount * 0.18f, targetH, tiltDeg, false, 0.48f);
  DrawTintedSprite(g, idx, cx + amount, bottomY - amount * 0.18f, targetH, tiltDeg, true, 0.48f);
  DrawSpriteCentered(g, idx, cx, bottomY, targetH, tiltDeg);
 }

 void DrawPeepholeRgbGhost(Graphics g, int idx, float cx, float cy, float r, float amount) {
  Bitmap sp = GetSprite(idx);
  if (sp == null) return;
  for (int pass = 0; pass < 2; pass++) {
   ColorMatrix cm = new ColorMatrix();
   cm.Matrix00 = pass == 0 ? 1f : 0f;
   cm.Matrix11 = pass == 0 ? 0f : 1f;
   cm.Matrix22 = 1f;
   cm.Matrix33 = 0.45f;
   using (ImageAttributes ia = new ImageAttributes()) {
    ia.SetColorMatrix(cm);
    float ox = pass == 0 ? -amount : amount;
    g.DrawImage(sp, new PointF[] { new PointF(cx - r + ox, cy - r), new PointF(cx + r + ox, cy - r), new PointF(cx - r + ox, cy + r) }, new RectangleF(0, 0, sp.Width, sp.Height), GraphicsUnit.Pixel, ia);
   }
  }
 }

 void DrawPeepholeAt(Graphics g, float cx, float cy, float baseR, double tSec, AudioAnalyzer analyzer, int spIdx, bool rainbowRing, bool cloudPuffs, float beatPulse) {
  float r = baseR; // Steady rim & eye image: beatPulse drives only outer glow / rainbow ring!
  Bitmap sp = GetSprite(spIdx);
  if (sp == null) return;

  if (rainbowRing) {
   Color[] cols = {
    Color.FromArgb(232, 65, 240, 245),
    Color.FromArgb(232, 255, 75, 180),
    Color.FromArgb(232, 255, 220, 65),
    Color.FromArgb(228, 255, 125, 55)
   };
   for (int c = 0; c < cols.Length; c++) {
    PointF[] pts = new PointF[48];
    for (int i = 0; i < pts.Length; i++) {
     double ang = i * (2 * Math.PI / pts.Length) + tSec * (1.45 + c * 0.35);
     float wobble = (float)Math.Sin(ang * 5.0 + tSec * 6.2 + c * 1.7) * (r * 0.068f + beatPulse * 6.5f);
     float rr = r + 5f + c * 4.5f + wobble;
     pts[i] = new PointF(cx + (float)Math.Cos(ang) * rr, cy + (float)Math.Sin(ang) * rr);
    }
    using (Pen pen = new Pen(cols[c], 3.4f)) g.DrawClosedCurve(pen, pts);
   }
  } else {
   using (Pen glow = new Pen(Color.FromArgb((int)(155 + beatPulse * 90), 82, 224, 232), 4.8f + beatPulse * 3.2f))
    g.DrawEllipse(glow, cx - r - 2, cy - r - 2, (r + 2) * 2, (r + 2) * 2);
  }
  g.DrawImage(sp, cx - r, cy - r, r * 2, r * 2);
  using (Pen rim = new Pen(Color.FromArgb(235, 36, 42, 56), 4.2f))
   g.DrawEllipse(rim, cx - r, cy - r, r * 2, r * 2);
  if (cloudPuffs) {
   for (int i = 0; i < 4; i++) {
    double ang = tSec * 0.95 + i * Math.PI * 0.5;
    float bx = cx + (float)Math.Cos(ang) * (r * 0.94f);
    float by = cy + (float)Math.Sin(ang) * (r * 0.94f);
    using (SolidBrush wb = new SolidBrush(Color.FromArgb(235, 248, 252, 255))) {
     g.FillEllipse(wb, bx - 14, by - 10, 20, 18);
     g.FillEllipse(wb, bx - 2, by - 14, 22, 20);
     g.FillEllipse(wb, bx + 6, by - 8, 16, 15);
    }
   }
   if (rainbowRing) {
    Color[] drops = { Color.FromArgb(225, 255, 215, 70), Color.FromArgb(225, 80, 240, 245), Color.FromArgb(225, 255, 95, 175) };
    for (int d = 0; d < 6; d++) {
     double da = tSec * 1.4 + d * (Math.PI / 3.0);
     float dx = cx + (float)Math.Cos(da) * (r * 1.24f);
     float dy = cy + (float)Math.Sin(da) * (r * 1.18f);
     using (SolidBrush db = new SolidBrush(drops[d % drops.Length]))
      g.FillEllipse(db, dx - 5, dy - 5, 10, 10);
    }
   } else {
    DrawSparkleStar(g, cx - r * 0.85f, cy - r * 0.72f, 11f + beatPulse * 4f, Color.FromArgb(240, 195, 255, 255));
    DrawSparkleStar(g, cx + r * 0.82f, cy + r * 0.68f, 9f + beatPulse * 4f, Color.FromArgb(240, 255, 245, 185));
   }
  }
  HitSprite=null;
  CharacterHitbox = new RectangleF(cx - r, cy - r, r * 2, r * 2);
 }

 // Computes tight foreground position & window rectangle for 3-layer sandwich mode (style==3)
 public ForegroundPlan ComputeForegroundPlan(int w, int h, double trueSec, int interactiveMode) {
  return interactiveMode==0?LivePlan(w,h,trueSec):ComputePlanCue(w,h,ToCueSec(trueSec),interactiveMode);
 }

 ForegroundPlan ComputePlanCue(int w, int h, double tSec, int interactiveMode) {
  int hudH = CalcHudHeight(h);
  float playH = h - hudH;
  ForegroundPlan plan = new ForegroundPlan {
   FullScreen = false,
   IsPeephole = false,
   CenterX = w * 0.5f,
   BottomY = playH - 8f,
   TargetH = playH * 0.76f,
   CenterY = playH * 0.48f
  };

  if (interactiveMode == 7 || interactiveMode == 6 || interactiveMode == 1) {
   plan.FullScreen = true;
   plan.TightBounds = new Rectangle(0, 0, w, h);
   return plan;
  }
  if (interactiveMode == 5) {
   plan.TargetH = playH * 0.74f;
   plan.CenterY = plan.BottomY - plan.TargetH * 0.5f;
   plan.TightBounds = new Rectangle(0, 0, w, h);
   plan.FullScreen = true;
   return plan;
  }
  if (interactiveMode == 0) {
   double songSec = SourceSecFromCue(tSec);
   if (tSec >= Act4Start && tSec < Act5Start) { plan.FullScreen = true; plan.TightBounds = new Rectangle(0, 0, w, h); return plan; }
   if (tSec >= Act8Start && tSec < Act9Start) { plan.FullScreen = true; plan.TightBounds = new Rectangle(0, 0, w, h); return plan; }
   if (tSec >= Act7Start && songSec < 115.60) { plan.FullScreen = true; plan.TightBounds = new Rectangle(0, 0, w, h); return plan; }
   if (songSec >= 87.70 && tSec < Act6Start) { plan.FullScreen = true; plan.TightBounds = new Rectangle(0, 0, w, h); return plan; }
   if (songSec >= 159.36 && tSec < Act10Start) { plan.FullScreen = true; plan.TightBounds = new Rectangle(0, 0, w, h); return plan; }

   if (songSec >= 33.39 && songSec < 35.43) {
    float lift = (float)Math.Sin((songSec - 33.39) / 2.04 * Math.PI) * playH * 0.14f;
    plan.BottomY = playH - 8f - lift;
   }
   if (songSec >= 36.80 && songSec < 38.18) plan.CenterX = w * 0.76f;
   if (tSec >= Act3Start && tSec < Act4Start) {
    plan.IsPeephole = !((songSec >= 54.93 && songSec < 55.83) || (songSec >= 70.21 && songSec < 72.00));
    if (plan.IsPeephole) {
     plan.TargetH = Math.Min(w, h) * 0.44f;
     plan.CenterY = playH * 0.48f;
     if (songSec >= 64.30 && songSec < 65.66) plan.CenterX = w * 0.72f;
    }
   } else if (tSec >= Act6Start && tSec < Act7Start) {
    plan.IsPeephole = true;
    plan.TargetH = Math.Min(w, h) * 0.46f;
    double[] ts = { 99.50, 105.20, 107.92, 110.65 };
    float[] xs = { 0.50f, 0.65f, 0.35f, 0.50f };
    float[] ys = { 0.49f, 0.50f, 0.48f, 0.49f };
    PointF pt = SmoothWaypoints(songSec, ts, xs, ys, 0.24);
    plan.CenterX = w * pt.X;
    plan.CenterY = playH * pt.Y;
   } else if (tSec >= Act9Start && songSec < 159.36) {
    plan.IsPeephole = true;
    plan.TargetH = Math.Min(w, h) * 0.46f;
    double[] ts = { 146.50, 150.73, 153.45, 156.18 };
    float[] xs = { 0.50f, 0.66f, 0.34f, 0.50f };
    float[] ys = { 0.49f, 0.41f, 0.54f, 0.49f };
    PointF pt = SmoothWaypoints(songSec, ts, xs, ys, 0.24);
    plan.CenterX = w * pt.X;
    plan.CenterY = playH * pt.Y;
   }
  }

  int pad = plan.IsPeephole ? 96 : 120;
  int boxW = Math.Min(w, Math.Max(360, (int)Math.Ceiling(plan.TargetH * (plan.IsPeephole ? 1.38f : 1.05f)) + pad));
  int boxH = Math.Min(h, Math.Max(380, (int)Math.Ceiling(plan.TargetH) + pad + 40));
  int bx = Math.Max(0, Math.Min(w - boxW, (int)Math.Round(plan.CenterX - boxW * 0.5f)));
  int by = plan.IsPeephole
   ? Math.Max(0, Math.Min(h - boxH, (int)Math.Round(plan.CenterY - boxH * 0.5f)))
   : Math.Max(0, Math.Min(h - boxH, (int)Math.Round(plan.BottomY - boxH + 40)));
  plan.TightBounds = new Rectangle(bx, by, boxW, boxH);
  return plan;
 }

 // === LAYER 1: BACKGROUND WALLPAPER STAGE (WorkerW / Progman behind real desktop icons!) ===
 public void RenderBackground(Graphics g, int w, int h, long elapsedMs, PointF relCursor, int interactiveMode, AudioAnalyzer analyzer, bool opaqueBg) {
  g.SmoothingMode = SmoothingMode.AntiAlias;
  g.InterpolationMode = InterpolationMode.HighQualityBilinear;
  g.PixelOffsetMode = PixelOffsetMode.HighQuality;
  BtnCmd = RectangleF.Empty;
  BtnExitShow = RectangleF.Empty;

  double realSec = elapsedMs / 1000.0;
  double tSec = ToCueSec(realSec);
  float beatPulse = Math.Max(analyzer != null ? analyzer.BeatPulse : 0f, TimelineBeatPulse(realSec));
  int beatCount = BeatIndex(realSec);
  int hudH = CalcHudHeight(h);
  float playH = h - hudH;
  Color accent = AccentForTime(tSec);

  if (interactiveMode == 5) accent = Color.FromArgb(244, 212, 122);
  else if (interactiveMode == 6) accent = Color.FromArgb(255, 86, 178);
  else if (interactiveMode == 1) accent = Color.FromArgb(172, 116, 250);
  else if (interactiveMode == 4) {
   g.Clear(Color.Transparent);
   DrawMikuWorldHudThemed(g, w, h, tSec, analyzer, 1f, Color.FromArgb(72, 230, 225), true);
   return;
  }

  // Dark vertical-grooved surveillance studio wall
  if (opaqueBg) {
   using (SolidBrush baseWall = new SolidBrush(Color.FromArgb(255, 10, 12, 20)))
    g.FillRectangle(baseWall, 0, 0, w, h);
   // Subtle vertical studio grooves + scanline atmosphere
   using (Pen groove = new Pen(Color.FromArgb(26, 48, 62, 86), 1.5f)) {
    for (int x = 0; x < w; x += 28) g.DrawLine(groove, x, 0, x, playH);
   }
   using (LinearGradientBrush floorGlow = new LinearGradientBrush(
    new PointF(0, playH - h * 0.28f), new PointF(0, playH),
    Color.FromArgb(0, accent.R, accent.G, accent.B),
    Color.FromArgb((int)(42 + beatPulse * 24), accent.R, accent.G, accent.B))) {
    g.FillRectangle(floorGlow, 0, playH - h * 0.28f, w, h * 0.28f);
   }
  }

  if(opaqueBg && Decorated && (interactiveMode==0||interactiveMode==1||interactiveMode==5||interactiveMode==6))
   DrawScenery(g,w,h,realSec,interactiveMode);
  if (interactiveMode == 1) {
   for (int i = 0; i < 18; i++) DrawCamMonitor(g, cams[i], w, h, relCursor, tSec, 1f, beatPulse, beatCount, false);
   DrawTargetReticle(g, relCursor, w, h, beatPulse);
   DrawViewfinderChrome(g, w, h, tSec, accent, true);
   DrawMikuWorldHudThemed(g, w, h, tSec, analyzer, 1f, accent, false);
   return;
  }
  if (interactiveMode == 5) {
   DrawGoldenRays(g, w, playH, tSec, beatPulse);
   DrawPetals(g, w, playH, tSec, 36);
   DrawViewfinderChrome(g, w, h, tSec, accent, true);
   DrawMikuWorldHudThemed(g, w, h, tSec, analyzer, 1f, accent, false);
   return;
  }
  if (interactiveMode == 6) {
   DrawFloatingHearts(g, w, (int)playH, tSec, 18, 0.85f);
   double bMod = realSec % 5.5;
   float blink = bMod > 5.22 ? (float)Math.Sin((bMod - 5.22) / 0.28 * Math.PI) : 0f;
   PointF eye=PositionEye(w,h,StandaloneLens(w,h),w*.19f,h*.15f);
   float hx=eye.X,hy=eye.Y;
   PointF aim=LookAt(StandaloneLens(w,h),hx,hy,Fit(w,h));
   float extent=FitEye(hy,w,h,h*.15f);
   Eyelids(g,hx,hy,w*.19f*extent,h*.15f*extent,aim,blink,true,true);
   DrawViewfinderChrome(g, w, h, tSec, accent, true);
   DrawMikuWorldHudThemed(g, w, h, tSec, analyzer, 1f, accent, false);
   return;
  }

  StageBack(g,w,h,realSec,relCursor,beatPulse);
  // Centered horizontal CRT power-off scanline behind Miku (Act 10)!
  if (realSec >= 174.56) {
   using (SolidBrush off = new SolidBrush(Color.FromArgb(250, 0, 0, 0))) g.FillRectangle(off, 0, 0, w, playH);
   if (realSec < 175.10) {
    float u = Math.Max(0f, Math.Min(1f, (float)((realSec - 174.56) / 0.54)));
    float lineH = Math.Max(2.5f, (playH * 0.25f) * (1f - Math.Min(1f, u * 1.45f)));
    float lineW = (w * 0.88f) * (1f - u);
    if (lineW > 2f) {
     int alpha = (int)((1f - u * 0.65f) * 245);
     using (SolidBrush glow = new SolidBrush(Color.FromArgb(alpha / 3, 180, 245, 255)))
      g.FillRectangle(glow, w * 0.5f - lineW * 0.5f, playH * 0.50f - lineH, lineW, lineH * 2f);
     using (SolidBrush beam = new SolidBrush(Color.FromArgb(alpha, 248, 252, 255)))
      g.FillRectangle(beam, w * 0.5f - lineW * 0.5f, playH * 0.50f - lineH * 0.5f, lineW, lineH);
    }
   }
  }

  LiveHud(g,w,h,realSec,analyzer,accent);
  if (ShowExtraHud) {
   DrawOptionalTopBar(g, w, tSec, accent, "MONITORING · STUDIO 4.9");
   DrawOptionalLyrics(g, w, (int)playH, tSec, beatPulse, accent);
  }
 }

 void DrawGoldenRays(Graphics g, int w, float stageFloor, double tSec, float beatPulse) {
  float apexX = w * 0.5f, apexY = -20f;
  for (int i = -3; i <= 3; i++) {
   float spread = (float)(i * w * 0.115f + Math.Sin(tSec * 0.6 + i) * 18f);
   float rayW = w * 0.048f;
   PointF[] poly = {
    new PointF(apexX - 18f, apexY),
    new PointF(apexX + 18f, apexY),
    new PointF(apexX + spread + rayW, stageFloor + 20f),
    new PointF(apexX + spread - rayW, stageFloor + 20f)
   };
   using (LinearGradientBrush lg = new LinearGradientBrush(
    new PointF(apexX, 0), new PointF(apexX, stageFloor),
    Color.FromArgb((int)(56 + beatPulse * 24), 255, 250, 232),
    Color.FromArgb(4, 255, 245, 215))) {
    g.FillPolygon(lg, poly);
   }
  }
 }

 // Draws Act 4 (73.9 .. 86.4s): Pupil blackout + rotating stage lettering + live recursive CRT desktop zoom!
 void DrawAct4EyeTunnel(Graphics g, int w, int h, double tSec, float beatPulse, Bitmap desktopSnapshot, PointF mouse) {
  double sourceSec = SourceSecFromCue(tSec);
  float cx = w * 0.5f, cy = h * 0.46f;
  if (sourceSec < 74.07) {
   float u = (float)((sourceSec - 72.0) / 2.07);
   float r = Math.Min(w, h) * (0.24f + u * u * 0.45f);
   int spIdx = (sourceSec < 73.16) ? 29 : 30;
   DrawPeepholeAt(g, cx, cy, r, tSec, null, spIdx, false, false, beatPulse);
   return;
  }
  if (sourceSec < 75.20) {
   float u = (float)((sourceSec - 74.07) / 1.13);
   float maxR = (float)Math.Sqrt(w * w + h * h) * 0.62f;
   float r = Math.Min(w, h) * 0.25f + (float)Math.Pow(u, 2.2) * maxR;
   using (SolidBrush dark = new SolidBrush(Color.FromArgb((int)Math.Min(255, 160 + u * 95), 0, 0, 0)))
    g.FillEllipse(dark, cx - r, cy - r, r * 2, r * 2);
   using (Pen iris = new Pen(Color.FromArgb((int)((1f - u * 0.5f) * 210), 68, 165, 198), Math.Max(4f, 38f * (1f - u * 0.5f))))
    g.DrawEllipse(iris, cx - r - 10, cy - r - 10, (r + 10) * 2, (r + 10) * 2);
   return;
  }

  // 75.20 .. 85.50s: recursive tunnel with rotating kana and CRT desktop zoom.
  float uZoom = Math.Max(0f, Math.Min(1f, (float)((sourceSec - 75.20) / 10.30)));
  g.Clear(Color.FromArgb(255, 4, 4, 8));

  // Concentric purple iris rings
  for (int i = 0; i < 6; i++) {
   float rr = Math.Min(w, h) * (0.19f + i * 0.085f + (float)Math.Sin(tSec * 2.5 + i) * 0.008f) * (1f + uZoom * 0.35f);
   int al = Math.Max(22, 130 - i * 18);
   using (Pen p = new Pen(Color.FromArgb(al, 152, 72, 208), 3.2f))
    g.DrawEllipse(p, cx - rr, cy - rr, rr * 2, rr * 2);
  }
  // Streaming outer miniature eyeballs
  for (int e = 0; e < 10; e++) {
   double ang = e * (2.0 * Math.PI / 10.0) + tSec * 0.25;
   float er = Math.Min(w, h) * (0.38f + ((e % 3) * 0.07f));
   float ex = cx + (float)Math.Cos(ang) * er * 1.35f;
   float ey = cy + (float)Math.Sin(ang) * er;
   PointF aim=MouseLook(mouse,ex,ey,48*Fit(w,h));
   SmallEye(g, ex, ey, 14*Fit(w,h), 9*Fit(w,h), aim, 0f, .82f, false);
  }
  // Rotating neon pink/cyan stage lettering ring
  float kanaR = Math.Min(w, h) * (0.33f + uZoom * 0.22f);
  for (int k = 0; k < tunnelKana.Length; k++) {
   double ang = k * (2.0 * Math.PI / tunnelKana.Length) + tSec * 0.75;
   float kx = cx + (float)Math.Cos(ang) * kanaR;
   float ky = cy + (float)Math.Sin(ang) * kanaR;
   Color kc = (k % 2 == 0) ? Color.FromArgb(242, 255, 102, 198) : Color.FromArgb(242, 82, 238, 250);
   using (SolidBrush kb = new SolidBrush(kc))
    g.DrawString(tunnelKana[k], fontKana, kb, kx - 16f, ky - 18f);
  }

  if(uZoom<.32f){
   float radius=h*.282f;
   Iris(g,w*.5f,h*.5f,radius,tSec,.55f);
   return;
  }
  uZoom=Sat((uZoom-.32)/.68);
  // Recursive barrel-curved CRT screen zooming out from pupil center back to real desktop!
  float sc = 0.08f + (float)Math.Pow(uZoom, 1.03) * 0.92f;
  float dw = w * sc;
  float dh = h * sc;
  RectangleF crtRect = new RectangleF(cx - dw * 0.5f, h * 0.5f - dh * 0.5f, dw, dh);
  // Subtle rounded CRT screen path
  float rad = Math.Max(10f, 44f * (1f - uZoom * 0.85f));
  using (GraphicsPath crt = RoundedRect(crtRect, rad)) {
   GraphicsState cl = g.Save();
   g.SetClip(crt, CombineMode.Intersect);
   if (desktopSnapshot != null) {
    g.DrawImage(desktopSnapshot, crtRect); DrawPeepholeAt(g,cx,h*.5f,dh*.19f,tSec,null,27,false,false,beatPulse);
   } else {
    using (SolidBrush fb = new SolidBrush(Color.FromArgb(255, 16, 22, 34))) g.FillRectangle(fb, crtRect);
    DrawPeepholeAt(g, cx, h * 0.5f, Math.Max(18f, dh * 0.19f), tSec, null, 27, false, false, beatPulse);
   }
   using (Pen scan = new Pen(Color.FromArgb(24, 0, 0, 0), 1f)) {
    for (float y = crtRect.Y; y < crtRect.Bottom; y += 4f) g.DrawLine(scan, crtRect.X, y, crtRect.Right, y);
   }
   g.Restore(cl);
   using (Pen rim = new Pen(Color.FromArgb(235, 185, 225, 255), Math.Max(2f, 4.5f * (1f - uZoom * 0.5f))))
    g.DrawPath(rim, crt);
  }
 }

 // === LAYER 2: FOREGROUND TOPMOST CHARACTER / PEEPHOLE / EFFECTS ===
 // Draws in full-screen coordinates translated by (-windowBounds.X, -windowBounds.Y) for perfect alignment!
 public void RenderForeground(
  Graphics g,
  Rectangle fullBounds,
  Rectangle windowBounds,
  long elapsedMs,
  PointF relCursor,
  int interactiveMode,
  AudioAnalyzer analyzer,
  string overrideSpeech,
  float speechRemainSec,
  Bitmap desktopSnapshot,
  float clickRipplePhase,
  PointF clickRippleCenter,
  bool forceShyPoke
 ) {
  g.SmoothingMode = SmoothingMode.AntiAlias;
  g.InterpolationMode = InterpolationMode.HighQualityBicubic;
  g.PixelOffsetMode = PixelOffsetMode.HighQuality;
  HitSprite = null; CharacterHitbox = RectangleF.Empty;

  GraphicsState tr = g.Save();
  g.TranslateTransform(-(windowBounds.X - fullBounds.X), -(windowBounds.Y - fullBounds.Y));

  int w = fullBounds.Width;
  int h = fullBounds.Height;
  int hudH = CalcHudHeight(h);
  float playH = h - hudH;
  double realSec = elapsedMs / 1000.0;
  double tSec = ToCueSec(realSec);
  float beatPulse = Math.Max(analyzer != null ? analyzer.BeatPulse : 0f, TimelineBeatPulse(realSec));
  int beatCount = BeatIndex(realSec);
  bool mouthOpen = (beatCount & 1) == 0;
  float bob = (float)Math.Sin(tSec * 4.4) * 3.8f - beatPulse * 5.2f;

  // Interactive standalone modes
  if (interactiveMode == 7) {
   // Command Summon ("来啦，看我的！") -> cyan energy orb -> wink!
   float u = Math.Min(1f, (float)(tSec / 1.65));
   float cx = w * 0.5f, cy = h * 0.52f;
   float r = Math.Min(w, h) * (0.12f + u * 0.25f);
   using (Pen glow = new Pen(Color.FromArgb((int)((1f - u * 0.45f) * 230), 76, 248, 242), 6f + beatPulse * 4f))
    g.DrawEllipse(glow, cx - r, cy - r, r * 2, r * 2);
   if (u >= 0.48f && u < 0.78f) {
    // Glowing energy orb morph flash!
    float ou = (u - 0.48f) / 0.30f;
    float orad = 28f + (float)Math.Sin(ou * Math.PI) * 95f;
    using (SolidBrush orb = new SolidBrush(Color.FromArgb(225, 165, 255, 252)))
     g.FillEllipse(orb, cx - orad, cy - orad, orad * 2, orad * 2);
   } else {
    int spIdx = (u < 0.48f) ? 2 : 3;
    DrawSpriteCentered(g, spIdx, cx, h * 0.86f - (float)Math.Sin(u * Math.PI) * 20f, h * 0.58f, (float)Math.Sin(tSec * 12.0) * 3.5f);
   }
   DrawBorderlessGlitchSpeech(g, "来啦，看我的！", cx, h * 0.26f, 1.65f - (float)tSec);
   g.Restore(tr);
   return;
  }
  if (interactiveMode == 2) {
   DrawPeepholeAt(g, w * 0.5f, h * 0.5f, Math.Min(w, h) * 0.42f, tSec, analyzer, 28, false, true, beatPulse);
   g.Restore(tr); return;
  }
  if (interactiveMode == 3) {
   int[] cycle = { 10, 11, 14, 15 };
   DrawSpriteCentered(g, cycle[((int)(tSec * 1.4)) % cycle.Length], w * 0.5f, h * 0.96f + bob, h * 0.88f, 0f);
   g.Restore(tr); return;
  }
  if (interactiveMode==1 || interactiveMode==5) g.TranslateTransform(ManualShift.X,ManualShift.Y);
  if (interactiveMode == 1) {
   DrawPeepholeAt(g, w * 0.5f, playH * 0.48f, Math.Min(w, h) * 0.22f, tSec, analyzer, 28, false, true, beatPulse);
   g.Restore(tr); return;
  }
  if (interactiveMode == 5) {
   DrawSpriteCentered(g, mouthOpen ? 36 : 37, w * 0.5f, playH - 8f + bob * 0.6f, playH * 0.74f, 0f);
   g.Restore(tr); return;
  }
  if (interactiveMode == 6) {
   PointF lens=StandaloneLens(w,h);
   DrawPeepholeAt(g, lens.X, lens.Y, Math.Min(w, h) * 0.23f, tSec, analyzer, 34, true, true, beatPulse);
   g.Restore(tr); return;
  }

  DrawReference(g,w,h,realSec,desktopSnapshot,forceShyPoke,beatPulse,relCursor);
  if (clickRipplePhase > 0f && clickRipplePhase < 1f) {
   float rr = 22f + clickRipplePhase * 110f;
   int ra = (int)((1f - clickRipplePhase) * 240);
   using (Pen rpen = new Pen(Color.FromArgb(ra, 255, 255, 255), 3.4f * (1f - clickRipplePhase * 0.5f)))
    g.DrawEllipse(rpen, clickRippleCenter.X - rr, clickRippleCenter.Y - rr, rr * 2, rr * 2);
   using (Pen gpen = new Pen(Color.FromArgb((int)(ra * 0.65f), 255, 115, 190), 5.0f))
    g.DrawEllipse(gpen, clickRippleCenter.X - rr * 0.8f, clickRippleCenter.Y - rr * 0.8f, rr * 1.6f, rr * 1.6f);
  }

  // Floating borderless speech (poke reaction or scripted iconic line)
  if (!String.IsNullOrEmpty(overrideSpeech)) {
   float sx = CharacterHitbox.IsEmpty ? (w * 0.5f) : (CharacterHitbox.X + CharacterHitbox.Width * 0.5f);
   float sy = CharacterHitbox.IsEmpty ? (h * 0.22f) : (CharacterHitbox.Y - 12f);
   DrawBorderlessGlitchSpeech(g, overrideSpeech, sx, sy, speechRemainSec);
  }

  g.Restore(tr);
 }

 // Convenience composite renderer for style==1, style==2, and QA contact sheets!
 public void RenderComposite(Graphics g, int w, int h, long elapsedMs, PointF relCursor, int interactiveMode, AudioAnalyzer analyzer, string overrideSpeech, float speechRemainSec, Bitmap desktopSnapshot) {
  RenderBackground(g, w, h, elapsedMs, relCursor, interactiveMode, analyzer, true);
  RenderForeground(g, new Rectangle(0, 0, w, h), new Rectangle(0, 0, w, h), elapsedMs, relCursor, interactiveMode, analyzer, overrideSpeech, speechRemainSec, desktopSnapshot, 0f, PointF.Empty, false);
 }

 public void Dispose() {
  ReleaseScenery();disc.Dispose();panelImage.Dispose();
  if (sprites != null) for (int i = 0; i < sprites.Length; i++) if (sprites[i] != null) sprites[i].Dispose();
  if (fontHud != null) fontHud.Dispose();
  if (fontCam != null) fontCam.Dispose();
  if (fontBig != null) fontBig.Dispose();
  if (fontKana != null) fontKana.Dispose();
  if (fontTiny != null) fontTiny.Dispose();
  if (fontBpm != null) fontBpm.Dispose();
  if (fontSpeech != null) fontSpeech.Dispose();
  if (fontLyricJp != null) fontLyricJp.Dispose();
  if (fontLyricZh != null) fontLyricZh.Dispose();
  if (fontBtn != null) fontBtn.Dispose();
  if (fontOsd != null) fontOsd.Dispose();
  if (fontCallig != null) fontCallig.Dispose();
 }
}
