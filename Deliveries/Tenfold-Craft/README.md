# 十年一线 · 各章特色道路与寒冬升块润色交付

[完整有声通关 · 3 分 04 秒](Decade.mp4)　[Faded 芯片导线与楼群 · 18 秒](Faded8Bit.mp4)　[春节花灯收信 · 15 秒](SpringFestival.mp4)　[全关十六景分镜](Storyboard.jpg)　[特色路面六宫格](CraftRoads.jpg)　[音乐](../Assets/Levels/Tenfold/Decade.ogg)

用 Unity 6000.3.23f1 打开已保存场景 [Tenfold.unity](../Assets/Levels/Tenfold/Tenfold.unity)，点击 Play 后按空格或鼠标左键起步。全曲 96 BPM、184 秒、268 个转弯、三处真实跳跃（46.48s 云海跃钢琴、63.67s 芯片引脚跃城芯、90.30s 破冰跃旅程）、10 钻 3 冠保持不变。

## 1. 各关手绘特色道路（无中心线铺路或逐块程序生成）

所有路面均在 [Letter.map](../Tools/Tenfold/Letter.map) 中按整片手绘轮廓定义，由 [plates.py](../Tools/Tenfold/plates.py) 导出完整多边形至 [Landscape.txt](../Assets/Levels/Tenfold/Landscape.txt)（63 片整块面板，最小边缘余量 ≥ 0.93m），结合 [Enamel.cginc](../Assets/Levels/Tenfold/Enamel.cginc)、[Inlay.cs](../Assets/Levels/Tenfold/Editor/Inlay.cs)、[Relief.cs](../Assets/Levels/Tenfold/Editor/Relief.cs) 与 [Joinery.cs](../Assets/Levels/Tenfold/Editor/Joinery.cs) 呈现各章专属质感与立体边缘：

- **寒冬 / 四季秋 / 风暴 / 园林 / 天空之城（0–48s）**：冰面微光雪道、秋叶错缝石径与落叶侧缘、闪电映亮的湿岩断崖与岩尖下垂、园林石砖月桥配朱漆栏杆、蓝纹云阶配古典拱廊与冰晶翼片。
- **三周年钢琴（48–60s）**：16 组 Haru 57 号原装琴键与击弦机模型（`Pinao_whitekey`、`Pinao_blackkey`、`Piano_Hammer`、`default_15`），[琴键接触表](KeyContacts.tsv) 实测 600 次 60Hz 采样全数落键平稳（最大高度偏差 `0.0000m`）。
- **Faded 8Bit 芯片金属丝道路（60–70s）**：前半 `Circuit` 采用暖金铜导线双镶边、电流脉冲光泽、三座带鸥翼引脚的芯片封装底座及 Haru 16/3 `ChipBigOptimized`（`Haru16/default_20_3.asset`），起跳与落点配金色排针接口；后半 `Relay` / `Skywire` 转为冷青硅片导线，跨越 Haru 16/4 原装升起楼群（`Building2`–`Building7`）。
- **终章钟楼与冰封（70–91s）**：黄铜擒纵路面蚀刻钟盘刻度与底轮轴承，80 秒后转为冰裂霜边路面并在 2020 冰封表盘前起跳破冰。
- **旅程五章（91–140s）**：浮冰裂纹与冰凌、木板船坞配木栈桥、风纹砂岩层理峡谷、熔岩脉动玄武岩裂板、白雏菊花簇草坡。
- **绿野 / 中国龙 / 秘境（140–170s）**：黄砖错缝村道、宣纸纤维折山墨边长卷、夜光叶脉与垂根藤蔓路径。
- **春节花灯收信（170–184s）**：`Wharf` 与 `Home` 采用朱金漆竹框镶边、红金团花丝绸灯面（`riverLamp` 随节拍暖光呼吸）、侧面连续透光灯裙与亮黄灯窗格，并由 4 盏 Haru 32 号河灯模型（`Haru32/hedeng.asset`）托起路面转折与收信码头。

## 2. 寒冬障碍方块升起动画（复刻 Haru Level0b）

