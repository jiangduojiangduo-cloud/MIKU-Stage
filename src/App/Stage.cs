using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.IO;
using System.Reflection;

partial class Pet {
 BinaryReader br = new BinaryReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("dance"));
 Backdrop stage;
 MonitoringStage monStage;
 TetrisStage tetrisStage;
 DesktopIcons desktopIcons = new DesktopIcons();
 WallpaperStageWindow wallpaperWin = new WallpaperStageWindow();
 SoundFx soundFx = new SoundFx();
 Song song = new Song();

 ToolStripMenuItem listen = new ToolStripMenuItem("自动识别歌曲 · 演出与变装") { Checked = true };
 ToolStripMenuItem info = new ToolStripMenuItem("识别初始化中") { Enabled = false };
 ToolStripMenuItem costume = new ToolStripMenuItem("保持运动服造型");
 ToolStripMenuItem iconChoreo = new ToolStripMenuItem("联动真实桌面图标编舞（可选，退出自动还原）") { Checked = false };
 ToolStripMenuItem extraHudItem = new ToolStripMenuItem("显示顶部状态栏（可选）") { CheckOnClick = true };
 ToolStripMenuItem muteSfxItem = new ToolStripMenuItem("静音语音与音效") { CheckOnClick = true };
 ToolStripMenuItem[] modes = new ToolStripMenuItem[4];

 int style = 1, savedClip = 0, savedFrame = 0;
 Point stageWinPos = new Point(-99999, -99999);
 bool active, uniform, ignoreSong, testing, manual, wasLoop, wasPaused;
 long lastSignal = -10000, lastSync = -10000, scanAt = 0;
 int lastHit = -1; long lastPosition=-5000;
 bool praiseArmed = false;

 void LoadShow(bool test) {
  testing = test;
  int playlistSlot = 11 + pieces.Length;
  long[] ids = new long[br.ReadInt32()];
  for (int j = 0; j < ids.Length; j++) { ids[j] = br.BaseStream.Position; int size = br.ReadInt32(); br.BaseStream.Seek(size, SeekOrigin.Current); }
  LoadEcho(ids);
  for (int k = 6; k <= 10; k++) {
   offsets[k] = new long[br.ReadInt32()];
   for (int i = 0; i < offsets[k].Length; i++) offsets[k][i] = ids[br.ReadInt32()];
  }
  stage = new Backdrop(br, offsets[10].Length);
  if (br.ReadInt32() != pieces.Length) throw new InvalidDataException("动作目录不匹配");
  for (int k = 0; k < pieces.Length; k++) {
   long[] part = new long[br.ReadInt32()];
   for (int i = 0; i < part.Length; i++) part[i] = ids[br.ReadInt32()];
   offsets[11 + k] = part;
  }
  stage.lift = br.ReadBytes(offsets[10].Length);
  offsets[playlistSlot] = new long[br.ReadInt32()];
  for (int i = 0; i < offsets[playlistSlot].Length; i++) offsets[playlistSlot][i] = ids[br.ReadInt32()];
  expanded = offsets[10]; lifts = stage.lift;
  if (br.ReadInt32() != expanded.Length) throw new InvalidDataException("3.1 时间轴不匹配");
  classic = new long[expanded.Length]; flat = new byte[expanded.Length];
  for (int i = 0; i < classic.Length; i++) classic[i] = ids[br.ReadInt32()];
  if (stage.lift.Length != offsets[10].Length) throw new EndOfStreamException();
  monStage = new MonitoringStage();
  tetrisStage = new TetrisStage();
 }

 long[] expanded, classic;
 byte[] lifts, flat;
 ToolStripMenuItem useClassic = new ToolStripMenuItem("切换到 3.1 原版编排") { CheckOnClick = true };
 void ChangeEdition() {
  bool original = useClassic.Checked;
  offsets[10] = original ? classic : expanded; stage.lift = original ? flat : lifts;
  useClassic.Text = original ? "使用 3.1 原版编排" : "切换到 3.1 原版编排";
  if (clip == 10) {
   int frame = Math.Max(last, 0);
   DrawFrame(10, frame);
  }
 }

 Track sample;
 long ignoreUntil = 0;
 int pending = -1, confirm = 0;
 void StopSample() {
  if (sample != null) { sample.Dispose(); sample = null; ignoreUntil = now + 2000; }
 }

 void WithMusic(int position) {
  BeginShow(false, position);
  if (PlayerOnly) return;
  try { sample = new Track("pcm", position, Track.Duration); start = now - position; }
  catch (Exception err) { EndShow(true); MessageBox.Show(err.Message, "MIKU"); }
 }

 void WithMonitoringMusic(int position) {
  BeginMonitoringShow(false, position);
  if (PlayerOnly) return;
  try { sample = new Track("mon_pcm", position, Track.MonitoringDuration); start = now - position; }
  catch (Exception err) { EndShow(true); MessageBox.Show(err.Message, "MIKU"); }
 }

 void AddShowMenu() {
  int playlistSlot = 11 + pieces.Length;
  menu.Items.Add(new ToolStripSeparator());

  ToolStripMenuItem cmdItem = new ToolStripMenuItem("对 MIKU 无框打字下达指令... [T]");
  cmdItem.Font = new Font(menu.Font, FontStyle.Bold);
  cmdItem.Click += delegate { EnterInlineTyping(); };
  menu.Items.Insert(0, cmdItem);

  ToolStripMenuItem playMon = new ToolStripMenuItem("视监完整全曲演出 · 小窗舞台 10 幕（带原曲）");
  playMon.Available = !PlayerOnly;
  playMon.Font = new Font(menu.Font, FontStyle.Bold);
  playMon.Click += delegate { WithMonitoringMusic(0); };
  menu.Items.Insert(1, playMon);
  menu.Items.Insert(2, new ToolStripMenuItem("视监完整全曲演出 · 仅动画", null, delegate { BeginMonitoringShow(false, 0); }));

  ToolStripMenuItem tetrisItem = new ToolStripMenuItem("桌面俄罗斯方块 · 全息触控板 + 激光认输");
  tetrisItem.Font = new Font(menu.Font, FontStyle.Bold);
  tetrisItem.Click += delegate { Choose(40); };
  menu.Items.Insert(3, tetrisItem);

  ToolStripMenuItem watchItem = new ToolStripMenuItem("窗口感应待机（指向外部播放器窗口）");
  watchItem.Click += delegate { Choose(45); };
  menu.Items.Insert(4, watchItem);

  ToolStripMenuItem hudItem = new ToolStripMenuItem("MIKU WORLD · 底部鼓点/BPM 监视器");
  hudItem.Click += delegate { Choose(41); };
  menu.Items.Insert(5, hudItem);

  ToolStripMenuItem monJump = new ToolStripMenuItem("视监 · 逐拍精校选段（132 BPM 原曲同步）");
  if (PlayerOnly) monJump.Text = "视监 · 分段预览（仅动画）";
  monJump.DropDownItems.Add("00:00  敲门与睁眼", null, delegate { WithMonitoringMusic(0); });
  monJump.DropDownItems.Add("00:22  左键拖动初音", null, delegate { WithMonitoringMusic(22000); });
  monJump.DropDownItems.Add("00:41  监控墙与猫眼", null, delegate { WithMonitoringMusic(41267); });
  monJump.DropDownItems.Add("01:12  瞳孔隧道", null, delegate { WithMonitoringMusic(72167); });
  monJump.DropDownItems.Add("01:24  捧心与蹲下", null, delegate { WithMonitoringMusic(84667); });
  monJump.DropDownItems.Add("01:39  爱心猫眼", null, delegate { WithMonitoringMusic(99534); });
  monJump.DropDownItems.Add("01:53  婚纱与捧花", null, delegate { WithMonitoringMusic(113867); });
  monJump.DropDownItems.Add("02:11  黄昏公寓", null, delegate { WithMonitoringMusic(131900); });
  monJump.DropDownItems.Add("02:26  拖动绯红猫眼", null, delegate { WithMonitoringMusic(146467); });
  monJump.DropDownItems.Add("02:41  结尾自动闪现", null, delegate { WithMonitoringMusic(161133); });
  monJump.DropDownItems.Add("02:52  告别与关机", null, delegate { WithMonitoringMusic(172200); });
  menu.Items.Insert(6, monJump);

  ToolStripMenuItem monMode = new ToolStripMenuItem("视监 · 独立互动模式");
  monMode.DropDownItems.Add("18路监控眼墙 · 跟随鼠标", null, delegate { Choose(37); });
  monMode.DropDownItems.Add("爱心瞳彩虹猫眼 · 独立模式", null, delegate { Choose(43); });
  monMode.DropDownItems.Add("婚纱头纱捧花 MIKU · 圣光花瓣", null, delegate { Choose(42); });
  monMode.DropDownItems.Add("猫眼窥视 · 独立挂件", null, delegate { Choose(38); });
  monMode.DropDownItems.Add("监控制服造型 · 独立挂件", null, delegate { Choose(39); });
  menu.Items.Insert(7, monMode);

  menu.Items.Insert(8, new ToolStripSeparator());

  ToolStripMenuItem play = new ToolStripMenuItem("脑蚀整曲演出 · 播放音乐");
  play.Available = !PlayerOnly;
  play.Click += delegate { WithMusic(0); };
  menu.Items.Insert(9, play);
  menu.Items.Insert(10, new ToolStripMenuItem("脑蚀整曲演出 · 仅动画", null, delegate { BeginShow(false, 0); }));
  AddMotions(11);

  ToolStripMenuItem actions = new ToolStripMenuItem("脑蚀 · 造型与动作");
  string[] names = { "运动服 · 歪头", "交替踢腿", "蹲下起身", "抱臂摇摆" };
  for (int i = 0; i < 4; i++) { int k = i + 6; actions.DropDownItems.Add(names[i], null, delegate { Choose(k); }); }
  costume.Click += delegate { uniform = !uniform; costume.Checked = uniform; Choose(uniform ? playlistSlot : 0); };
  actions.DropDownItems.Add(new ToolStripSeparator()); actions.DropDownItems.Add(costume);
  menu.Items.Insert(14, actions);
  useClassic.Click += delegate { ChangeEdition(); };
  menu.Items.Insert(13, useClassic);

  ToolStripMenuItem styleMenu = new ToolStripMenuItem("演出显示模式");
  string[] styles = {
   "仅显示角色（桌面挂件）",
   "小舞台（悬浮小窗 · 默认）",
   "全屏影院舞台（单层合成）",
   "三层桌面壁纸插件（壁纸层 + 顶层初音）"
  };
  for (int j = 0; j < 4; j++) {
   int which = j;
   modes[j] = new ToolStripMenuItem(styles[j]) { Checked = j == style };
   modes[j].Click += delegate {
    FinishPlacement(); placementDirty=true;
    style = which;if(clip==Duet){duetStyle=which;desktopDuo.Checked=which==3;}
    for (int a = 0; a < 4; a++) modes[a].Checked = a == style;
    if (style != 3) wallpaperWin.DetachAndRestoreWallpaper();
    if (IsShowClip(clip) || clip == 37 || clip == 40 || clip == 42 || clip == 43) { stage.DisposeSurface(); last = -1; Render(); }
   };
   styleMenu.DropDownItems.Add(modes[j]);
  }
  menu.Items.Add(styleMenu);

  extraHudItem.Click += delegate { monStage.ShowExtraHud = extraHudItem.Checked; last = -1; Render(); };
  menu.Items.Add(extraHudItem);
  var backdropToggle=new ToolStripMenuItem("视监 · 动态布景"){CheckOnClick=true,Checked=monStage.Decorated};
  backdropToggle.Click+=delegate{
   monStage.Decorated=backdropToggle.Checked;
   if(!monStage.Decorated)monStage.ReleaseScenery();
   if(ManualClip(clip)){placementDirty=true;Render();}
  };
  menu.Items.Add(backdropToggle);
  var panelItem=new ToolStripMenuItem("视监 · 显示右侧同步小窗"){CheckOnClick=true,Checked=true};
  panelItem.Click+=delegate{monStage.ShowPanel=panelItem.Checked;last=-1;Render();};
  if (!PlayerOnly) menu.Items.Add(panelItem);
  var home=new ToolStripMenuItem("视监 · 初音和猫眼回中",null,delegate { ResetPlacement(); Render(); });
  menu.Items.Add(home);
  menu.Opening+=delegate { home.Enabled=ManualClip(clip) && (clip!=36 || monStage.BeforeFinale(shownMs)); };

  muteSfxItem.Click += delegate { soundFx.Muted = muteSfxItem.Checked; if (soundFx.Muted) soundFx.StopAll(); };
  if (!PlayerOnly) menu.Items.Add(muteSfxItem);

  iconChoreo.Click += delegate {
   desktopIcons.Enabled = !desktopIcons.Enabled;
   iconChoreo.Checked = desktopIcons.Enabled;
   if (!desktopIcons.Enabled) desktopIcons.Restore();
  };
  menu.Items.Add(iconChoreo);
  menu.Items.Add("立即还原桌面图标位置", null, delegate { desktopIcons.Restore(); });

  listen.Click += delegate { song.Enabled = !song.Enabled;dressAuto.Checked=song.Enabled; listen.Checked = song.Enabled; song.Reset(); ignoreSong = false; if (active) EndShow(false); };
  menu.Items.Add("移回主屏幕", null, delegate {
   if (IsShowClip(clip) || IsOverlayMode(clip)) EndShow(true);
   Rectangle r = Screen.PrimaryScreen.WorkingArea; anchor = new Point(r.Right - 180, r.Bottom - 12);
   Clamp(); TopMost = true; pin.Checked = true; last = -1; Render();
  });
  menu.Items.Add(listen); menu.Items.Add(info);
  ToolStripMenuItem stop = new ToolStripMenuItem("结束演出");
  stop.Click += delegate { EndShow(true); }; menu.Items.Add(stop);
  menu.Opening += delegate {
   stop.Enabled = IsShowClip(clip) || IsOverlayMode(clip);
   pause.Enabled = repeat.Enabled = !active;
   if(clip==Duet)stop.Text=act==1?"结束 T氏  "+Stamp(duetMs)+" / 02:43":"结束双人演出 / 雨夜";
   else if(IsDress(clip))stop.Text="结束变装 · 恢复原造型";
   else if (clip == 10) {
    int seconds = Math.Max(0, last) / 30;
    stop.Text = String.Format("结束脑蚀演出　{0:00}:{1:00} / 02:03", seconds / 60, seconds % 60);
   } else if (clip == 36) {
    int seconds = Math.Max(0, last) / 30;
    stop.Text = String.Format("结束视监演出　{0:00}:{1:00} / 02:57", seconds / 60, seconds % 60);
   } else if (clip == 44) stop.Text = "取消应援开场";
   else if (clip == 45) stop.Text = "退出窗口感应待机";
   else if (clip == 37) stop.Text = "退出监控眼墙";
   else if (clip == 40) stop.Text = "退出桌面俄罗斯方块";
   else if (clip == 41) stop.Text = "关闭 MIKU WORLD 监视器";
   else if (clip == 42) stop.Text = "退出婚纱圣光模式";
   else if (clip == 43) stop.Text = "退出爱心瞳猫眼模式";
   else stop.Text = "结束演出";
   string matchedName = clip==Duet?(act==2?"《雑踏、僕らの街》":"《T氏の話を信じるな》"):clip==Teal?"《Miku》":clip==Ice?"《恭喜发财》":(clip == 36) ? "《视监》" : "《脑蚀》";
   string beatInfo = song.Analyzer.HasSignal ? String.Format(" · {0} BPM ({1:0.0} dB)", song.Analyzer.DisplayBpm, song.Analyzer.RmsDb) : "";
   info.Text = !song.Enabled ? "歌曲识别已关闭" + beatInfo : active ? (holdDuo && clip==Duet ? "暂停联动 "+matchedName : song.CloudLive&&song.Title ? "网易云联动 "+matchedName : song.Title && song.Catalog>=0 ? "播放器同步 "+matchedName : song.Age < 900 ? "已确认音频指纹 " + matchedName : "已匹配播放器曲名 " + matchedName) + beatInfo : song.Blocked ? "非目标歌曲、暂停或多源播放 · 未联动" : song.CloudStatus.Length>0 ? song.CloudStatus+beatInfo : ignoreSong ? "本次演出已停止" + beatInfo : song.Ready ? (song.MediaReady ? "曲名/指纹/鼓点/壁纸层已就绪" : "音频指纹与鼓点已就绪") + beatInfo : song.MediaReady ? "曲名识别已就绪" : "正在连接音频设备";
  };
 }

 void Choose(int k) {
  if (IsShowClip(clip) || IsOverlayMode(clip)) EndShow(true);
  if (k < 6 || k >= 36) { uniform = false; costume.Checked = false; }
  if (IsOverlayMode(k) && !IsShowClip(clip) && !IsOverlayMode(clip)) {
   savedClip = clip; savedFrame = Math.Max(last, 0); wasPaused = paused; wasLoop = loop;
  }
  Play(k);
 }

 void BeginShow(bool auto, int ms) {
  ResetPlacement();
  StopSample();
  soundFx.StopLoop();
  wallpaperWin.DetachAndRestoreWallpaper();
  if (!IsShowClip(clip) && !IsOverlayMode(clip)) { savedClip = clip; savedFrame = Math.Max(last, 0); wasPaused = paused; wasLoop = loop; }
  active = auto; manual = !auto; lastSignal = now;
  pending = -1; confirm = 0; clip = 10; start = now - Math.Min(Track.Duration - 1, Math.Max(0, ms)); paused = false; pause.Text = "暂停"; rest = 0; last = -1;
  loop = false; repeat.Checked = false; if (!auto) ignoreSong = true;
  lastSync = -10000;
  Render();
 }

 void BeginMonitoringShow(bool auto, int ms) {
  ResetPlacement();
  StopSample();
  soundFx.StopLoop();
  if (!IsShowClip(clip) && !IsOverlayMode(clip)) { savedClip = clip; savedFrame = Math.Max(last, 0); wasPaused = paused; wasLoop = loop; }
  active = auto; manual = !auto; lastSignal = now;
  pending = -1; confirm = 0; clip = 36; start = now - Math.Min(Track.MonitoringDuration - 1, Math.Max(0, ms)); paused = false; pause.Text = "暂停"; rest = 0; last = -1;
  loop = false; repeat.Checked = false; if (!auto) ignoreSong = true;
  lastSync = -10000;
  pokeBubble = ""; pokeUntil = 0; forceShyPokeUntil = 0;
  ClearTunnelSnapshot();
  Render();
 }

 void BeginCommandSummon(bool standbyAfter) {
  ResetPlacement();
  StopSample();
  soundFx.StopLoop();
  summonStandbyAfter = standbyAfter;
  if (!IsShowClip(clip) && !IsOverlayMode(clip)) { savedClip = clip; savedFrame = Math.Max(last, 0); wasPaused = paused; wasLoop = loop; }
  active = false; manual = true; clip = 44; start = now; paused = false; rest = 0; last = -1;
  if (!testing) soundFx.PlayOneShot(SoundFx.SfxVoiceSummon);
  Render();
 }

 void EndShow(bool suppress) {
  if(clip==Duet){held=drag=dragStageWin=false;if(Capture)Capture=false;}
  ResetPlacement();
  bool wasMon = (clip == 36);
  StopSample();
  soundFx.StopLoop();
  wallpaperWin.DetachAndRestoreWallpaper();
  if (!testing) desktopIcons.Restore();
  stage.DisposeSurface(); active = manual = false; ignoreSong = suppress;
  ClearTunnelSnapshot();
  clip = savedClip; last = -1; start = now - savedFrame * 1000L / 30; rest = 0;
  pause.Enabled = repeat.Enabled = true; loop = wasLoop; repeat.Checked = loop; paused = wasPaused; pause.Text = paused ? "继续" : "暂停";
  pokeBubble = ""; pokeUntil = 0; forceShyPokeUntil = 0;
  if (wasMon) praiseArmed = true;
  land = -1000; Render(); if (!testing && Bounds.Contains(System.Windows.Forms.Cursor.Position)) SetCursor(Cursors.Hand.Handle);
 }

 void ListenTick() {
  if (!song.Enabled || testing || manual || held || now < scanAt || now < ignoreUntil) return;
  scanAt = now + 55;
  SyncMusic();
 }
 void SyncMusic(){
  lock(song.Gate)SyncListening();
 }
 int lastRecognized=-1;
 void SyncListening(){
  if(song.Blocked||song.Expired){
   if(!song.Expired&&active&&clip==Duet&&song.PausedStage==act+3&&autoDuo.Checked){
    holdDuo=true;lastSignal=now;return;
   }
   pending=-1;confirm=0;ignoreSong=false;
   if(active)EndShow(false);
   return;
  }
  bool named=song.Title&&song.TitleSong>=0;
  bool fp=song.Age>=0&&song.Age<900&&song.MatchSong>=0&&
   (!named||song.TitleSong==song.MatchSong&&song.Catalog<0);
  int detectedSong=named?song.TitleSong:(fp?song.MatchSong:-1);
  // Stopping one automatic show only suppresses that particular song.
  if(detectedSong>=0){
   if(lastRecognized>=0&&lastRecognized!=detectedSong)ignoreSong=false;
   lastRecognized=detectedSong;
  }
  if(clip==Duet&&active&&song.Enabled&&song.PausedStage==act+3&&!song.Title&&autoDuo.Checked){
   holdDuo=true;lastSignal=now;return;
  }
  if(detectedSong>=4){
   if(autoDuo.Checked){FollowDuo(detectedSong);return;}
   detectedSong=-1;
  }
  if(!dressAuto.Checked&&detectedSong>=2)detectedSong=-1;
  if(detectedSong<0){
   // Level alone cannot extend a partial fingerprint across a song switch.
   if(now-lastSignal>(IsDress(clip)?820:1450)){
    ignoreSong=false;
    if(active)EndShow(false);
   }
   return;
  }
  if(detectedSong>=2){
   lastSignal=now;
   if(ignoreSong||paused)return;
   int look=detectedSong==2?Teal:Ice;
   if(!active||clip!=look)BeginDress(look,true);
   audioDress=fp;
   return;
  }

  lastSignal = now; if (ignoreSong || paused) return;
  int targetDuration = (detectedSong == 1) ? Track.MonitoringDuration : Track.Duration;
  int targetClip = (detectedSong == 1) ? 36 : 10;
  bool continuing=active&&clip==targetClip;
  // A name alone cannot determine which section is playing.
  if(!fp&&song.Catalog<0){
   if(!continuing){if(active)EndShow(false);return;}
   if(now-lastPosition>1800)EndShow(false);
   return;
  }
  int pos=fp?song.MatchPosition+song.Age:song.PlayerMs;
  if(pos>=targetDuration){
   if(active)EndShow(false);
   return;
  }
  lastPosition=now;
  if (!active || clip != targetClip) {
   if (pos > targetDuration - 200) {if(active)EndShow(false);return;}
   if (detectedSong == 1) BeginMonitoringShow(true, pos); else BeginShow(true, pos);
   lastSync = now;
  }
  if (fp && lastHit != song.MatchTime) {
   lastHit = song.MatchTime;
   long difference = pos - (now - start);
   if (Math.Abs(difference) < 550) {
    if (Math.Abs(difference) > 65) start -= Math.Sign(difference) * Math.Min(16L, Math.Abs(difference));
    pending = -1; confirm = 0;
   } else {
    if (pending >= 0 && now-lastSync<600 && Math.Abs(pos - pending - (now - lastSync)) < 240) confirm++; else confirm = 1;
    pending = pos;
    if (confirm >= (detectedSong==1?7:4) && song.Score>=78) { start = now - pos; pending = -1; confirm = 0; last = -1; }
   }
   lastSync = now;
  } else if(!fp){
   pending=-1;confirm=0;
   long drift=pos-(now-start);
   if(Math.Abs(drift)>260){start=now-pos;last=-1;}
   else if(Math.Abs(drift)>45)start-=Math.Sign(drift)*Math.Min(15,Math.Abs(drift));
   lastSync=now;
  }
 }

 Rectangle ShowBounds() {
  Screen s = Screen.FromPoint(anchor);
  Rectangle r = s.WorkingArea;
  Rectangle rect;
  if (style == 2 || style == 3) rect = s.Bounds;
  else {
   int w = Math.Min(r.Width - 40, Math.Min((int)(r.Height * 1.25), Math.Max(720, (int)(r.Width * 0.42))));
   int h = w * 9 / 16;
   int x, y;
   if (stageWinPos.X > -90000) {
    x = Math.Min(r.Right - w - 8, Math.Max(r.Left + 8, stageWinPos.X));
    y = Math.Min(r.Bottom - h - 8, Math.Max(r.Top + 8, stageWinPos.Y));
   } else {
    x = r.Left + (r.Width - w) / 2;
    y = r.Top + (r.Height - h) / 2;
   }
   rect = new Rectangle(x, y, w, h);
  }
  if (testing) rect = new Rectangle(-7600, -7700, 960, 540);
  return rect;
 }
}
