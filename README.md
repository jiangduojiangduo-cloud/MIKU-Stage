<div align="center">

<sub>✦　デスクトップライブ　 ·　DESKTOP LIVE　✦</sub>

# MIKU STAGE

**把一首歌的时间，留给桌面上的初音。**

一只会听歌换装的 Windows 桌宠，和一座可以拖进桌面的互动舞台。

![Version](https://img.shields.io/badge/STAGE-4.9.20-39C5BB?style=flat-square&labelColor=203143)
![Windows](https://img.shields.io/badge/WINDOWS-x64-86C6FF?style=flat-square&labelColor=203143)
![C Sharp](https://img.shields.io/badge/C%23-WinForms-C6ADFF?style=flat-square&labelColor=203143)
[![MIT License](https://img.shields.io/github/license/jiangduojiangduo-cloud/MIKU-Stage?style=flat-square&label=LICENSE&labelColor=203143&color=FFA3C4)](LICENSE)

### [↓ 下载 Windows x64 单文件版](https://github.com/jiangduojiangduo-cloud/MIKU-Stage/releases/download/v4.9.20/MIKU-Stage-4.9.20-win-x64.exe)

[发布说明和文件校验](https://github.com/jiangduojiangduo-cloud/MIKU-Stage/releases/tag/v4.9.20)　 ·　 [MIT 许可证](#许可证)

[安装与启动](#安装与启动)　 ·　 [演出曲目](#演出曲目)　 ·　 [桌面互动](#桌面互动)　 ·　 [源码自检](#源码自检)　 ·　 [开发导航](#开发导航)

</div>

> [!TIP]
> **想直接使用桌宠？** 下载上方 EXE 即可。角色、舞台和换装动画已经打包。手动预览为静音，想听歌时请打开自己的音乐播放器。公开版不内置原曲、录制音效、歌词或《视监》的录屏小窗。

## 安装与启动

| 你手里的文件 | 下一步 |
|:--|:--|
| [`MIKU-Stage-4.9.20-win-x64.exe`](https://github.com/jiangduojiangduo-cloud/MIKU-Stage/releases/download/v4.9.20/MIKU-Stage-4.9.20-win-x64.exe) | [直接运行桌宠](#直接运行桌宠)，无需安装开发工具。 |
| GitHub 源码 ZIP 或克隆的仓库 | [运行源码自检](#源码自检)。仅凭公开文件无法生成完整桌宠。 |
| 源码和兼容资源 | [从源码构建桌宠](#从源码构建桌宠)。 |

### 直接运行桌宠

适用于 **Windows 10 / 11 x64**。单文件程序需要系统具备 .NET Framework 4.x 运行环境。

1. **下载程序**　将 `MIKU-Stage-4.9.20-win-x64.exe` 保存到固定文件夹，例如 `文档\MIKU-Stage`。如需校验，在下载目录运行 `Get-FileHash .\MIKU-Stage-4.9.20-win-x64.exe -Algorithm SHA256`，与发布页的 SHA-256 比对。
2. **启动**　双击 EXE。桌面出现初音，任务栏通知区域出现 MIKU 图标，即可使用。想从桌面启动，可以为 EXE 创建快捷方式。
3. **验证换装**　右键初音或托盘图标，选择 **音乐变装 · Miku / 恭喜发财 → Miku · 亮青色歌姬**。看到换装后，选择 **恢复原造型**。这一步无需打开播放器。
4. **开启联动**　确认 **自动识别歌曲 · 演出与变装** 和变装子菜单里的 **跟随音乐自动变装** 已勾选，再用网易云音乐播放 Anamanaguchi 的《Miku》。[查看联动说明](#网易云音乐联动)

**只看到托盘图标？** 右键它，选择 **移回主屏幕**。如果图标被折叠，先点任务栏通知区域的上箭头。

**更新或移除**　右键选择 **退出 MIKU**，再替换或删除 EXE 和自己创建的快捷方式。如果开启了图标编舞，可先点击 **立即还原桌面图标位置**。

## 演出曲目

| # | 曲目 | 舞台上的变化 |
|:--:|:--|:--|
| 01 | **Miku** · Anamanaguchi | 一道青色光带扫过，换上亮青造型，随后跟着节拍律动。 |
| 02 | **恭喜发财** · J-Dillon | 切换到冰封唐装，可开启除夕倒计时。 |
| 03 | **脑蚀** · ブレインロット | 在经典 3.1 编排与扩展舞段之间切换，快速动作带有残影。 |
| 04 | **视监** · モニタリング | 从夜景切到监视器墙。拖动初音，大眼睛反向移动并盯着她，小眼睛追随鼠标。 |
| 05 | **T氏の話を信じるな** | 初音与重音轮流登场。2 分 43 秒，15 个章节，102 个镜头提示点。 |
| 06 | **雑踏、僕らの街** | 切入雨夜短场景，支持独立预览。 |

<details>
<summary><strong>幕后 · 《视监》如何防止主歌误切到爱心眼？</strong></summary>

相似乐句可能同时匹配歌曲的好几个位置。播放器给出的连续有效进度优先，只有缺少进度时，程序才通过连续音频指纹来定位。前景与背景还共享同一组爱心眼时间窗。

| 演出时间 | 场景 |
|:--|:--|
| 01:29.20 | 夜景与普通眼 |
| 01:37.30 | 跪坐托腮 |
| 01:39.49 至 01:53.86 | 第一段爱心眼 |
| 02:26.47 至 02:39.27 | 红色爱心眼 |
| 02:48.32 至 02:49.20 | 尾声短切 |

可从 [场景判定](src/Monitoring/Reference.cs) 和 [时间边界测试](src/Tests/SourceCheck.cs) 查看实现。手动选择的独立爱心眼模式不受整曲时间窗限制。

</details>

## 桌面互动

完整资源版默认使用悬浮小舞台。右键打开 **演出显示模式**，还可以切换到仅角色、全屏影院或桌面壁纸层。

| 操作 | 效果 |
|:--|:--|
| 鼠标拖动 | 移动角色，或在《视监》里调整初音与猫眼的位置。 |
| <kbd>T</kbd> → 输入指令 → <kbd>Enter</kbd> | 桌宠获得焦点后，试试 `音乐变装`、`T氏`、`雨夜`、`婚纱` 或 `恢复图标`。 |
| <kbd>Esc</kbd> | 取消输入，或退出当前演出。 |
| 右键 → 自动识别歌曲 | 开关播放器联动。单独的变装和双人演出开关位于各自子菜单。 |

### 网易云音乐联动

正常播放音乐即可。右键菜单会显示识别状态。网易云缩到托盘后，窗口可能仍保留上一首歌名，所以桌宠还会检查网易云进程自己的音频输出。

- **刚切歌**　连续两次检测到网易云出声后，程序才采用后台窗口的曲名。播放器暂停时，其他应用的声音不能单独激活这个标题。
- **从中途播放**　如果播放器没有提供时间轴，《T氏》会先从开场演出，再尝试用已知片段校准。只有局部指纹的曲目无法保证从任意位置精确同步。
- **没有触发**　检查自动识别与对应演出的开关。多个播放器同时播放、歌手信息有冲突或标题带有未支持的混音后缀时，程序可能会暂缓联动。

## 源码自检

在 **Windows x64** 上准备 Windows PowerShell、.NET Framework 4.x 的 64 位 C# 编译器，以及带有 `Windows.winmd` 的 Windows SDK。项目在 SDK `10.0.26100.0` 上验证过。下面两种源码获取方式任选一种。

**使用 ZIP**　[下载源码 ZIP](https://github.com/jiangduojiangduo-cloud/MIKU-Stage/archive/refs/heads/main.zip)，解压后在包含 `build.ps1` 的文件夹中打开 PowerShell，执行 `.\build.ps1`。

**使用 Git**　在 PowerShell 中依次执行以下命令。

```powershell
git clone https://github.com/jiangduojiangduo-cloud/MIKU-Stage.git
Set-Location MIKU-Stage
.\build.ps1
```

默认命令会编译全部 C# 源码，运行三个离线检查。无需启动网易云、播放音乐或提供私有资源。

```text
PASS  CloudMusic state transitions
PASS  Monitoring scene boundaries
PASS  Duet timeline: 102 cues / 15 chapters
```

## 从源码构建桌宠

先按[源码自检](#源码自检)准备开发环境。在源码文件夹旁新建 `MIKU-Assets` 文件夹，将有权使用的兼容资源直接放在里面。播放器联动版需要表中除声音以外的 14 个文件。本地声音版需要全部 17 个文件。资源包未随源码发布，文件格式和内部索引都要与读取器匹配。

| 类型 | 文件 |
|:--|:--|
| 应用与动效 | `miku.ico` · `anim_hd_q.bin` · `timing.bin` · `dance.bin` |
| 角色与舞台 | `mon.bin` · `focus.bin` · `costumes.bin` · `duo.bin` |
| 声音 | `song.pcm` · `mon_true.pcm` · `sfx_v49.bin` |
| 音频指纹 | `track.fp` · `mon_true.fp` · `teal.fp` · `ice.fp` · `duet.fp` · `rain.fp` |

在 `build.ps1` 所在目录执行第一行，等构建和测试成功后，再执行第二行启动播放器联动版。

```powershell
.\build.ps1 -AssetRoot '..\MIKU-Assets' -PlayerOnly -Test
.\out\MIKU-Stage-4.9.20-win-x64.exe
```

如已备齐本地声音资源，省略 `-PlayerOnly` 可构建 `out\MIKU-Stage-4.9.20.exe`。

| 遇到的情况 | 处理方法 |
|:--|:--|
| `out` 里只有 `SourceCheck.exe` | 这是离线测试程序。准备好资源后，使用带 `-AssetRoot` 的命令构建桌宠。 |
| 提示 `Missing local resources` | 对照错误列出的文件名，检查资源是否齐全、是否多套了一层文件夹。 |
| 找不到 `Windows.winmd` | 检查 Windows SDK 安装位置。若使用自定义目录，可通过 `-WindowsMetadata` 指定该文件的完整路径。 |
| 构建完成但自检失败 | 查看 `out\test.log` 和 `out\test-errors.log`。`-Test` 中部分检查依赖 4.9.20 原始资源尺寸，使用自定义资源时需相应调整。 |

## 开发导航

| 想改什么 | 从这里开始 |
|:--|:--|
| 歌名匹配、网易云窗口与音频指纹 | [Recognition.cs](src/Audio/Recognition.cs) · [Cloud.cs](src/Audio/Cloud.cs) · [Song.cs](src/Audio/Song.cs) |
| 自动触发、切歌与恢复桌宠 | [Stage.cs](src/App/Stage.cs) · [Pet.cs](src/App/Pet.cs) |
| 《视监》的视线、拖动与布景 | [Gaze.cs](src/Monitoring/Gaze.cs) · [Drag.cs](src/Monitoring/Drag.cs) · [Scenery.cs](src/Monitoring/Scenery.cs) |
| 《T氏》的镜头与播放器同步 | [Score.cs](src/Duet/Score.cs) · [Direction.cs](src/Duet/Direction.cs) · [Playback.cs](src/Duet/Playback.cs) |
| 《脑蚀》的发梢、轮廓与残影 | [HairLayer.cs](src/BrainRot/HairLayer.cs) · [Clear.cs](src/BrainRot/Clear.cs) · [Echo.cs](src/BrainRot/Echo.cs) |
| 变装与桌面集成 | [Dress.cs](src/Costumes/Dress.cs) · [Desktop](src/Desktop) |
| 测试与资源清单 | [Tests](src/Tests) · [build.ps1](build.ps1) |

### 本地数据与桌面权限

自动识别在本机处理系统播放输出、媒体会话和播放器窗口标题。它使用 WASAPI 回环采集，不使用麦克风。《视监》的隧道转场会临时截取舞台区域画面，在内存中绘制后释放。桌面图标编舞默认关闭，启用后会临时移动真实图标，可通过菜单恢复。

## 许可证

本项目的代码和文档采用 [MIT License](LICENSE)。发行版内也可通过右键菜单 **关于 MIKU Stage · MIT 许可** 查看许可全文。

本项目为非官方同人作品。MIT 许可不涵盖第三方角色、商标、美术、音乐或其他第三方素材。

---

<div align="center">

<sub>MIKU STAGE　 /　 非官方同人项目　 ·　 角色、音乐及原作素材的相关权利归各自权利人所有。</sub>

</div>
