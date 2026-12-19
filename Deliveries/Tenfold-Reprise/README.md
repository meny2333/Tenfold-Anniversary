# 十年一线 · Decade　｜　十周年重制版

[完整有声通关 · 1 分 44 秒](Decade.mp4)　[琴键下落 · 13 秒](Keystrokes.mp4)　[同拍新旧对照](Compare.jpg)　[十二帧分镜](Storyboard.jpg)

用 Unity `6000.3.23f1` 打开 [Tenfold.unity](../Assets/Levels/Tenfold/Tenfold.unity)，按 Play。点击或按空格起步，在白心标记处跟着乐音转向。第一弯在 **1.25 秒**，最后一弯在 **97.5 秒**。拾冠后可在复活界面按 `E` 回到检查点。

雪岸上的小印记在终点变成一座铜字「10」。十幕各藏一颗钻石，每颗点亮一段笔画。最后一弯，镜头从灯河转向广场，露出 **2016 ✦ 2026**。红线在第 100 秒停下，余下四秒留给烟花和最后一个和弦。

## 琴键落下来，红线才有路可走

[R11 的六帧动作与高度曲线](Keystrokes.jpg)　[18 组琴键逐组记录](KeyContacts.tsv)　[60 Hz 原始采样](keys.tsv)

钢琴段撤掉了原先的琴槌和固定琴身。左右两排共 18 组长键交替下落，黑键、白键、圆形音符标记和可走的键端一起运动。镜头在进段时向前多看 1.3 米，先让玩家看到下一组键落向暖黄色的低槽。

以右侧的 **R11** 为例，63.810 秒从高处开始下压，64.375 秒触底，轻微回弹 0.17 秒。红线在 64.851 秒踏上它，65.000 秒转向。图中高度为相对落平位置的偏移，0 米对应键面世界高度 −0.5 米。

在 **59.85105–69.83461 秒**，从玩家位置向下对琴键的 `MeshCollider` 做射线检测，连续 600 次命中，依次走过 R01 至 L18。每次命中的键都已落平。表中的 `-` 表示该次采样没有命中琴键，包含进段前和离段后的普通地面。

## 十幕里的路与镜头

《探索》的菌林已从当前场景、网格库和标注选集移除。保留第六幕的拨弦旋律，用黄砖广场接住它。第九幕则从霓虹街机直接转入留白的水墨画面。

| 整关时间 | 场景 | 地形与动作 |
|---|---|---|
| 0–10 秒 | 雪原 | 两岸错开的白色雪台围出蓝灰冰槽，树枝让出第一弯。 |
| 10–20 秒 | 秋园 | 叶形空地在枫树和长椅之间收窄，落叶横过路面。 |
| 20–30 秒 | 风暴与秘境 | 雨中断崖分段起落，闪电照亮急弯。约 26–31 秒，镜头穿过暗紫树冠、青蓝溪石和红叶。 |
| 30–40 秒 | 荷庭 | 红栏沿水面折入八角台，鱼群从下方游过。 |
| 40–50 秒 | 云堡 | 镜头压低，露出高拱白桥与细柱。拾冠后云层分开。 |
| 50–60 秒 | 绿野仙踪 | 黄砖路在蓝顶圆屋之间展开成广场，风车、橙树和花圃标出街角。 |
| 60–70 秒 | 钢琴 | 琴键在对应转向前一拍触底，红线从两排键端之间穿过。 |
| 70–80 秒 | 街机 | 路沿切出像素缺口，记分牌亮出 `0010`。第三冠打开霓虹门。 |
| 80–90 秒 | 中国龙 | 棱脊像折起的纸，池面泛出墨圈，龙从水中升起，沿右侧游过。 |
| 90–104 秒 | 灯河与广场 | 红栏木栈伸向圆形码头。视角转正后，烟花在铜字两侧展开。 |

[地形图](../Assets/Levels/Tenfold/Landscape.txt) 保存 49 片手绘轮廓及其固定三角面，包含岸边地形与琴键端部。可见地面与碰撞共用网格。编辑器读取整片轮廓，不按谱面生成道路，也没有按弯道逐块拼接路砖。[转向坐标](../Assets/Levels/Tenfold/Pearls.txt) 用于放置标记和回归测试。静态检查覆盖了沿中心线向两侧各 0.93 米的范围，未发现缺口。活动地面另在 Play 模式下验证。

## 画面与配乐参考

