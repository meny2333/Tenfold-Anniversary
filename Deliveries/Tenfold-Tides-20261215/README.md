# 十年潮生 · Tenfold

[听《回潮》](ReturningCurrent.mp3) · [完整演出](Tides.mp4) · [十二帧分镜](Storyboard.jpg) · [Unity 场景](../Assets/Levels/Tenfold/Tenfold.unity)

在 Unity 6000.3.23f1 按 Play，点击或按空格起步。白色珠点指示转弯，第一弯在 1.25 秒。沿浅滩穿过深海，在第十颗宝石之后抵达扇贝。最后一次转向在 97.5 秒，100 秒落下终止和弦。

## 一座礁的十年

[Apple 中国区记录](https://itunes.apple.com/lookup?id=1177953618&country=cn) 给出的发行时间为 2016-12-12 17:41:35 UTC。十个乐段各占四小节，沿途珊瑚从几支幼枝长成层叠的盘状群落。对照 Haru [r270 标注](../../haru/tools/scene_annotations/data/catalog.json) 的 LevelThirdAnniversary 和 Level4Anniversary，避开年份展台、微缩关卡和主题串烧。

- 0–40 秒参考 LevelExploration S03–04 的浅滩石板和错位岸岩，以及 LevelStorm S02–03 的下坠和抬升。手绘的[海岸多边形和三角面](../Assets/Levels/Tenfold/ReefMesh.txt)决定承载边界。整片礁体带着珊瑚抬起，经过后下沉。可见礁面与 MeshCollider 使用同一个网格。[珠点坐标](../Assets/Levels/Tenfold/Pearls.txt)只管指示和测试转向。
- 40–80 秒借鉴[海洋的跟随视角](../../haru/tools/scene_annotations/media/ffa784e47fd54ecf9ead1d941af5dd66.mp4)和风暴高差段的俯仰。43 秒降至 29°，62 秒抬至 61° 看清密弯。运动时机为本关原创。
- 80–100 秒参考[海洋 S03](../../haru/tools/scene_annotations/media/7494fb8b64cc4b89bc37f0a88f595b6a.mp4)的鱼群、下射光束和海底植物。金色鱼群带出开阔水面，镜头转向扇贝上的十颗珠子。

## 《回潮》Returning Current

[多轨 MIDI](../Tools/Tenfold/ReturningCurrent.mid) · [乐谱与混音脚本](../Tools/Tenfold/score.py) · [游戏内音轨](../Assets/Levels/Tenfold/Postmarked.ogg)

分析了 Haru《海洋》《钢琴》《探索》各三段实机视频的混合音频。以 16 kHz 单声道、100 ms 汉宁窗比较频带能量，《海洋》入口片段低于 140 Hz 的占比为 15.3%，后段为 55.0%。《钢琴》cc72df 与 590f4e 两段的 100 ms RMS 中位数相差约 11 dB。由此选择拉开前后段配器密度。40 秒撤鼓，长笛和大提琴对答。80 秒钢琴高八度再现主题，90 秒收束。成曲 96 BPM，104 秒，-17.5 LUFS，响度范围 8.5 LU。

使用 mido、FluidSynth、[FluidR3 GM 3.1-5.3](https://deb.debian.org/debian/pool/main/f/fluid-soundfont/fluid-soundfont-gm_3.1-5.3_all.deb) 和 FFmpeg。在仓库根运行 `python Tools/Tenfold/score.py /path/to/FluidR3_GM.sf2` 可重写 MIDI 和原路径 OGG。[音色授权](../Tools/Tenfold/FluidR3-LICENSE.txt)。

## 实测记录

- [实时 Play](real.txt) 受控调用模板 StartGame 和 Turn，140 次转向，10 宝石，3 皇冠，UI 100%。101 个路线与音轨时间样本的绝对差中位数 11 ms，最大 20 ms。未测人工按键手感。
- [漏按复活](revive.txt) 第三冠后落水，返回 77.8125 秒，继续至 81 秒。
- [画面采集](film.txt) 为换曲前同一场景的固定步长 Camera.Render，60 Hz 取每两帧之一，不含屏幕 UI。用新曲合成 30 fps 预览。实时同步以换曲后的 real.txt 为准。
- 场景重建采集、最终实时通关、复活与音视频编码均退出 0。Unity 日志位于 `/tmp/opencode/tide-MZRh/{cut,soundtrack,checkpoint}/unity.log`。早期 pass1 缺少闭括号、pass3 着色器变量名冲突均已修复。

场景由 [TenfoldBuilder](../Assets/Levels/Tenfold/Editor/TenfoldBuilder.cs) 导入礁体和布景，保存至 Tenfold.unity 和 Atoll.asset。[TenfoldStage](../Assets/Levels/Tenfold/TenfoldStage.cs) 控制镜头、鱼群和升沉。[Paper.shader](../Assets/Levels/Tenfold/Paper.shader) 绘制水纹。原版《十年一信》的视频和报告仍在 Tenfold-Delivery-20261215，工程入口已更新。
