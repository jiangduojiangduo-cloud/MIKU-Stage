using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

class TetrisStage : IDisposable {
 const int Cols = 10, Rows = 20;
 int[,] board = new int[Rows, Cols];
 int[,] iconBoard = new int[Rows, Cols]; // bound desktop icon ID per cell (-1 = none)
 int curType, curRot, curX, curY;
 int curIconId = -1;
 int nextIconCursor = 0;
 int maxDesktopIcons = 16;
 int nextType;
 int score = 18902;
 int linesCleared = 0;
 int level = 1;
 int lastBeatSeen = -1;
 double fallbackAcc = 0;
 double clearFlash = 0;
 // Defeat sequence: 0=playing, 1=drooped sit (1.0s), 2=cyan laser teleport beam (1.1s), 3=surrender speech (4.5s)
 int defeatPhase = 0;
 double defeatTimer = 0;
 bool defeatSfxFired = false;
 bool surrenderVoiceFired = false;

 int[] clearingRows = new int[0];
 bool autoPlay = true;
 int aiTargetX = 3, aiTargetRot = 0;
 bool aiComputed = false;
 Random rng = new Random(20261225);

 Font fontScore, fontLabel, fontSmall, fontPill;

 public RectangleF BtnClose;
 public RectangleF HoldingBoxRect;
 public int ActiveIconIndex = -1;
 public PointF ActiveIconPos = PointF.Empty;
 public int[] LockedIconIds = new int[0];
 public PointF[] LockedIconPos = new PointF[0];
 public bool InDefeatSequence { get { return defeatPhase > 0; } }
 public int DefeatPhase { get { return defeatPhase; } }
 public bool IconsVisible = false;

 static readonly Color[] pieceColors = {
  Color.Transparent,
  Color.FromArgb(245, 62, 235, 235),  // I - cyan
  Color.FromArgb(245, 250, 218, 72),  // O - yellow
  Color.FromArgb(245, 195, 96, 245),  // T - purple
  Color.FromArgb(245, 86, 232, 126),  // S - green
  Color.FromArgb(245, 245, 84, 112),  // Z - red
  Color.FromArgb(245, 78, 152, 250),  // J - blue
  Color.FromArgb(245, 250, 160, 68)   // L - orange
 };

 static readonly int[,,,] shapes = {
  {{{0,1},{1,1},{2,1},{3,1}}, {{2,0},{2,1},{2,2},{2,3}}, {{0,2},{1,2},{2,2},{3,2}}, {{1,0},{1,1},{1,2},{1,3}}},
  {{{1,0},{2,0},{1,1},{2,1}}, {{1,0},{2,0},{1,1},{2,1}}, {{1,0},{2,0},{1,1},{2,1}}, {{1,0},{2,0},{1,1},{2,1}}},
  {{{1,0},{0,1},{1,1},{2,1}}, {{1,0},{1,1},{2,1},{1,2}}, {{0,1},{1,1},{2,1},{1,2}}, {{1,0},{0,1},{1,1},{1,2}}},
  {{{1,0},{2,0},{0,1},{1,1}}, {{1,0},{1,1},{2,1},{2,2}}, {{1,1},{2,1},{0,2},{1,2}}, {{0,0},{0,1},{1,1},{1,2}}},
  {{{0,0},{1,0},{1,1},{2,1}}, {{2,0},{1,1},{2,1},{1,2}}, {{0,1},{1,1},{1,2},{2,2}}, {{1,0},{0,1},{1,1},{0,2}}},
  {{{0,0},{0,1},{1,1},{2,1}}, {{1,0},{2,0},{1,1},{1,2}}, {{0,1},{1,1},{2,1},{2,2}}, {{1,0},{1,1},{0,2},{1,2}}},
  {{{2,0},{0,1},{1,1},{2,1}}, {{1,0},{1,1},{1,2},{2,2}}, {{0,1},{1,1},{2,1},{0,2}}, {{0,0},{1,0},{1,1},{1,2}}}
 };

 public int Score { get { return score; } }
 public int Lines { get { return linesCleared; } }
 public bool AutoPlay { get { return autoPlay; } set { autoPlay = value; aiComputed = false; } }

