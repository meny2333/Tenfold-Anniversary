# 十年一线 · 原版青石巷 80% 移植、先谱优美旋律后铺路、纯金属丝芯片路、极简天空之梦与电影感 AO/Bloom/滤镜版

[完整有声通关 · 3 分 04 秒](Decade.mp4)　[Haru 青石巷 80% 终章 · 15 秒](TheAlley80.mp4)　[Faded 纯金属丝芯片路 · 11 秒](FadedPureWires.mp4)　[极简天空之梦 · 11 秒](DreamOfSky.mp4)　[水墨中国龙入画 · 12 秒](ChineseDragon.mp4)　[全关十六景分镜](Storyboard.jpg)　[六大改动特写](Highlights.jpg)　[青石巷 80% 四联](TheAlley80_Finale.jpg)　[极简天空与纯金属丝四联](MinimalSky_PureWires.jpg)

用 Unity 6000.3.23f1 打开已保存场景 [Tenfold.unity](../Assets/Levels/Tenfold/Tenfold.unity)，点击 Play 后按空格或鼠标左键起步。完整保留 96 BPM 节拍同步（[Decade.ogg](../Assets/Levels/Tenfold/Decade.ogg)，184 秒）、三处真实跳跃、10 钻 3 冠、三周年钢琴 16 键 600 次零误差触键、寒冬 24 块升起动画与 63 片手绘整块道路轮廓。

## 本轮 6 项反馈逐条落实

1. **直接复制 Haru 项目 `LevelAlley` 80%–100% 原场景（零自建模型替代）**
   - 直接从 `../haru/twdxsqb_unity_project/ExportedProject/Assets/LevelAlley.unity` 的 80% 进度点（`Percents (1)/80` 对应 `Part7FinalField`，`z ∈ [776.5, 973.2]`）提取全部 **289 个原场景活动渲染物体**（[Part7FinalField.tsv](../Assets/Levels/Tenfold/Haru24/Part7FinalField.tsv)），并原样拷贝 `ToonGrass02.asset`、`WaterfallRocks03.asset`、`Root06.asset`、`Circle.001_1.asset`、`Circle.002_0.asset`、`FantasyBuilding01..04.asset`、`CrystalBig.asset`、`Crystal01..03.asset` 及 `Slavic_D_15.png` / `TexturesCom_SoilSand0020_1_seamless_S.png` 贴图至 `Assets/Levels/Tenfold/Haru24/`。
   - 在 [Encore.cs](../Assets/Levels/Tenfold/Editor/Encore.cs) `Festival()` 与 `Marquee()` 中彻底删除原先用 `Cut.Box`/`Twig`/`Facet` 手工搭的草地盒、小溪盒、折面树与石台，直接按原场景层级坐标实例化 `Part7FinalField` 的草甸台地、211 排 `ToonGrass02`、3 座原版旋转大风车与终点全套 `Ending / ZFantasyBuildings` 童话水晶城堡群。

2. **先谱写华丽优美的统一旋律，再顺应自然乐句铺设道路与 228 个转弯**
   - 重写 [remix.py](../Tools/Tenfold/remix.py)：不再迁就旧版零碎的 1 拍抽搐转弯，而是先在密切关联的 `G 大调 / E 小调 / D 大调 / B 小调` 和声体系中谱写一首连贯抒情、带有浪漫派左手流水钢琴与竖琴琶音织体的 72 小节交响钢琴幻想曲（串联《La Serenissima》《Gift of Piano》《Storm Evolution》、江南笛筝、《天空之梦》、《三周年》钢琴独奏、Alan Walker《Faded》、钟摆与八音盒、《旅程》五乐章、王雪舟《中国龙》五声笛筝，直至魏琮霏《青石巷》G 大调抒情钢琴终章）。
   - 由旋律的自然呼吸重拍导出 **228 个从容流畅的转弯**写入 [Turns.map](../Tools/Tenfold/Turns.map)（彻底消除旧版连续 `1-1-1-1-1` 机枪式怪异碎弯），同步重绘 [Letter.map](../Tools/Tenfold/Letter.map) 手绘整块轮廓并通过 `plates.py` 校验（`63 plates / 228 turns, margin >= 0.93m`）。

3. **移除进入下一关卡场景时玩家脚下的八卦状震波阵环**
   - 在 [Transitions.cs](../Assets/Levels/Tenfold/Editor/Transitions.cs)、[Letters.cs](../Assets/Levels/Tenfold/Letters.cs) 与 [TenfoldBuilder.cs](../Assets/Levels/Tenfold/Editor/TenfoldBuilder.cs) 中彻底删除全部 10 处 `Shockwave` 同心多边辐条脚下阵环（`halos` / `haloTimes`），转场仅保留三周年式升起门柱、拨云雾帘与音乐白屏转场（见 [Shot010_Transition_NoBagua.jpg](Shot010_Transition_NoBagua.jpg)）。

