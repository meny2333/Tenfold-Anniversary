# 十年一线 · Faded 8Bit 与节奏修订

[钢琴到钟楼 · 18 秒](Faded8Bit.mp4)　[完整有声通关 · 3 分 04 秒](Decade.mp4)　[全关分镜](Storyboard.jpg)　[音乐](../Assets/Levels/Tenfold/Decade.ogg)

用 Unity 6000.3.23f1 打开 [Tenfold.unity](../Assets/Levels/Tenfold/Tenfold.unity)，按 Play，单击或按空格起步。第一弯在 1.25 秒。1 分钟进入电路板，连续四个八分音符转向，然后等四格、走一格、两格、五格。1 分 05 秒在楼顶重复同一句，1 分 10 秒进入钟楼。1 分 30 秒冰封齿轮重启，《旅程》和收信结尾保留。

## 两次八弯

[六帧实机画面](Faded8Bit.jpg) 对应 Haru 16 号场景的[电路](../../haru/tools/scene_annotations/media/1d962ba59866467f8c9977069f42cfce.mp4)与[楼群](../../haru/tools/scene_annotations/media/21ae268bbe144ba083b324bb666fdc03.mp4)。[道路对照](RoadSources.tsv) 第七段取 `LevelFaded8bit` 的 64.08483–74.75772 秒，按每格 1/3 秒量化，保留全部 16 个折长，以 96 BPM 演奏。原电玩段为 20 弯，换段后全关共 268 弯。楼群采用 16/4 的十组位置与尺寸标注，另配六座塔。道路为两片手绘轮廓，模型和着色器按画面重做。芯片声部使用新编旋律。保留《平安夜》《茉莉花》和绿野拨弦。

## 用落点和障碍引路

全关加入 138 个可碰撞障碍，包括雪台、树篱、坝墙、琴键止挡、芯片和屋顶女儿墙。第一弯故意直行时在 1.41667 秒撞上雪台，模板进入 Died。[撞击截图](Impact.jpg) · [判定记录](impact.txt) · [第三冠后漏拍复活](revive.txt)

[正常速度测试](real.txt) 记录每次调用模板 Turn 前的播放时间。[逐弯对照](Sync.tsv) 将它与 OGG 相应格点附近最强起音相比，绝对时间差中位数 8.8 毫秒，95 分位 19.13 毫秒，最大 29.667 毫秒。使用受控输入，未计入扬声器延迟和真人反应。

[上版](Before.tsv)和[本版](Attacks.tsv)各按自身谱面区分转弯与直行。将 OGG 解码到 24 kHz 单声道，用 20 毫秒 Hann 窗、2.5 毫秒步长，取频谱相隔 10 毫秒的正向增量之和，再取格点前 10 到后 42.5 毫秒内峰值。转弯与直行的中位峰值比从 1.35 升至 4.74。这个比值描述起音的突出程度，不能直接代表主观听感。

[录制记录](film.txt)显示 100%、10 钻、3 冠，10,801 次路面检测无缺口。[琴键接触](KeyContacts.tsv)共 600 次。视频采用玩家相机画面合成关卡音轨，固定帧率录制的 audio 列不用于测量同步。[帧号与屏幕位置](frames.tsv) · [红线可见性](visibility.txt)

## 制作文件与日志

[关卡](../Assets/Levels/Tenfold/)更新 Tenfold.unity、Decade.asset、Decade.ogg、Bends.txt、Fragments.txt、Landscape.txt、Pearls.txt、Letters.cs、TenfoldStage.cs、Paper.shader、Sparks.shader。[编辑脚本](../Assets/Levels/Tenfold/Editor/)新增 Faded.cs、Edges.cs，更新 Encore.cs、Light.cs、TenfoldBuilder.cs、TenfoldReview.cs。[源文件](../Tools/Tenfold/)更新 Decade.mid、Letter.map、Turns.map、fragments.py、remix.py。

本机日志在 `/tmp/opencode/tenfold-cadence-GqPd/`。`bake`、`impact`、`movie`、`real`、`revive` 的 Unity 退出码均为 0，各自有 `unity.log` 和 `route.txt`。轮廓校验、最终编曲和两次编码均退出 0。音频与编码日志见 `music3.log`、`new.log`、`encode.log`。初次编曲的秘境段少写两音，已修正并重新导出。
