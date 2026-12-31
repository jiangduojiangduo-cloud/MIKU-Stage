using System;
sealed partial class Shrine {
 public const int Duration=163000;
 public const double Step=60000.0/143;
 public static int AtBeat(int beat){return beat==0?0:(int)Math.Round(620+beat*Step);}
 public static readonly int[] Sections={0,8,40,56,88,96,128,160,176,220,252,268,300,332,364};
 public static readonly string[] Titles={"开场 · 密封来信","第一幕 · 问答","间奏 · 水晶球","第二幕 · 反转","蓄势 · 钟摆","副歌 · 双人交叉","副歌 · 对视","间奏 · 万花镜","第三幕 · 角色互换","间奏 · 信号错位","桥段 · 月蚀","副歌 · 红蓝反拍","副歌 · 双重钟摆","终章 · 同台","尾声 · 归位"};
 public static int Section(long ms){int i=0;while(i+1<Sections.Length&&ms>=AtBeat(Sections[i+1]))i++;return i;}
 enum Shot {Single,Two,Cross,Prayer,Near,Seal,Mirror,Opening,Bow}
 enum Light {Ink,Split,Paper,Blue,Red,Night}
 enum Fx {Quiet,Dial,Ask,Coins,Glass,Fault,Orbit,Moon,Fall}
 struct Cue{
  public int Beat,Ms,Left,Right;public Shot View;public Light Shade;public Fx Deco;
  public Cue(int b,Shot v,int l,int r,Light a,Fx f){Beat=b;Ms=AtBeat(b);View=v;Left=l;Right=r;Shade=a;Deco=f;}
 }
 static readonly Cue[] Score={
  new Cue(0,Shot.Opening,4,8,Light.Ink,Fx.Dial),
  new Cue(6,Shot.Two,6,7,Light.Split,Fx.Quiet),
  new Cue(8,Shot.Two,6,7,Light.Blue,Fx.Ask),
  new Cue(12,Shot.Near,8,0,Light.Red,Fx.Glass),
  new Cue(15,Shot.Single,4,0,Light.Paper,Fx.Ask),
  new Cue(16,Shot.Two,5,8,Light.Red,Fx.Ask),
  new Cue(21,Shot.Single,6,0,Light.Paper,Fx.Ask),
  new Cue(24,Shot.Near,8,0,Light.Ink,Fx.Coins),
  new Cue(28,Shot.Two,4,7,Light.Split,Fx.Coins),
  new Cue(32,Shot.Near,6,0,Light.Blue,Fx.Dial),
  new Cue(36,Shot.Two,4,8,Light.Ink,Fx.Glass),
  new Cue(40,Shot.Seal,8,0,Light.Night,Fx.Glass),
  new Cue(44,Shot.Mirror,5,7,Light.Blue,Fx.Dial),
  new Cue(48,Shot.Seal,5,0,Light.Paper,Fx.Orbit),
  new Cue(52,Shot.Two,6,7,Light.Red,Fx.Coins),
  new Cue(56,Shot.Two,4,8,Light.Red,Fx.Ask),
  new Cue(61,Shot.Near,6,0,Light.Blue,Fx.Ask),
  new Cue(64,Shot.Single,8,0,Light.Ink,Fx.Glass),
  new Cue(69,Shot.Single,4,0,Light.Paper,Fx.Dial),
  new Cue(72,Shot.Two,5,7,Light.Split,Fx.Dial),
  new Cue(76,Shot.Near,7,0,Light.Red,Fx.Ask),
  new Cue(80,Shot.Two,4,8,Light.Night,Fx.Coins),
  new Cue(84,Shot.Near,6,0,Light.Blue,Fx.Glass),
  new Cue(88,Shot.Single,8,0,Light.Ink,Fx.Dial),
  new Cue(92,Shot.Single,4,0,Light.Paper,Fx.Quiet),
  new Cue(96,Shot.Cross,6,7,Light.Split,Fx.Quiet),
  new Cue(99,Shot.Single,4,0,Light.Ink,Fx.Quiet),
  new Cue(100,Shot.Prayer,4,8,Light.Split,Fx.Quiet),
  new Cue(103,Shot.Single,6,0,Light.Ink,Fx.Quiet),
  new Cue(104,Shot.Single,5,0,Light.Blue,Fx.Quiet),
  new Cue(108,Shot.Single,5,0,Light.Paper,Fx.Quiet),
  new Cue(112,Shot.Cross,6,7,Light.Split,Fx.Quiet),
  new Cue(115,Shot.Single,4,0,Light.Ink,Fx.Quiet),
  new Cue(116,Shot.Prayer,4,8,Light.Split,Fx.Quiet),
  new Cue(119,Shot.Single,4,0,Light.Ink,Fx.Quiet),
  new Cue(120,Shot.Single,7,0,Light.Red,Fx.Quiet),
  new Cue(124,Shot.Single,7,0,Light.Paper,Fx.Quiet),
  new Cue(128,Shot.Two,5,7,Light.Split,Fx.Dial),
  new Cue(132,Shot.Near,8,0,Light.Red,Fx.Coins),
  new Cue(136,Shot.Mirror,4,8,Light.Blue,Fx.Orbit),
  new Cue(140,Shot.Near,6,0,Light.Paper,Fx.Glass),
  new Cue(144,Shot.Prayer,4,8,Light.Split,Fx.Dial),
  new Cue(148,Shot.Cross,6,7,Light.Split,Fx.Dial),
  new Cue(152,Shot.Two,5,7,Light.Ink,Fx.Coins),
  new Cue(156,Shot.Two,4,8,Light.Split,Fx.Glass),
  new Cue(160,Shot.Mirror,5,7,Light.Night,Fx.Orbit),
  new Cue(164,Shot.Seal,7,0,Light.Red,Fx.Glass),
  new Cue(168,Shot.Mirror,4,8,Light.Blue,Fx.Orbit),
  new Cue(172,Shot.Seal,6,0,Light.Paper,Fx.Dial),
  new Cue(176,Shot.Two,6,7,Light.Red,Fx.Ask),
  new Cue(180,Shot.Near,5,0,Light.Blue,Fx.Ask),
  new Cue(184,Shot.Near,7,0,Light.Paper,Fx.Ask),
  new Cue(188,Shot.Two,4,8,Light.Red,Fx.Glass),
  new Cue(192,Shot.Two,5,7,Light.Blue,Fx.Ask),
  new Cue(197,Shot.Single,8,0,Light.Night,Fx.Dial),
  new Cue(200,Shot.Seal,4,0,Light.Blue,Fx.Coins),
  new Cue(204,Shot.Seal,7,0,Light.Red,Fx.Coins),
  new Cue(208,Shot.Two,6,8,Light.Ink,Fx.Orbit),
  new Cue(212,Shot.Single,5,0,Light.Paper,Fx.Dial),
  new Cue(216,Shot.Two,4,7,Light.Split,Fx.Fault),
  new Cue(220,Shot.Cross,6,7,Light.Split,Fx.Fault),
  new Cue(222,Shot.Single,7,0,Light.Red,Fx.Fault),
  new Cue(224,Shot.Mirror,5,8,Light.Night,Fx.Fault),
  new Cue(228,Shot.Single,6,0,Light.Blue,Fx.Fault),
  new Cue(232,Shot.Prayer,4,8,Light.Split,Fx.Fault),
  new Cue(236,Shot.Seal,8,0,Light.Ink,Fx.Dial),
  new Cue(240,Shot.Two,5,7,Light.Paper,Fx.Orbit),
  new Cue(244,Shot.Mirror,6,8,Light.Red,Fx.Fault),
  new Cue(248,Shot.Single,4,0,Light.Night,Fx.Moon),
  new Cue(252,Shot.Single,8,0,Light.Night,Fx.Moon),
  new Cue(260,Shot.Two,4,8,Light.Night,Fx.Moon),
  new Cue(266,Shot.Two,6,7,Light.Ink,Fx.Glass),
  new Cue(268,Shot.Prayer,4,8,Light.Split,Fx.Orbit),
  new Cue(272,Shot.Cross,6,7,Light.Split,Fx.Quiet),
  new Cue(276,Shot.Near,5,0,Light.Blue,Fx.Dial),
  new Cue(280,Shot.Single,5,0,Light.Paper,Fx.Glass),
  new Cue(284,Shot.Cross,6,7,Light.Split,Fx.Coins),
  new Cue(288,Shot.Prayer,4,8,Light.Split,Fx.Quiet),
  new Cue(292,Shot.Near,7,0,Light.Red,Fx.Dial),
  new Cue(296,Shot.Single,8,0,Light.Paper,Fx.Glass),
  new Cue(300,Shot.Two,6,7,Light.Ink,Fx.Orbit),
  new Cue(304,Shot.Seal,5,0,Light.Blue,Fx.Glass),
  new Cue(308,Shot.Two,4,8,Light.Split,Fx.Dial),
  new Cue(312,Shot.Seal,8,0,Light.Red,Fx.Glass),
  new Cue(316,Shot.Mirror,5,7,Light.Night,Fx.Orbit),
  new Cue(320,Shot.Prayer,4,8,Light.Split,Fx.Orbit),
  new Cue(324,Shot.Two,6,7,Light.Paper,Fx.Coins),
  new Cue(328,Shot.Two,4,8,Light.Ink,Fx.Dial),
  new Cue(332,Shot.Cross,6,7,Light.Split,Fx.Fall),
  new Cue(336,Shot.Prayer,4,8,Light.Split,Fx.Fall),
  new Cue(340,Shot.Two,5,8,Light.Blue,Fx.Fall),
  new Cue(344,Shot.Two,4,7,Light.Red,Fx.Fall),
  new Cue(348,Shot.Near,6,0,Light.Paper,Fx.Orbit),
  new Cue(350,Shot.Near,7,0,Light.Ink,Fx.Orbit),
  new Cue(352,Shot.Two,4,8,Light.Night,Fx.Fall),
  new Cue(356,Shot.Cross,6,7,Light.Split,Fx.Fall),
  new Cue(360,Shot.Prayer,4,8,Light.Split,Fx.Fall),
  new Cue(364,Shot.Two,6,7,Light.Split,Fx.Coins),
  new Cue(368,Shot.Seal,8,0,Light.Night,Fx.Glass),
  new Cue(372,Shot.Two,4,8,Light.Ink,Fx.Moon),
  new Cue(378,Shot.Bow,6,7,Light.Night,Fx.Fall),
  new Cue(384,Shot.Single,4,0,Light.Ink,Fx.Quiet)
 };
 public static int ShotAt(long ms){
  int l=0,h=Score.Length;
  while(l+1<h){int m=(l+h)/2;if(Score[m].Ms<=ms)l=m;else h=m;}return l;
 }
 public static int CueCount{get{return Score.Length;}}
 public static int CueTime(int index){return Score[index].Ms;}
}
