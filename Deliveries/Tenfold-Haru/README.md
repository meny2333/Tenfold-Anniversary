# 十年一线 · Haru 原装道路、三周年过渡、雾气白屏与祥瑞中国龙修订

[完整有声通关 · 3 分 04 秒](Decade.mp4)　[Faded 8Bit 导线与城芯 · 18 秒](Faded8Bit.mp4)　[祥瑞中国龙云海 · 15 秒](ChineseDragon.mp4)　[春节牌楼舞狮与孔明灯 · 16 秒](SpringFestival.mp4)　[全关十六景分镜](Storyboard.jpg)　[六大亮点特写](Highlights.jpg)　[音乐](../Assets/Levels/Tenfold/Decade.ogg)

用 Unity 6000.3.23f1 打开已保存场景 [Tenfold.unity](../Assets/Levels/Tenfold/Tenfold.unity)，点击 Play 后按空格或鼠标左键起步。保留既有 96 BPM 编曲、184 秒总长、268 个转弯、三处真实跳跃、10 钻 3 冠与全部 63 片手绘整块道路轮廓基础（`63 plates / 268 turns, margin >=0.93m`）。

## 1. 套用 Haru 十二个对应关卡的真实道路设计与原装资产

保留 [Letter.map](../Tools/Tenfold/Letter.map) 手绘道路轮廓基础，共绑定 **58 项 Haru 原装网格与调色板贴图资产**（见 [Haru 资产映射表](Models.tsv)），并在 [Inlay.cs](../Assets/Levels/Tenfold/Editor/Inlay.cs)、[Relief.cs](../Assets/Levels/Tenfold/Editor/Relief.cs)、[Joinery.cs](../Assets/Levels/Tenfold/Editor/Joinery.cs)、[Enamel.cginc](../Assets/Levels/Tenfold/Enamel.cginc) 中逐章还原 Haru 真实道路形态、立柱高度与材质：

- **寒冬（`Level0b` / `Haru45`）**：复刻原关纯白雪顶配粉蓝高耸冰崖承柱（深 16m）、雪檐倒角、两侧 `default_17_4` 台阶雪块，以及 24 座复刻 `LocalPosAnimator`（`Ease.OutBack=27`，`0.3908333s`）的 `Cube1x2_5x1_1` 升起雪块（[寒冬升块表](WinterLift.tsv)）。
- **秋天（`LevelAutumnB` / `Haru07`）**：复刻暖金赭石路面、苔绿褐木连续路缘、深棕高桥墩与 `default_56_0` 路侧岩块。
- **风暴（`LevelStorm` / `Haru06`）**：湿润青灰石板路面、深靛高耸海崖 `Filars` 承柱、`SidePath` 挡墙高光与雨滴涟漪闪电反射。
- **中国园林（`LevelChinaB` / `Haru58`）**：浅玉石桥面直接承托在 Haru 原装朱红拱桥跨 `Brighe_span_2.asset` 之上，两侧安装原装雕花木栏 `Shape_0.asset`。
- **天空之梦（`LevelHeaven` / `Haru30`）**：暖象牙鎏金神殿长桥、高耸云柱、Haru 原装 `balloon_2.asset` 浮空气球路标与 `Line001_1.asset` 天际彩虹拱。
- **三周年钢琴（`LevelThirdAnniversary` / `Haru57`）**：原装 `Pinao_whitekey`、`Pinao_blackkey`、`Piano_Hammer`、`default_15` 琴键击弦组（600 次接触偏差 `0.0000m`，见 [KeyContacts.tsv](KeyContacts.tsv)），并加入三周年标志性的 `FUDONG` 侧翼浮键与共鸣金梁。
- **Faded 8Bit（`LevelFaded8bit` / `Haru16`）**：前半暗黑电路板镶嵌 `wire.mat` 亮金多股金属丝与 `ChipBigOptimized`（`default_20_3`），下方与侧翼直接架设原装 `01Road01`（`default_26_4`）与 `01Road02`（`default_33_1`）金色线束路；后半采用原关深蓝赛博楼顶路配 `CarpetLine` 青色霓虹边线与 `Building2`–`Building7` 升起楼群。
- **终章与时间齿轮（`LevelTheEnd` `Haru39` / `LevelBeginning` `Haru12`）**：70–80s 架设 `LevelTheEnd` 原装钢桁架 `body01_0`、木桥板 `wood02_0`、`Gear01`/`Gear02` 工业齿轮与 `Platonic_0`（配原版 `TheEnd_color_0.png` 贴图）；80–90s 采用 `LevelBeginning` 冰晶时计路面配 `Clock_0`、`pGear2` 立体钟盘齿轮（`Clock_D_0.png`）。
- **旅程五章（`LevelTheJournay` / `Haru33`）**：冰川段配 `floor_2` 浮冰块，扬帆段配木栈桥，沙谷与熔岩段架设原装 `Cube.080`（`shiqiao` 石拱高架桥），白花高桥段架设原装 `3.asset` / `4.asset`（`daqiao` 白色大桥跨与 `boat.png` 贴图）。
- **青石巷村落（`LevelAlley` / `Haru24`）**：暖色石砖村道配草肩石缘、原装木篱笆 `FieldFence01`、路边蓝花 `BlueFlower` 及旋转的原装风车 `Windmill_01` + `Windmill_Blades_01`（`Slavic_D_15.png`）。
- **中国龙长城云岭（`LevelChinaB` GreatWall / `Haru58`）**：花岗岩条石路面配原装长城垛口 `Abstract_Castle_Block_1_Unit_Beige_Wall_Parapet_Right_01_0`。
- **武士秘境（`LevelSamurai` / `Haru29`）**：桧木朱漆桥面，两侧耸立原装鸟居门廊 `SM_Env_Archway_01`、石灯笼 `SM_Prop_Stone_Lantern_02` 与石阶台基 `SM_Bld_Platform_Stairs_01_0`。
- **春节团圆收信（`LevelSpringFestival` / `Haru32`）**：朱金团花呼吸灯面配原装河灯 `hedeng`、入口两侧迎宾牌楼 `wall_3_01`（`wa.png`）、宫灯 `lantern-long` 以及终点广场两侧喜庆迎宾的原装舞狮 `wushi.asset`（`SF_color_0.png`）。