 public TetrisStage() {
  fontScore = new Font("Consolas", 24f, FontStyle.Bold);
  fontLabel = new Font("Consolas", 10.5f, FontStyle.Bold);
  fontSmall = new Font("Consolas", 9f, FontStyle.Regular);
  fontPill = new Font("Consolas", 13f, FontStyle.Bold);
  ResetGame();
 }

 public void SetDesktopIconCount(int count) {
  maxDesktopIcons = Math.Max(0, count);
 }

 public void ResetGame() {
  Array.Clear(board, 0, board.Length);
  for (int r = 0; r < Rows; r++)
   for (int c = 0; c < Cols; c++)
    iconBoard[r, c] = -1;
  int[] seedCols = { 0, 1, 2, 4, 5, 6, 7, 9 };
  for (int i = 0; i < seedCols.Length; i++) board[Rows - 1, seedCols[i]] = (i % 7) + 1;
  int[] seedRow2 = { 0, 1, 5, 6, 7 };
  for (int i = 0; i < seedRow2.Length; i++) board[Rows - 2, seedRow2[i]] = ((i + 3) % 7) + 1;
  score = 18902;
  linesCleared = 0;
  level = 1;
  clearFlash = 0;
  defeatPhase = 0;
  defeatTimer = 0;
  defeatSfxFired = false;
  surrenderVoiceFired = false;
  nextIconCursor = 0;
  nextType = rng.Next(0, 7);
  SpawnPiece();
 }

 int PickFreeIconId() {
  if (maxDesktopIcons <= 0) return -1;
  for (int attempt = 0; attempt < maxDesktopIcons; attempt++) {
   int cand = (nextIconCursor + attempt) % maxDesktopIcons;
   bool used = false;
   for (int r = 0; r < Rows && !used; r++)
    for (int c = 0; c < Cols; c++)
     if (iconBoard[r, c] == cand) { used = true; break; }
   if (!used) {
    nextIconCursor = (cand + 1) % maxDesktopIcons;
    return cand;
   }
  }
  return -1;
 }

 void SpawnPiece() {
  curType = nextType;
  nextType = rng.Next(0, 7);
  curRot = 0;
  curX = 3;
  curY = 0;
  curIconId = PickFreeIconId();
  ActiveIconIndex = curIconId;
  aiComputed = false;
  if (!CanPlace(curType, curRot, curX, curY)) {
   // Trigger full 3-phase classic Miku defeat -> cyan laser beam -> surrender speech!
   defeatPhase = 1;
   defeatTimer = 0;
   defeatSfxFired = false;
   surrenderVoiceFired = false;
   curIconId = -1;
   ActiveIconIndex = -1;
  }
 }

 public void TriggerDefeatDemo() {
  defeatPhase = 1;
  defeatTimer = 0;
  defeatSfxFired = false;
  surrenderVoiceFired = false;
  curIconId = -1;
 }

 bool CanPlace(int type, int rot, int px, int py) {
  for (int i = 0; i < 4; i++) {
   int x = px + shapes[type, rot, i, 0];
   int y = py + shapes[type, rot, i, 1];
   if (x < 0 || x >= Cols || y >= Rows) return false;
   if (y >= 0 && board[y, x] != 0) return false;
  }
  return true;
 }

 void ComputeAiPlan() {
  double bestScore = -1e9;
  int bestX = curX, bestRot = curRot;
  for (int rot = 0; rot < 4; rot++) {
   for (int px = -2; px < Cols + 1; px++) {
    if (!CanPlace(curType, rot, px, 0)) continue;
    int py = 0;
    while (CanPlace(curType, rot, px, py + 1)) py++;
    int[,] sim = (int[,])board.Clone();
    for (int i = 0; i < 4; i++) {
     int x = px + shapes[curType, rot, i, 0];
     int y = py + shapes[curType, rot, i, 1];
     if (y >= 0 && y < Rows && x >= 0 && x < Cols) sim[y, x] = curType + 1;
    }
    int complete = 0;
    for (int r = 0; r < Rows; r++) {
     bool full = true;
     for (int c = 0; c < Cols; c++) if (sim[r, c] == 0) { full = false; break; }
     if (full) complete++;
    }
    int aggHeight = 0, holes = 0, bump = 0, prevH = -1;
    for (int c = 0; c < Cols; c++) {
     int h = 0; bool seen = false;
     for (int r = 0; r < Rows; r++) {
      if (sim[r, c] != 0) {
       if (!seen) { h = Rows - r; seen = true; }
      } else if (seen) holes++;
     }
     aggHeight += h;
     if (prevH >= 0) bump += Math.Abs(h - prevH);
     prevH = h;
    }
    double val = complete * 1.85 - aggHeight * 0.51 - holes * 0.92 - bump * 0.22;
    if (val > bestScore) { bestScore = val; bestX = px; bestRot = rot; }
   }
  }
  aiTargetX = bestX;
  aiTargetRot = bestRot;
  aiComputed = true;
 }

