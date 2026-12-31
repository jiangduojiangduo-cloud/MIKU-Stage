using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

class WallpaperStageWindow : Form {
 const int GWL_STYLE = -16;
 const int GWL_EXSTYLE = -20;
 const int WS_CHILD = 0x40000000;
 const int WS_VISIBLE = 0x10000000;
 const int WS_CLIPSIBLINGS = 0x04000000;
 const uint WS_POPUP = 0x80000000u;
 const int WS_EX_LAYERED = 0x00080000;
 const int WS_EX_TOOLWINDOW = 0x00000080;
 const int WS_EX_NOACTIVATE = 0x08000000;
 const int WS_EX_TRANSPARENT = 0x00000020;
 const uint LWA_ALPHA = 0x00000002;
 const uint SWP_NOACTIVATE = 0x0010;
 const uint SWP_SHOWWINDOW = 0x0040;
 const uint SWP_NOOWNERZORDER = 0x0200;
 const uint SWP_NOMOVE = 0x0002;
 const uint SWP_NOSIZE = 0x0001;
 const uint SMTO_NORMAL = 0x0000;
 const uint RDW_INVALIDATE = 0x0001;
 const uint RDW_ALLCHILDREN = 0x0080;
 const uint RDW_UPDATENOW = 0x0100;
 static readonly IntPtr HWND_BOTTOM = new IntPtr(1);

 delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
 [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }

 [DllImport("user32.dll", SetLastError = true)] static extern IntPtr FindWindow(string lpClassName, string lpWindowName);
 [DllImport("user32.dll", SetLastError = true)] static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string lpszClass, string lpszWindow);
 [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
 [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam, uint fuFlags, uint uTimeout, out IntPtr lpdwResult);
 [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetParent(IntPtr hWndChild, IntPtr hWndNewParent);
 [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hWnd, int nIndex);
 [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
 [DllImport("user32.dll", SetLastError = true)] static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint crKey, byte bAlpha, uint dwFlags);
 [DllImport("user32.dll", SetLastError = true)] static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
 [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr hWnd, ref POINT lpPoint);
 [DllImport("user32.dll")] static extern bool InvalidateRect(IntPtr hWnd, IntPtr lpRect, bool bErase);
 [DllImport("user32.dll")] static extern bool RedrawWindow(IntPtr hWnd, IntPtr lprcUpdate, IntPtr hrgnUpdate, uint flags);

 Bitmap backBuffer;
 readonly object bufLock = new object();
 IntPtr attachedHost = IntPtr.Zero;
 string attachMode = "none";
 Rectangle targetScreen;
 bool isAttached = false;

 public bool IsAttached { get { return isAttached; } }
 public string AttachMode { get { return attachMode; } }

 protected override bool ShowWithoutActivation { get { return true; } }

 protected override CreateParams CreateParams {
  get {
   CreateParams cp = base.CreateParams;
   cp.ExStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TRANSPARENT;
   return cp;
  }
 }

 public WallpaperStageWindow() {
  FormBorderStyle = FormBorderStyle.None;
  ShowInTaskbar = false;
  StartPosition = FormStartPosition.Manual;
  AutoScaleMode = AutoScaleMode.None;
  DoubleBuffered = true;
  BackColor = Color.FromArgb(10, 14, 23);
  SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
  Text = "MIKU Wallpaper Stage 4.9";
 }

 public static string ProbeDesktopHost() {
  IntPtr progman = FindWindow("Progman", null);
  if (progman == IntPtr.Zero) return "missing_progman";
  IntPtr defView = FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
  if (defView != IntPtr.Zero) return "win11_progman_child";
  IntPtr foundWorker = IntPtr.Zero;
  EnumWindows(delegate(IntPtr hWnd, IntPtr lParam) {
   IntPtr dv = FindWindowEx(hWnd, IntPtr.Zero, "SHELLDLL_DefView", null);
   if (dv != IntPtr.Zero) {
    foundWorker = FindWindowEx(IntPtr.Zero, hWnd, "WorkerW", null);
    return false;
   }
   return true;
  }, IntPtr.Zero);
  if (foundWorker != IntPtr.Zero) return "win10_workerw_sibling";
  return "fallback_bottommost";
 }

 public bool AttachToDesktopWallpaper(Rectangle screenBounds) {
  targetScreen = screenBounds;
  Bounds = screenBounds;
  if (!IsHandleCreated) CreateHandle();
  EnsureBuffer(screenBounds.Width, screenBounds.Height);
  if (!Visible) Show();

  try {
   IntPtr progman = FindWindow("Progman", null);
   if (progman != IntPtr.Zero) {
    IntPtr result;
    SendMessageTimeout(progman, 0x052C, new IntPtr(0x0D), new IntPtr(1), SMTO_NORMAL, 1000, out result);
    SendMessageTimeout(progman, 0x052C, IntPtr.Zero, IntPtr.Zero, SMTO_NORMAL, 1000, out result);

    // Path A: Windows 11 24H2 / Build 26100-26300 (SHELLDLL_DefView is direct child of Progman)
    IntPtr shellDefView = FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
    if (shellDefView != IntPtr.Zero) {
     int ex = GetWindowLong(Handle, GWL_EXSTYLE);
     SetWindowLong(Handle, GWL_EXSTYLE, ex | WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TRANSPARENT);
     SetLayeredWindowAttributes(Handle, 0, 255, LWA_ALPHA);
     SetParent(Handle, progman);
     int st = GetWindowLong(Handle, GWL_STYLE);
     int newSt = unchecked((int)((uint)st & ~WS_POPUP)) | WS_CHILD | WS_VISIBLE | WS_CLIPSIBLINGS;
     SetWindowLong(Handle, GWL_STYLE, newSt);
     POINT pt = new POINT { X = screenBounds.Left, Y = screenBounds.Top };
     ScreenToClient(progman, ref pt);
     // Insert directly BEHIND SHELLDLL_DefView (behind real desktop icons) and IN FRONT of mpv/WorkerW!
     SetWindowPos(Handle, shellDefView, pt.X, pt.Y, screenBounds.Width, screenBounds.Height, SWP_NOACTIVATE | SWP_SHOWWINDOW);
     attachedHost = progman;
     attachMode = "win11_progman_child";
     isAttached = true;
     return true;
    }

    // Path B: Windows 10 / Win11 23H2 (sibling WorkerW behind SHELLDLL_DefView host)
    IntPtr workerHost = IntPtr.Zero;
    EnumWindows(delegate(IntPtr hWnd, IntPtr lParam) {
     IntPtr dv = FindWindowEx(hWnd, IntPtr.Zero, "SHELLDLL_DefView", null);
     if (dv != IntPtr.Zero) {
      workerHost = FindWindowEx(IntPtr.Zero, hWnd, "WorkerW", null);
      return false;
     }
     return true;
    }, IntPtr.Zero);
    if (workerHost != IntPtr.Zero) {
     int ex = GetWindowLong(Handle, GWL_EXSTYLE);
     SetWindowLong(Handle, GWL_EXSTYLE, ex | WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TRANSPARENT);
     SetLayeredWindowAttributes(Handle, 0, 255, LWA_ALPHA);
     SetParent(Handle, workerHost);
     int st = GetWindowLong(Handle, GWL_STYLE);
     int newSt = unchecked((int)((uint)st & ~WS_POPUP)) | WS_CHILD | WS_VISIBLE | WS_CLIPSIBLINGS;
     SetWindowLong(Handle, GWL_STYLE, newSt);
     POINT pt = new POINT { X = screenBounds.Left, Y = screenBounds.Top };
     ScreenToClient(workerHost, ref pt);
     SetWindowPos(Handle, IntPtr.Zero, pt.X, pt.Y, screenBounds.Width, screenBounds.Height, SWP_NOACTIVATE | SWP_SHOWWINDOW);
     attachedHost = workerHost;
     attachMode = "win10_workerw_sibling";
     isAttached = true;
     return true;
    }
   }
  } catch {}

  // Path C: Safe fallback bottom-most non-activating window
  SetWindowPos(Handle, HWND_BOTTOM, screenBounds.Left, screenBounds.Top, screenBounds.Width, screenBounds.Height, SWP_NOACTIVATE | SWP_SHOWWINDOW | SWP_NOOWNERZORDER);
  attachedHost = IntPtr.Zero;
  attachMode = "fallback_bottommost";
  isAttached = true;
  return true;
 }

 public void KeepBehindIcons() {
  if (!isAttached || !IsHandleCreated) return;
  if (attachMode == "win11_progman_child" && attachedHost != IntPtr.Zero) {
   IntPtr shellDefView = FindWindowEx(attachedHost, IntPtr.Zero, "SHELLDLL_DefView", null);
   if (shellDefView != IntPtr.Zero) {
    SetWindowPos(Handle, shellDefView, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
   }
  } else if (attachMode == "fallback_bottommost") {
   SetWindowPos(Handle, HWND_BOTTOM, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_NOOWNERZORDER);
  }
 }

 void EnsureBuffer(int w, int h) {
  w = Math.Max(64, w);
  h = Math.Max(64, h);
  lock (bufLock) {
   if (backBuffer == null || backBuffer.Width != w || backBuffer.Height != h) {
    if (backBuffer != null) backBuffer.Dispose();
    backBuffer = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
   }
  }
 }

 public void RenderFrame(Action<Graphics, int, int> drawAction) {
  int w = targetScreen.Width > 0 ? targetScreen.Width : Width;
  int h = targetScreen.Height > 0 ? targetScreen.Height : Height;
  EnsureBuffer(w, h);
  lock (bufLock) {
   using (Graphics g = Graphics.FromImage(backBuffer)) {
    g.CompositingMode = CompositingMode.SourceOver;
    g.SmoothingMode = SmoothingMode.AntiAlias;
    g.InterpolationMode = InterpolationMode.HighQualityBilinear;
    drawAction(g, w, h);
   }
  }
  if (IsHandleCreated && Visible) {
   Invalidate(false);
  }
 }

 protected override void OnPaintBackground(PaintEventArgs e) {
  // Prevent flicker: OnPaint covers 100% of surface
 }

 protected override void OnPaint(PaintEventArgs e) {
  lock (bufLock) {
   if (backBuffer != null) {
    e.Graphics.CompositingMode = CompositingMode.SourceCopy;
    e.Graphics.DrawImageUnscaled(backBuffer, 0, 0);
   }
  }
 }

 public void DetachAndRestoreWallpaper() {
  if (!isAttached && !Visible) return;
  try {
   Hide();
   if (IsHandleCreated && attachedHost != IntPtr.Zero) {
    SetParent(Handle, IntPtr.Zero);
    int st = GetWindowLong(Handle, GWL_STYLE);
    SetWindowLong(Handle, GWL_STYLE, unchecked((int)(((uint)st & ~(uint)WS_CHILD) | WS_POPUP)));
   }
   IntPtr progman = FindWindow("Progman", null);
   if (progman != IntPtr.Zero) {
    InvalidateRect(progman, IntPtr.Zero, true);
    RedrawWindow(progman, IntPtr.Zero, IntPtr.Zero, RDW_INVALIDATE | RDW_ALLCHILDREN | RDW_UPDATENOW);
   }
  } catch {}
  attachedHost = IntPtr.Zero;
  attachMode = "none";
  isAttached = false;
 }

 protected override void Dispose(bool disposing) {
  if (disposing) {
   DetachAndRestoreWallpaper();
   lock (bufLock) {
    if (backBuffer != null) { backBuffer.Dispose(); backBuffer = null; }
   }
  }
  base.Dispose(disposing);
 }
}
