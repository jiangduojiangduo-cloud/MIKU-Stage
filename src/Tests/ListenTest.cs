using System;
using System.IO;
partial class Pet {
 static int ScanAudio(){
  var m=new Matcher();
  using(var input=new BinaryReader(Console.OpenStandardInput()))
  using(var output=new StreamWriter(Console.OpenStandardOutput())){
   int samples;
   while((samples=input.ReadInt32())>0){
    m.Clear();
    for(int i=0;i<samples;i++){
     m.Add(input.ReadSingle(),48000);
     if(m.Position>=0){
      output.WriteLine("{0} {1} {2} {3}",(i+1)/48,m.SongIndex,m.Position,(int)(1000*m.Score));
      m.Position=-1;
     }
    }
    output.WriteLine("end");
   }
  }
  return 0;
 }
 void HearMon(int ms){song.Observe(1,"player","モニタリング (feat. 初音ミク)","DECO*27",ms,176866,-1);SyncMusic();}
 void TestListening(){
  style=1;Play(0);song.Reset();manual=active=ignoreSong=paused=false;
  foreach(string bad in new[]{"监控","小区监控录像","Monitoring the Stars","Monitoring (live cover)","Miku Hatsune","DECO*27 - Other","世界第一的公主殿下 feat. 初音ミク","Brain Rot Compilation","Miku - Another Song","T氏の話を信じるな remix","モニタリング / メドレー","恭喜发财之歌"})
   if(Song.DetectSong(bad)>=0)throw new Exception("unrelated title "+bad);
  foreach(string name in new[]{"Miku","Monitoring","Brain Rot","恭喜发财"}){
   for(int i=0;i<3;i++)song.Observe(1,"player",name,"Other Artist",1120+i*240,176866,-1);
   SyncMusic();if(active)throw new Exception("artist "+name);
  }
  HearMon(28750);if(active)throw new Exception("first poll");
  HearMon(29000);if(!active||clip!=36)throw new Exception("start verse");
  for(int i=0;i<9;i++){
   song.MatchSong=i==0?0:1;song.MatchPosition=149000+250*i;song.MatchTime=Environment.TickCount;song.Score=97;
   SyncMusic();if(clip!=36||Math.Abs(now-start-29000)>850)throw new Exception("false chorus");
  }
  HearMon(149000);if(now-start>31000)throw new Exception("one bad clock");
  HearMon(29250);HearMon(29500);HearMon(104000);HearMon(104250);
  if(!MonitoringStage.HeartSection((now-start)/1000.0))throw new Exception("genuine chorus seek");
  HearMon(88600);HearMon(88850);
  if(Math.Abs(now-start-88850)>600)throw new Exception("verse seek");
  song.Observe(1,"player","Another song","DECO*27",0,176866,-1);SyncMusic();
  if(active||song.MatchSong>=0||clip!=0)throw new Exception("new unrelated song");
  song.MatchSong=1;song.MatchTime=Environment.TickCount;SyncMusic();
  if(active)throw new Exception("unknown metadata veto");
  song.Observe(2,"player","Monitoring","DECO*27",100,176866,-1);SyncMusic();
  if(active||!song.Blocked)throw new Exception("mixed playback");
  HearMon(17000);HearMon(17250);
  song.Observe(0,"","","",-1,-1,1);SyncMusic();
  if(active||!song.Blocked)throw new Exception("paused monitoring");
  for(int i=0;i<2;i++)song.Observe(1,"player","Miku","Anamanaguchi",250*i,200000,-1);
  SyncMusic();if(!active||clip!=Teal)throw new Exception("trusted artist");
  for(int i=0;i<2;i++)HearMon(-1);
  if(active)throw new Exception("old outfit while waiting for time");
  for(int i=0;i<2;i++)song.Observe(1,"player","T氏の話を信じるな","",250*i,163000,-1);
  SyncMusic();if(!active||clip!=Duet)throw new Exception("T link");
  song.Observe(1,"player","Other","初音ミク",0,163000,-1);SyncMusic();
  if(active||clip!=0)throw new Exception("duet stale");
  for(int i=0;i<2;i++)song.Observe(1,"player","Monitoring","",250*i,176866,-1);
  SyncMusic();if(active)throw new Exception("ambiguous title without artist");
  song.Reset();song.MatchSong=1;song.MatchTime=Environment.TickCount;song.MatchPosition=29000;
  SyncMusic();if(!active||clip!=36)throw new Exception("audio only");
  for(int i=0;i<4;i++){
   song.MatchPosition=149000+i*250;song.MatchTime=Environment.TickCount-3+i;SyncMusic();
  }
  if(now-start>31000)throw new Exception("audio jumped");
  song.Reset();lastSignal=-9000;SyncMusic();
  monStage.TestHeartCuts();
  Console.WriteLine("Strict playback: title, artist, stale audio, clock spike, mixed sessions, pause, seek, verse and chorus cuts passed.");
 }
}
partial class MonitoringStage{
 public void TestHeartCuts(){
  int count=0;
  for(int ms=0;ms<176866;ms++){
   bool inside=ms>=99490&&ms<113860||ms>=146470&&ms<159270||ms>=168320&&ms<169200;
   if(HeartSection(ms*.001)!=inside)throw new Exception("backdrop "+ms);
   if(At(ms*.001).pose==34){
    if(!inside)throw new Exception("heart outside chorus "+ms);
    count++;
   }
  }
  if(count<26000)throw new Exception("lost hearts");
 }
}