 public bool HandleKey(Keys key) {
  if (defeatPhase > 0) {
   if (key == Keys.R) { ResetGame(); return true; }
   return false;
  }
  if (key == Keys.A) { autoPlay = !autoPlay; aiComputed = false; return true; }
  if (key == Keys.R) { ResetGame(); return true; }
  if (key == Keys.Left) { autoPlay = false; if (CanPlace(curType, curRot, curX - 1, curY)) curX--; return true; }
  if (key == Keys.Right) { autoPlay = false; if (CanPlace(curType, curRot, curX + 1, curY)) curX++; return true; }
  if (key == Keys.Up) {
   autoPlay = false;
   int nr = (curRot + 1) % 4;
   if (CanPlace(curType, nr, curX, curY)) curRot = nr;
   else if (CanPlace(curType, nr, curX - 1, curY)) { curX--; curRot = nr; }
   else if (CanPlace(curType, nr, curX + 1, curY)) { curX++; curRot = nr; }
   return true;
  }
  if (key == Keys.Down) { autoPlay = false; StepDown(); return true; }
  if (key == Keys.Space) {
   autoPlay = false;
   while (CanPlace(curType, curRot, curX, curY + 1)) { curY++; score += 2; }
   LockAndClear();
   return true;
  }
  return false;
 }

 public void StepDown() {
  if (defeatPhase > 0) return;
  if (autoPlay) {
   if (!aiComputed) ComputeAiPlan();
   if (curRot != aiTargetRot) {
    int nr = (curRot + 1) % 4;
    if (CanPlace(curType, nr, curX, curY)) curRot = nr;
   }
   if (curX < aiTargetX && CanPlace(curType, curRot, curX + 1, curY)) curX++;
   else if (curX > aiTargetX && CanPlace(curType, curRot, curX - 1, curY)) curX--;
  }
  if (CanPlace(curType, curRot, curX, curY + 1)) {
   curY++;
   score += 4;
  } else {
   LockAndClear();
  }
 }

 void LockAndClear() {
  // Attach carried desktop icon to the piece's centroid block
  bool iconPlaced = false;
  for (int i = 0; i < 4; i++) {
   int x = curX + shapes[curType, curRot, i, 0];
   int y = curY + shapes[curType, curRot, i, 1];
   if (y >= 0 && y < Rows && x >= 0 && x < Cols) {
    board[y, x] = curType + 1;
    if (!iconPlaced && curIconId >= 0) {
     iconBoard[y, x] = curIconId;
     iconPlaced = true;
    }
   }
  }
  int cleared = 0;
  int[] found = new int[4];
  for (int r = Rows - 1; r >= 0; r--) {
   bool full = true;
   for (int c = 0; c < Cols; c++) if (board[r, c] == 0) { full = false; break; }
   if (full) {
    if (cleared < 4) found[cleared] = r;
    cleared++;
    for (int rr = r; rr > 0; rr--) {
     for (int c = 0; c < Cols; c++) {
      board[rr, c] = board[rr - 1, c];
      iconBoard[rr, c] = iconBoard[rr - 1, c];
     }
    }
    for (int c = 0; c < Cols; c++) { board[0, c] = 0; iconBoard[0, c] = -1; }
    r++;
   }
  }
  if (cleared > 0) {
   linesCleared += cleared;
   level = 1 + linesCleared / 8;
   int[] pts = { 0, 100, 300, 500, 800 };
   score += pts[Math.Min(4, cleared)] * level;
   clearFlash = 1.0;
   clearingRows = new int[cleared];
   Array.Copy(found, clearingRows, cleared);
  }
  SpawnPiece();
 }

