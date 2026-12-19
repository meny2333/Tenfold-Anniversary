# 十年一线 · 独立浮水花灯、水墨画中国龙、后处理与实时阴影修订版

[完整有声通关 · 3 分 04 秒](Decade.mp4)　[水墨画中国龙 · 14 秒](ChineseDragon.mp4)　[春节独立花灯水面路 · 16 秒](SpringFestival.mp4)　[Faded 8Bit 导线与城芯 · 16 秒](Faded8Bit.mp4)　[全关十六景分镜](Storyboard.jpg)　[六大亮点特写](Highlights.jpg)　[水墨龙四联图](ChineseDragon_Ink.jpg)　[春节独立花灯四联图](SpringFestival_Lanterns.jpg)

用 Unity 6000.3.23f1 打开已保存场景 [Tenfold.unity](../Assets/Levels/Tenfold/Tenfold.unity)，点击 Play 后按空格或鼠标左键起步。完整保留既有 96 BPM 编曲（[Decade.ogg](../Assets/Levels/Tenfold/Decade.ogg)，184 秒）、268 个转弯、三处真实跳跃、10 钻 3 冠、三周年钢琴 600 次零误差触键、寒冬升块、Haru 十二关原装道路资产与三周年式章节过渡。

## 1. 春节水面「一个个独立的花灯」道路（保留完整碰撞体积）

- **碰撞与显示解耦（[TenfoldBuilder.cs](../Assets/Levels/Tenfold/Editor/TenfoldBuilder.cs) / [Inlay.cs](../Assets/Levels/Tenfold/Editor/Inlay.cs)）**：`Wharf` 与 `Home` 保留原手绘轮廓生成的整块 `MeshCollider` 及 `Home` 升起动画（`10,801` 次底盘射线检测 **`0` 缺口**），同时关闭连续平板 `MeshRenderer` 并移除连续裙边与封框。
- **一盏盏独立浮水河灯（`Haru32/hedeng`）**：参照 Haru `LevelSpringFestival` 第八段河灯踏石设计，沿手绘轮廓内的 3m 节拍格逐盏布置独立的双层莲瓣河灯（直径约 `2.04m`，相邻花灯之间留出近 `1m` 的深蓝夜河水面与金色水波纹环），并在河道两侧点缀漂浮伴灯、终点 `(870, 858)` 布置独立主花灯与外圈伴灯群，两侧舞狮 `wushi` 也各自独立安放于朱金浮鼓之上。
- **踏灯点亮（[Enamel.cginc](../Assets/Levels/Tenfold/Enamel.cginc) `riverLamp`）**：复刻原关 `hedeng` → `hedeng_liang` 的踩踏点亮反馈，玩家踏上每盏独立花灯时灯芯由暖橘渐亮为鎏金暖白并触发柔和 HDR 辉光。

## 2. 《跳舞的线 · 龙（The Loong）》水墨画风格中国龙

- **Wiki 原型考据与宣纸水墨山水（[Reprise.cs](../Assets/Levels/Tenfold/Editor/Reprise.cs) / [Enamel.cginc](../Assets/Levels/Tenfold/Enamel.cginc)）**：依据《跳舞的线》Wiki 中官方关卡《龙（The Loong，v3.1.0）》的黑白灰中国水墨山水画设定及传统水墨画龙技法（陈容「泼墨成云、焦墨点睛、干湿浓淡飞白」），将 150–160s 整体重构为温润宣纸留白天空（`#F4F1E8`）、远山淡墨—中景水墨—近峰焦墨留白群峰、山腰泼墨云带、江南水墨乌篷扁舟、水墨残荷与水墨涟漪、左上角传统朱砂方印，以及毛笔中锋浓淡飞白质感的长城画卷路面。
- **写意水墨神龙造型**：彻底移除旧版尖刺与夸张张口雕塑，采用 72 段平滑书法曲线与「焦、浓、重、淡、清」五色墨阶塑造横空腾云回首的 **3/4 侧面水墨中国龙**：天庭饱满、如意翘鼻、微合祥瑞龙颔、焦墨点睛（温润白玉眼白配沉静墨瞳）、双歧水墨鹿角、六米迎风飘逸长须、柔顺背鬃墨带、祥云肘毛龙爪与七股毛笔飞白扫尾，正对前方明月宝珠，并在 `Enamel.cginc`（`kind == 19`）叠加毫颖飞白与墨迹晕染纹理。

