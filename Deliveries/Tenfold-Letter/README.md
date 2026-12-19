# 十年一线 · 给十年后的你

[完整有声通关 · 3 分 04 秒](Decade.mp4)　[从封存到《旅程》· 59 秒](Journey.mp4)　[全关分镜](Storyboard.jpg)　[《旅程》分镜](Journey.jpg)　[单听配乐](../Assets/Levels/Tenfold/Decade.ogg)

用 Unity `6000.3.23f1` 打开 [Tenfold.unity](../Assets/Levels/Tenfold/Tenfold.unity)，按 Play。单击、空格或回车起步，之后每按一次转一个弯。第一弯在 **1.25 秒**，最后一弯在 **177.5 秒**。拾冠后失误可在复活界面按 `E`。场景已经保存，游玩无需运行制作脚本或打开 Haru。

## 一封信走了十年

2016 年，一封写给十年后玩家的信从雪原寄出。信经过秋林、断崖、荷庭和云堡，在琴键间问了一句「还记得，第一次转弯吗？」钟楼的齿轮渐渐停下，信封被冻在写着 2020 的表盘旁。

**1 分 30 秒，邮戳跳到 2023 年 11 月 16 日。** 齿轮带动指针，冰层向两边裂开。镜头压低，玩家看见信封飞回路旁。大提琴接过停表前的旋律。接下来的 50 秒都留给复更首关《旅程》。

| 全片时间 | 场景与动作 |
| --- | --- |
| 0:00–0:50 | 雪岸围出冰槽。长椅旁的路穿过秋林，雨中崖面升起，荷庭红栏沿水面转到云桥。 |
| 0:50–1:10 | 左右两排共 16 组琴键依次落平接住红线。路面切成像素缺口，街机计分牌亮出 `0010`。 |
| 1:10–1:30 | 钟楼转入冰封。齿轮停住，八音盒留下半句。 |
| 1:30–1:50 | 碎冰让开浮冰上的两只熊。红线从冰岸上码头，白帆贴着木栈掠过。 |
| 1:50–2:10 | 红气球和小熊在沙谷里再次出现。碎石岸收窄，熔岩从玄武岩柱之间亮起。 |
| 2:10–2:20 | 热气球升到云上，白花沿高桥指向下一段黄砖路。 |
| 2:20–2:50 | 绿野风车接回旧版的拨弦。黄砖小镇转入水墨山脊，墨龙游过水面，秘境的流萤渐渐变成河灯。 |
| 2:50–3:04 | 2026 年的收件人终于出现。每颗钻石点亮铜字「10」的一段。第 180 秒红线停下，镜头转正，余下 4 秒留给回信和烟火。 |

## 路怎么接进场景

[道路出处表](RoadSources.tsv) 逐段列出本地 [Haru r270 标注](../../haru/tools/scene_annotations/data/catalog.json) 的槽位、源场景、时间区间、两端 `fileID`、原折长和本关折长。18 段来自 14 个源关。按 `HintLine.endPos` 的 `EndPosTime` 排序，相邻时间差除以表中的源每格秒数，四舍五入且最少取一格。本关一格为 0.3125 秒。14 段保留量化后的折长，雪原、钢琴、终章和封存各有调整。尾段的最后 8 格直达终点。

《旅程》的五段都取自 `33 / LevelTheJournay`。熔岩和白花高桥用到部分相同的源区间，高桥按两倍的每格时长重新分句。Haru 缺少的三关分别借用青石巷的切分给《绿野仙踪》、山脉的急弯给《中国龙》、武士的回环给《秘境》。社区关《探索》已移除。

路面按场景整片重绘，未导入原关网格。[Letter.map](../Tools/Tenfold/Letter.map) 记录 60 片闭合轮廓，包含岸线与活动琴键。[Turns.map](../Tools/Tenfold/Turns.map) 单独记录转向位置。[plates.py](../Tools/Tenfold/plates.py) 离线平移和三角化已有轮廓，检查重叠与中心线两侧各 0.93 米的覆盖范围。编辑器读取 [固定面片](../Assets/Levels/Tenfold/Landscape.txt)，可见地面与碰撞共用网格。没有从谱面生成路面、逐弯铺砖或在转角放提示点。桥栏、冰沿、船索与键端给出下一弯的方向。

[布景选集](../Assets/Levels/Tenfold/Fragments.txt) 保留 140 条位置和尺寸记录，末列是 `slot/entry/fileID`。钢琴对应标注 `11/1–3`。《旅程》对照 `33/2–3` 浮冰和熊、`33/5` 帆船、`33/8–9` 沙谷和气球、`33/11–12` 岩谷及 `33/13–16` 吊桥、白花、高桥和气球。镜头和动画按本关节拍重新编排。