 public void Update(double dtSec, AudioAnalyzer analyzer, SoundFx sfx) {
  if (clearFlash > 0) clearFlash = Math.Max(0, clearFlash - dtSec * 3.2);
  if (defeatPhase > 0) {
   defeatTimer += dtSec;
   if (defeatPhase == 1) {
    if (!defeatSfxFired && sfx != null) {
     defeatSfxFired = true;
     sfx.StopLoop();
     sfx.PlayOneShot(SoundFx.SfxTetrisLoseBeam);
    }
    if (defeatTimer >= 1.0) { defeatPhase = 2; defeatTimer = 0; }
   } else if (defeatPhase == 2) {
    if (defeatTimer >= 1.1) {
     defeatPhase = 3;
     defeatTimer = 0;
     if (!surrenderVoiceFired && sfx != null) {
      surrenderVoiceFired = true;
      sfx.PlayOneShot(SoundFx.SfxVoiceSurrender);
     }
    }
   } else if (defeatPhase == 3) {
    if (defeatTimer >= 5.2) {
     ResetGame();
     if (sfx != null) sfx.StartLoop(SoundFx.SfxTetrisBgm);
    }
   }
   return;
  }

  if (analyzer != null && analyzer.HasSignal) {
   int bc = analyzer.BeatCount;
   if (lastBeatSeen < 0) lastBeatSeen = bc;
   if (bc > lastBeatSeen) {
    int steps = Math.Min(2, bc - lastBeatSeen);
    lastBeatSeen = bc;
    for (int i = 0; i < steps; i++) StepDown();
   }
  } else {
   int bpm = analyzer != null ? analyzer.DisplayBpm : 132;
   double stepSec = 60.0 / Math.Max(60, bpm);
   fallbackAcc += dtSec;
   if (fallbackAcc >= stepSec) {
    fallbackAcc -= stepSec;
    StepDown();
   }
  }
 }

 static GraphicsPath RoundedRect(RectangleF r, float rad) {
  GraphicsPath p = new GraphicsPath();
  float d = rad * 2f;
  p.AddArc(r.X, r.Y, d, d, 180, 90);
  p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
  p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
  p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
  p.CloseFigure();
  return p;
 }

 // Electric cyan jagged lightning portal rift (0.0 .. 1.2s) matching video 00:01-00:03
 void DrawPortalRift(Graphics g, int w, int h, double tSec) {
  if (tSec > 1.8) return;
  float u = (float)(tSec / 1.8);
  float cx = w * 0.5f, cy = h * 0.44f;
  float alpha = 1f - u;
  float maxR = Math.Min(w, h) * 0.46f;
  for (int k = 0; k < 4; k++) {
   float ku = Math.Max(0f, Math.Min(1f, u * 1.4f - k * 0.14f));
   if (ku <= 0f) continue;
   float r = 22f + ku * maxR;
   int a = (int)(Math.Max(0f, (1f - ku) * alpha) * 235);
   if (a < 4) continue;
   using (Pen pen = new Pen(Color.FromArgb(a, 78, 248, 242), Math.Max(1.8f, 6.0f * (1f - ku)))) {
    g.DrawEllipse(pen, cx - r, cy - r, r * 2, r * 2);
   }
  }
  // Jagged electric cyan arcs shooting vertically from center
  if (u < 0.72f) {
   int ea = (int)((1f - u / 0.72f) * 240);
   using (Pen arcPen = new Pen(Color.FromArgb(ea, 175, 255, 255), 3.0f)) {
    for (int bolt = 0; bolt < 6; bolt++) {
     PointF[] pts = new PointF[7];
     double ang = bolt * Math.PI / 3.0 + tSec * 3.5;
     for (int s = 0; s < pts.Length; s++) {
      float dist = (s / 6f) * maxR * (0.4f + u * 0.9f);
      float jit = (s == 0 || s == 6) ? 0f : (float)(Math.Sin(tSec * 45.0 + bolt * 7.1 + s * 2.3) * 18f);
      pts[s] = new PointF(cx + (float)Math.Cos(ang) * dist + jit, cy + (float)Math.Sin(ang) * dist + jit * 0.5f);
     }
     g.DrawLines(arcPen, pts);
    }
   }
  }
 }

