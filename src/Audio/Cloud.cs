using System;
using System.Diagnostics;
using System.Text;
using System.Runtime.InteropServices;
using System.Collections.Generic;

// For CloudMusic builds that do not publish a Windows media session.
// Its tray window can keep the last title for hours. Only a metered
// render session owned by CloudMusic can make this source eligible.
sealed class CloudPlayer : IDisposable {
 delegate bool Visit(IntPtr hwnd,IntPtr unused);
 [DllImport("user32.dll")] static extern bool EnumWindows(Visit callback,IntPtr unused);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out int pid);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd,StringBuilder name,int count);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr hwnd,StringBuilder name,int count);
 [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Endpoints{void All(int flow,int state,out DeviceList collection);}
 [ComImport,Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface DeviceList{void Count(out int n); void Item(int index,out IDevice dev);}
 [ComImport,Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface SessionManager{void Skip1();void Skip2();void List(out Sessions sessions);}
 [ComImport,Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Sessions{void Count(out int n);void At(int index,[MarshalAs(UnmanagedType.IUnknown)]out object obj);}
 [ComImport,Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Session{
  void State(out int state);void GetName();void SetName();void GetIcon();void SetIcon();
  void GetGroup();void SetGroup();void Register();void Unregister();void Id();void Instance();void Pid(out int pid);
 }
 [ComImport,Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Meter{void Peak(out float value);}
 [ComImport,Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Volume{void SetVolume();void Level(out float value);void SetMute();void Muted([MarshalAs(UnmanagedType.Bool)]out bool muted);}
 readonly List<SessionManager> managers=new List<SessionManager>();
 readonly HashSet<int> ids=new HashSet<int>();
 IntPtr host;
 int lastScan,deviceScan;
 bool scanned;
 public string Caption="";
 public float Peak;
 public int Active,Matches;
 public string Fault="";
 static void Release(object obj){if(obj!=null)Marshal.ReleaseComObject(obj);}
 static string TextOf(IntPtr h){
  var s=new StringBuilder(512);GetWindowText(h,s,s.Capacity);return s.ToString().Trim();
 }
 void Scan(int tick){
  ids.Clear();host=IntPtr.Zero;lastScan=tick;scanned=true;
  foreach(var p in Process.GetProcessesByName("cloudmusic"))using(p)ids.Add(p.Id);
  if(ids.Count==0)return;
  var cname=new StringBuilder(128);
  EnumWindows(delegate(IntPtr h,IntPtr unused){
   int pid;GetWindowThreadProcessId(h,out pid);if(!ids.Contains(pid))return true;
   cname.Clear();GetClassName(h,cname,cname.Capacity);
   string cls=cname.ToString();
   if(cls=="OrpheusBrowserHost"){host=h;return false;}
   if(cls=="icon"||cls=="CloudMusicMainWindow")host=h;
   return true;
  },IntPtr.Zero);
 }
 void Devices(int tick){
  Dispose();deviceScan=tick;
  object e=new Enumerator();DeviceList list=null;
  try{
   ((Endpoints)e).All(0,1,out list);
   int n;list.Count(out n);
   for(int i=0;i<n;i++){
    IDevice dev=null;
    try{
     list.Item(i,out dev);object obj;Guid iid=typeof(SessionManager).GUID;
     dev.Activate(ref iid,23,IntPtr.Zero,out obj);managers.Add((SessionManager)obj);
    }catch(Exception ex){Fault=ex.Message;}finally{Release(dev);}
   }
  }finally{Release(list);Release(e);}
 }
 void Sample(SessionManager manager){
  Sessions sessions=null;
  try{
   manager.List(out sessions);int count;sessions.Count(out count);
   for(int i=0;i<count;i++){
    object obj=null;
    try{
     sessions.At(i,out obj);var s=(Session)obj;
     int pid,state;s.Pid(out pid);if(!ids.Contains(pid))continue;
     Matches++;s.State(out state);if(state!=1)continue;
     bool muted;float vol,peak;var v=(Volume)obj;v.Muted(out muted);v.Level(out vol);
     if(muted||vol<=0)continue;
     Active++;((Meter)obj).Peak(out peak);Peak=Math.Max(Peak,peak);
    }catch(Exception ex){Fault=ex.Message;}finally{Release(obj);}
   }
  }finally{Release(sessions);}
 }
 public void Read(){
  Peak=0;Active=Matches=0;Caption=Fault="";
  try{
   int tick=Environment.TickCount;
   if(!scanned||unchecked(tick-lastScan)> (host==IntPtr.Zero?1200:3500))Scan(tick);
   if(host==IntPtr.Zero)return;
   int pid;GetWindowThreadProcessId(host,out pid);if(!ids.Contains(pid)){scanned=false;return;}
   Caption=TextOf(host);if(Caption.Length==0)return;
   if(managers.Count==0||unchecked(tick-deviceScan)>8000)Devices(tick);
   foreach(var manager in managers)try{Sample(manager);}catch(Exception ex){Fault=ex.Message;deviceScan=tick-9000;}
  }catch(Exception ex){Fault=ex.Message;}
 }
 public void Dispose(){foreach(var m in managers)Release(m);managers.Clear();}
}