## 3. Post-Processing 后处理与 Player / 场景实时软阴影

- **Post-Processing Stack v2（[TenfoldPost.asset](../Assets/Levels/Tenfold/TenfoldPost.asset) / [TenfoldBuilder.cs](../Assets/Levels/Tenfold/Editor/TenfoldBuilder.cs)）**：保留并配置主摄像机 `PostProcessLayer`（HDR + FXAA + 防 NaN 扩散）与独立全局 `PostProcessVolume`，启用校准后的 **HDR Bloom**（`intensity=2.4, threshold=1.15, softKnee=0.20`，仅让花灯芯、Faded 金青导线、时空门、烟花与孔明灯产生柔和辉光而不泛白雪地或琴键）、**Neutral HDR 色调映射与色彩分级**（`contrast=+10, saturation=+8`）、经典柔光 **Vignette**（`intensity=0.22`）及微距光学色差（`0.04`）。
- **Player 头尾与场景实时软阴影（[Vermilion.shader](../Assets/Levels/Tenfold/Vermilion.shader) / [Paper.shader](../Assets/Levels/Tenfold/Paper.shader) / [Lacquer.shader](../Assets/Levels/Tenfold/Lacquer.shader)）**：
  - 新增 `Tenfold/Vermilion` 着色器（含立体明暗与 `ShadowCaster` 通道），使 `Player` 本体与整条 `Tail` 拖尾全程投射清晰实时阴影（不改动 `Assets/#Template/**` 任何模板代码）。
  - 为 `Paper.shader` 与 `Lacquer.shader` 补齐 `ForwardBase` 实时阴影接收（`SHADOW_ATTENUATION`）与 `ShadowCaster` 投射通道，配置主平行光 `LightShadows.Soft`（`shadowStrength=0.75`，`VeryHigh` 分辨率，斜向投影角 `(46°, -28°)` 确保 `+X` 与 `+Z` 双向行进时玩家阴影均清晰落在路面上），并在构建期与运行期同步开启 `QualitySettings` 软阴影（`shadowDistance=78m, shadowCascades=2`）。

## 4. Unity 实机验收与数据核验

独立证据目录位于 `/tmp/opencode/tenfold-ink-20261218/`（`bake3 -rebuild`、`saved2`、`edge2 -edgeMiss`、`revive2 -miss`、`movie2 -movie` 五项批处理退出码全部为 **`0`**，`errors=0`）：
- **重开已保存场景像素一致性**：`bake3` 与 `saved2` 共 181 张截图对比，中位 RMS = **`0.0000`**。
- **全程受控通关（[route.txt](route.txt)）**：`UI=100%`、`turns=268`、`gems=10`、`crowns=3`、`Deck samples=10801 gaps=0`；三次真实跳跃落地余量分别为 `0.458s / 0.349s / 0.632s`。
- **5,522 帧全片与同步校验（[visibility.txt](visibility.txt) / [KeyContacts.tsv](KeyContacts.tsv) / [WinterLift.tsv](WinterLift.tsv)）**：中位红线像素 `582.0`，音画最大偏移 `0.0102s`，钢琴 16 键 600 次接触偏差 `0.0000m`，寒冬 24 座升起雪块与首弯碰撞（[Impact.jpg](Impact.jpg) · [impact.txt](impact.txt)）、三冠复活（[revive.txt](revive.txt)）全部通过。所有验收图片宽度均为 `900px` 且体积小于 `150 KB`（远低于 `1 MB` 上限）。