 void DrawCell(Graphics g, float x, float y, float sz, Color col, bool ghost) {
  RectangleF r = new RectangleF(x + 1.5f, y + 1.5f, sz - 3f, sz - 3f);
  if (ghost) {
   using (Pen p = new Pen(Color.FromArgb(95, col.R, col.G, col.B), 1.4f))
    g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height);
   return;
  }
  using (SolidBrush b = new SolidBrush(col)) g.FillRectangle(b, r);
  using (SolidBrush hi = new SolidBrush(Color.FromArgb(95, 255, 255, 255)))
   g.FillRectangle(hi, r.X + 1, r.Y + 1, r.Width - 2, r.Height * 0.32f);
  using (Pen sh = new Pen(Color.FromArgb(145, 12, 18, 28), 1.2f))
   g.DrawRectangle(sh, r.X, r.Y, r.Width, r.Height);
 }

 void DrawHologramTablet(Graphics g, float x, float y, float tw, float th, double tSec, float beatPulse) {
  GraphicsState st = g.Save();
  g.TranslateTransform(x, y);
  g.RotateTransform(-12f);
  RectangleF tab = new RectangleF(-tw * 0.5f, -th * 0.5f, tw, th);
  using (GraphicsPath tp = RoundedRect(tab, 8f)) {
   using (SolidBrush glow = new SolidBrush(Color.FromArgb((int)(55 + beatPulse * 45), 72, 245, 240)))
    g.FillPath(glow, tp);
   using (Pen border = new Pen(Color.FromArgb(220, 110, 250, 248), 2.0f))
    g.DrawPath(border, tp);
   using (Pen grid = new Pen(Color.FromArgb(115, 130, 245, 245), 1.0f)) {
    g.DrawLine(grid, tab.X + 8, tab.Y + tab.Height * 0.35f, tab.Right - 8, tab.Y + tab.Height * 0.35f);
    g.DrawLine(grid, tab.X + 8, tab.Y + tab.Height * 0.68f, tab.Right - 8, tab.Y + tab.Height * 0.68f);
    g.DrawLine(grid, tab.X + tab.Width * 0.33f, tab.Y + 6, tab.X + tab.Width * 0.33f, tab.Bottom - 6);
    g.DrawLine(grid, tab.X + tab.Width * 0.66f, tab.Y + 6, tab.X + tab.Width * 0.66f, tab.Bottom - 6);
   }
   // Animated tap ripple
   float rp = (float)((tSec * 2.8) % 1.0);
   float rx = ((int)(tSec * 2.8) % 2 == 0) ? -tw * 0.16f : tw * 0.16f;
   float rr = 6f + rp * 18f;
   using (Pen rip = new Pen(Color.FromArgb((int)((1f - rp) * 210), 215, 255, 255), 1.8f))
    g.DrawEllipse(rip, rx - rr, -rr * 0.6f, rr * 2, rr * 1.2f);
  }
  g.Restore(st);
 }

 public void Render(Graphics g, int w, int h, long elapsedMs, AudioAnalyzer analyzer, MonitoringStage monStage) {
  g.SmoothingMode = SmoothingMode.AntiAlias;
  g.InterpolationMode = InterpolationMode.HighQualityBilinear;
  g.PixelOffsetMode = PixelOffsetMode.HighQuality;

  double tSec = elapsedMs / 1000.0;
  float beatPulse = analyzer != null ? analyzer.BeatPulse : 0f;
  int hudH = MonitoringStage.CalcHudHeight(h);
  float playH = h - hudH;

  using (SolidBrush bg = new SolidBrush(Color.FromArgb(108, 8, 12, 22))) g.FillRectangle(bg, 0, 0, w, playH);

  // Compute grid geometry first so desktop icon bindings stay exact!
  float cell = Math.Max(14f, Math.Min((playH - 104f) / Rows, (w * 0.33f) / Cols));
  float wellW = cell * Cols;
  float wellH = cell * Rows;
  float wellX = (w - wellW) * 0.5f;
  float wellY = Math.Max(64f, (playH - wellH) * 0.56f);

  float cardW = Math.Min(210f, Math.Max(164f, wellX - 38f));
  HoldingBoxRect = IconsVisible ? new RectangleF(18f, wellY, cardW, Math.Min(playH - wellY - 18f, wellH * 0.90f)) : RectangleF.Empty;

  // Update exported desktop icon target coordinates for Mode 3
  if (defeatPhase == 0) {
   if (curIconId >= 0) {
    float cxSum = 0f, cySum = 0f;
    for (int i = 0; i < 4; i++) {
     cxSum += wellX + (curX + shapes[curType, curRot, i, 0] + 0.5f) * cell;
     cySum += wellY + (curY + shapes[curType, curRot, i, 1] + 0.5f) * cell;
    }
    ActiveIconIndex = curIconId;
    ActiveIconPos = new PointF(cxSum * 0.25f, cySum * 0.25f);
   } else {
    ActiveIconIndex = -1;
   }
   List<int> lkIds = new List<int>();
   List<PointF> lkPts = new List<PointF>();
   for (int r = 0; r < Rows; r++) {
    for (int c = 0; c < Cols; c++) {
     if (iconBoard[r, c] >= 0) {
      lkIds.Add(iconBoard[r, c]);
      lkPts.Add(new PointF(wellX + (c + 0.5f) * cell, wellY + (r + 0.5f) * cell));
     }
    }
   }
   LockedIconIds = lkIds.ToArray();
   LockedIconPos = lkPts.ToArray();
  } else {
   // Release carried icons back to left holding box during defeat/laser beam!
   ActiveIconIndex = -1;
   LockedIconIds = new int[0];
   LockedIconPos = new PointF[0];
  }

  // Defeat Phase 2: Vertical Cyan Laser Teleportation Beam (matching 00:19)!
  if (defeatPhase == 2) {
   float u = Math.Min(1f, (float)(defeatTimer / 1.1));
   float beamW = wellW * (1.15f - u * 0.85f);
   float bx = w * 0.5f - beamW * 0.5f;
   using (LinearGradientBrush lb = new LinearGradientBrush(
    new RectangleF(bx, 0, Math.Max(4f, beamW), playH),
    Color.FromArgb((int)((1f - u * 0.45f) * 235), 95, 250, 255),
    Color.FromArgb((int)((1f - u * 0.45f) * 195), 215, 255, 255),
    LinearGradientMode.Horizontal)) {
    g.FillRectangle(lb, bx, 0, Math.Max(4f, beamW), playH);
   }
   for (int i = 0; i < 6; i++) {
    float ry = playH - ((u * 2.2f + i * 0.16f) % 1.0f) * playH;
    float rw = beamW * (0.9f + (i % 3) * 0.25f);
    using (Pen rp = new Pen(Color.FromArgb(200, 170, 255, 255), 2.5f))
     g.DrawEllipse(rp, w * 0.5f - rw * 0.5f, ry - 10, rw, 20);
   }
   if (monStage != null) monStage.DrawMikuWorldHudThemed(g, w, h, tSec, analyzer, 1f, Color.FromArgb(72, 232, 228), false);
   return;
  }

  // Defeat Phase 3: Standing Classic Miku surrender speech ("方块堆到顶了……这局先认输，米库回来喘口气。")
  if (defeatPhase == 3 && monStage != null) {
   int spIdx = (((int)(defeatTimer * 5.0)) % 2 == 0) ? 1 : 0;
   Bitmap cm = monStage.GetSprite(spIdx);
   if (cm != null) {
    float th = playH * 0.68f;
    float tw = cm.Width * (th / cm.Height);
    g.DrawImage(cm, (w - tw) * 0.5f, playH - th - 4f, tw, th);
    monStage.DrawBorderlessGlitchSpeech(g, "方块堆到顶了……这局先认输，米库\n回来喘口气。", w * 0.5f, playH - th - 16f, (float)Math.Max(0.0, 5.2 - defeatTimer));
   }
   monStage.DrawMikuWorldHudThemed(g, w, h, tSec, analyzer, 1f, Color.FromArgb(72, 232, 228), false);
   return;
  }

  DrawPortalRift(g, w, h, tSec);

  // Score above well
  string scoreStr = score.ToString();
  SizeF scoreSz = g.MeasureString(scoreStr, fontScore);
  float scX = wellX + (wellW - scoreSz.Width) * 0.5f;
  float scY = wellY - scoreSz.Height - 6f;
  using (SolidBrush glow = new SolidBrush(Color.FromArgb(95, 70, 245, 190)))
   g.DrawString(scoreStr, fontScore, glow, scX + 1.5f, scY + 1.5f);
  using (SolidBrush sb = new SolidBrush(Color.FromArgb(245, 112, 255, 186)))
   g.DrawString(scoreStr, fontScore, sb, scX, scY);

  // Well container
  RectangleF wellRect = new RectangleF(wellX - 5, wellY - 5, wellW + 10, wellH + 10);
  using (GraphicsPath wp = RoundedRect(wellRect, 10f)) {
   using (SolidBrush wb = new SolidBrush(Color.FromArgb(196, 10, 14, 24))) g.FillPath(wb, wp);
   int rimG = (int)Math.Min(255, 195 + beatPulse * 60);
   using (Pen wpen = new Pen(Color.FromArgb(215, 75, rimG, 235), 1.8f + beatPulse * 1.4f)) g.DrawPath(wpen, wp);
  }

  using (Pen gp = new Pen(Color.FromArgb(30, 115, 210, 225), 1f)) {
   for (int c = 1; c < Cols; c++) g.DrawLine(gp, wellX + c * cell, wellY, wellX + c * cell, wellY + wellH);
   for (int r = 1; r < Rows; r++) g.DrawLine(gp, wellX, wellY + r * cell, wellX + wellW, wellY + r * cell);
  }

  for (int r = 0; r < Rows; r++)
   for (int c = 0; c < Cols; c++)
    if (board[r, c] > 0 && board[r, c] < pieceColors.Length)
     DrawCell(g, wellX + c * cell, wellY + r * cell, cell, pieceColors[board[r, c]], false);

  if (defeatPhase == 0) {
   int ghostY = curY;
   while (CanPlace(curType, curRot, curX, ghostY + 1)) ghostY++;
   for (int i = 0; i < 4; i++) {
    int gx = curX + shapes[curType, curRot, i, 0];
    int gy = ghostY + shapes[curType, curRot, i, 1];
    if (gy >= 0 && gy < Rows && gx >= 0 && gx < Cols) DrawCell(g, wellX + gx * cell, wellY + gy * cell, cell, pieceColors[curType + 1], true);
   }
   for (int i = 0; i < 4; i++) {
    int ax = curX + shapes[curType, curRot, i, 0];
    int ay = curY + shapes[curType, curRot, i, 1];
    if (ay >= 0 && ay < Rows && ax >= 0 && ax < Cols) DrawCell(g, wellX + ax * cell, wellY + ay * cell, cell, pieceColors[curType + 1], false);
   }
   // Subtle tether marker only when desktop icon binding is explicitly enabled
   if (IconsVisible && ActiveIconIndex >= 0) {
    using (Pen ip = new Pen(Color.FromArgb(190, 255, 255, 255), 1.6f))
     g.DrawEllipse(ip, ActiveIconPos.X - 10f, ActiveIconPos.Y - 10f, 20f, 20f);
   }
  }

  if (clearFlash > 0.02) {
   int fa = (int)(clearFlash * 190);
   using (SolidBrush fb = new SolidBrush(Color.FromArgb(fa, 175, 255, 250))) {
    for (int i = 0; i < clearingRows.Length; i++)
     g.FillRectangle(fb, wellX, wellY + clearingRows[i] * cell, wellW, cell);
   }
  }

  // Left desktop icon holding bay (ONLY drawn when real icon choreography is explicitly enabled)
  if (IconsVisible && HoldingBoxRect.Width >= 140f) {
   using (GraphicsPath lp = RoundedRect(HoldingBoxRect, 10f)) {
    using (SolidBrush lb = new SolidBrush(Color.FromArgb(148, 12, 16, 26))) g.FillPath(lb, lp);
    using (Pen lpen = new Pen(Color.FromArgb(155, 85, 205, 215), 1.4f)) g.DrawPath(lpen, lp);
   }
  }

  BtnClose = new RectangleF(w - 86, 14, 70, 24);
  using (GraphicsPath cp = RoundedRect(BtnClose, 6f)) {
   using (SolidBrush cb = new SolidBrush(Color.FromArgb(175, 26, 32, 46))) g.FillPath(cb, cp);
   using (Pen cpen = new Pen(Color.FromArgb(150, 115, 215, 220), 1.1f)) g.DrawPath(cpen, cp);
   using (SolidBrush wb = new SolidBrush(Color.FromArgb(220, 215, 235, 245))) g.DrawString("ESC 退出", fontSmall, wb, BtnClose.X + 8, BtnClose.Y + 5);
  }

  // Bottom-left volume pill beside well
  int pillVal = analyzer != null && analyzer.HasSignal ? Math.Max(1, Math.Min(99, (int)((analyzer.RmsDb + 60.0) * 1.65))) : 28;
  RectangleF pill = new RectangleF(Math.Max(20f, wellX - 118f), playH - 44f, 96f, 30f);
  using (GraphicsPath pp = RoundedRect(pill, 14f)) {
   using (SolidBrush pb = new SolidBrush(Color.FromArgb(195, 16, 22, 34))) g.FillPath(pb, pp);
   using (Pen ppen = new Pen(Color.FromArgb(180, 82, 228, 224), 1.4f)) g.DrawPath(ppen, pp);
   using (SolidBrush tb = new SolidBrush(Color.FromArgb(240, 120, 245, 238)))
    g.DrawString(pillVal.ToString("00"), fontPill, tb, pill.X + 12, pill.Y + 4);
   float barW = Math.Max(4f, (pill.Width - 52f) * (0.25f + 0.75f * beatPulse));
   using (SolidBrush bb = new SolidBrush(Color.FromArgb(220, 78, 240, 225)))
    g.FillRectangle(bb, pill.X + 44, pill.Y + 11, barW, 8f);
  }

  // Right sitting Classic Miku tapping glowing cyan holographic touch-panel (sprites 5/6 or defeat sprite 7)
  if (monStage != null) {
   int spIdx = (defeatPhase == 1) ? 7 : (((analyzer != null ? analyzer.BeatCount : (int)(tSec * 2.2)) % 2 == 0) ? 5 : 6);
   Bitmap sit = monStage.GetSprite(spIdx);
   if (sit != null) {
    float targetH = Math.Min(playH * 0.56f, Math.Max(190f, w * 0.25f));
    float scale = targetH / sit.Height;
    float dw = sit.Width * scale, dh = targetH;
    float sx = w - dw - Math.Max(14f, w * 0.025f);
    float sy = playH - dh + 6f - (defeatPhase == 1 ? 0f : (float)(beatPulse * 6.0 + Math.Sin(tSec * 3.2) * 3.0));
    using (SolidBrush glow = new SolidBrush(Color.FromArgb((int)(46 + beatPulse * 48), 68, 235, 235)))
     g.FillEllipse(glow, sx + dw * 0.16f, playH - 28f, dw * 0.68f, 24f);
    g.DrawImage(sit, sx, sy, dw, dh);
    if (defeatPhase == 0) {
     // Sprites 05/06 already contain the angled hologram tablet; add only a subtle cyan tap-ripple ring!
     float rp = (float)((tSec * 2.8) % 1.0);
     float rx = sx + dw * 0.26f;
     float ry = sy + dh * 0.62f;
     float rr = 6f + rp * 18f;
     using (Pen rip = new Pen(Color.FromArgb((int)((1f - rp) * 190), 160, 255, 252), 1.8f))
      g.DrawEllipse(rip, rx - rr, ry - rr * 0.55f, rr * 2f, rr * 1.1f);
    }
   }
   monStage.DrawMikuWorldHudThemed(g, w, h, tSec, analyzer, 1f, Color.FromArgb(72, 232, 228), false);
  }
 }

 public void Dispose() {
  if (fontScore != null) fontScore.Dispose();
  if (fontLabel != null) fontLabel.Dispose();
  if (fontSmall != null) fontSmall.Dispose();
  if (fontPill != null) fontPill.Dispose();
 }
}