4. **《天空之梦》（`40–50s`）大幅做减法，呈现纯净简洁美**
   - 在 [Encore.cs](../Assets/Levels/Tenfold/Editor/Encore.cs) `Heaven()`、[Inlay.cs](../Assets/Levels/Tenfold/Editor/Inlay.cs) `HaruRoad()`、[Transitions.cs](../Assets/Levels/Tenfold/Editor/Transitions.cs) 与 [Light.cs](../Assets/Levels/Tenfold/Editor/Light.cs) 中移除原先杂乱的 12 个悬空黄方块及吊线、浮空尖塔岛、桥面多余气球与巨型彩弧、天空彩带及密集粒子；仅保留象牙金古典拱柱长桥、桥下静谧远云与远处 2 只点缀热气球（见 [Shot044_DreamOfSky_Minimal.jpg](Shot044_DreamOfSky_Minimal.jpg)）。

5. **修正 `Faded 8Bit`（`60–63.5s`）芯片道路为纯金属丝（仅金属丝）**
   - 对照 Haru `LevelFaded8bit.unity` 的 `Part1CyberIsCool / Road`（碰撞盒 `MeshRenderer` 关闭，仅显示 `wire.mat` 金色金属丝束与 `Torus_1` 焊环）：在 [Inlay.cs](../Assets/Levels/Tenfold/Editor/Inlay.cs) `Silicon()` 与 [Faded.cs](../Assets/Levels/Tenfold/Editor/Faded.cs) 中关闭 `Circuit` 实心底板的 `MeshRenderer`（保留 `MeshCollider` 物理碰撞），删除底板芯片盒与边框贴片，仅在黑色虚空上悬空铺设发光纯金色金属丝束、`Torus_1.asset` 焊环及 Haru `01Road01..03` 原版金属丝网（见 [Shot062_FadedPureWires.jpg](Shot062_FadedPureWires.jpg)）。

6. **增强后处理：加入明显 AO、更饱满的梦幻 Bloom 与电影感暖金滤镜**
   - 在 [TenfoldBuilder.cs](../Assets/Levels/Tenfold/Editor/TenfoldBuilder.cs) `BuildPostProfile()` 与 [TenfoldStage.cs](../Assets/Levels/Tenfold/TenfoldStage.cs) 中开启相机深度纹理（`DepthTextureMode.Depth`），升级 [TenfoldPost.asset](../Assets/Levels/Tenfold/TenfoldPost.asset)：
     - **Ambient Occlusion（MSVO）**：`intensity = 1.05, thicknessModifier = 1.18`，显著增强寒冬升块、琴键、石阶与建筑转角的体积层次；
     - **Bloom**：提升至 `intensity = 2.15, threshold = 1.02, diffusion = 6.6`（暖金高光色 `#FFF7EB`），令金属丝、水晶城堡与灯火熠熠生辉且上屏天空依旧通透不泛白；
     - **Color Grading 电影滤镜**：ACES 色调映射搭配暖金胶片滤镜（`colorFilter = (1.02, 0.99, 0.96)`, `temperature = +4.5`, `tint = +2.0`, `contrast = +15`, `saturation = +14`）及冷暗部/暖高光微妙分离调色（`lift` / `gain`）与柔和暗角（`vignette = 0.24`）。

## Unity 实机验收汇总

独立验证目录：`/tmp/opencode/tenfold-grace-20261218/`（`bake4 -rebuild`、`saved`、`edge -edgeMiss`、`revive -miss`、`movie -movie` 退出码全部为 **`0`**，`errors=0`）：
- **重开已保存场景像素一致性**：`bake4` 与 `saved` 抽样对比 **中位 RMS = `0.0000`**。
- **全程受控通关（[route.txt](route.txt)）**：`UI=100%`、`turns=228`（100% 贴合新旋律乐句）、`gems=10`、`crowns=3`、`Deck samples=10801 gaps=0`，三次真实跳跃全部稳健落板。
- **5,522 帧全片与专项校验（[visibility.txt](visibility.txt) / [KeyContacts.tsv](KeyContacts.tsv) / [WinterLift.tsv](WinterLift.tsv)）**：中位红线像素 `1891.0`，最大音画偏差 `0.0102s`；三周年 16 枚琴键 600 次触键最大偏差 `0.0000m`；寒冬 24 块 `Ease.OutBack` 升起峰值 `1.10`、落定 `1.00`；首弯碰撞（[Impact.jpg](Impact.jpg) · [impact.txt](impact.txt)）与三冠复活（[revive.txt](revive.txt)）全部通过。所有验收图片均为 `900px` 宽且 `< 160 KB`。
