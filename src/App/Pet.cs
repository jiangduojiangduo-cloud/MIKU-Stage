using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Reflection;

partial class Pet : Form {
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 [DllImport("user32.dll", SetLastError = true)] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr screen, ref Point dst, ref Size size, IntPtr dc, ref Point src, int key, ref Blend b, int flags);
 [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
 [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr b);
 [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr b);
 [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
 [StructLayout(LayoutKind.Sequential, Pack = 1)] struct Blend { public byte op, flags, opacity, format; }
 protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x80000 | 0x40000; return p; } }
 protected override bool ShowWithoutActivation { get { return clip != 40 && !typingInline; } }

 BinaryReader input = new BinaryReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("clips"));
 long[][] offsets = new long[36][];
 string[] labels = { "害羞 · 低头", "抱臂 · 低头", "抚胸 · 思考", "抬手 · 回应", "轮滑装 · 敬礼", "背带裙 · 舞蹈" };
 Timer clock = new Timer { Interval = 15 };
 Stopwatch watch = Stopwatch.StartNew();
 int clip = 0, last = -1, automatic = 0, side = 256, rest = 0;
 long start = 0, land = -1000, clickAt = -1000, lastTickMs = 0, lastIconTickMs = 0, lastWallKeepMs = 0;
 string pokeBubble = "";
 long pokeUntil = 0, forceShyPokeUntil = 0;
 int pokeCount = 0;
 long clickRippleStartMs = -10000;
 PointF clickRippleCenter = PointF.Empty;
 long idleSpecialUntil = 0;
 int idleSpecialSprite = -1;
 bool summonStandbyAfter = false;

 // Live desktop snapshot for Act 4 recursive CRT eye-tunnel
 Bitmap tunnelSnapshot;
 bool tunnelSnapCaptured = false;

 // Borderless on-desktop inline typing with native Chinese IME support
 TextBox imeBox;
 bool typingInline = false;
 string dissolveText = "";
 long dissolveUntil = 0;
 string lastTypedVal = "";

 // Head-pat gesture detector state
 int patLastX = -9999;
 int patLastDir = 0;
 int patReversals = 0;
 long patWindowStart = 0;
 long patCooldownUntil = 0;

 float[] iconScopeBuf = new float[AudioAnalyzer.ScopeBins];
 bool[] iconBeatBuf = new bool[AudioAnalyzer.ScopeBins];
 Rectangle cachedPlayerRect = Rectangle.Empty;
 string cachedPlayerTitle = "";
 long lastPlayerScanMs = -5000;

 static readonly string[] pokeLines = {
  "那里没有隐藏开关啦！",
  "呜哇！偷袭是要扣分的！",
  "别一直戳人家啦～",
  "发现你咧❤ 视监进度 100%",
  "正在很努力地给你表演呢！"
 };

 Point anchor, down, origin;
 bool held, drag, dragStageWin, loop = false, paused = false;
 long now { get { return watch.ElapsedMilliseconds; } }
 ContextMenuStrip menu = new ContextMenuStrip();
 ToolStripMenuItem pin = new ToolStripMenuItem("保持置顶") { Checked = true };
 ToolStripMenuItem repeat = new ToolStripMenuItem("循环当前动作");
 ToolStripMenuItem pause = new ToolStripMenuItem("暂停");
 NotifyIcon tray;

 ToolStripMenuItem[] actionItems = new ToolStripMenuItem[6];
 [DllImport("user32.dll")] static extern IntPtr SetCursor(IntPtr cursor);

 bool IsShowClip(int k) { return k == 10 || k == 36 || k==Duet; }
 bool IsMonitoringClip(int k) { return k >= 36 && k <= 45; }
 bool IsOverlayMode(int k) { return IsDress(k) || k == 37 || k == 40 || k == 41 || k == 42 || k == 43 || k == 44 || k == 45; }
 bool UsesWallpaperSandwich(int k) { return style == 3 && (k == 36 || k == 37 || k == 41 || k == 42 || k == 43); }

 protected override void WndProc(ref Message m) {
  if (m.Msg == 0x20 && clip == 10 && !paused && !menu.Visible) { SetCursor(IntPtr.Zero); m.Result = new IntPtr(1); return; }
  base.WndProc(ref m);
 }

 public Pet(bool test) {
  FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = !test; Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); TopMost = true; StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None;
  KeyPreview = true;
  Text = "MIKU · 舞台 4.9.20 · 网易云联动 / 桌面图标推子与方块 / 无框指令与摸头语音"; Cursor = Cursors.Hand; DoubleBuffered = false;

  // Hidden IME TextBox for borderless on-desktop Chinese/Japanese typing!
  imeBox = new TextBox { Location = new Point(-2000, -2000), Size = new Size(1, 1), Multiline = false, TabStop = false };
  imeBox.TextChanged += OnImeTextChanged;
  imeBox.KeyDown += OnImeKeyDown;
  Controls.Add(imeBox);

  for (int k = 0; k < 6; k++) {
   offsets[k] = new long[input.ReadInt32()];
   for (int i = 0; i < offsets[k].Length; i++) {
    offsets[k][i] = input.BaseStream.Position;
    int len = input.ReadInt32(); input.BaseStream.Seek(len, SeekOrigin.Current);
   }
  }
  LoadShow(test);
  Rectangle r = Screen.PrimaryScreen.WorkingArea; anchor = new Point(r.Right - 178, r.Bottom - 10);
  if (test) anchor = new Point(-8000, -8000);
  Size = new Size(side, side * 390 / 320); Location = new Point(anchor.X - side / 2, anchor.Y - Height);
  for (int k = 0; k < 6; k++) {
   int id = k; actionItems[id] = (ToolStripMenuItem)menu.Items.Add(labels[k], null, delegate { Choose(id); });
  }
  menu.Items.Add(new ToolStripSeparator());
  AddShowMenu(); AddEchoMenu(); AddDressMenu(); DuetMenu();
  ToolStripMenuItem scales = new ToolStripMenuItem("角色大小");
  foreach (int px in new int[] { 160, 208, 256, 320, 400 }) {
   int s = px; scales.DropDownItems.Add((int)(s * 360 / 320) + " px", null, delegate { side = s; Clamp(); last = -1; Render(); });
  }
  menu.Items.Add(scales);
  repeat.Click += delegate { loop = !loop; repeat.Checked = loop; rest = 0; }; menu.Items.Add(repeat);
  pause.Click += delegate { if(clip==Duet){if(active)return;paused=!paused;if(!paused)start=now-duetMs;pause.Text=paused?"继续":"暂停";return;} if (sample != null) sample.Pause(!paused); if (paused) { start = now - (long)(Math.Max(0, last) * 1000.0 / 30); paused = false; } else paused = true; pause.Text = paused ? "继续" : "暂停"; }; menu.Items.Add(pause);
  pin.Click += delegate { TopMost = !TopMost; pin.Checked = TopMost; }; menu.Items.Add(pin);
  menu.Items.Add(new ToolStripSeparator()); menu.Items.Add("退出 MIKU", null, delegate { Close(); });
  menu.Opening += delegate { for (int i = 0; i < 6; i++) actionItems[i].Checked = i == clip; };
  ContextMenuStrip = menu;
  FormClosing += delegate { CleanupAll(); };
  AppDomain.CurrentDomain.ProcessExit += delegate { CleanupAll(); };
  AppDomain.CurrentDomain.UnhandledException += delegate { CleanupAll(); };
  clock.Tick += delegate {
   if (signal != null && signal.WaitOne(0)) {
    WindowState = FormWindowState.Normal; TopMost = true; pin.Checked = true; Show(); BringToFront(); WithMonitoringMusic(0);
   }
   PollHeadPatGesture();
   ListenTick();
   Render();
  };
  if (!test) Shown += delegate {
   tray = new NotifyIcon { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath), Text = "MIKU 4.9.20 · 网易云联动 / 图标推子与方块 / 摸头语音互动", ContextMenuStrip = menu, Visible = true };
   tray.DoubleClick += delegate { if (IsShowClip(clip) || IsOverlayMode(clip)) EndShow(true); else WithMonitoringMusic(0); };
   Play(0); clock.Start(); song.Start();
  };
 }

 void CleanupAll() {
  if (!testing) {
   try { desktopIcons.Restore(); } catch {}
   try { wallpaperWin.DetachAndRestoreWallpaper(); } catch {}
   try { soundFx.StopAll(); } catch {}
  }
 }

 void ClearTunnelSnapshot() {
  if (tunnelSnapshot != null) { tunnelSnapshot.Dispose(); tunnelSnapshot = null; }
  tunnelSnapCaptured = false;
 }

 // === BORDERLESS ON-DESKTOP TYPING (Phase 4) ===
 void EnterInlineTyping() {
  if (testing) return;
  typingInline = true;
  lastTypedVal = "";
  imeBox.Text = "";
  Activate();
  Focus();
  imeBox.Focus();
  last = -1;
  Render();
 }

 void CancelInlineTyping() {
  typingInline = false;
  last = -1;
  Render();
 }

 void OnImeTextChanged(object sender, EventArgs e) {
  if (!typingInline) return;
  string cur = imeBox.Text;
  if (cur != lastTypedVal) {
   lastTypedVal = cur;
   if (!testing) soundFx.PlayOneShot(SoundFx.SfxKeyTick);
   last = -1;
   Render();
  }
 }

 void OnImeKeyDown(object sender, KeyEventArgs e) {
  if (!typingInline) return;
  if (e.KeyCode == Keys.Escape) {
   CancelInlineTyping();
   e.SuppressKeyPress = true;
   e.Handled = true;
   return;
  }
  if (e.KeyCode == Keys.Enter) {
   string cmd = imeBox.Text;
   bool standby = e.Shift;
   typingInline = false;
   if (!String.IsNullOrWhiteSpace(cmd)) {
    dissolveText = cmd;
    dissolveUntil = now + 450;
   }
   e.SuppressKeyPress = true;
   e.Handled = true;
   ExecuteCommand(cmd, standby);
  }
 }

 public string ExecuteCommand(string cmd, bool standbyPreference) {
  if (String.IsNullOrWhiteSpace(cmd)) return "empty";
  string s = cmd.Trim().ToLowerInvariant();
  if(s=="t氏"||s.Contains("双人演出")||s.Contains("双人舞台")||s.Contains("t氏の話")){EnterDuo(1,false,0);return "duet";}
  if(s=="雨夜"||s.Contains("雑踏")||s.Contains("我们的城市")){EnterDuo(2,false,0);return "rain";}
  if(s.Contains("恢复原造型")||s.Contains("结束变装")){if(IsDress(clip))EndShow(true);return "dress_off";}
  if(s.Contains("恭喜发财")||s.Contains("恭喜發財")||s.Contains("冰封")||s.Contains("唐装")){BeginDress(Ice,false);return "ice";}
  if(s=="miku"||s.Contains("亮青")||s.Contains("音乐变装")||s.Contains("miku变装")){BeginDress(Teal,false);return "teal";}
  if (s.Contains("还原") || s.Contains("恢复图标")) { if (!testing) desktopIcons.Restore(); return "restore_icons"; }
  if (s.Contains("俄罗斯") || s.Contains("方块") || s.Contains("tetris")) { Choose(40); return "tetris"; }
  if (s.Contains("婚纱") || s.Contains("捧花")) { Choose(42); return "bridal"; }
  if (s.Contains("爱心") || s.Contains("猫眼")) { Choose(43); return "heart_peep"; }
  if (s.Contains("监控墙") || s.Contains("眼墙")) { Choose(37); return "cam_wall"; }
  if (s.Contains("脑蚀") || s.Contains("brain")) { WithMusic(0); return "brainrot"; }
  if (s.Contains("监视器") || s.Contains("hud")) { Choose(41); return "hud"; }
  if (s.Contains("待机") || s.Contains("指窗")) { Choose(45); return "watch"; }
  if (s.Contains("停") || s.Contains("退出") || s.Contains("结束")) { EndShow(true); return "stop"; }
  BeginCommandSummon(standbyPreference);
  return "summon_monitoring";
 }

 // === HEAD-PAT GESTURE DETECTOR (Pure testable state machine) ===
 public bool UpdateHeadPatState(Point cursor, RectangleF headRect, long nowMs) {
  if (nowMs < patCooldownUntil) return false;
  if (!headRect.Contains(cursor.X, cursor.Y)) {
   if (nowMs - patWindowStart > 950) { patReversals = 0; patLastDir = 0; patLastX = -9999; }
   return false;
  }
  if (patLastX == -9999) {
   patLastX = cursor.X;
   patWindowStart = nowMs;
   patLastDir = 0;
   patReversals = 0;
   return false;
  }
  int dx = cursor.X - patLastX;
  if (Math.Abs(dx) >= 14) {
   int dir = dx > 0 ? 1 : -1;
   if (patLastDir == 0) {
    patLastDir = dir;
    patWindowStart = nowMs;
   } else if (dir != patLastDir) {
    if (nowMs - patWindowStart > 950) {
     patWindowStart = nowMs;
     patReversals = 1;
    } else {
     patReversals++;
    }
    patLastDir = dir;
   }
   patLastX = cursor.X;
   if (patReversals >= 3 && nowMs - patWindowStart <= 950) {
    patReversals = 0;
    patLastDir = 0;
    patLastX = -9999;
    patCooldownUntil = nowMs + 3600;
    return true;
   }
  }
  return false;
 }

 void PollHeadPatGesture() {
  if (testing || held || typingInline) return;
  if (clip >= 6 && clip != 45) return; // active in idle classic or window-watch standby
  Point cur = Cursor.Position;
  RectangleF headRect = new RectangleF(Location.X + Width * 0.14f, Location.Y + Height * 0.04f, Width * 0.72f, Height * 0.34f);
  if (UpdateHeadPatState(cur, headRect, now)) {
   idleSpecialSprite = 8; // blushing happy closed-eye headpat!
   idleSpecialUntil = now + 2800;
   pokeBubble = "怎么突然就摸上来啦！";
   pokeUntil = now + 2800;
   soundFx.PlayOneShot(SoundFx.SfxVoiceHeadpat);
   last = -1;
   Render();
  }
 }

 void Play(int k) {
  ResetPlacement();
  clip = k; last = -1; start = now; rest = 0; paused = false; pause.Text = "暂停";
  if (k == 40 && tetrisStage != null) {
   tetrisStage.IconsVisible = desktopIcons.Enabled;
   tetrisStage.SetDesktopIconCount(desktopIcons.Available ? desktopIcons.IconCount : 12);
   tetrisStage.ResetGame();
   if (!testing) soundFx.StartLoop(SoundFx.SfxTetrisBgm);
  }
  Render();
  if (k == 40 && !testing) { Activate(); Focus(); }
 }

 void Clamp() {
  Rectangle r = Screen.FromPoint(anchor).WorkingArea;
  anchor.X = Math.Max(r.Left + side / 2, Math.Min(r.Right - side / 2, anchor.X));
  anchor.Y = Math.Max(r.Top + side * 390 / 320, Math.Min(r.Bottom, anchor.Y));
 }

 protected override void OnKeyDown(KeyEventArgs e) {
  base.OnKeyDown(e);
  if (typingInline) return;
  if (e.KeyCode == Keys.T && clip != 40) { EnterInlineTyping(); e.Handled = true; return; }
  if (e.KeyCode == Keys.Escape && (IsShowClip(clip) || IsOverlayMode(clip))) {
   EndShow(true); e.Handled = true; return;
  }
  if (clip == 40 && tetrisStage != null && tetrisStage.HandleKey(e.KeyCode)) {
   last = -1; Render(); e.Handled = true;
  }
 }

 protected override void OnMouseDown(MouseEventArgs e) {
  base.OnMouseDown(e);
  if (e.Button != MouseButtons.Left) return;
  if (typingInline) return;

  if(clip==Duet){DuoDown(e);return;}
  if (clip == 40 && tetrisStage != null) {
   if (tetrisStage.BtnClose.Contains(e.Location)) { EndShow(true); return; }
   if (!testing) { Activate(); Focus(); }
   if (style == 1 && !testing) {
    held = true; drag = false; dragStageWin = true; down = Cursor.Position; origin = ShowBounds().Location; Capture = true;
   }
   return;
  }

  if (ManualClip(clip) && StartPlacement(PlacementPointer(e))) return;

  // Optional top bar / BPM buttons in non-wallpaper-sandwich modes
  if (monStage != null && style!=0 && !UsesWallpaperSandwich(clip) && (clip == 36 || clip == 37 || clip == 41 || clip == 42 || clip == 43)) {
   if (monStage.BtnBpmDown.Contains(e.Location)) { song.Analyzer.AdjustBpm(-1); last = -1; Render(); return; }
   if (monStage.BtnBpmUp.Contains(e.Location)) { song.Analyzer.AdjustBpm(1); last = -1; Render(); return; }
   if (monStage.BtnCmd.Contains(e.Location)) { EnterInlineTyping(); return; }
   if (monStage.BtnExitShow.Contains(e.Location)) { EndShow(true); return; }
  }

  // Floating small window dragging (style == 1) for Monitoring / standalone stage clips!
  if (style == 1 && !testing && (clip == 36 || clip == 37 || clip == 42 || clip == 43 || clip == 10)) {
   held = true; drag = false; dragStageWin = true; down = Cursor.Position; origin = ShowBounds().Location; Capture = true;
   return;
  }

  // Contextual click ripple & voice reactions during Monitoring!
  if (clip == 36 && monStage != null) {
   TriggerMonitoringPoke(e.Location);
   return;
  }

  if (clip == 44) {
   if (summonStandbyAfter) Choose(45);
   else WithMonitoringMusic(0);
   return;
  }
  if (clip == 45) { WithMonitoringMusic(0); return; }
  if (clip == 37 || clip == 42 || clip == 43) { EndShow(true); return; }

  held = true; drag = false; dragStageWin = false; down = Cursor.Position; origin = anchor; Capture = true;
 }

 void TriggerMonitoringPoke(Point clickLoc) {
  double realSec = shownMs / 1000.0;
  PointF screenClick = new PointF(lastBlit.X+clickLoc.X-shownStage.X,lastBlit.Y+clickLoc.Y-shownStage.Y);
  clickRippleStartMs = now;
  clickRippleCenter = screenClick;
  if (!testing) soundFx.PlayOneShot(SoundFx.SfxPokePop);
  if (realSec >= 84.68 && realSec < 113.86) {
   pokeBubble = "呜哇！偷袭是要扣分的！";
   pokeUntil = now + 2600;
   forceShyPokeUntil = now + 2200;
  } else if (realSec < 72.0) {
   pokeBubble = "那里没有隐藏开关啦！";
   pokeUntil = now + 2500;
  } else {
   pokeBubble = pokeLines[(pokeCount++) % pokeLines.Length];
   pokeUntil = now + 2500;
  }
  last = -1; Render();
 }

 protected override void OnMouseMove(MouseEventArgs e) {
  base.OnMouseMove(e); if (!held) return;
  if(clip==Duet){DuoMove(Cursor.Position);return;}
  if(placing){ MovePlacement(PlacementPointer(e)); return; }
  Point p = Cursor.Position; int x = p.X - down.X, y = p.Y - down.Y;
  if (Math.Abs(x) + Math.Abs(y) > 5) drag = true;
  if (drag) {
   if (dragStageWin) {
    Rectangle r = Screen.FromPoint(p).WorkingArea;
    Rectangle sb = ShowBounds();
    stageWinPos = new Point(
     Math.Min(r.Right - sb.Width - 8, Math.Max(r.Left + 8, origin.X + x)),
     Math.Min(r.Bottom - sb.Height - 8, Math.Max(r.Top + 8, origin.Y + y))
    );
    last = -1; Render();
   } else {
    anchor = new Point(origin.X + x, origin.Y + y); land = -1000; Position();
   }
  }
 }

 protected override void OnMouseUp(MouseEventArgs e) {
  base.OnMouseUp(e); if (!held || e.Button != MouseButtons.Left) return;
  if(clip==Duet){DuoUp();return;}
  if(placing){
   MovePlacement(PlacementPointer(e));
   bool tap=!drag;
   FinishPlacement();
   if(tap && clip==36) TriggerMonitoringPoke(e.Location);
   return;
  }
  bool wasStageDrag = dragStageWin;
  bool didDrag = drag;
  held = false; dragStageWin = false; Capture = false;
  if (wasStageDrag) {
   if (!didDrag) {
    if (clip == 36 && monStage != null) TriggerMonitoringPoke(e.Location);
    else if (clip == 37 || clip == 42 || clip == 43) EndShow(true);
   }
   return;
  }
  if (clip == 41) { Clamp(); last = -1; Render(); return; }
  if(IsDress(clip)){
   if(didDrag){Clamp();land=-1000;Position();}
   else{lookLead=0;lookSource=1;start=now;lookPulse=start+280;lookHit=-5000;}
   last=-1;Render();return;
  }
  if (didDrag) { Clamp(); land = now; Position(); clickAt = -1000; }
  else if (now - clickAt < SystemInformation.DoubleClickTime) { clickAt = -1000; Play(uniform ? 7 : 5); }
  else {
   clickAt = now;
   if (praiseArmed && !uniform) {
    praiseArmed = false;
    idleSpecialSprite = 9; // proud praise pose!
    idleSpecialUntil = now + 3500;
    pokeBubble = "这次可是很努力的！你觉得怎么样？";
    pokeUntil = now + 3500;
    if (!testing) soundFx.PlayOneShot(SoundFx.SfxVoicePraise);
    last = -1; Render();
   } else {
    Play(uniform ? 8 : 3);
   }
  }
 }

 protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if (!Capture && held) {
  if(clip==Duet){held=drag=dragStageWin=false;return;}
   if(placing){ FinishPlacement(); return; }
   held=false;
   if(dragStageWin){ dragStageWin=false; return; }
   Clamp(); Position();
  } }

 void Position() {
  if (clip == 41) { last = -1; Render(); return; }
  double t = (now - land) / 1000.0; int bounce = t < .55 ? (int)(Math.Abs(Math.Sin(17 * t)) * Math.Exp(-6 * t) * side * .105) : 0;
  Location = new Point(anchor.X - side / 2, anchor.Y - side * 390 / 320 - bounce);
 }

 void CaptureDesktopSnapshotIfNeeded(Rectangle fullBounds, double realSec) {
  if(testing)return; if(tunnelSnapCaptured){if(realSec>85||realSec<68)ClearTunnelSnapshot();return;}
  if (realSec >= 71.2 && realSec < 72.0) {
   try {
    Bitmap snap = new Bitmap(Math.Max(64, fullBounds.Width), Math.Max(64, fullBounds.Height), PixelFormat.Format32bppPArgb);
    using (Graphics sg = Graphics.FromImage(snap)) {
     sg.CopyFromScreen(fullBounds.Left, fullBounds.Top, 0, 0, fullBounds.Size, CopyPixelOperation.SourceCopy);
    }
    ClearTunnelSnapshot();
    tunnelSnapshot = snap;
    tunnelSnapCaptured = true;
   } catch {}
  } else if (realSec < 68.0 || realSec > 86.0) {
   if (tunnelSnapshot != null) ClearTunnelSnapshot();
  }
 }

 void UpdateDesktopIconsIfActive(long curMs, long elapsedMs, Rectangle fullBounds) {
  if (testing || !desktopIcons.Enabled) return;
  if (curMs - lastIconTickMs < 48) return; // ~21 Hz smooth icon choreography
  lastIconTickMs = curMs;
  double tSec = elapsedMs / 1000.0;
  Rectangle wa = Screen.FromPoint(anchor).WorkingArea;
  song.Analyzer.CopyScope(iconScopeBuf, iconBeatBuf);

  if (clip == 36) {
   int mode = MonitoringStage.IconModeForTime(tSec);
   MonitoringStage.ForegroundPlan plan = monStage.ComputeForegroundPlan(fullBounds.Width, fullBounds.Height, tSec, 0);
   PointF mikuCtr = new PointF(fullBounds.Left + plan.CenterX, fullBounds.Top + (plan.IsPeephole ? plan.CenterY : plan.BottomY - plan.TargetH * 0.5f));
   desktopIcons.AnimateChoreography(
    mode, wa, tSec, song.Analyzer.BeatPulse, iconScopeBuf,
    OffsetRect(monStage.MasterFaderTrackRect, fullBounds.Location),
    fullBounds.Top + monStage.MasterFaderKnobY,
    OffsetRect(monStage.ScopeBoxRect, fullBounds.Location),
    OffsetRect(monStage.TempoBoxRect, fullBounds.Location),
    mikuCtr, Rectangle.Empty, -1, PointF.Empty, null, null, RectangleF.Empty
   );
  } else if (clip == 40) {
   desktopIcons.AnimateChoreography(
    3, wa, tSec, song.Analyzer.BeatPulse, iconScopeBuf,
    RectangleF.Empty, 0f, RectangleF.Empty, RectangleF.Empty, PointF.Empty, Rectangle.Empty,
    tetrisStage.ActiveIconIndex,
    new PointF(fullBounds.Left + tetrisStage.ActiveIconPos.X, fullBounds.Top + tetrisStage.ActiveIconPos.Y),
    tetrisStage.LockedIconIds,
    OffsetPoints(tetrisStage.LockedIconPos, fullBounds.Location),
    OffsetRect(tetrisStage.HoldingBoxRect, fullBounds.Location)
   );
  } else if (clip == 45 && cachedPlayerRect != Rectangle.Empty) {
   desktopIcons.AnimateChoreography(
    4, wa, tSec, song.Analyzer.BeatPulse, iconScopeBuf,
    RectangleF.Empty, 0f, RectangleF.Empty, RectangleF.Empty, PointF.Empty, cachedPlayerRect,
    -1, PointF.Empty, null, null, RectangleF.Empty
   );
  } else if (clip == 37 || clip == 41 || clip == 42 || clip == 43) {
   int mode = (clip == 41 || clip == 43) ? 2 : 1;
   desktopIcons.AnimateChoreography(
    mode, wa, tSec, song.Analyzer.BeatPulse, iconScopeBuf,
    OffsetRect(monStage.MasterFaderTrackRect, fullBounds.Location),
    fullBounds.Top + monStage.MasterFaderKnobY,
    OffsetRect(monStage.ScopeBoxRect, fullBounds.Location),
    OffsetRect(monStage.TempoBoxRect, fullBounds.Location),
    new PointF(fullBounds.Left + fullBounds.Width * 0.5f, fullBounds.Top + fullBounds.Height * 0.48f),
    Rectangle.Empty, -1, PointF.Empty, null, null, RectangleF.Empty
   );
  }
 }

 static RectangleF OffsetRect(RectangleF r, Point offset) {
  if (r.IsEmpty) return r;
  return new RectangleF(r.X + offset.X, r.Y + offset.Y, r.Width, r.Height);
 }

 static PointF[] OffsetPoints(PointF[] pts, Point offset) {
  if (pts == null || pts.Length == 0) return pts;
  PointF[] res = new PointF[pts.Length];
  for (int i = 0; i < pts.Length; i++) res[i] = new PointF(pts[i].X + offset.X, pts[i].Y + offset.Y);
  return res;
 }

 Point lastEyeMouse;
 void Render() {
  int playlistSlot = 11 + pieces.Length;
  long curMs = now;
  double dtSec = (lastTickMs > 0) ? Math.Max(0.005, Math.Min(0.2, (curMs - lastTickMs) / 1000.0)) : 0.033;
  lastTickMs = curMs;
  song.Analyzer.DecayVisuals(dtSec);
  if(clip==Duet){RenderDuo();return;}

  if (!IsShowClip(clip) && !IsOverlayMode(clip) && now - land < 640) Position();
  if(paused && ManualClip(clip) && shownClip==clip){
   if(placementDirty || last<0 || ((clip==36 || clip==37) && lastEyeMouse!=Cursor.Position)) DrawMonitoringFrame(clip,shownMs);
   last=(int)(shownMs*30/1000);return;
  }
  if (paused && last >= 0) return;
  long elapsed = Math.Max(0, now - start);
  if (IsShowClip(clip) && sample != null) { long position = sample.Position; if (position >= 0) elapsed = position; }
  int frame = (int)(elapsed * 30 / 1000);

  if(IsDress(clip)){RenderDress(elapsed,frame);return;}
  if (IsMonitoringClip(clip)) {
   if (clip == 44 && elapsed >= 1650) {
    if (testing) { clip = 36; return; }
    if (summonStandbyAfter) Choose(45); else WithMonitoringMusic(0);
    return;
   }
   if (clip == 36 && elapsed >= Track.MonitoringDuration) {
    if (loop) {
     if (sample != null) { WithMonitoringMusic(0); loop = true; repeat.Checked = true; return; }
     start = now; frame = 0; last = -1; elapsed = 0;
    } else { EndShow(true); return; }
   }
   if (clip == 40 && tetrisStage != null) {
    tetrisStage.IconsVisible = desktopIcons.Enabled;
    tetrisStage.Update(dtSec, song.Analyzer, testing ? null : soundFx);
   }

   Rectangle fullBounds = ShowBounds();
   if (clip == 45 && curMs - lastPlayerScanMs > 900) {
    lastPlayerScanMs = curMs;
    if (!testing) DesktopIcons.FindExternalPlayerWindow(fullBounds, Handle, out cachedPlayerRect, out cachedPlayerTitle);
   }
   if (clip == 36) CaptureDesktopSnapshotIfNeeded(fullBounds, elapsed / 1000.0);
   UpdateDesktopIconsIfActive(curMs, elapsed, fullBounds);

   bool animActive = (ManualClip(clip) && placementDirty) || (now - clickRippleStartMs < 500) || typingInline || (now < dissolveUntil);
   if (last == frame && !animActive) return;
   last = frame;
   DrawMonitoringFrame(clip, elapsed);
   return;
  }

  // Idle special sprite override (head-pat / praise) or inline typing on classic pet
  if (clip < 6 && (now < idleSpecialUntil || typingInline || now < dissolveUntil)) {
   if (last == frame && !typingInline && now >= dissolveUntil && now >= idleSpecialUntil) return;
   last = frame;
   DrawIdleSpecialFrame();
   return;
  }

  int n = offsets[clip].Length;
  if (clip == 10 && elapsed >= Track.Duration) {
   if (loop) {
    if (sample != null) { WithMusic(0); loop = true; repeat.Checked = true; return; }
    start = now; frame = 0; last = -1;
   } else { EndShow(true); return; }
  }
  if (frame >= n) {
   if (!loop && clip < 3 && rest == 0) rest = 50;
   if (frame < n + rest) frame = n - 1;
   else {
    if (!loop) { int[] order = { 2, 1, 0, 1, 2, 0 }; clip = uniform ? playlistSlot : clip >= 3 ? 0 : order[automatic++ % order.Length]; }
    frame = 0; start = now; rest = 0; last = -1;
   }
  }
  if (last == frame) return;
  if (clip == 10 && last >= 0 && offsets[10][last] == offsets[10][frame] && !EchoActive(10,last) && !EchoActive(10,frame) && (style == 0 || stage.Same(last, frame, Width, Height))) { last = frame; return; }
  last = frame; DrawFrame(clip, frame);
 }

 void DrawInlineTypingOverlay(Graphics g, float anchorRightX, float topY) {
  string txt = typingInline ? imeBox.Text : (now < dissolveUntil ? dissolveText : "");
  if (typingInline) {
   string caret = (((now / 420) % 2) == 0) ? "|" : "";
   string disp = String.IsNullOrEmpty(txt) ? ("输入指令…" + caret) : (txt + caret);
   using (Font f = new Font("Microsoft YaHei UI", 12.5f, FontStyle.Bold)) {
    SizeF sz = g.MeasureString(disp, f);
    float x = Math.Max(8f, anchorRightX - sz.Width - 10f);
    using (SolidBrush sh = new SolidBrush(Color.FromArgb(225, 10, 14, 24))) {
     g.DrawString(disp, f, sh, x + 1.5f, topY + 1.5f);
     g.DrawString(disp, f, sh, x - 1.5f, topY);
    }
    using (SolidBrush wb = new SolidBrush(String.IsNullOrEmpty(txt) ? Color.FromArgb(210, 200, 235, 245) : Color.FromArgb(255, 255, 255, 255)))
     g.DrawString(disp, f, wb, x, topY);
    if (!String.IsNullOrEmpty(caret) && !String.IsNullOrEmpty(txt)) {
     SizeF ts = g.MeasureString(txt, f);
     using (SolidBrush pk = new SolidBrush(Color.FromArgb(255, 255, 98, 178)))
      g.DrawString("|", f, pk, x + ts.Width - 8f, topY);
    }
   }
  } else if (now < dissolveUntil && !String.IsNullOrEmpty(txt)) {
   float rem = (dissolveUntil - now) / 1000f;
   monStage.DrawBorderlessGlitchSpeech(g, txt, Math.Max(80f, anchorRightX - 90f), topY + 28f, rem);
  }
 }

 void DrawIdleSpecialFrame() {
  int spIdx = (now < idleSpecialUntil && idleSpecialSprite >= 0) ? idleSpecialSprite : 0;
  int extraW = (typingInline || now < dissolveUntil) ? 260 : 0;
  int w = side + extraW;
  int h = side * 390 / 320;
  Point dst = new Point(anchor.X - side / 2 - extraW, anchor.Y - h);
  using (Bitmap output = new Bitmap(w, h, PixelFormat.Format32bppPArgb)) {
   using (Graphics g = Graphics.FromImage(output)) {
    g.Clear(Color.Transparent);
    g.SmoothingMode = SmoothingMode.AntiAlias;
    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
    Bitmap sp = monStage.GetSprite(spIdx);
    if (sp != null) {
     float th = h * 0.90f;
     float tw = sp.Width * (th / sp.Height);
     g.DrawImage(sp, extraW + (side - tw) * 0.5f, h - th - 4f, tw, th);
    }
    if (now < pokeUntil && !String.IsNullOrEmpty(pokeBubble)) {
     monStage.DrawBorderlessGlitchSpeech(g, pokeBubble, extraW + side * 0.5f, h * 0.24f, (pokeUntil - now) / 1000f);
    }
    DrawInlineTypingOverlay(g, extraW + side * 0.15f, h * 0.28f);
   }
   BlitLayered(output, dst);
  }
 }

 void DrawMonitoringFrame(int k, long elapsedMs) {
  Rectangle fullBounds = ShowBounds();
  if(ManualClip(k))fullBounds=PreparePlacement(k,elapsedMs,fullBounds);
  Point cur = Cursor.Position;
  lastEyeMouse=cur;
  PointF relCursorFull = new PointF(cur.X - fullBounds.X, cur.Y - fullBounds.Y);
  string activeSpeech = (now < pokeUntil) ? pokeBubble : "";
  float speechRem = (now < pokeUntil) ? ((pokeUntil - now) / 1000f) : 1f;
  float ripplePhase = (now - clickRippleStartMs >= 0 && now - clickRippleStartMs < 460) ? ((now - clickRippleStartMs) / 460f) : 0f;
  bool forceShy = (now < forceShyPokeUntil);
  int interactiveMode = (k == 36) ? 0 : (k == 37) ? 1 : (k == 38) ? 2 : (k == 39) ? 3 : (k == 41) ? 4 : (k == 42) ? 5 : (k == 43) ? 6 : (k == 44) ? 7 : 8;

  // Mode 45: Window-Watch Standby (sprite 4 back-turned pointing toward detected player window!)
  if (k == 45) {
   int w = Math.Max(260, side + 80), h = (int)(w * 1.15f);
   Point dst;
   if (cachedPlayerRect != Rectangle.Empty) {
    dst = new Point(Math.Max(fullBounds.Left + 8, cachedPlayerRect.Left - w + 28), Math.Max(fullBounds.Top + 16, Math.Min(fullBounds.Bottom - h - 42, cachedPlayerRect.Bottom - h + 18)));
   } else {
    dst = new Point(anchor.X - w / 2, anchor.Y - h);
   }
   using (Bitmap output = new Bitmap(w, h, PixelFormat.Format32bppPArgb)) {
    using (Graphics g = Graphics.FromImage(output)) {
     g.Clear(Color.Transparent);
     g.SmoothingMode = SmoothingMode.AntiAlias;
     g.InterpolationMode = InterpolationMode.HighQualityBicubic;
     Bitmap sp = monStage.GetSprite(4);
     if (sp != null) {
      float th = h * 0.86f, tw = sp.Width * (th / sp.Height);
      g.DrawImage(sp, (w - tw) * 0.5f, h - th - 6f, tw, th);
     }
     string msg = cachedPlayerRect != Rectangle.Empty ? "点开这个就能开始咯！" : "等待播放《视监》或《脑蚀》…";
     monStage.DrawBorderlessGlitchSpeech(g, msg, w * 0.5f, h * 0.22f, 2.0f);
     DrawInlineTypingOverlay(g, w * 0.85f, h * 0.28f);
    }
    BlitLayered(output, dst);
   }
   return;
  }

  // Standalone Tetris (clip 40)
  if (k == 40) {
   wallpaperWin.DetachAndRestoreWallpaper();
   Rectangle bounds = testing ? new Rectangle(-7600, -7700, 960, 540) : (style == 1 ? fullBounds : Screen.FromPoint(anchor).WorkingArea);
   using (Bitmap output = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppPArgb)) {
    using (Graphics g = Graphics.FromImage(output)) {
     g.Clear(Color.Transparent);
     tetrisStage.Render(g, bounds.Width, bounds.Height, elapsedMs, song.Analyzer, monStage);
    }
    BlitLayered(output, bounds.Location);
   }
   return;
  }

  // Standalone floating HUD bar (clip 41)
  if (k == 41) {
   Rectangle wa = Screen.FromPoint(anchor).WorkingArea;
   int hw = Math.Min(wa.Width - 32, Math.Max(680, (int)(wa.Width * 0.68)));
   int hh = 128;
   Rectangle bounds = testing ? new Rectangle(-7600, -7700, 760, 128) : new Rectangle(Math.Max(wa.Left + 12, Math.Min(wa.Right - hw - 12, anchor.X - hw / 2)), wa.Bottom - hh - 4, hw, hh);
   using (Bitmap output = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppPArgb)) {
    using (Graphics g = Graphics.FromImage(output)) {
     g.Clear(Color.Transparent);
     monStage.DrawMikuWorldHudThemed(g, bounds.Width, bounds.Height, elapsedMs / 1000.0, song.Analyzer, 1f, Color.FromArgb(72, 230, 225), true);
     int beatIdx = song.Analyzer.BeatCount;
     Bitmap sit = monStage.GetSprite((beatIdx % 2 == 0) ? 5 : 6);
     if (sit != null) {
      float sh = Math.Min(bounds.Height - 6f, 108f);
      float sw = sit.Width * (sh / sit.Height);
      g.DrawImage(sit, bounds.Width - sw - 8f, Math.Max(2f, bounds.Height - sh - 4f), sw, sh);
     }
    }
    BlitLayered(output, bounds.Location);
   }
   return;
  }

  // === 3-LAYER DESKTOP WALLPAPER SANDWICH (Phase 2 Priority!) ===
  if (UsesWallpaperSandwich(k) && !testing) {
   if (!wallpaperWin.IsAttached) wallpaperWin.AttachToDesktopWallpaper(fullBounds);
   if (now - lastWallKeepMs > 1200) { lastWallKeepMs = now; wallpaperWin.KeepBehindIcons(); }
   wallpaperWin.RenderFrame(delegate(Graphics wg, int ww, int wh) {
    monStage.RenderBackground(wg, ww, wh, elapsedMs, relCursorFull, interactiveMode, song.Analyzer, true);
   });

   MonitoringStage.ForegroundPlan plan = monStage.ComputeForegroundPlan(fullBounds.Width, fullBounds.Height, elapsedMs / 1000.0, interactiveMode);
   Rectangle fgBounds = new Rectangle(
    fullBounds.Left + plan.TightBounds.X,
    fullBounds.Top + plan.TightBounds.Y,
    plan.TightBounds.Width,
    plan.TightBounds.Height
   );
   using (Bitmap output = new Bitmap(fgBounds.Width, fgBounds.Height, PixelFormat.Format32bppPArgb)) {
    using (Graphics g = Graphics.FromImage(output)) {
     g.Clear(Color.Transparent);
     monStage.RenderForeground(g, fullBounds, fgBounds, elapsedMs, relCursorFull, interactiveMode, song.Analyzer, activeSpeech, speechRem, tunnelSnapshot, ripplePhase, clickRippleCenter, forceShy);
     DrawInlineTypingOverlay(g, fgBounds.Width * 0.45f, fgBounds.Height * 0.24f);
    }
    BlitLayered(output, fgBounds.Location);
   }
   return;
  }

  // === Composite Fallback (style==0, style==1, style==2, clip==38/39/44, or --test) ===
  Rectangle compBounds;
  if (k == 38) {
   int sz = Math.Max(240, (int)(side * 1.18));
   compBounds = new Rectangle(anchor.X - sz / 2, anchor.Y - sz, sz, sz);
  } else if (k == 39) {
   compBounds = new Rectangle(anchor.X - side / 2, anchor.Y - side * 390 / 320, side, side * 390 / 320);
  } else {
   compBounds = fullBounds;
  }
  using (Bitmap output = new Bitmap(compBounds.Width, compBounds.Height, PixelFormat.Format32bppPArgb)) {
   using (Graphics g = Graphics.FromImage(output)) {
    g.Clear(Color.Transparent);
    if (k == 38 || k == 39 || k == 44 || style == 0) {
     monStage.RenderForeground(g, compBounds, compBounds, elapsedMs, relCursorFull, interactiveMode, song.Analyzer, activeSpeech, speechRem, tunnelSnapshot, ripplePhase, clickRippleCenter, forceShy);
    } else {
     monStage.RenderBackground(g, compBounds.Width, compBounds.Height, elapsedMs, relCursorFull, interactiveMode, song.Analyzer, true);
     monStage.RenderForeground(g, compBounds, compBounds, elapsedMs, relCursorFull, interactiveMode, song.Analyzer, activeSpeech, speechRem, tunnelSnapshot, ripplePhase, clickRippleCenter, forceShy);
    }
    DrawInlineTypingOverlay(g, compBounds.Width * 0.45f, compBounds.Height * 0.24f);
   }
   BlitLayered(output, compBounds.Location);
  }
 }

 void BlitLayered(Bitmap output, Point dst) {
  lastBlit=dst;
  IntPtr dc = CreateCompatibleDC(IntPtr.Zero);
  IntPtr bm = output.GetHbitmap(Color.FromArgb(0));
  IntPtr old = SelectObject(dc, bm);
  try {
   Size size = output.Size;
   Point src = Point.Empty;
   Blend b = new Blend { opacity = 255, format = 1 };
   if (!UpdateLayeredWindow(Handle, IntPtr.Zero, ref dst, ref size, dc, ref src, 0, ref b, 2))
    throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
  } finally {
   SelectObject(dc, old); DeleteObject(bm); DeleteDC(dc);
  }
 }

 void DrawFrame(int k, int i) {
  BinaryReader reader = k < 6 ? input : br;
  reader.BaseStream.Position = offsets[k][i];
  bool onStage = k == 10 && style != 0;
  Rectangle bounds = onStage ? ShowBounds() : new Rectangle(anchor.X - side / 2, anchor.Y - side * 390 / 320, side, side * 390 / 320);
  if(k>=6){DrawBrain(k,i,bounds,onStage);return;}
  using(var stream=new MemoryStream(reader.ReadBytes(reader.ReadInt32())))
  using(var image=new Bitmap(stream))
  using(var output=new Bitmap(bounds.Width,bounds.Height,PixelFormat.Format32bppPArgb)){
   using(var g=Graphics.FromImage(output))
   using(var ia=new ImageAttributes()){
    g.CompositingMode=CompositingMode.SourceCopy;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
    g.PixelOffsetMode=PixelOffsetMode.HighQuality;g.CompositingQuality=CompositingQuality.HighQuality;g.SmoothingMode=SmoothingMode.HighQuality;
    ia.SetWrapMode(WrapMode.TileFlipXY);
    g.DrawImage(image,new Rectangle(Point.Empty,output.Size),0,0,image.Width,image.Height,GraphicsUnit.Pixel,ia);
   }
   BlitLayered(output,now-land<600?Location:bounds.Location);
  }
 }

 void RenderQaContactSheet(string outPath) {
  int tw = 480, th = 270, cols = 4, rows = 4;
  using (Bitmap sheet = new Bitmap(cols * tw, rows * th, PixelFormat.Format32bppArgb))
  using (Graphics sg = Graphics.FromImage(sheet))
  using (Bitmap synthSnap = new Bitmap(960, 540, PixelFormat.Format32bppArgb)) {
   using (Graphics sn = Graphics.FromImage(synthSnap)) {
    monStage.RenderComposite(sn, 960, 540, 52000, new PointF(480, 270), 0, song.Analyzer, "", 0f, null);
   }
   sg.Clear(Color.FromArgb(255, 8, 10, 16));
   long[] times = {
    2900, 34300, 48000, 69600,
    79500, 89200, 97300, 106500,
    113400, 120000, 137800, 141900,
    152000, 161600, 171500, -1 // -1 = Tetris!
   };
   string[] names = {
    "Act1 Knock 00:02.9", "Act2 Float 00:34.3", "Act3 18-CAM 00:48.0", "Act3 5-Clone 01:09.6",
    "Act4 CRT Tunnel 01:19.5", "Act5 Zukyun 01:29.2", "Act5 Crouch 01:37.3", "Act6 CalmHeart 01:46.5",
    "Act6 4-Clone 01:53.4", "Act7 Bridal 02:00.0", "Act8 FOUND Eye 02:17.8", "Act8 FOUND Smile 02:21.9",
    "Act9 CalmHeart 02:32.0", "Act9 Pose S24 02:41.6", "Act9 BridalWave 02:51.5", "Tetris + Hologram"
   };
   using (Font f = new Font("Consolas", 11f, FontStyle.Bold))
   using (SolidBrush bgTag = new SolidBrush(Color.FromArgb(200, 0, 0, 0)))
   using (SolidBrush fgTag = new SolidBrush(Color.FromArgb(255, 110, 255, 245))) {
    for (int i = 0; i < 16; i++) {
     int r = i / cols, col = i % cols;
     using (Bitmap tile = new Bitmap(960, 540, PixelFormat.Format32bppPArgb))
     using (Graphics tg = Graphics.FromImage(tile)) {
      tg.Clear(Color.FromArgb(255, 10, 12, 20));
      if (times[i] >= 0) {
       monStage.RenderComposite(tg, 960, 540, times[i], new PointF(610, 250), 0, song.Analyzer, "", 0f, synthSnap);
      } else {
       tetrisStage.ResetGame();
       tetrisStage.Render(tg, 960, 540, 800, song.Analyzer, monStage);
      }
      sg.DrawImage(tile, col * tw, r * th, tw, th);
      sg.FillRectangle(bgTag, col * tw + 4, r * th + 4, 210, 22);
      sg.DrawString(names[i], f, fgTag, col * tw + 10, r * th + 7);
     }
    }
   }
   Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)));
   sheet.Save(outPath, ImageFormat.Jpeg);
  }
 }

 static double MeasureNonDarkRatio(Bitmap bmp) {
  int total = 0, bright = 0;
  for (int y = 40; y < bmp.Height - 90; y += 8) {
   for (int x = 40; x < bmp.Width - 40; x += 8) {
    Color c = bmp.GetPixel(x, y);
    total++;
    int l = (c.R + c.G + c.B) / 3;
    if (c.A > 120 && l > 34) bright++;
   }
  }
  return total == 0 ? 0.0 : (bright / (double)total);
 }

 protected override void Dispose(bool disposing) {
  if (disposing) {
   song.Closed = true;ritual.Dispose();
   if(costumes!=null){foreach(Bitmap f in costumes)if(f!=null)f.Dispose();costumes=null;}
   ClearTunnelSnapshot();
   if (!testing) { desktopIcons.Dispose(); wallpaperWin.Dispose(); soundFx.Dispose(); }
   else { wallpaperWin.Dispose(); soundFx.Dispose(); }
   if (sample != null) StopSample();
   if (tray != null) { tray.Visible = false; tray.Dispose(); tray = null; }
   clock.Dispose(); menu.Dispose(); input.Dispose(); br.Dispose();
   if (monStage != null) monStage.Dispose();
   if (tetrisStage != null) tetrisStage.Dispose();
   ReleaseArt(); Owner = null; stage.Dispose();
  }
  base.Dispose(disposing);
 }

 static System.Threading.EventWaitHandle signal;
 [STAThread] static int Main(string[] args) {
  SetProcessDPIAware(); Application.EnableVisualStyles();
  bool proof=args.Length==2 && args[0]=="--brain-check", video=args.Length==1 && args[0]=="--brain-video";
  bool monvid=args.Length==1&&(args[0]=="--monitor-video"||args[0]=="--monitor-check"||args[0]=="--drag-demo"||args[0]=="--gaze-demo");
  if(args.Length==1&&args[0]=="--scan-audio")return ScanAudio();
  if(args.Length==1&&args[0]=="--dress-match")return MatchExcerpt();
  bool dressVideo=args.Length==1&&args[0]=="--dress-video";
  bool duetVideo=args.Length==1&&args[0]=="--duet-video";
  bool fullVideo=args.Length==1&&args[0]=="--t-video";
  bool test = fullVideo||duetVideo||dressVideo || monvid || proof || video || (args.Length > 0 && args[0] == "--test");
  string qaPath = (args.Length >= 2 && args[0] == "--render-qa") ? args[1] : null;
  try {
   if (!test && qaPath == null) {
    bool first;
    signal = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.AutoReset, @"Local\MikuStage4920_Start", out first);
    if (!first) { signal.Set(); signal.Dispose(); return 0; }
   }
   using (Pet p = new Pet(test || qaPath != null)) {
    if(fullVideo){p.ScoreVideo();return 0;}
    if(duetVideo){p.DuetVideo();return 0;}
    if(dressVideo){p.DressMovie();return 0;}
    if(monvid){p.MonitorMovie(args[0]=="--monitor-check",args[0]=="--drag-demo",args[0]=="--gaze-demo");return 0;}
    if(proof||video){p.StageFrames(proof?args[1]:null,video);return 0;}
    if (qaPath != null) {
     p.RenderQaContactSheet(qaPath);
     return 0;
    }
    if (test) {
     p.TestPlacement();
     p.TestGaze();
     p.TestOrbit();
     p.TestScenery();p.TestBrainQuality();
     var pose=p.monStage.GetSprite(23);
     if(pose.Width!=472 || pose.Height!=488)throw new Exception("Kneel cel");
     for(int y=0;y<220;y++)for(int x=0;x<pose.Width;x++)if(pose.GetPixel(x,y).A>0 && (y<33?(x<120||x>360):(x<72||x>410)))throw new Exception("extra hair");
     foreach(double t in new[]{95.9,97.0,98.31,166.2,166.33,166.4}){
      var plan=p.monStage.ComputeForegroundPlan(1280,720,t,0);
      if(plan.TargetH<245 || plan.TargetH>254 || Math.Abs(plan.CenterX-(t<100?628:852))>20)throw new Exception("Kneel placement");
     }
     var lean=p.monStage.GetSprite(22);
     if(lean.GetPixel(260,278).R>185)throw new Exception("Unexpected pointer on pose 22");
     // 1. Verify ALL embedded resources & counts
     using (Stream music = Assembly.GetExecutingAssembly().GetManifestResourceStream("pcm")) if (music == null || music.Length != 23594668) throw new Exception("brainrot_audio");
     using (Stream monMusic = Assembly.GetExecutingAssembly().GetManifestResourceStream("mon_pcm")) if (monMusic == null || monMusic.Length != 33958348) throw new Exception("mon_studio_audio");
     if (p.monStage.SpriteCount < 45) throw new Exception("mon_sprites:" + p.monStage.SpriteCount);
     if (p.soundFx.Count < 8) throw new Exception("sfx_count:" + p.soundFx.Count);
     string hostMode = WallpaperStageWindow.ProbeDesktopHost();
     Console.WriteLine("Desktop host probe: " + hostMode);

     // 2. STRICT NON-BLANK PIXEL VERIFICATION across ALL 10 Monitoring Acts (direct true-MP3 ms)!
     long[] checkMs = { 2900, 18000, 34300, 48000, 55400, 69600, 79500, 89200, 97300, 106500, 120000, 137800, 141900, 152000, 161600, 171500, 174800 };
     using (Bitmap synthSnap = new Bitmap(960, 540, PixelFormat.Format32bppPArgb)) {
      using (Graphics sn = Graphics.FromImage(synthSnap)) {
       p.monStage.RenderComposite(sn, 960, 540, 52000, new PointF(480, 270), 0, p.song.Analyzer, "", 0f, null);
      }
      foreach (long ms in checkMs) {
       using (Bitmap bmp = new Bitmap(960, 540, PixelFormat.Format32bppPArgb))
       using (Graphics g = Graphics.FromImage(bmp)) {
        g.Clear(Color.FromArgb(255, 8, 10, 16));
        p.monStage.RenderComposite(g, 960, 540, ms, new PointF(560, 250), 0, p.song.Analyzer, "", 0f, synthSnap);
        double ratio = MeasureNonDarkRatio(bmp);
        if (ratio < 0.06 && ms < 174500) throw new Exception("Blank/dark Monitoring frame at " + ms + "ms ratio=" + ratio.ToString("0.000"));
       }
       // Also verify tight Foreground layer has visible alpha pixels!
       MonitoringStage.ForegroundPlan plan = p.monStage.ComputeForegroundPlan(960, 540, ms / 1000.0, 0);
       using (Bitmap fg = new Bitmap(plan.TightBounds.Width, plan.TightBounds.Height, PixelFormat.Format32bppPArgb))
       using (Graphics g = Graphics.FromImage(fg)) {
        g.Clear(Color.Transparent);
        p.monStage.RenderForeground(g, new Rectangle(0, 0, 960, 540), plan.TightBounds, ms, new PointF(560, 250), 0, p.song.Analyzer, "", 0f, synthSnap, 0f, PointF.Empty, false);
        int opaque = 0;
        for (int y = 0; y < fg.Height; y += 6) for (int x = 0; x < fg.Width; x += 6) if (fg.GetPixel(x, y).A > 180) opaque++;
        if (opaque < 120) throw new Exception("Empty foreground layer at " + ms + "ms opaque=" + opaque);
       }
      }
     }

     // 3. Real-time AudioAnalyzer kick-drum onset & BPM detection (128 BPM)
     AudioAnalyzer az = p.song.Analyzer;
     int sr = 48000;
     int beatSamples = (int)(sr * 60.0 / 128.0);
     for (int n = 0; n < sr * 5; n++) {
      int phase = n % beatSamples;
      double s = (phase < 2800) ? Math.Sin(2.0 * Math.PI * (110.0 - 55.0 * (phase / 2800.0)) * phase / sr) * Math.Exp(-phase / 650.0) * 0.85 : Math.Sin(2.0 * Math.PI * 440.0 * n / sr) * 0.02;
      az.AddSample(s, s * 0.92, sr);
     }
     if (az.BeatCount < 6) throw new Exception("beat_detect_count:" + az.BeatCount);
     if (az.DetectedBpm < 115 || az.DetectedBpm > 140) throw new Exception("beat_detect_bpm:" + az.DetectedBpm);

     // 4. DesktopIcons pure coordinate choreography checks (zero Explorer mutation!)
     Rectangle desk = new Rectangle(0, 0, 1920, 1080);
     Point[] cOrbit = DesktopIcons.ComputeChoreography(1, 14, 3, desk, 1.0, 0.3f, null, RectangleF.Empty, 0f, RectangleF.Empty, RectangleF.Empty, new PointF(960, 500), Rectangle.Empty, -1, PointF.Empty, null, null, RectangleF.Empty);
     Point[] cFusion = DesktopIcons.ComputeChoreography(2, 16, 3, desk, 2.0, 0.6f, new float[160], new RectangleF(120, 960, 20, 90), 990f, new RectangleF(240, 955, 1300, 110), new RectangleF(1600, 955, 280, 110), new PointF(960, 500), Rectangle.Empty, -1, PointF.Empty, null, null, RectangleF.Empty);
     if (Math.Abs(cFusion[3].X - 104) > 4 || Math.Abs(cFusion[3].Y - 964) > 4) throw new Exception("recycle_fader_binding");
     Point[] cWin = DesktopIcons.ComputeChoreography(4, 10, 0, desk, 0.5, 0f, null, RectangleF.Empty, 0f, RectangleF.Empty, RectangleF.Empty, PointF.Empty, new Rectangle(1100, 220, 620, 380), -1, PointF.Empty, null, null, RectangleF.Empty);
     if (cWin[0].Y < 595 || cWin[0].Y > 625) throw new Exception("window_watch_icons");

     // 5. TetrisStage icon-carry + defeat laser sequence
     p.tetrisStage.SetDesktopIconCount(12);
     p.tetrisStage.ResetGame();
     if (p.tetrisStage.ActiveIconIndex < 0) throw new Exception("tetris_icon_bind");
     int scoreBefore = p.tetrisStage.Score;
     p.tetrisStage.HandleKey(Keys.Left);
     p.tetrisStage.HandleKey(Keys.Up);
     p.tetrisStage.HandleKey(Keys.Space);
     if (p.tetrisStage.Score <= scoreBefore) throw new Exception("tetris_score");
     p.tetrisStage.TriggerDefeatDemo();
     p.tetrisStage.Update(1.2, az, null);
     if (p.tetrisStage.DefeatPhase != 2) throw new Exception("tetris_laser_phase:" + p.tetrisStage.DefeatPhase);
     p.DrawMonitoringFrame(40, 1200);
     p.tetrisStage.Update(1.2, az, null);
     if (p.tetrisStage.DefeatPhase != 3) throw new Exception("tetris_surrender_phase:" + p.tetrisStage.DefeatPhase);
     p.DrawMonitoringFrame(40, 2500);
     p.tetrisStage.ResetGame();

     // 6. Head-pat reversal state machine + inline command parser
     RectangleF head = new RectangleF(100, 100, 160, 80);
     bool pat = false;
     int[] xs = { 120, 175, 125, 180, 130, 185 };
     for (int i = 0; i < xs.Length; i++) if (p.UpdateHeadPatState(new Point(xs[i], 130), head, 1000 + i * 110)) pat = true;
     if (!pat) throw new Exception("head_pat_detect");
     if (p.ExecuteCommand("MikuMiku，给我表演视监。", false) != "summon_monitoring") throw new Exception("cmd_summon");
     p.EndShow(false);

     // 7. Standalone modes, basic interactions, dual-song triggers & all 24 《脑蚀》 HD modules
     p.DrawMonitoringFrame(44, 600);
     p.DrawMonitoringFrame(45, 600);
     p.DrawMonitoringFrame(41, 3000);
     p.DrawMonitoringFrame(42, 3000);
     p.DrawMonitoringFrame(43, 3000);
     p.DrawMonitoringFrame(37, 15000);
     p.DrawMonitoringFrame(38, 15000);
     p.DrawMonitoringFrame(39, 2000);
     if (MonitoringStage.IconModeForTime(15.0) != 1 || MonitoringStage.IconModeForTime(55.0) != 2 || MonitoringStage.IconModeForTime(108.0) != 2 || MonitoringStage.IconModeForTime(160.0) != 2) throw new Exception("icon_mode");

     p.Play(1);
     MouseEventArgs e = new MouseEventArgs(MouseButtons.Left, 1, 40, 40, 0);
     p.OnMouseDown(e); p.OnMouseUp(e); if (p.clip != 3) throw new Exception("click");
     p.OnMouseDown(e); p.OnMouseUp(e); if (p.clip != 5) throw new Exception("double");
     p.pause.PerformClick(); if (!p.paused) throw new Exception("pause");
     p.pause.PerformClick(); if (p.paused) throw new Exception("resume");
     p.repeat.PerformClick(); if (!p.loop) throw new Exception("repeat");
     p.OnMouseDown(e); p.down = Point.Add(p.down, new Size(25, 30)); p.OnMouseMove(e);
     Point moved = p.anchor; if (!p.drag || moved.X != -8025) throw new Exception("drag");
     p.held = false; p.Capture = false;

     p.song.TitleSong = 0; p.song.Catalog=0; p.song.Title = true; p.testing = false; p.style = 0; p.ListenTick(); p.testing = true;
     if (!p.active || p.clip != 10) throw new Exception("trigger_brainrot");
     p.song.Title = false; p.song.TitleSong = -1; p.testing = false; p.lastSignal = -10000; p.scanAt = 0; p.ListenTick(); p.testing = true; if (p.clip != 5) throw new Exception("restore_brainrot");
     p.song.TitleSong = 1; p.song.Title = true; p.testing = false; p.style = 2; p.scanAt = 0; p.ListenTick(); p.testing = true;
     if (!p.active || p.clip != 36) throw new Exception("trigger_monitoring");
     p.song.Title = false; p.song.TitleSong = -1; p.testing = false; p.lastSignal = -10000; p.scanAt = 0; p.ListenTick(); p.testing = true; if (p.clip != 5) throw new Exception("restore_monitoring");

     if (!Song.IsSong("ブレインロット") || !Song.IsSong("Brain Rot") || !Song.IsSong("脑蚀") || Song.IsSong("Monitoring")) throw new Exception("titles_brainrot");
     if (!Song.IsMonitoring("DECO*27 - モニタリング feat. 初音ミク") || !Song.IsMonitoring("Monitoring") || !Song.IsMonitoring("视监") || Song.IsMonitoring("脑蚀")) throw new Exception("titles_monitoring");
     p.TestModules();p.TestDress();p.TestDuo();p.TestScore();p.TestListening();p.TestNetEase();
     Console.WriteLine("ALL 4.9.20 SELF-TESTS PASSED!");
     return 0;
    }
    if(args.Length>0&&args[0]=="--t-full")p.Shown+=delegate{p.EnterDuo(1,false,0);};
    if(args.Length>0&&args[0]=="--duet")p.Shown+=delegate{p.EnterDuo(0,false,0);};
    if(args.Length>0&&args[0]=="--miku")p.Shown+=delegate{p.BeginDress(Teal,false);};
    if(args.Length>0&&args[0]=="--ice")p.Shown+=delegate{p.BeginDress(Ice,false);};
    if (args.Length > 0 && args[0] == "--demo") p.Shown += delegate { p.BeginShow(false, 0); };
    if (args.Length > 0 && args[0] == "--monitoring") p.Shown += delegate { p.WithMonitoringMusic(0); };
    if (args.Length > 0 && args[0] == "--tetris") p.Shown += delegate { p.Choose(40); };
    if (args.Length > 0 && args[0] == "--hud") p.Shown += delegate { p.Choose(41); };
    if (args.Length > 0 && args[0] == "--bridal") p.Shown += delegate { p.Choose(42); };
    if (args.Length > 0 && args[0] == "--watch") p.Shown += delegate { p.Choose(45); };
    Application.Run(p);
   }
   return 0;
  } catch (Exception ex) {
   if (test || qaPath != null) { Console.Error.WriteLine(ex); return 1; }
   MessageBox.Show(ex.Message, "MIKU 4.9.20");
   return 1;
  }
 }
}
