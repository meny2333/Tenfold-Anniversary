# 十年安可 · Encore

[104 秒有声演出](Encore.mp4) · [十二帧分镜](Storyboard.jpg) · [打开关卡](../Assets/Levels/Tenfold/Tenfold.unity)

Unity 6000.3.23f1 中按 Play，点击或按空格起步，在深色菱形处转弯。第一弯 1.25 秒。每颗宝石点亮一列脚灯和终场灯牌的一段，每顶皇冠拉开一道幕。沿用《回潮》、140 个转弯和手绘地板轮廓。谱面不参与铺路，转向标记没有碰撞。

## 四幕

1. 开场到 20.31 秒：观众席熄灯，乐谱架随侧台升降。
2. 到 49.06 秒：管风琴按四分音符分组起落，鼓声退去时进入悬星布景。
3. 到 77.81 秒：星幕转为青色灯墙，密弯处俯看地板。
4. 末幕：观众席重新出现，挥灯、烟火和抬镜接入 2016 至 2026 灯牌。铜字固定，金灯取决于收集结果。

参考 [Haru 标注库](../../haru/tools/scene_annotations/data/catalog.json) 的 LevelStorm S02–03 升降平台、LevelHeaven S06–07 门廊与抬视、[LevelVideoGame S02 斜向光束](../../haru/tools/scene_annotations/media/03906bdd691a42caa3dddc6bc9011fd0.mp4)和 [LevelSpringFestival S07 点灯与烟火](../../haru/tools/scene_annotations/media/a187238075504ba38bc4309c88ce3e1c.mp4)。各段共用剧场空间，不复刻旧关。

## 实测与工程

[完整通关](film.txt)：140 弯，10 灯，3 次开幕，结算 100%，[终场画面](Full.jpg)。[漏按复活](revive.txt)：79.37 秒漏按，回到 77.8125 秒，复活后收回两颗宝石，结算 100%，[铜字完整且两段亮灯](ReviveFinal.jpg)。两次均为编辑器 Play 受控调用模板 StartGame 与 Turn，固定 60 Hz，非人工输入。预览从场景相机每两帧取一帧，与原曲合成；音视频均为 104 秒。固定步长日志中的音频时钟不用于评价实时同步。

[布景](../Assets/Levels/Tenfold/Editor/Encore.cs) · [构建](../Assets/Levels/Tenfold/Editor/TenfoldBuilder.cs) · [演出](../Assets/Levels/Tenfold/TenfoldStage.cs) · [着色器](../Assets/Levels/Tenfold/Paper.shader) · [受控测试](../Assets/Levels/Tenfold/Editor/TenfoldReview.cs)。构建会重写 Tenfold.unity、Tenfold.asset、Encore.asset 和本关材质。此前版本备份在 `/tmp/opencode/encore-o5Nl/before`。

最终 Unity 重建及复活、通关采集、FFmpeg 编码退出码均为 0。日志：`/tmp/opencode/encore-o5Nl/{bronze,encore}/unity.log`。早期首弯离地已通过拆分标记与碰撞网格修复，复活缺字已通过独立铜字网格修复。
