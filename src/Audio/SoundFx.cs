using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

class SoundFx : IDisposable {
 public const int SfxTetrisBgm = 0;
 public const int SfxTetrisLoseBeam = 1;
 public const int SfxVoiceSurrender = 2;
 public const int SfxKeyTick = 3;
 public const int SfxVoiceSummon = 4;
 public const int SfxVoiceHeadpat = 5;
 public const int SfxVoicePraise = 6;
 public const int SfxPokePop = 7;

 [StructLayout(LayoutKind.Sequential, Pack = 2)]
 struct WaveFmt {
  public ushort tag, ch;
  public uint rate, bps;
  public ushort align, bits, extra;
 }

 [StructLayout(LayoutKind.Sequential)]
 struct WaveHdr {
  public IntPtr data;
  public uint length, rec;
  public IntPtr user;
  public uint flags, loops;
  public IntPtr next, reserved;
 }

 [DllImport("winmm.dll")] static extern int waveOutOpen(out IntPtr h, uint id, ref WaveFmt fmt, IntPtr cb, IntPtr user, int flags);
 [DllImport("winmm.dll")] static extern int waveOutPrepareHeader(IntPtr h, IntPtr hdr, int n);
 [DllImport("winmm.dll")] static extern int waveOutUnprepareHeader(IntPtr h, IntPtr hdr, int n);
 [DllImport("winmm.dll")] static extern int waveOutWrite(IntPtr h, IntPtr hdr, int n);
 [DllImport("winmm.dll")] static extern int waveOutReset(IntPtr h);
 [DllImport("winmm.dll")] static extern int waveOutClose(IntPtr h);

 sealed class Clip {
  public byte[] Pcm;
  public ushort Channels;
  public uint SampleRate;
  public ushort BitsPerSample;
 }

 sealed class VoiceChannel : IDisposable {
  public IntPtr Device;
  public IntPtr Header;
  public GCHandle Pin;
  public bool Prepared;
  public int HdrSize = Marshal.SizeOf(typeof(WaveHdr));

  public bool Open(Clip c, bool loop) {
   if (c == null || c.Pcm == null || c.Pcm.Length == 0) return false;
   try {
    ushort align = (ushort)(c.Channels * (c.BitsPerSample / 8));
    WaveFmt fmt = new WaveFmt {
     tag = 1,
     ch = c.Channels,
     rate = c.SampleRate,
     bps = c.SampleRate * align,
     align = align,
     bits = c.BitsPerSample,
     extra = 0
    };
    if (waveOutOpen(out Device, 0xffffffff, ref fmt, IntPtr.Zero, IntPtr.Zero, 0) != 0) {
     Device = IntPtr.Zero;
     return false;
    }
    Pin = GCHandle.Alloc(c.Pcm, GCHandleType.Pinned);
    Header = Marshal.AllocHGlobal(HdrSize);
    WaveHdr hdr = new WaveHdr {
     data = Pin.AddrOfPinnedObject(),
     length = (uint)c.Pcm.Length,
     flags = loop ? 0x00000004u | 0x00000008u : 0u, // WHDR_BEGINLOOP | WHDR_ENDLOOP
     loops = loop ? 0x7ffffffeu : 0u
    };
    Marshal.StructureToPtr(hdr, Header, false);
    if (waveOutPrepareHeader(Device, Header, HdrSize) != 0) { Dispose(); return false; }
    Prepared = true;
    if (waveOutWrite(Device, Header, HdrSize) != 0) { Dispose(); return false; }
    return true;
   } catch {
    Dispose();
    return false;
   }
  }

  public bool IsDone() {
   if (Device == IntPtr.Zero || Header == IntPtr.Zero) return true;
   int flags = Marshal.ReadInt32(Header, IntPtr.Size * 2 + 8);
   return (flags & 1) != 0; // WHDR_DONE
  }

