using System;
using System.Windows.Forms;
partial class Pet {
 sealed class Piece {
  public readonly string Label;
  public Piece(string s){Label=s;}
 }
 readonly Piece[] pieces={
  new Piece("收拳交替踢"),
  new Piece("翻掌交叉步"),
  new Piece("提线垂腕"),
  new Piece("左右翻花"),
  new Piece("侧指托腮"),
  new Piece("指尖切拍"),
  new Piece("歪头收拳"),
  new Piece("点额换步"),
  new Piece("低扫前踢"),
  new Piece("绕腕交叉"),
  new Piece("侧蹲摆臂"),
  new Piece("侧指耸肩"),
  new Piece("抱臂反踢"),
  new Piece("遮脸窥视"),
  new Piece("半遮收势"),
  new Piece("单侧猫爪"),
  new Piece("踏步翻掌"),
  new Piece("托腮拨腕"),
  new Piece("翻腕收腰"),
  new Piece("敬礼眨眼"),
  new Piece("双向比指"),
  new Piece("展臂滑步"),
  new Piece("开臂收跳"),
  new Piece("蓄力轻跳"),
 };

 ToolStripMenuItem[] motionItems;
 void AddMotions(int insertAt){
  int n=pieces.Length,playlistSlot=11+n;
  var group=new ToolStripMenuItem("脑蚀 · 独立动作（24 组）");
  var jump=new ToolStripMenuItem("脑蚀 · MV 分段跳转（带音乐）");
  motionItems=new ToolStripMenuItem[n+1];
  motionItems[n]=new ToolStripMenuItem("二十四组连播 · 仅动作",null,delegate{Choose(playlistSlot);});
  group.DropDownItems.Add(motionItems[n]);
  group.DropDownItems.Add(new ToolStripSeparator());
  ToolStripMenuItem part=null;
  for(int i=0;i<n;i++){
   if(i%8==0){
    string range=String.Format("{0:00}–{1:00}　{2} · {3}",i+1,i+8,pieces[i].Label,pieces[i+7].Label);
    part=new ToolStripMenuItem(range);
    group.DropDownItems.Add(part);
   }
   int slot=i+11;
   string text=String.Format("{0:00}　{1}",i+1,pieces[i].Label);
   motionItems[i]=new ToolStripMenuItem(text,null,delegate{Choose(slot);});
   part.DropDownItems.Add(motionItems[i]);
  }
  int[] cue={0,3300,6867,10434,13967,17534,21100,24634,28200,31767,33967,34634,35767,38867,42434,45967,49534,53100,56634,60200,63767,64634,67300,70867,71767,74434,77967,81534,85100,88634,90634,91100,92434,95100,95967,99300,102434,102867,106434,107300,109967,113534,117100,120634};
  string[] title={"黄廊 · 抱臂交替踢与翻掌","水池 · 低扫提膝前踢","画廊 · 收拳换脚","货架 · 侧指后托腮","笑脸墙 · 抬肘垂腕交替点脚","车厢 · 摆髋前踢","便利店 · 抬肘垂腕","便利店 · 侧指交叉步","彩池 · 抱臂踢步","彩池 · 低摆换重心","书库 · 点额停拍","书库 · 胸前绕腕","斑马线 · 反踢翻掌","办公室 · 侧指托腮","鸟居 · 交替踢腿","电梯 · 低扫提膝","水族馆 · 翻腕交叉步","长廊 · 侧指点地","机房 · 收拳换脚","雨夜 · 摆髋伸腿","彩灯 · 双袖遮脸","书堆 · 抱臂再翻掌","暗廊 · 侧指托腮","售货机 · 单侧蹲起","洗衣房 · 起身换步","夜庭 · 摆髋前踢","肋骨廊 · 反向踢腿","肋骨廊 · 收腕托腮","花房 · 抱臂交替踢","花房 · 低摆换步","病房 · 靠脸抬手","病房 · 贴眼比指眨眼","书库 · 翻掌交叉","暗室 · 收手下沉","火环 · 侧指收袖","树冠 · 抱臂反踢","树冠 · 翻腕落步","倒城 · 摆髋低扫","圆窗 · 捧脸腾空","高楼 · 落地后翻掌","楼梯 · 侧指托腮","蓝廊 · 抱臂踢步","海面 · 末次前踢","片尾 · 放下双袖"};
  ToolStripMenuItem page=null;
  for(int i=0;i<cue.Length;i++){
   int ms=cue[i];
   if(i%9==0){
    int end=cue[Math.Min(i+8,cue.Length-1)];
    page=new ToolStripMenuItem(String.Format("{0:00}:{1:00} – {2:00}:{3:00}　{4}",ms/60000,(ms/1000)%60,end/60000,(end/1000)%60,title[i].Split('·')[0]));
    jump.DropDownItems.Add(page);
   }
   page.DropDownItems.Add(String.Format("{0:00}:{1:00}.{2}　{3}",ms/60000,(ms/1000)%60,(ms/100)%10,title[i]),null,delegate{if(useClassic.Checked)useClassic.PerformClick();WithMusic(ms);});
  }
  jump.DropDownItems.Add(new ToolStripSeparator());
  foreach(int slot in new int[]{4,10,20,23,30,38}){
   int ms=cue[slot];
   jump.DropDownItems.Add(String.Format("{0:00}:{1:00}.{2}　{3}",ms/60000,(ms/1000)%60,(ms/100)%10,title[slot]),null,delegate{if(useClassic.Checked)useClassic.PerformClick();WithMusic(ms);});
  }
  group.DropDownOpening+=delegate{
   for(int i=0;i<motionItems.Length;i++)motionItems[i].Checked=clip==i+11;
  };
  menu.Items.Insert(insertAt,group);menu.Items.Insert(insertAt+1,jump);
 }
 void TestModules(){
  int n=pieces.Length,playlistSlot=11+n;
  loop=false;repeat.Checked=false;
  int total=0;
  for(int j=0;j<=n;j++){
   int k=j+11;
   motionItems[j].PerformClick();
   if(clip!=k||paused||offsets[k].Length<100)throw new Exception("module "+j);
   if(j<n)total+=offsets[k].Length;
   else if(total!=n*107||offsets[k].Length!=2560)throw new Exception("playlist "+total+"/"+offsets[k].Length);
   DrawFrame(k,0);
   repeat.PerformClick();start=now-99000;Render();if(clip!=k||last!=0)throw new Exception("motion loop");
   repeat.PerformClick();start=now-99000;Render();if(clip!=0)throw new Exception("return to idle");
  }
  costume.PerformClick();
  if(clip!=playlistSlot||!uniform)throw new Exception("uniform playlist");
  start=now-99000;Render();if(clip!=playlistSlot||last!=0)throw new Exception("playlist transition");
  costume.PerformClick();
  Choose(15);last=25;BeginShow(false,32000);EndShow(true);
  BeginShow(false,32000);
  int at=last;
  long stamp=start;
  useClassic.PerformClick();
  if(offsets[10]!=classic||last!=at||start!=stamp)throw new Exception("classic");
  DrawFrame(10,2140);DrawFrame(10,3600);
  useClassic.PerformClick();
  if(offsets[10]!=expanded||last!=at||start!=stamp)throw new Exception("expansion");
  EndShow(true);
  if(clip!=15)throw new Exception("resume motion");
  Choose(0);
 }
}