- 寒冬段共绑定 28 处 Haru 45/1 原装雪块网格 `Haru45/Cube1x2_5x1_1.asset`（见 [Haru 模型映射表](Models.tsv)），其中路径两侧 13 座可碰撞 `Snow ledge` 与远景 11 座动态 `Snowbank` 共 24 座升起方块严格复刻 `Level0b` 的 `LocalPosAnimator` 参数：行程 `+1.0m`（`-3.2` 至 `-2.2` 等效局部抬升 `0 -> 1`）、时长 `RiseSeconds = 0.3908333s`、缓动 `DG.Tweening.Ease.OutBack`（`Ease = 27`）。
- [寒冬升块采样表](WinterLift.tsv)（源自 [snow.tsv](snow.tsv)）验证全部 24 座方块初始高度 `0.000000`、`OutBack` 回弹峰值 `1.1000`、落定高度 `1.000000`。

## 3. 构建后同会话回放旧网格/材质预览差异修复

- **根因**：此前 `TenfoldBuilder.Generate()` 更新 `Decade.asset` 内已加载的同名子网格时调用了 `EditorUtility.CopySerialized(mesh, prior)`。在 Unity 6000 中，该接口只覆盖 `Mesh` 的 CPU 序列化字段（供磁盘保存与 `MeshCollider` 烘焙），不会令当前会话已上传至 `GfxDevice` 的旧顶点/索引缓冲失效，导致 `-rebuild` 后直接进 Play Mode 仍渲染旧版直折青色/木纹网格，重开场景才从磁盘重新上传 GPU 缓冲。
- **修复**：在 [TenfoldBuilder.cs](../Assets/Levels/Tenfold/Editor/TenfoldBuilder.cs) 新增 `SyncMesh`（`Clear()` 后写入顶点、法线、顶点色、UV、三角面与包围盒并显式调用 `UploadMeshData(false)` 立即刷新 GPU 缓冲），材质更新改用 `CopyPropertiesFromMaterial` 并统一资产命名消除导入告警，同时在 [TenfoldBuilder.cs](../Assets/Levels/Tenfold/Editor/TenfoldBuilder.cs) 与 [TenfoldReview.cs](../Assets/Levels/Tenfold/Editor/TenfoldReview.cs) 关闭异步着色器编译。
- **一致性验证**：以旧版 `Decade.asset` + `Tenfold.unity` 为起点执行 `-rebuild` 同会话回放（`bake`），与全新 Unity 进程重开已保存场景回放（`saved`）逐秒比对全部 181 张截图，中位像素差 RMS 为 `0.000`（`shot005`、`shot027`、`shot061`、`shot171` 均为 `0.000`）。

## 4. 验收结果与日志路径

- **全程自动受控验收（[route.txt](route.txt)）**：`UI=100%`、`turns=268`、`gems=10`、`crowns=3`、`Deck samples=10801 gaps=0`、`errors=0`。三处跳跃均净空越障平稳落地（`Flight 1` 峰值 `1.718m` 余量 `0.458s`；`Flight 2` 峰值 `1.200m` 余量 `0.349s`；`Flight 3` 峰值 `2.963m` 余量 `0.632s`）。
- **画面与红线可见性（[visibility.txt](visibility.txt) / [frames.tsv](frames.tsv)）**：共录制 5,522 帧（900×506 @ 30fps），前 5,400 帧玩家采样点最少红线像素 160、中位数 600，`<35` 红线像素帧数为 0，视频与谱面最大时间偏差 `0.0102s`。
- **首弯碰撞与皇冠复活**：首弯不转弯在 `1.41667s` 撞击 `Snow ledge` 进入 `Died`（[Impact.jpg](Impact.jpg) · [impact.txt](impact.txt)）；第三冠后故意漏拍死亡可正常在 `140.3125s` 复活并跑满 `100%`（[revive.txt](revive.txt)）。
- **本轮运行日志**：全部保存在独立目录 `/tmp/opencode/tenfold-polish-20261217/`（`bake`、`saved`、`edge`、`revive`、`movie` 的 Unity 退出码均为 `0`，编码日志见 `encode.log`、`full.log`、`short.log`、`festival.log`），未覆盖历史临时证据。