## 2. 三周年式章节过渡、动态雾气与白屏转场

- **统一距离雾 + 山谷云海高度雾**：[Paper.shader](../Assets/Levels/Tenfold/Paper.shader) 与 [Lacquer.shader](../Assets/Levels/Tenfold/Lacquer.shader) 共享 `_TenfoldFog`，让深谷桥墩、楼群底座与章节底板自然消融于云雾中，彻底消除章节地台硬接缝；参照 `LevelThirdAnniversary` 的 `FogTimeAnimator`，跨章时雾距收拢柔化远景、进入开阔主景时推远展开。
- **三周年式门廊与分云过渡（[Transitions.cs](../Assets/Levels/Tenfold/Editor/Transitions.cs)）**：18 处跨章节点两侧布置 `Haru57/enter_pillar` 与 `Sky_cube`（`color_3th.png`）按 `Ease.OutBack` 提前升起旋正，并在 8 处云境交界加入复刻三周年 `cloud_open` 的左右分云帷幕，配合更多整片路面的平滑升降衔接。
- **音乐节拍白屏转场（[Whiteout.shader](../Assets/Levels/Tenfold/Whiteout.shader) / [Letters.cs](../Assets/Levels/Tenfold/Letters.cs)）**：在皇冠开启、三次起跳破界与大章切换共 11 个强拍节点（20.6s、24.4s、40.0s、47.7s、64.1s、70.5s、91.1s 时空门最高峰 `0.94`、120.0s、140.3s、150.0s、170.0s）加入干脆起光、柔和消散的白屏转场与薄雾暗角。

## 3. 正面祥瑞中国龙、动态镜头设计与新特效

- **祥瑞金红白玉中国龙（150–160s，[Reprise.cs](../Assets/Levels/Tenfold/Editor/Reprise.cs)）**：彻底移除原先黑灰邪龙造型，改为千里江山青绿暖金云海中的**金鳞红鬃白玉腹祥瑞神龙**：鹿角分枝、长须飘逸、温润翠玉明眸，正前方追逐旋转金光**龙珠**与祥云金红丝带；两侧云峰同时伫立 Haru `58` 原装玉白鎏金朱红龙雕（`Box138.asset` 与 `Dragon_body.asset`）。
- **镜头编排升级（[TenfoldStage.cs](../Assets/Levels/Tenfold/TenfoldStage.cs)）**：重排 56 组俯仰/偏航/臂长关键帧，加入随段落呼吸的动态 FOV（`36°–46.5°`）、跳跃与腾龙段横滚倾角（`roll`）及侧向景别偏移，低机位仰拍穿越 90 秒旋转时空门（`Haru12/ClockRing_0`）与伴飞祥瑞神龙。
- **新增惊喜特效**：10 处随音乐与落点炸开的 3D 双层冲击波光环（`Shockwave`）、四段螺旋流光丝带（天际极光、赛博金青激光、神龙祥云金红绸带、春节金红彩带），以及 150–184 秒漫天缓升的数百盏暖金**孔明灯**（[Sparks.shader](../Assets/Levels/Tenfold/Sparks.shader) `Style 5`）。

## 4. Unity 实机验收与日志

独立验证日志位于 `/tmp/opencode/tenfold-haru-20261217/`（`bake`、`bake2`、`saved`、`edge`、`revive`、`movie` 退出码全部为 **`0`**）：
- **已保存场景全程通关（[route.txt](route.txt)）**：`UI=100%`、`turns=268`、`gems=10`、`crowns=3`、`Deck samples=10801 gaps=0`、`errors=0`；三次真实跳跃余量 `0.458s / 0.349s / 0.632s`。
- **可见性与白屏核验（[visibility.txt](visibility.txt)）**：5,522 帧（900×506 @ 30fps），玩家屏幕范围 `x ∈ [334, 587], y ∈ [273, 370]`，中位红线像素 `604`；仅在 11 处设计白屏转场瞬间短暂全白，其余全程无任何模型遮挡红线。
- **碰撞与复活**：首弯漏转撞击 `Snow ledge`（[Impact.jpg](Impact.jpg) · [impact.txt](impact.txt)）及第三冠漏拍复活通关（[revive.txt](revive.txt)）均验证通过。