  public void Dispose() {
   if (Device != IntPtr.Zero) {
    try { waveOutReset(Device); } catch {}
    if (Prepared && Header != IntPtr.Zero) {
     try { waveOutUnprepareHeader(Device, Header, HdrSize); } catch {}
     Prepared = false;
    }
    try { waveOutClose(Device); } catch {}
    Device = IntPtr.Zero;
   }
   if (Header != IntPtr.Zero) {
    Marshal.FreeHGlobal(Header);
    Header = IntPtr.Zero;
   }
   if (Pin.IsAllocated) Pin.Free();
  }
 }

 Clip[] clips = new Clip[0];
 VoiceChannel loopChannel;
 VoiceChannel[] activeOnes = new VoiceChannel[6];
 int oneShotSlot = 0;
 public bool Muted = false;
 readonly object sync = new object();

 public int Count { get { return clips.Length; } }

 public SoundFx() {
  using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("sfx_bin")) {
   if (s == null) return;
   using (BinaryReader br = new BinaryReader(s)) {
    int n = br.ReadInt32();
    clips = new Clip[n];
    for (int i = 0; i < n; i++) {
     int len = br.ReadInt32();
     byte[] wav = br.ReadBytes(len);
     clips[i] = ParseWav(wav);
    }
   }
  }
 }

 static Clip ParseWav(byte[] wav) {
  if (wav == null || wav.Length < 44) return null;
  if (wav[0] != 'R' || wav[1] != 'I' || wav[2] != 'F' || wav[3] != 'F') return null;
  int pos = 12;
  ushort ch = 1, bits = 16;
  uint rate = 24000;
  byte[] pcm = null;
  while (pos + 8 <= wav.Length) {
   string id = System.Text.Encoding.ASCII.GetString(wav, pos, 4);
   int sz = BitConverter.ToInt32(wav, pos + 4);
   pos += 8;
   if (pos + sz > wav.Length) sz = wav.Length - pos;
   if (id == "fmt " && sz >= 16) {
    ch = BitConverter.ToUInt16(wav, pos + 2);
    rate = BitConverter.ToUInt32(wav, pos + 4);
    bits = BitConverter.ToUInt16(wav, pos + 14);
   } else if (id == "data") {
    pcm = new byte[sz];
    Buffer.BlockCopy(wav, pos, pcm, 0, sz);
   }
   pos += sz + (sz & 1);
  }
  if (pcm == null) return null;
  return new Clip { Pcm = pcm, Channels = ch, SampleRate = rate, BitsPerSample = bits };
 }

 public bool HasClip(int idx) {
  return idx >= 0 && idx < clips.Length && clips[idx] != null && clips[idx].Pcm != null && clips[idx].Pcm.Length > 0;
 }

 public void PlayOneShot(int idx) {
  if (Muted) return;
  lock (sync) {
   if (!HasClip(idx)) return;
   CleanupDoneLocked();
   int slot = oneShotSlot % activeOnes.Length;
   oneShotSlot++;
   if (activeOnes[slot] != null) { activeOnes[slot].Dispose(); activeOnes[slot] = null; }
   VoiceChannel vc = new VoiceChannel();
   if (vc.Open(clips[idx], false)) activeOnes[slot] = vc;
   else vc.Dispose();
  }
 }

 public void StartLoop(int idx) {
  if (Muted) return;
  lock (sync) {
   StopLoopLocked();
   if (!HasClip(idx)) return;
   VoiceChannel vc = new VoiceChannel();
   if (vc.Open(clips[idx], true)) loopChannel = vc;
   else vc.Dispose();
  }
 }

 public void StopLoop() {
  lock (sync) { StopLoopLocked(); }
 }

 void StopLoopLocked() {
  if (loopChannel != null) {
   loopChannel.Dispose();
   loopChannel = null;
  }
 }

 void CleanupDoneLocked() {
  for (int i = 0; i < activeOnes.Length; i++) {
   if (activeOnes[i] != null && activeOnes[i].IsDone()) {
    activeOnes[i].Dispose();
    activeOnes[i] = null;
   }
  }
 }

 public void StopAll() {
  lock (sync) {
   StopLoopLocked();
   for (int i = 0; i < activeOnes.Length; i++) {
    if (activeOnes[i] != null) { activeOnes[i].Dispose(); activeOnes[i] = null; }
   }
  }
 }

 public void Dispose() {
  StopAll();
 }
}