[国区 App Store 版本历史](https://apps.apple.com/cn/app/id1177953618) 记录了《旅程》的上线日期和冰封齿轮复动的描述。黄砖小镇、水墨山脊和琴键通道另参考 [Steam 官方预告](https://store.steampowered.com/app/4395300/Dancing_Line/)，秘境参考 [官方商店截图](https://store.steampowered.com/app/4698580/Dancing_Line__The_Mystery/)。这些公开资料只覆盖预告与截图，未逐关观看官方全程录像。

## 配乐与光效

[配乐](../Assets/Levels/Tenfold/Decade.ogg) 为 96 BPM，主体 72 小节、16 个乐器声部。旧版拨弦移到 2 分 20 秒，保留《平安夜》和《茉莉花》的旋律。停表前空出的两拍在扬帆时补回。272 个转向点都有旋律或和声起音。配乐由 [MIDI](../Tools/Tenfold/Decade.mid) 重新演奏，未使用官方录音。[编曲脚本](../Tools/Tenfold/remix.py) · [音色授权](../Tools/Tenfold/FluidR3-LICENSE.txt)

`Sparks.shader` 在 GPU 上绘制碎冰、沙尘、火星、花粉、流萤和烟花粒子。`Undertow.shader` 负责海面焦散与熔岩，`Paper.shader` 处理冰裂和墨龙，`Postmark.shader` 显示七句信文。动画随玩家位置更新，复活时一起回到检查点。[同帧对照](Readability.jpg) 展示三处拾冠光晕、钢琴镜头、停表齿轮和冰尖的调整。

## 通关和复活记录

[验收脚本](../Assets/Levels/Tenfold/Editor/TenfoldReview.cs) 在 Unity Play 模式受控调用模板的 `StartGame` 和 `Turn`。结果覆盖关卡运行、碰撞和复活，真人按键手感尚未测试。

| 检查 | 实测结果 |
| --- | --- |
| [最终场景通关](film.txt) | 单独重开已保存场景，180.023 秒到达终点。UI 为 100%，272 弯、10 钻、3 冠。连续 10,801 次向下检测，路面缺口 0。 |
| [琴键接触表](KeyContacts.tsv) · [逐帧高度](keys.tsv) | 49.85082–59.83438 秒按顺序经过 L01 至 R16。60 Hz 连续 600 次命中琴键碰撞体，接触时相对落平位置的最大偏移为 0.0000 米。 |
| [红线抽检数据](visibility.txt) · [帧号、时间、屏幕坐标、累计转向](frames.tsv) | 3 分钟内共 5,400 个画面采样。每帧线头附近都检测到红色像素，最低 240 个。该指标辅助检查遮挡，同帧对照见上图。 |
| [正常时钟](real.txt) | 181 次位置时间与音乐时间对照，绝对差中位数 8 毫秒，最大 21 毫秒。最终 100%，10 钻、3 冠。 |
| [漏拍复活](revive.txt) · [复活后终点](ReviveFinal.jpg) | 第三冠后在 141.8962 秒故意漏拍，模板从 140.3125 秒恢复，消耗一冠并清空已收钻石。重新收集 2 钻，以 2 冠到达 100%。 |

正常时钟和复活测试使用同一路面与音轨，时间早于最后的镜头和遮挡微调。视频采用玩家相机 `Camera.Render` 与原关卡音轨合成，保留信文，不含屏幕空间 UI。固定步长录制的 `audio` 列随实际渲染时间推进，音画同步以正常时钟记录为准。最终捕获 5,522 帧，全片取前 5,520 帧，30 fps，含 [18 个章节](chapters.ffmeta)。短片取全片第 82 秒至第 141 秒，共 1,770 帧。两片的音视频轨时长均已用 `ffprobe` 核对。

## 工程与日志

- [关卡目录](../Assets/Levels/Tenfold/) 更新 `Tenfold.unity`、`Tenfold.asset`、`Decade.asset`、`Decade.ogg`、`Bends.txt`、`Landscape.txt`、`Pearls.txt`、`TenfoldStage.cs` 和 `Paper.shader`。新增 `Letters.cs`、`Postmarks.png` 及 `Postmark`、`Sparks`、`Undertow` 的着色器和材质。
- [关卡编辑脚本](../Assets/Levels/Tenfold/Editor/) 更新 `TenfoldBuilder.cs`、`Joinery.cs`、`Encore.cs`、`Reprise.cs`、`TenfoldReview.cs`，新增 `Journey.cs`、`Light.cs`。[制作源文件](../Tools/Tenfold/) 新增 `Letter.map`、`Turns.map`、`plates.py`、`letters.py`，更新 `remix.py` 和 `Decade.mid`。
- 本机日志在 `/tmp/opencode/tenfold-letter-70qS/`。`plates` 与 `score` 退出码均为 0，编曲日志为 `music.log`。Unity 入口为 `Tenfold.TenfoldReview.Run`。最终重建 `bake5 -rebuild`、录制 `film3 -movie`、实时 `real -realTime`、复活 `revive -miss` 均退出 0，各目录下有 `unity.log` 和 `route.txt`，运行历史见 `runs`。两次成片编码均退出 0，记录在 `full3.log`、`short3.log`、`encode3.log`，媒体信息在 `Decade3.json` 和 `Journey3.json`。
