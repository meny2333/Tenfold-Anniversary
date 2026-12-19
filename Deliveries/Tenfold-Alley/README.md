# 十年一线 · 通透后处理、所翁水墨中国龙入画、青石巷终章与全关主题旋律重制版

[完整有声通关 · 3 分 04 秒](Decade.mp4)　[青石巷终章 · 16 秒](TheAlley.mp4)　[水墨中国龙长卷 · 14 秒](ChineseDragon.mp4)　[Faded 8Bit · 16 秒](Faded8Bit.mp4)　[全关十六景分镜](Storyboard.jpg)　[六大亮点特写](Highlights.jpg)　[水墨龙长卷四联](ChineseDragon_Scroll.jpg)　[青石巷终章四联](TheAlley_Finale.jpg)

用 Unity 6000.3.23f1 打开已保存场景 [Tenfold.unity](../Assets/Levels/Tenfold/Tenfold.unity)，点击 Play 后按空格或鼠标左键起步。完整保留 96 BPM 节拍同步（[Decade.ogg](../Assets/Levels/Tenfold/Decade.ogg)，184 秒）、268 个转弯、三处真实跳跃、10 钻 3 冠、三周年钢琴 600 次零误差触键、寒冬升块与全部 63 片手绘整块道路轮廓。

## 1. 修复后处理画面上部泛白，恢复全局通透质感

定位并根治了此前导致画面上半部分泛白的三处叠加源：
- **移除全屏常驻上屏白雾（[Whiteout.shader](../Assets/Levels/Tenfold/Whiteout.shader) / [Letters.cs](../Assets/Levels/Tenfold/Letters.cs)）**：删除 `Whiteout.shader` 中常驻叠加在屏幕上半部 `uv.y ∈ [0.35, 1.05]` 的白色薄雾层；非音乐白屏转场帧直接关闭 `WhiteoutVeil` 渲染器，零常驻灰白蒙版。
- **关闭 PostProcess 双重深度雾并拉远雾距（[TenfoldBuilder.cs](../Assets/Levels/Tenfold/Editor/TenfoldBuilder.cs) / [TenfoldStage.cs](../Assets/Levels/Tenfold/TenfoldStage.cs)）**：显式设 `ppLayer.fog.enabled = false` 杜绝屏幕空间二次雾化叠加；远景雾起始/结束距离拉远至 `30–52m / 80–124m`，雾色严格贴合各章天空原色。
- **ACES 电影级色调映射与收敛 HDR Bloom（[TenfoldPost.asset](../Assets/Levels/Tenfold/TenfoldPost.asset)）**：改用 `Tonemapper.ACES`（`postExposure = -0.08, contrast = +9, saturation = +7`），Bloom 阈值提升至 `1.26`（`intensity = 1.35, softKnee = 0.12`），高光扎实通透，全片低红线帧由 `796` 帧大幅降至仅 `133` 帧（全部为 11 处瞬时节拍白屏转场）。

## 2. 考据南宋陈容《九龙图》与《跳舞的线 · 龙》，中国龙直接水墨入画（零 3D 龙模型）

- **正统传统水墨龙画法（[loong_ink.py](../Tools/Tenfold/loong_ink.py) → [LoongScroll.png](../Assets/Levels/Tenfold/LoongScroll.png)）**：依据南宋陈容《九龙图》「三停九似、泼墨成云、噀水成雾、焦墨点睛」与《跳舞的线》官方关卡《龙（The Loong）》黑白水墨山水设定重新绘制：
  - **龙首**：天庭饱满隆起、如意肉鼻翻卷、驼首修长、微张吐纳云气的端庄龙颔、火焰剑眉下「焦墨点睛」、双歧苍劲鹿角高耸向后、两道迎风长须与披拂龙髯。
  - **龙身与四爪**：盘旋起伏的修长蛇项鲤鳞龙身（中锋勾鳞、腹似蜃留白），穿行于翻涌泼墨云海之间（云雾自然掩映下盘龙身，呈现「神龙见首不见尾、云中潜现」的国画气韵），四肢健硕虎掌配四趾鹰爪与火焰肘毛，前爪向明月骊珠探出，尾部毛笔飞白扫锋，左上角钤盖朱砂方印。
- **直接入画卷展开（[InkScroll.shader](../Assets/Levels/Tenfold/InkScroll.shader) / [Reprise.cs](../Assets/Levels/Tenfold/Editor/Reprise.cs)）**：彻底删除原先的 3D 管道拼接龙模型，将水墨画作直接绘入悬于水墨群峰上空的宣纸横卷，随玩家踏入第 16 章由左至右徐徐展卷。

## 3. 舍弃春节结尾，终章全面替换为 Haru《青石巷（LevelAlley）》原景

