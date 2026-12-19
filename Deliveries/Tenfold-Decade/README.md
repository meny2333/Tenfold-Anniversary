# 十年一线 · Decade

[有声通关预览（1:44）](Decade.mp4) · [十二帧分镜](Storyboard.jpg) · [前后对照（左为《安可》，右为《十年一线》）](Compare.jpg) · [配乐试听](Decade.mp3)

在 Unity `6000.3.23f1` 打开 [`Assets/Levels/Tenfold/Tenfold.unity`](../Assets/Levels/Tenfold/Tenfold.unity)，按 Play。点击或按空格起步，看到路面上的白色方标时，跟着乐音再次点击或按空格转向。第一弯在 **1.25 秒**，最后一弯在 **97.5 秒**。三顶皇冠提供复活点，在复活页可按 `E`。

## 十段回顾，走向同一个终点

从雪地出发，穿过秋林、雨峡、荷庭、云堡、深林、琴身、街机与星轨，最终沿春节灯河上岸。每段有一颗宝石，对应终点广场上铜字 **10** 的一段。集齐十颗就能点亮整个数字，下方刻着 **2016 ✦ 2026**。跑动在第 100 秒结束，最后两朵烟火在四秒余音中绽放。纪年据 [Apple 中国区条目](https://itunes.apple.com/lookup?id=1177953618&country=cn) 的 2016-12-12 上架记录。

从 [Haru r270 场景标注](../../haru/tools/scene_annotations/data/catalog.json) 中按组取出景物的相对位置和尺寸，对照参考画面调整间距，给弯道和镜头留出空间。[`Fragments.txt`](../Assets/Levels/Tenfold/Fragments.txt) 保存 227 条来源，末列为 `slot/entry/localFileID`，前两项从 0 起算。下表按乐段划分时间，下一段的景物会提前进入视野。

| 秒 | Haru 标注 | 取用及改动 |
|---|---|---|
| 0–10 | The Winter，45/1、45/2 | 错列雪块、裸树与雪台边缘。把近处雪块向外退，留出起步与第一弯。 |
| 10–20 | The Autumn，7/5 | 低模秋林夹着长椅与开口，落叶横过园道。将遮挡红线的树冠移离弯顶。 |
| 20–30 | The Storm，6/1 | 平台和侧路沿崖壁下坠，前方的岩台从雨中升起，镜头在连续急弯处抬高。 |
| 30–40 | The Chinese Garden，58/4、58/40 | 青顶红柱园亭、荷叶与尖瓣花围合水庭，长折桥在亭台间穿行，锦鲤绕过外侧水面。 |
| 40–50 | 天空之梦，30/5 | 镜头放平，先露出红气球和云堡。拾冠后云层向两侧分开，露出林口。 |
| 50–60 | The Exploration，31/4 | 红菌与青蓝菌分在深林两侧，萤火点出靠近路缘的空地。 |
| 60–70 | The Piano，11/4 | 保留琴内两列琴槌的错位关系，琴身承载整段路线，琴槌按拍交替抬起。 |
| 70–80 | The Video Game，28/9 | 沿用三枚像素硬币的相对位置，用 `0010` 记分牌预告终点。拾冠后霓虹门抬起。 |
| 80–90 | LevelSpace，62/40 | 保留蓝柱的远近层次，把内侧柱顶压到路下，让琥珀色折线与行星环分出前后。 |
| 90–104 | The Spring Festival，32/14、32/16 | 窗屋、挂灯、河灯与跨水折线。将浮灯移入两岸水道，最后一弯后把镜头转向新作的十周年广场。 |

十幕按乐句和景物的衔接排序，避开《三周年》的年份展台和《回忆》的「云层 → 池水 → 琴键 → 暗林 → 齿轮」顺序。模型为本关重新制作，未导入 APK 网格。

## 道路与音乐

- **地形决定道路。** [`Landscape.txt`](../Assets/Levels/Tenfold/Landscape.txt) 记录 38 片手绘轮廓和三角面，同时用作可见地形和行走碰撞。雪岸、风暴裂台、琴身与栈桥都用整片承载，17 片带起落时机，侧台物件随母面运动。[`Pearls.txt`](../Assets/Levels/Tenfold/Pearls.txt) 只提供转向标记与复测坐标，不生成路面。沿用已通关的 140 个转向拍点。
- **同一首曲子在十个场景里换声音。** 《十年一信》《回潮》的主题重新配器，以公版《平安夜》在雪段开篇、传统《茉莉花》在园林接句。风暴用钢琴、大提琴与鼓，琴身段让钢琴独奏领拍，街机改用方波，星轨加铜管，终场重现开头旋律。全曲用 MIDI 重新编配，未采样各关卡原版录音。
- 96 BPM，十组四小节加尾声。140 个转向的 MIDI 时刻都有非打击乐落音。关卡音轨为 [`Decade.ogg`](../Assets/Levels/Tenfold/Decade.ogg)，104 秒，实测 −16.0 LUFS、真峰 −1.6 dBFS。[多轨 MIDI](../Tools/Tenfold/Decade.mid) · [编曲脚本](../Tools/Tenfold/remix.py) · [FluidR3 GM 授权](../Tools/Tenfold/FluidR3-LICENSE.txt)。

## 验收与维护

- [正常时钟受控通关](realtime.txt)使用已保存的场景，在 Play 模式调用模板的 `StartGame` 和 `Turn`。140 次转向、10 颗宝石、3 顶皇冠，结算 UI 100%，运行时记录 0 错误。101 个逐秒采样中，路线进度与音轨时钟绝对差的中位数为 5 ms，最大值为 21 ms。未做人工按键手感测试。
- [漏拍复活测试](revive.txt)在第三冠后故意漏掉一次转向，通过模板复活回到 **77.8125 秒**，接着跑到 100%。复活消耗一顶皇冠并清空宝石。此后捡到两颗，[终点画面](ReviveFinal.jpg)中的铜字只亮对应两段。
- [相机录制](film.txt)从存盘场景重开，以 60 Hz 固定步长运行，每两帧取实际玩家相机的一帧，再配入关卡曲。MP4 为 900×506、30 fps、104 秒，含十段索引，不含屏幕 UI。[采样坐标](frames.tsv)逐帧记录文件名、路线秒数、玩家像素 x/y 和累计转向数。复看[红线筛查](visibility.txt)标出的 16 帧后，确认红色像素减少是拾冠闪光所致。同步统计取自正常时钟通关记录。

实现集中在 `Assets/Levels/Tenfold/`，模板脚本和场景列表保持原样。`Editor/TenfoldBuilder.cs` 导入承载面并保存 `Tenfold.unity`、`Tenfold.asset`、`Decade.asset`。`Editor/Encore.cs` 重建布景，`TenfoldStage.cs` 带动地形、镜头、拾取反馈和尾声。`Editor/TenfoldReview.cs` 仅供回归验证。日常 Play 不依赖 Haru。若需重导标注，请确认相邻 `../haru` 使用 r270 数据，再从项目根运行 `python Tools/Tenfold/fragments.py`。

从项目根执行 `bash /tmp/opencode/decade-Ie2v/go <新日志目录名> [参数]` 可复测，脚本启动前查 `pgrep -x UnityDLMTP`。`fix -rebuild`、`film -movie`、`revive -miss`、`realtime -realTime` 和 FFmpeg 合成均退出 0，Unity 原日志在 `/tmp/opencode/decade-Ie2v/{fix,film,revive,realtime}/unity.log`。中间两次重启曾因另一关卡正在修改的 `DFStageA*.cs` 编译错误退出 1。本次没有改动该关卡。最终录制和测试均重新打开了保存的同一版本。前身关卡备份在 `/tmp/opencode/decade-Ie2v/before`，旧版预览未覆盖。
