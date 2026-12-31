using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;

class DesktopIcons : IDisposable {
 const int LVM_FIRST = 0x1000;
 const int LVM_GETITEMCOUNT = LVM_FIRST + 4;
 const int LVM_SETITEMPOSITION = LVM_FIRST + 15;
 const int LVM_GETITEMPOSITION = LVM_FIRST + 16;
 const int LVM_SETITEMPOSITION32 = LVM_FIRST + 49;
 const int LVM_SETEXTENDEDLISTVIEWSTYLE = LVM_FIRST + 54; // 0x1036
 const int LVM_GETEXTENDEDLISTVIEWSTYLE = LVM_FIRST + 55; // 0x1037
 const int LVM_GETITEMTEXTW = LVM_FIRST + 115;            // 0x1073
 const int LVS_EX_SNAPTOGRID = 0x00080000;

 const uint PROCESS_VM_OPERATION = 0x0008;
 const uint PROCESS_VM_READ = 0x0010;
 const uint PROCESS_VM_WRITE = 0x0020;
 const uint MEM_COMMIT = 0x1000;
 const uint MEM_RELEASE = 0x8000;
 const uint PAGE_READWRITE = 0x04;

 delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
 [DllImport("user32.dll", SetLastError = true)] static extern IntPtr FindWindow(string lpClassName, string lpWindowName);
 [DllImport("user32.dll", SetLastError = true)] static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string lpszClass, string lpszWindow);
 [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
 [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hWnd);
 [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hWnd);
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
 [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);
 [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowTextLength(IntPtr hWnd);
 [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);
 [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr VirtualAllocEx(IntPtr hProcess, IntPtr lpAddress, uint dwSize, uint flAllocationType, uint flProtect);
 [DllImport("kernel32.dll", SetLastError = true)] static extern bool VirtualFreeEx(IntPtr hProcess, IntPtr lpAddress, uint dwSize, uint dwFreeType);
 [DllImport("kernel32.dll", SetLastError = true)] static extern bool ReadProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, out POINT lpBuffer, int dwSize, out IntPtr lpNumberOfBytesRead);
 [DllImport("kernel32.dll", SetLastError = true)] static extern bool ReadProcessMemoryBytes(IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, int dwSize, out IntPtr lpNumberOfBytesRead);
 [DllImport("kernel32.dll", EntryPoint = "ReadProcessMemory", SetLastError = true)] static extern bool ReadProcessMemoryRaw(IntPtr hProcess, IntPtr lpBaseAddress, [Out] byte[] lpBuffer, int dwSize, out IntPtr lpNumberOfBytesRead);
 [DllImport("kernel32.dll", EntryPoint = "WriteProcessMemory", SetLastError = true)] static extern bool WriteProcessMemoryRaw(IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, int dwSize, out IntPtr lpNumberOfBytesWritten);
 [DllImport("kernel32.dll", SetLastError = true)] static extern bool WriteProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, ref POINT lpBuffer, int dwSize, out IntPtr lpNumberOfBytesWritten);
 [DllImport("kernel32.dll", SetLastError = true)] static extern bool CloseHandle(IntPtr hObject);

 [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
 [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }

 // 64-bit safe LVITEMW layout
 [StructLayout(LayoutKind.Sequential)]
 struct LVITEM64 {
  public uint mask;
  public int iItem;
  public int iSubItem;
  public uint state;
  public uint stateMask;
  public int pad0;
  public long pszText;
  public int cchTextMax;
  public int iImage;
  public long lParam;
 }

 IntPtr listView = IntPtr.Zero;
 IntPtr hProc = IntPtr.Zero;
 IntPtr remoteMem = IntPtr.Zero;
 Point[] savedPos;
 string[] itemLabels = new string[0];
 int recycleIdx = 0;
 bool hadSnapToGrid = false;
 bool captured = false;

 public bool Enabled = false;
 public bool Available { get { return listView != IntPtr.Zero && captured; } }
 public int IconCount { get { return savedPos != null ? savedPos.Length : 0; } }
 public int RecycleBinIndex { get { return recycleIdx; } }

 static IntPtr FindDesktopListView() {
  IntPtr progman = FindWindow("Progman", null);
  IntPtr defView = FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
  if (defView != IntPtr.Zero) {
   IntPtr lv = FindWindowEx(defView, IntPtr.Zero, "SysListView32", null);
   if (lv != IntPtr.Zero) return lv;
  }
  IntPtr found = IntPtr.Zero;
  EnumWindows(delegate(IntPtr hWnd, IntPtr lParam) {
   IntPtr dv = FindWindowEx(hWnd, IntPtr.Zero, "SHELLDLL_DefView", null);
   if (dv != IntPtr.Zero) {
    IntPtr lv = FindWindowEx(dv, IntPtr.Zero, "SysListView32", null);
    if (lv != IntPtr.Zero) { found = lv; return false; }
   }
   return true;
  }, IntPtr.Zero);
  return found;
 }

 static readonly string[] MediaWindowKeywords = {
  "bilibili", "モニタリング", "monitoring", "视监", "视奸", "脑蚀", "ブレインロット",
  "brain rot", "brainrot", "cloudmusic", "网易云", "qq音乐", "spotify",
  "potplayer", "vlc", "media player", "edge", "chrome"
 };

 public static bool FindExternalPlayerWindow(Rectangle screenBounds, IntPtr ignoreHwnd, out Rectangle winRect, out string winTitle) {
  winRect = Rectangle.Empty;
  winTitle = "";
  Rectangle best = Rectangle.Empty;
  string bestTitle = "";
  EnumWindows(delegate(IntPtr hWnd, IntPtr lParam) {
   if (hWnd == ignoreHwnd || !IsWindowVisible(hWnd) || IsIconic(hWnd)) return true;
   int tlen = GetWindowTextLength(hWnd);
   if (tlen <= 0 || tlen > 260) return true;
   StringBuilder sb = new StringBuilder(tlen + 2);
   GetWindowText(hWnd, sb, sb.Capacity);
   string title = sb.ToString();
   string lower = title.ToLowerInvariant();
   if (lower.Contains("miku") && lower.Contains("舞台")) return true;
   bool match = false;
   for (int i = 0; i < MediaWindowKeywords.Length; i++) {
    if (lower.Contains(MediaWindowKeywords[i])) { match = true; break; }
   }
   if (!match) return true;
   RECT rc;
   if (!GetWindowRect(hWnd, out rc)) return true;
   int rw = rc.Right - rc.Left;
   int rh = rc.Bottom - rc.Top;
   if (rw < 180 || rh < 110) return true;
   // Skip maximized/full-screen windows (we want a floating player window)
   if (rw >= screenBounds.Width - 20 && rh >= screenBounds.Height - 60) return true;
   Rectangle r = new Rectangle(rc.Left, rc.Top, rw, rh);
   if (!r.IntersectsWith(screenBounds)) return true;
   best = r;
   bestTitle = title;
   return false;
  }, IntPtr.Zero);
  if (best != Rectangle.Empty) {
   winRect = best;
   winTitle = bestTitle;
   return true;
  }
  return false;
 }

 public bool Capture() {
  if (captured) return true;
  try {
   listView = FindDesktopListView();
   if (listView == IntPtr.Zero) return false;
   int count = (int)SendMessage(listView, LVM_GETITEMCOUNT, IntPtr.Zero, IntPtr.Zero);
   if (count <= 0) return false;
   if (count > 96) count = 96;
   uint pid;
   GetWindowThreadProcessId(listView, out pid);
   hProc = OpenProcess(PROCESS_VM_OPERATION | PROCESS_VM_READ | PROCESS_VM_WRITE, false, pid);
   if (hProc == IntPtr.Zero) return false;
   // Allocate 1024 bytes remotely for POINT / LVITEM64 + UTF-16 text buffer
   remoteMem = VirtualAllocEx(hProc, IntPtr.Zero, 1024, MEM_COMMIT, PAGE_READWRITE);
   if (remoteMem == IntPtr.Zero) { ReleaseHandles(); return false; }

   // Save & temporarily disable LVS_EX_SNAPTOGRID so icons slide smoothly pixel-by-pixel!
   int exStyle = (int)SendMessage(listView, LVM_GETEXTENDEDLISTVIEWSTYLE, IntPtr.Zero, IntPtr.Zero);
   hadSnapToGrid = (exStyle & LVS_EX_SNAPTOGRID) != 0;
   if (hadSnapToGrid) {
    SendMessage(listView, LVM_SETEXTENDEDLISTVIEWSTYLE, (IntPtr)LVS_EX_SNAPTOGRID, IntPtr.Zero);
   }

   savedPos = new Point[count];
   itemLabels = new string[count];
   recycleIdx = 0;
   IntPtr read;
   for (int i = 0; i < count; i++) {
    SendMessage(listView, LVM_GETITEMPOSITION, (IntPtr)i, remoteMem);
    POINT pt;
    if (ReadProcessMemory(hProc, remoteMem, out pt, Marshal.SizeOf(typeof(POINT)), out read)) {
     savedPos[i] = new Point(pt.X, pt.Y);
    }
    itemLabels[i] = ReadItemLabel(i);
    string low = itemLabels[i] != null ? itemLabels[i].ToLowerInvariant() : "";
    if (low.Contains("回收站") || low.Contains("recycle bin")) {
     recycleIdx = i;
    }
   }
   captured = true;
   return true;
  } catch {
   ReleaseHandles();
   return false;
  }
 }

 string ReadItemLabel(int index) {
  if (IntPtr.Size != 8 || remoteMem == IntPtr.Zero || hProc == IntPtr.Zero) return "";
  try {
   IntPtr textAddr = new IntPtr(remoteMem.ToInt64() + 128);
   LVITEM64 lvi = new LVITEM64 {
    mask = 1, // LVIF_TEXT
    iItem = index,
    iSubItem = 0,
    pszText = textAddr.ToInt64(),
    cchTextMax = 128
   };
   int lviSize = Marshal.SizeOf(typeof(LVITEM64));
   byte[] buf = new byte[lviSize];
   IntPtr localPtr = Marshal.AllocHGlobal(lviSize);
   try {
    Marshal.StructureToPtr(lvi, localPtr, false);
    Marshal.Copy(localPtr, buf, 0, lviSize);
   } finally {
    Marshal.FreeHGlobal(localPtr);
   }
   IntPtr written;
   if (!WriteProcessMemoryRaw(hProc, remoteMem, buf, lviSize, out written)) return "";
   SendMessage(listView, LVM_GETITEMTEXTW, (IntPtr)index, remoteMem);
   byte[] textBuf = new byte[256];
   IntPtr read;
   if (!ReadProcessMemoryRaw(hProc, textAddr, textBuf, textBuf.Length, out read)) return "";
   string s = Encoding.Unicode.GetString(textBuf);
   int nul = s.IndexOf('\0');
   if (nul >= 0) s = s.Substring(0, nul);
   return s;
  } catch {
   return "";
  }
 }

 void SetIconPos(int idx, int x, int y) {
  if (!captured || hProc == IntPtr.Zero || remoteMem == IntPtr.Zero) return;
  POINT pt = new POINT { X = x, Y = y };
  IntPtr written;
  if (WriteProcessMemory(hProc, remoteMem, ref pt, Marshal.SizeOf(typeof(POINT)), out written)) {
   SendMessage(listView, LVM_SETITEMPOSITION32, (IntPtr)idx, remoteMem);
  } else {
   IntPtr lp = (IntPtr)(((y & 0xFFFF) << 16) | (x & 0xFFFF));
   SendMessage(listView, LVM_SETITEMPOSITION, (IntPtr)idx, lp);
  }
 }

 // Pure coordinate computation helper (unit-testable in --test without touching explorer!)
 public static Point[] ComputeChoreography(
  int mode,
  int iconCount,
  int recycleIndex,
  Rectangle screenArea,
  double tSec,
  float beatPulse,
  float[] scopeAmp,
  RectangleF faderTrackRect,
  float faderKnobY,
  RectangleF scopeBoxRect,
  RectangleF tempoBoxRect,
  PointF mikuCenter,
  Rectangle playerWinRect,
  int tetrisActiveIcon,
  PointF tetrisActivePos,
  int[] lockedIconIds,
  PointF[] lockedIconPos,
  RectangleF holdingBoxRect
 ) {
  Point[] outPts = new Point[Math.Max(0, iconCount)];
  if (iconCount <= 0) return outPts;

  if (mode == 4 && playerWinRect != Rectangle.Empty) {
   // Mode 4: Window-Watch Standby — park 8-10 icons neatly along bottom edge of external player window!
   int count = Math.Min(iconCount, 10);
   int step = Math.Max(68, Math.Min(92, (playerWinRect.Width - 20) / Math.Max(1, count)));
   int baseX = playerWinRect.Left + Math.Max(4, (playerWinRect.Width - count * step) / 2);
   int baseY = Math.Min(screenArea.Bottom - 84, playerWinRect.Bottom + 8);
   for (int i = 0; i < iconCount; i++) {
    if (i < count) {
     int bob = (int)(Math.Sin(tSec * 2.8 + i * 0.55) * 3.0);
     outPts[i] = new Point(
      Math.Max(screenArea.Left + 8, Math.Min(screenArea.Right - 72, baseX + i * step)),
      Math.Max(screenArea.Top + 12, Math.Min(screenArea.Bottom - 78, baseY + bob))
     );
    } else {
     outPts[i] = new Point(screenArea.Left + 24 + ((i - count) % 3) * 82, screenArea.Top + 40 + ((i - count) / 3) * 90);
    }
   }
   return outPts;
  }

  if (mode == 3) {
   // Mode 3: Icon-Carrying Tetris!
   bool[] placed = new bool[iconCount];
   if (tetrisActiveIcon >= 0 && tetrisActiveIcon < iconCount) {
    outPts[tetrisActiveIcon] = new Point(
     Math.Max(screenArea.Left, Math.Min(screenArea.Right - 54, (int)Math.Round(tetrisActivePos.X - 24))),
     Math.Max(screenArea.Top, Math.Min(screenArea.Bottom - 54, (int)Math.Round(tetrisActivePos.Y - 24)))
    );
    placed[tetrisActiveIcon] = true;
   }
   if (lockedIconIds != null && lockedIconPos != null) {
    int lk = Math.Min(lockedIconIds.Length, lockedIconPos.Length);
    for (int j = 0; j < lk; j++) {
     int id = lockedIconIds[j];
     if (id >= 0 && id < iconCount && !placed[id]) {
      outPts[id] = new Point((int)Math.Round(lockedIconPos[j].X - 24), (int)Math.Round(lockedIconPos[j].Y - 24));
      placed[id] = true;
     }
    }
   }
   int cols = 2;
   float hx = holdingBoxRect.IsEmpty ? (screenArea.Left + 28) : (holdingBoxRect.X + 18);
   float hy = holdingBoxRect.IsEmpty ? (screenArea.Top + 96) : (holdingBoxRect.Y + 34);
   int slot = 0;
   for (int i = 0; i < iconCount; i++) {
    if (placed[i]) continue;
    int r = slot / cols;
    int c = slot % cols;
    int bounce = (int)(Math.Sin(tSec * 4.2 + slot * 0.7) * 3.0 - beatPulse * 6.0);
    outPts[i] = new Point(
     (int)hx + c * 78,
     Math.Min(screenArea.Bottom - 138, (int)hy + r * 82 + bounce)
    );
    slot++;
   }
   return outPts;
  }

  if (mode == 2) {
   // Mode 2: Chorus/Climax HUD Fusion!
   // 1) Recycle Bin rides the bottom-left MASTER fader knob!
   int rIdx = Math.Max(0, Math.Min(iconCount - 1, recycleIndex));
   float fx = faderTrackRect.IsEmpty ? (screenArea.Left + 108f) : (faderTrackRect.X + faderTrackRect.Width * 0.5f);
   float fy = faderTrackRect.IsEmpty ? (screenArea.Bottom - 62f) : faderKnobY;
   outPts[rIdx] = new Point((int)Math.Round(fx - 26f), (int)Math.Round(fy - 26f));

   // Build list of remaining icons
   int remCount = iconCount - 1;
   int[] rem = new int[remCount];
   int rp = 0;
   for (int i = 0; i < iconCount; i++) if (i != rIdx) rem[rp++] = i;

   // 2) Up to 2 guard icons beside center Miku
   int guardUsed = Math.Min(2, remCount);
   for (int g = 0; g < guardUsed; g++) {
    int side = (g == 0) ? -1 : 1;
    int bob = (int)(Math.Sin(tSec * 3.2 + g * 1.9) * 6.0 - beatPulse * 8.0);
    outPts[rem[g]] = new Point(
     Math.Max(screenArea.Left + 12, Math.Min(screenArea.Right - 72, (int)(mikuCenter.X + side * Math.Min(230f, screenArea.Width * 0.16f)) - 26)),
     Math.Max(screenArea.Top + 40, Math.Min(screenArea.Bottom - 150, (int)(mikuCenter.Y + 24) + bob))
    );
   }

   // 3) Up to 2 icons pulsing inside TEMPO LED area
   int tempoUsed = Math.Min(2, Math.Max(0, remCount - guardUsed));
   for (int t = 0; t < tempoUsed; t++) {
    float tx = tempoBoxRect.IsEmpty ? (screenArea.Right - 140 + t * 52) : (tempoBoxRect.X + 20 + t * 54);
    float ty = tempoBoxRect.IsEmpty ? (screenArea.Bottom - 70) : (tempoBoxRect.Bottom - 58 - beatPulse * 10f);
    outPts[rem[guardUsed + t]] = new Point((int)tx, (int)ty);
   }

   // 4) Up to 12 icons ride inside SCOPE · 8s waveform box bottom!
   int scopeStart = guardUsed + tempoUsed;
   int scopeAvail = Math.Max(0, remCount - scopeStart);
   int scopeUsed = Math.Min(12, scopeAvail);
   int hudH = MonitoringStage.CalcHudHeight(screenArea.Height);
   float sLeft = scopeBoxRect.IsEmpty ? (screenArea.Left + 190f) : (scopeBoxRect.X + 18f);
   float sRight = scopeBoxRect.IsEmpty ? (screenArea.Right - 270f) : (scopeBoxRect.Right - 58f);
   float sSpan = Math.Max(140f, sRight - sLeft);
   float sBaseY = scopeBoxRect.IsEmpty ? (screenArea.Bottom - hudH * 0.5f - 22f) : (scopeBoxRect.Bottom - 54f);
   for (int s = 0; s < scopeUsed; s++) {
    float u = scopeUsed > 1 ? (s / (float)(scopeUsed - 1)) : 0.5f;
    float amp = 0f;
    if (scopeAmp != null && scopeAmp.Length > 0) {
     int bin = (int)(u * (scopeAmp.Length - 1));
     amp = Math.Abs(scopeAmp[bin]);
    }
    float waveLift = (amp > 0.01f) ? (amp * 38f) : (float)(Math.Abs(Math.Sin(u * 12.0 + tSec * 7.2)) * (10f + beatPulse * 20f));
    outPts[rem[scopeStart + s]] = new Point((int)(sLeft + u * sSpan), (int)(sBaseY - waveLift));
   }

   // 5) Park overflow icons cleanly along top-left corner
   for (int k = scopeStart + scopeUsed; k < remCount; k++) {
    int o = k - (scopeStart + scopeUsed);
    outPts[rem[k]] = new Point(screenArea.Left + 18 + (o % 4) * 78, screenArea.Top + 48 + (o / 4) * 82);
   }
   return outPts;
  }

  // Mode 1: Verse Elliptical Orbit around center Miku (up to 12 icons)
  float cx = mikuCenter.IsEmpty ? (screenArea.Left + screenArea.Width * 0.5f) : mikuCenter.X;
  float cy = mikuCenter.IsEmpty ? (screenArea.Top + screenArea.Height * 0.46f) : mikuCenter.Y;
  float rx = Math.Min(screenArea.Width * 0.28f, 340f) * (1f + beatPulse * 0.08f);
  float ry = Math.Min(screenArea.Height * 0.25f, 210f) * (1f + beatPulse * 0.08f);
  int orbitCount = Math.Min(iconCount, 12);
  for (int i = 0; i < iconCount; i++) {
   if (i < orbitCount) {
    double ang = tSec * 0.78 + i * (2.0 * Math.PI / orbitCount);
    int tx = (int)(cx + Math.Cos(ang) * rx) - 28;
    int ty = (int)(cy + Math.Sin(ang) * ry) - 28;
    outPts[i] = new Point(
     Math.Max(screenArea.Left + 16, Math.Min(screenArea.Right - 80, tx)),
     Math.Max(screenArea.Top + 36, Math.Min(screenArea.Bottom - 148, ty))
    );
   } else {
    int o = i - orbitCount;
    outPts[i] = new Point(screenArea.Left + 20 + (o % 2) * 80, screenArea.Top + 54 + (o / 2) * 86);
   }
  }
  return outPts;
 }

 public void AnimateChoreography(
  int mode,
  Rectangle screenArea,
  double tSec,
  float beatPulse,
  float[] scopeAmp,
  RectangleF faderTrackRect,
  float faderKnobY,
  RectangleF scopeBoxRect,
  RectangleF tempoBoxRect,
  PointF mikuCenter,
  Rectangle playerWinRect,
  int tetrisActiveIcon,
  PointF tetrisActivePos,
  int[] lockedIconIds,
  PointF[] lockedIconPos,
  RectangleF holdingBoxRect
 ) {
  if (!Enabled) return;
  if (!captured && !Capture()) return;
  Point[] pts = ComputeChoreography(
   mode, savedPos.Length, recycleIdx, screenArea, tSec, beatPulse, scopeAmp,
   faderTrackRect, faderKnobY, scopeBoxRect, tempoBoxRect, mikuCenter, playerWinRect,
   tetrisActiveIcon, tetrisActivePos, lockedIconIds, lockedIconPos, holdingBoxRect
  );
  for (int i = 0; i < pts.Length; i++) {
   SetIconPos(i, pts[i].X, pts[i].Y);
  }
 }

 public void Restore() {
  if (!captured || savedPos == null) return;
  try {
   for (int i = 0; i < savedPos.Length; i++) {
    SetIconPos(i, savedPos[i].X, savedPos[i].Y);
   }
   if (hadSnapToGrid && listView != IntPtr.Zero) {
    SendMessage(listView, LVM_SETEXTENDEDLISTVIEWSTYLE, (IntPtr)LVS_EX_SNAPTOGRID, (IntPtr)LVS_EX_SNAPTOGRID);
   }
  } catch {}
 }

 void ReleaseHandles() {
  if (remoteMem != IntPtr.Zero && hProc != IntPtr.Zero) {
   try { VirtualFreeEx(hProc, remoteMem, 0, MEM_RELEASE); } catch {}
   remoteMem = IntPtr.Zero;
  }
  if (hProc != IntPtr.Zero) {
   try { CloseHandle(hProc); } catch {}
   hProc = IntPtr.Zero;
  }
 }

 public void Dispose() {
  Restore();
  ReleaseHandles();
  captured = false;
 }
}