- **导入全套 25 项 Haru `LevelAlley` 原装资产（`Assets/Levels/Tenfold/Haru24/`，见 [Models.tsv](Models.tsv)）**：从 `LevelAlley.unity` 提取并挂载村庄木屋 `House_1`/`House02`/`House03`、古井 `Well`、路牌 `Signpost01`、大风车塔与转翼 `Circle.001_1` + `Circle.002_0`、木栅栏 `FieldFence01`/`FieldFence03`、路畔野花草丛 `BlueFlower`/`VioletFlower`/`ToonGrassSmall_02`，以及原关 `Ending / ZFantasyBuildings` 终点全套**童话水晶城堡**（`FantasyBuilding01` + 巨型发光顶晶 `CrystalBig` + `FantasyBuilding01.002/.003` + 两侧 `FantasyBuilding02/03/04` 与 `Crystal01` 浮空晶簇）。
- **晴朗青石巷村落与城堡广场（[Inlay.cs](../Assets/Levels/Tenfold/Editor/Inlay.cs) / [Encore.cs](../Assets/Levels/Tenfold/Editor/Encore.cs) / [Letter.map](../Tools/Tenfold/Letter.map)）**：`170–184s` 切换为原关晴朗湛蓝天空（`#84B6FA`）、阳光青石板路、翠绿草甸溪流、旋转大风车、随风飘舞的蒲公英与彩蝶、引导流光丝带，以及矗立在 `2016 ★ 2026` 十周年徽章后方的宏伟童话水晶城堡；字幕印章同步更新为 `2026 / 青石巷 · 走过长巷，你也一直在这里`（[Postmarks.png](../Assets/Levels/Tenfold/Postmarks.png)）。

## 4. 全曲 18 章旋律重做：章章皆有高辨识度原关主题 +《青石巷》钢琴终章

在 [remix.py](../Tools/Tenfold/remix.py) 中提取 Haru 各关原声轨的标志性旋律动机，按 96 BPM 与全部 **268 个转弯零漏音对齐**重新编配 184 秒完整音轨 [Decade.ogg](../Assets/Levels/Tenfold/Decade.ogg)：
1. `0–10s` **寒冬**：《La Serenissima》小提琴主旋律（`A4-E5-F5-E5-D5-C5-B4`）配拨弦律动
2. `10–20s` **秋天**：《Gift of Piano》标志性同音反复暖调钢琴与木吉他（`A4-A4-A4-F4-A4-C5`）
3. `20–30s` **风暴**：《Storm Evolution》高音弦乐戏剧张力下行主题与急促大提琴低音
4. `30–40s` **中国园林**：五声古筝与竹笛齐奏江南水庭旋律
5. `40–50s` **天空之梦**：《Dream of Sky》开阔上扬钢琴与空灵合唱团旋律
6. `50–60s` **三周年**：《The Third Anniversary》庆典三角钢琴八度主旋律
7. `60–70s` **Faded 8Bit**：Alan Walker《Faded》经典主旋律（`F#4-F#4-F#4-A#4-D#5-D#5-D#5-C#5-A#4-A#4-A#4-F4`）8-Bit 方波合成器演绎
8. `70–80s` **末日（The End）**：Theo5970 忧郁 E 小调钢琴与颤音琴钟摆主题
9. `80–90s` **时光（The Time）**：水晶八音盒琶音与秒针滴答声（2020 停更封存）
10. `90–140s` **旅程（The Journey 五乐章）**：破冰大提琴觉醒 → 扬帆钢琴弦乐 → 沙谷长笛 → 熔岩激昂律动 → 白花高桥凯旋高潮
11. `140–150s` **绿野仙踪**：轻快田园拨弦与木管舞曲
12. `150–160s` **中国龙（The Loong）**：王雪舟《中国龙》东方竹笛与古筝五声大气旋律
13. `160–170s` **武士（The Samurai）**：日式都节音阶三味线/古琴与尺八旋律（`E5-F#5-G5-B5-C6-B5-G5-F#5-E5`）
14. `170–184s` **青石巷（The Alley 终章）**：魏琮霏《青石巷》经典 G 大调抒情钢琴主旋律（`D5-E5-G5-E5-B5-G5-D6-B5-A5`）配八音盒与分解吉他琶音，在 `180s` 落定温暖澄澈的 G 大调九音延绵终章和弦。

## 5. Unity 实机验收与日志

独立验证日志位于 `/tmp/opencode/tenfold-alley-20261218/`（`bake`、`bake2`、`saved`、`edge`、`revive`、`movie` 退出码全部为 **`0`**，`errors=0`）：
- **重开已保存场景像素一致性**：`bake2` 与 `saved` 181 帧对比 **中位 RMS = `0.0000`**。
- **全程受控通关（[route.txt](route.txt)）**：`UI=100%`、`turns=268`、`gems=10`、`crowns=3`、`Deck samples=10801 gaps=0`；三次真实跳跃落地余量 `0.458s / 0.349s / 0.632s`。
- **5,522 帧全片与同步校验（[visibility.txt](visibility.txt) / [KeyContacts.tsv](KeyContacts.tsv) / [WinterLift.tsv](WinterLift.tsv)）**：中位红线像素提升至 `593.0`（仅 133 帧位于设计白屏转场内），音画最大偏移 `0.0102s`，钢琴 16 键 600 次触键偏差 `0.0000m`，首弯碰撞（[Impact.jpg](Impact.jpg) · [impact.txt](impact.txt)）与三冠复活（[revive.txt](revive.txt)）全部通过。所有验收图片均为 `900px` 宽且 `< 190 KB`。
