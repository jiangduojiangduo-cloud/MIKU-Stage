using System;
using System.Text.RegularExpressions;
using System.Threading;
using Windows.Media.Control;

partial class Song {
 const string Miku=@"(?:初音(?:ミク|未来|未來)|Hatsune\s*Miku|Miku\s*Hatsune)";
 const string Teto=@"(?:重音(?:テト|Teto)|Kasane\s*Teto|Teto\s*Kasane)";
 const string Deco=@"DECO\s*[*＊]?\s*27";
 const string Tokyo=@"(?:東京真中|东京真中|Tokyo\s*Manaka)";
 const string Band=@"(?:トゲナシトゲアリ|Togenashi\s*Togeari)";
 static string Clean(string text){
  if(String.IsNullOrWhiteSpace(text))return "";
  string s=text.Normalize(System.Text.NormalizationForm.FormKC).Trim();
  s=Regex.Replace(s,@"(?i)\.(?:mp3|flac|aac|m4a|ogg|wav|opus)$","");
  s=Regex.Replace(s,@"[\u200B-\u200F\u2060\uFEFF]","");
  return Regex.Replace(s,@"\s+"," ").Trim();
 }
 static bool Full(string text,string pattern){
  return text.Length<240 && Regex.IsMatch(text,@"\A(?:"+pattern+@")\z",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
 }
 static bool Artist(string text,string allowed){
  if(text.Length==0)return false;
  foreach(string part in Regex.Split(text,@"\s*(?:[,、;/&+・×]|(?i:\bfeat\.?|\bft\.?|\bwith\b))\s*"))
   if(!Full(part,allowed))return false;
  return true;
 }
 static readonly string[] Credits={Tokyo+"|"+Teto,Deco+"|"+Miku,"Anamanaguchi|"+Miku,@"刘德华|劉德華|Andy Lau|J[- ]?Dillon",Miku+"|"+Teto+"|ピノキオピー|Pinocchio[- ]?P|匹诺曹P|匹諾曹P",Band};
 static readonly string[] Names={
  @"脑蚀|腦蝕|脳蝕|ブレインロット|brain[ _\-・]*rot",
  @"モニタリング|monitoring|视监|視監|视奸|視姦",
  "Miku",
  @"恭喜[发發][財财]|gong\s*xi\s*fa\s*cai",
  @"don['’]?t believe in T|T\s*氏\s*の\s*話\s*を\s*信じるな|(?:别|別|不要|请勿|請勿)(?:相信|信)\s*[「『]?T(?:氏|先生|君)(?:所?[说說])?的[話话][」』]?|don['’]?t (?:believe|trust) (?:what )?(?:mr\.? *T|T[- ]?san)(?: says)?|T[- ]?shi no hanashi (?:wo|o) shinjiru na",
  @"雑踏[、, ]*僕らの街|[杂雜]踏[、, ]*我[们們]的(?:城市|街道)|照耀[剧劇][场場][、, ]*我[们們]的城市|zattou?[, ]+bokura no machi|wrong world"
 };
 static int Identify(string raw,string artist){
  string title=Clean(raw);
  if(title.Length==0||title.Length>220)return -1;
  for(int i=0;i<Names.Length;i++){
   string s=title,credits=Credits[i];
   int split=s.IndexOf(" - ",StringComparison.Ordinal);
   if(split>=0){
    string left=s.Substring(0,split),right=s.Substring(split+3);
    if(Artist(left,credits))s=right;
    else if(Artist(right,credits))s=left;
   }
   if(i==3)s=Regex.Replace(s,@"(?i)\s*\(J[- ]?Dillon (?:remix|bootleg)\)$","");
   if(i==3&&Regex.IsMatch(artist??"",@"(?i)Aurora\.歆Official|洛天依"))
    s=Regex.Replace(s,@"(?i)\s*\(cover (?:刘德华|劉德華)\)$","");
   if(i==4){
    var alias=Regex.Match(s,@"^(.+?)\s*[(【\[]([^()【】\[\]]+)[)】\]]$");
    if(alias.Success&&(Full(alias.Groups[2].Value,Names[i])||Artist(alias.Groups[2].Value,credits)))
     s=alias.Groups[1].Value.Trim();
   }
   var feature=Regex.Match(s,@"(?i)(?: +|\s*\()(?:feat\.?|ft\.?|with) +([^()]+)\)?$");
   if(feature.Success && Artist(feature.Groups[1].Value,credits))s=s.Substring(0,feature.Index).TrimEnd();
   if(!Full(s,Names[i]))continue;
   if(Full(s,"wrong world")&&!Regex.IsMatch(title+" "+artist,Band,RegexOptions.IgnoreCase))continue;
   return i;
  }
  return -1;
 }
 public static int DetectSong(string name){return Identify(name,"");}
 public static int DetectLook(string name,string artist){int id=Identify(name,artist);return id>=2?id:-1;}
 public static bool IsSong(string name){return DetectSong(name)==0;}
 public static bool IsMonitoring(string name){return DetectSong(name)==1;}

 // One complete player observation is published at a time. Audio buffers collected
 // before a change cannot be committed into the new session.
 public readonly object Gate=new object();
 public volatile string PlayingTrack="";
 public volatile int PausedStage=-1;
 public volatile bool Blocked;
 volatile int generation;
 int expected=-1, observations, priorMs=-1, priorTick, clockTick;
 string identity="";
 volatile bool allowAudio=true;
 public int PlayerMs {get{return Catalog<0?-1:Catalog+(clockTick==0?0:Math.Min(450,Math.Max(0,unchecked(Environment.TickCount-clockTick))));}}
 public bool Expired {get{return identity!="" && unchecked(Environment.TickCount-priorTick)>1550;}}
 void ForgetAudio(){MatchTime=-1;MatchSong=-1;MatchPosition=Score=0;generation++;}
 public void Reset(){
  lock(Gate){
   ForgetAudio();Title=false;Blocked=CloudLive=false;CloudStatus="";Catalog=PausedStage=TitleSong=expected=priorMs=-1;
   PlayingTrack=identity="";observations=clockTick=0;allowAudio=true;
  }
 }
 static bool Trusted(int id,string title,string artist,int duration){
  if(id<0)return false;
  string info=title+" "+artist;
  if(id==0||id==1){
   int nominal=id==0?122889:176866;
   if(duration>0&&Math.Abs(duration-nominal)>3500)return false;
   if(artist.Length>0&&!Artist(artist,Credits[id]))return false;
   return Regex.IsMatch(info,id==0?Tokyo:Deco,RegexOptions.IgnoreCase)
    ||duration>0&&artist.Length>0;
  }
  if(id==2)return Regex.IsMatch(info,@"\bAnamanaguchi\b",RegexOptions.IgnoreCase)
    &&(artist.Length==0||Artist(artist,Credits[id]));
  if(id==3&&Full(title,@"恭喜[发發][財财]\s*\((?i:Cover) (?:刘德华|劉德華)\)"))
   return Artist(artist,@"Aurora\.歆Official|洛天依");
  if(id==3)return (artist.Length>0&&Artist(artist,Credits[id]))||
    Regex.IsMatch(title,Credits[3],RegexOptions.IgnoreCase);
  if(id==4&&duration>0&&Math.Abs(duration-163000)>5500)
   return Artist(artist,Credits[4])&&duration>=145000&&duration<=180000;
  return true;
 }
 public void Observe(int playing,string app,string title,string artist,int ms,int duration,int hold){
  lock(Gate){
   if(!Enabled){Reset();return;}
   int tick=Environment.TickCount;
   title=Clean(title);artist=Clean(artist);
   string key=playing==0&&hold<0?"":String.Join("\n",playing.ToString(),app,title,artist,hold.ToString());
   if(identity!=key||Expired){
    ForgetAudio();identity=key;observations=0;priorMs=-1;Catalog=-1;clockTick=0;
   }
   observations++;
   expected=playing==1?Identify(title,artist):-1;
   PausedStage=playing==0?hold:-1;
   PlayingTrack=playing==1?title:"";
   Blocked=playing>1||PausedStage>=0||(playing==1&&title!=""&&expected<0);
   allowAudio=!Blocked;
   CloudLive=app==CloudSource&&playing==1;
   bool stable=(observations>=2||CloudLive)&&Trusted(expected,title,artist,duration);
   // Two successive readings must describe the same advancing time span.
   // A one-poll jump or a cached time from the previous track is never rendered.
   int delta=unchecked(tick-priorTick);
   bool aligned=ms>priorMs&&priorMs>=0&&Math.Abs((long)ms-priorMs-delta)<400;
   if(stable&&aligned){Catalog=ms;clockTick=tick;}
   else if(!stable||ms<0||unchecked(tick-clockTick)>750){Catalog=-1;clockTick=0;}
   priorTick=tick;priorMs=ms;
   TitleSong=stable?expected:-1;Title=stable;
  }
 }
 public void Publish(int epoch,int id,int ms,int score){
  lock(Gate){
   if(!Enabled||epoch!=generation||!allowAudio||Expired||expected>=0&&id!=expected)return;
   MatchPosition=ms;MatchSong=id;Score=score;MatchTime=Environment.TickCount;
  }
 }
 // The hidden OrpheusBrowserHost title is "song - artist1/artist2".
 // It is never sufficient by itself, even when it names a supported song.
 const string CloudSource="NetEase.CloudMusic.Meter";
 public volatile bool CloudLive;
 public volatile string CloudStatus="";
 string cloudTrack="";
 int loudTick,heardCount;
 bool cloudConfirmed;
 static void SplitCloud(string caption,out string title,out string artist){
  title=Clean(caption);artist="";
  title=Regex.Replace(title,@"(?i)\s*(?:[-|–—]|_)\s*(?:网易云音乐|網易雲音樂|NetEase Cloud Music)$","");
  if(Full(title,"网易云音乐|網易雲音樂|NetEase Cloud Music")){title="";return;}
  var pair=Regex.Match(title,@"^(.+?)\s+[-–—|]\s+(.+)$");
  if(!pair.Success)return;
  string a=pair.Groups[1].Value.Trim(),b=pair.Groups[2].Value.Trim();
  if(Identify(a,b)<0&&Identify(b,a)>=0){title=b;artist=a;}
  else{title=a;artist=b;}
 }
 public void Combine(int playing,string app,string title,string artist,int ms,int duration,int hold,
                     string caption,bool active,float peak,int tick){
  string songName,singers;SplitCloud(caption,out songName,out singers);
  int id=Identify(songName,singers);
  bool isCloud=Regex.IsMatch(app??"","cloudmusic|netease",RegexOptions.IgnoreCase);
  if(cloudTrack!=caption||!Enabled){
   cloudTrack=caption;heardCount=0;cloudConfirmed=false;
  }
  if(active&&peak>.000015f){
   if(heardCount>0&&unchecked(tick-loudTick)>450)heardCount=0;
   loudTick=tick;
   if(heardCount<2)heardCount++;
   if(heardCount>=2)cloudConfirmed=true;
  }
  int age=unchecked(tick-loudTick);
  if(!active||age>450)heardCount=0;
  bool running=cloudConfirmed&&active&&age<720&&(heardCount>=2||CloudLive);
  bool paused=cloudConfirmed&&!running;
  CloudStatus=caption==""?"":running?(id>=0?"网易云 · 正在播放":"网易云 · 非目标歌曲"):active&&heardCount>0?"网易云 · 确认中":"网易云 · 等待播放";
  if(Enabled&&running&&songName!=""){
   if(playing==0){
    playing=1;app=CloudSource;title=songName;artist=singers;hold=-1;ms=duration=-1;
   }else if(playing==1){
    if(isCloud){
     int mediaId=Identify(title,artist);
     if(mediaId>=0&&id>=0&&mediaId!=id){playing=2;hold=-1;}
     else if(mediaId<0||id==mediaId){
      if(mediaId!=id){ms=duration=-1;}
      title=songName;
      if(singers.Length>0)artist=singers;
      app=CloudSource;
     }
    }else if(Identify(title,artist)!=id||id<0){
     playing=2;hold=-1;
    }
   }
  }else if(Enabled&&paused&&playing==0&&id>=0){
   hold=id;
  }
  Observe(playing,app,title,artist,ms,duration,hold);
 }
 void Monitor(){
  using(var player=new CloudPlayer()){
   GlobalSystemMediaTransportControlsSessionManager service=null;
   int retry=Environment.TickCount;
   while(!Closed){
    int count=0,hold=-1,ms=-1,duration=-1;
    string title="",artist="",app="";
    if(!Enabled){Reset();cloudTrack="";cloudConfirmed=false;heardCount=0;Thread.Sleep(170);continue;}
    if(service==null&&unchecked(Environment.TickCount-retry)>=0){
     try{
      var request=GlobalSystemMediaTransportControlsSessionManager.RequestAsync().AsTask();
      if(request.Wait(450))service=request.Result;
     }catch{}
     retry=Environment.TickCount+4000;
    }
    try{
     if(service!=null)foreach(var session in service.GetSessions()){
      var status=session.GetPlaybackInfo().PlaybackStatus;
      bool play=status==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
      if(!play&&status!=GlobalSystemMediaTransportControlsSessionPlaybackStatus.Paused)continue;
      if(play&&++count>1)break;
      if(!play&&count>0)continue;
      var task=session.TryGetMediaPropertiesAsync().AsTask();
      if(!task.Wait(play?300:90)){if(play)count=2;continue;}
      var track=task.Result;
      if(!play){int id=Identify(track.Title,track.Artist);if(id>=0)hold=id;continue;}
      app=session.SourceAppUserModelId;title=track.Title;artist=track.Artist;
      var t=session.GetTimelineProperties();
      double age=(DateTimeOffset.UtcNow-t.LastUpdatedTime).TotalMilliseconds;
      double end=t.EndTime.TotalMilliseconds, pos=t.Position.TotalMilliseconds;
      if(end>0&&end<Int32.MaxValue)duration=(int)end;
      if(duration>0&&pos>=0&&age>=-250&&age<end&&pos+age<=duration+300.0)
       ms=(int)Math.Min(duration,pos+Math.Max(0,age));
     }
    }catch{service=null;retry=Environment.TickCount+2200;count=2;}
    MediaReady=service!=null;
    try{
     player.Read();
     Combine(count,app,title,artist,ms,duration,hold,player.Caption,player.Active>0,player.Peak,Environment.TickCount);
    }catch{Observe(2,"","","",-1,-1,-1);}
    Thread.Sleep(player.Caption.Length>0?105:200);
   }
  }
 }
}