- [国区 App Store 版本历史](https://apps.apple.com/cn/app/id1177953618) 记载了复更后的《绿野仙踪》（2024 年 1 月）与《中国龙》（2024 年 5 月）。[Steam 官方预告](https://store.steampowered.com/app/4395300/Dancing_Line/) 约 24.5–28.5 秒可见黄砖小镇和水墨山脊，40–42.5 秒可见错位的黑白键与低槽。《秘境》过门参考 [Steam 的官方截图](https://store.steampowered.com/app/4698580/Dancing_Line__The_Mystery/)。本次查看的是官方预告片段和商店截图，未看这些新关的独立全程录像。
- [Haru r270 场景标注](../../haru/tools/scene_annotations/data/catalog.json) 的钢琴 `11/1–3` 记录了三组活动琴键。实机片段分别为 [前段键面](../../haru/tools/scene_annotations/media/7c92b047ea46410388b0efb9cc406ae2.mp4)、[琴内通道](../../haru/tools/scene_annotations/media/590f4e91547c48a49d50ee8812bc2a42.mp4) 和 [末段键面](../../haru/tools/scene_annotations/media/cc72df4cd5a142048b4bfa2d923824a0.mp4)。本关重新制作了模型、运动时间和镜头。
- [布景选集](../Assets/Levels/Tenfold/Fragments.txt) 记录了 140 个景物的位置、尺寸和来源。末列为 `slot/entry/fileID`，前两项从 0 起算。雪岸取 `45/1、45/2`，秋林取 `7/5`，风暴取 `6/1`，荷庭取 `58/4、58/40`，气球取 `30/5`，街机取 `28/9`，灯河取 `32/14、32/16`。日常 Play 无需打开 Haru。
- [关卡配乐](../Assets/Levels/Tenfold/Decade.ogg) 保留上一版全部音频，以《十年一信》《回潮》为主题，穿插《平安夜》和传统民歌《茉莉花》。96 BPM，140 个转向都有旋律或和声起音。用 [多轨 MIDI](../Tools/Tenfold/Decade.mid) 重新配器，未使用官方录音。本次只更新两处 MIDI 段名，其他事件不变。[编曲脚本](../Tools/Tenfold/remix.py) · [音色授权](../Tools/Tenfold/FluidR3-LICENSE.txt)

## 运行记录与工程入口

- [正常时钟通关](real.txt) 在已保存的场景中调用模板的 `StartGame` 和 `Turn`。结算 **100%、140 弯、10 钻、3 冠**，十段铜字全部点亮。101 次逐秒采样中，路线进度与音乐时钟的绝对差中位数为 5 毫秒，最大 21 毫秒。未做人工按键手感测试。
- [第三冠后故意漏拍](revive.txt) 在 79.818 秒触发失败，复活回到 77.8125 秒。模板扣除一冠并清空钻石，随后重收两钻，通关 100%。[复活后的广场](ReviveFinal.jpg) 只亮两段。
- [玩家相机录制](film.txt) 从存盘场景重开，以 60 Hz 固定步长运行，每两帧取一次 `Camera.Render`，取前 3,120 帧与关卡音轨合成。视频为 900×506、30 fps，带[十幕章节](chapters.ffmeta)，不含屏幕 UI。短片对应整关第 58–71 秒。[帧坐标](frames.tsv) 依次为文件名、路线秒数、玩家像素 x/y 和累计转向数。复看[红线筛查](visibility.txt)中的五帧，均处于[拾冠闪光](Crowns.jpg)期间。音画同步统计取自正常时钟通关。

本次主要改动在 [Tenfold 目录](../Assets/Levels/Tenfold/)。[场景构建](../Assets/Levels/Tenfold/Editor/TenfoldBuilder.cs) 保存 `Tenfold.unity` 和 `Decade.asset`。[布景](../Assets/Levels/Tenfold/Editor/Encore.cs)、[键体与桥栏](../Assets/Levels/Tenfold/Editor/Joinery.cs)、[新增场景](../Assets/Levels/Tenfold/Editor/Reprise.cs) 与 [地面和墨龙着色](../Assets/Levels/Tenfold/Paper.shader) 负责画面。[TenfoldStage.cs](../Assets/Levels/Tenfold/TenfoldStage.cs) 控制镜头、落键、拾取和尾声。[标注提取](../Tools/Tenfold/fragments.py) 与编曲工具位于 `Tools/Tenfold/`。[TenfoldReview.cs](../Assets/Levels/Tenfold/Editor/TenfoldReview.cs) 仅用于验收。

本机工作目录为 `/tmp/opencode/tenfold-keys-KBjQ`。从工程根目录串行执行 `bash /tmp/opencode/tenfold-keys-KBjQ/go`，本次参数依次为 `polish -rebuild`、`film -movie`、`revive -miss`、`real -realTime`，均退出 0。各次 `unity.log` 与 `route.txt` 在同名子目录。复测时用新的子目录名。两次 FFmpeg 合成均退出 0，日志为 `full.log` 和 `short.log`。旧场景和工具备份在 `before/`。
