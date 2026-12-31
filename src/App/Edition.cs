using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("MIKU Stage")]
[assembly: AssemblyProduct("MIKU Stage")]
[assembly: AssemblyVersion("4.9.20.0")]
[assembly: AssemblyFileVersion("4.9.20.0")]
[assembly: AssemblyCopyright("Code © 2026 jiangduojiangduo-cloud · MIT")]

partial class Pet {
#if PLAYER_ONLY
 static readonly bool PlayerOnly = true;
#else
 static readonly bool PlayerOnly = false;
#endif

 static string CodeLicense() {
  using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("LICENSE"))
  using (var reader = new StreamReader(stream)) return reader.ReadToEnd();
 }

 void AboutStage(object sender, EventArgs args) {
  string mode = PlayerOnly ? "播放器联动版 · 请使用本机播放器播放音乐" : "本地资源版";
  MessageBox.Show(this, mode + "\n\nMIT 许可适用于项目代码和文档。角色、图像和其他第三方素材的权利归各自权利人所有。\n\n" +
    CodeLicense(), "MIKU Stage 4.9.20", MessageBoxButtons.OK, MessageBoxIcon.Information);
 }

 void CheckEdition() {
  if (!CodeLicense().Contains("MIT License")) throw new Exception("license");
  var asm = Assembly.GetExecutingAssembly();
  if (PlayerOnly) {
   foreach (var name in new[]{"pcm","mon_pcm","sfx_bin"})
    if (asm.GetManifestResourceInfo(name)!=null) throw new Exception("unexpected audio " + name);
   if (soundFx.Count != 0 || monStage.HasRecordedPanel) throw new Exception("unexpected media");
   WithMusic(12000);
   if (sample != null || clip != 10) throw new Exception("silent brainrot");
   EndShow(false);
   WithMonitoringMusic(34000);
   if (sample != null || clip != 36) throw new Exception("silent monitoring");
   EndShow(false);
   Console.WriteLine("Player edition: embedded license, no music, effects or recorded panel, both manual stages passed.");
  } else {
   using (var music = asm.GetManifestResourceStream("pcm"))
    if (music == null || music.Length != 23594668) throw new Exception("brainrot_audio");
   using (var music = asm.GetManifestResourceStream("mon_pcm"))
    if (music == null || music.Length != 33958348) throw new Exception("mon_studio_audio");
   if (soundFx.Count < 8) throw new Exception("sfx_count:" + soundFx.Count);
  }
 }
}