partial class Pet{
 void TestNetEase(){
  song.Reset();Play(0);manual=ignoreSong=active=paused=false;style=1;
  int tick=500;
  Action<string,bool,float> audio=delegate(string name,bool audible,float peak){
   song.Combine(0,"","","",-1,-1,-1,name,audible,peak,tick);
   tick+=105;SyncMusic();
  };
  string m="Miku - Anamanaguchi/初音ミク",ice="恭喜发财 - J-Dillon",t="T氏の話を信じるな - ピノキオピー/初音ミク/重音テト";
  for(int i=0;i<5;i++)audio(m,false,0);
  if(active||song.Title)throw new Exception("inactive tray caption");
  for(int i=0;i<10;i++)audio(m,true,0);
  if(active)throw new Exception("open but silent");
  audio(m,true,.4f);
  if(active)throw new Exception("single transient");
  audio(m,true,.12f);
  if(!active||!song.CloudLive||clip!=Teal||lookLead!=95)throw new Exception("NetEase Miku");
  audio(ice,true,.2f);audio(ice,true,.3f);
  if(clip!=Ice||previousLook!=Teal||lookLead!=0)throw new Exception("NetEase Ice");
  audio(t,true,.3f);audio(t,true,.5f);
  if(clip!=Duet||act!=1||!active||holdDuo||song.TitleSong!=4||duetMs>650)throw new Exception("NetEase T intro");
  audio(t,false,0);long ms=duetMs;
  Render();if(!holdDuo||duetMs!=ms)throw new Exception("NetEase T pause");
  audio(t,true,.2f);audio(t,true,.2f);
  if(holdDuo||clip!=Duet||act!=1)throw new Exception("NetEase T resume");
  song.MatchTime=Environment.TickCount;song.MatchSong=4;song.MatchPosition=2700;
  SyncMusic();Render();
  if(duetMs<42000||duetMs>43000)throw new Exception("T audio anchor");
  string other="Other song - 初音ミク/重音テト";
  audio(other,true,.2f);audio(other,true,.3f);
  if(active||clip!=0||!song.Blocked)throw new Exception("NetEase track switch");
  foreach(string title in new[]{"Ｔ氏の話を信じるな（不要相信T氏的话）","T氏の話を信じるな feat. 初音ミク・重音テト","Don't Believe in T","别信T氏的话","T氏の話を信じるな (feat. 初音ミク & 重音テト)"}){
   string nowPlaying=title+" - ピノキオピー";
   audio(nowPlaying,true,.2f);audio(nowPlaying,true,.2f);
   if(clip!=Duet||act!=1||!song.Title)throw new Exception("music title "+title);
  }
  song.Combine(1,"browser","Other","",0,-1,-1,t,true,.32f,tick);tick+=105;
  song.Combine(1,"browser","Other","",0,-1,-1,t,true,.32f,tick);tick+=105;SyncMusic();
  if(active||!song.Blocked)throw new Exception("overlapping sources");
  foreach(string bad in new[]{"Miku - Other Artist","Miku remix - Anamanaguchi","T氏の話を信じるな remix - ピノキオピー","恭喜发财 - Other Artist","Another Song - Anamanaguchi/初音ミク"}){
   audio(bad,true,.32f);audio(bad,true,.5f);
   if(song.Title||active)throw new Exception("NetEase false positive "+bad);
  }
  string cover="恭喜发财（Cover 刘德华） - Aurora.歆Official/洛天依";
  audio(cover,true,.3f);audio(cover,true,.3f);
  if(clip!=Ice)throw new Exception("NetEase ice cover");
  audio(cover,false,0);
  if(active||clip!=0)throw new Exception("NetEase restore pet");
  audio(m,true,.25f);audio(m,true,.25f);
  EndShow(true);audio(m,true,.25f);
  if(active)throw new Exception("manual stop ignored");
  audio(ice,true,.25f);audio(ice,true,.25f);
  if(!active||clip!=Ice)throw new Exception("new song suppressed");
  EndShow(false);
  song.Reset();
  Console.WriteLine("CloudMusic: inactive tray, silence, onset, rapid outfits, T aliases/anchor/pause/resume, track switch, multi-player and restoration passed.");
 }
}
