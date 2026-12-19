# 十年一信 · Tenfold

在 Unity 6000.3.23f1 打开 [Tenfold.unity](../Assets/Levels/Tenfold/Tenfold.unity)，按 Play，点击或按空格起步。听到主旋律的下一次落音时再按一次，折向红色菱形。第一弯在 1.25 秒，前四弯相隔两拍。拿到皇冠后失误，可在复活页按 E。

[完整有声预览](Tenfold.mp4) · [十二帧分镜](Storyboard.jpg) · [原曲 Postmarked](../Assets/Levels/Tenfold/Postmarked.ogg)

## 一封信的十段旅程

[Apple 中国区条目](https://itunes.apple.com/lookup?id=1177953618&country=cn) 记录的上架时间为 2016 年 12 月 12 日 17 时 41 分 35 秒 UTC。把 2016 和 2026 写在两只信封上，十年由十颗宝石串起来。每十秒四小节，每段一颗，曲速 96 BPM。路线长 960 个 Unity 单位，速度 9.6，最后一弯在 97.5 秒，收束和弦在 100 秒，留四秒余音。

| 秒 | 画面与节奏 | Haru 标注依据及改编 |
|---|---|---|
| 0–20 | 书桌到琴键。铅笔排成琴槌，纸飞机先飞出画面中心 | [钢琴 S01–S04](../../haru-workspace/notes/haru-piano-c1-reader-20261211/README.md) 的活动键和琴内机构，改成随转弯落下的键组 |
| 20–40 | 风车、春田与秋收。田垄改变斜向，暖窗引向下一段 | [穿过竹林，沿田入村](../../haru-workspace/notes/haru-imagery-groups-current/field.json) 的田块方向与村口视线 |
| 40–60 | 从云上气球降到荷灯水面，听见钟琴 | [回忆 S05、S06](../../haru-workspace/notes/haru-fourth-anniversary-a2-reader-current/README.md) 的高低空间对照 |
| 60–80 | 齿轮交错，灯笼升入夜城。半拍连弯最密 | 同读本 S09 的暗井和高桥。用旋转的齿轮预告终点钟面 |
| 80–100 | 晨曦重现气球与书桌。起句重奏，信封换成 2026 | 同读本 S10 的回亮处理，回到开场的物件和旋律 |

## 工程和验证

[关卡目录](../Assets/Levels/Tenfold/) 包含场景、LevelData、谱面、音乐、模型、材质、演出脚本和编辑器工具。项目场景列表追加 Tenfold，供模板重新开始时加载。[配乐脚本](../Tools/Tenfold/score.py) 从项目根运行，依赖 NumPy 和 FFmpeg，重新生成 Postmarked.ogg 和 Bends.txt。Tenfold.TenfoldBuilder.Build 会重建关卡，手改场景后请先保留副本。

- [实时 Play](real.txt) 调用模板 StartGame 和 Turn，140 次转向，10 颗宝石，3 顶皇冠，结算 100%。0 到 100 秒每秒采样，路线与音轨绝对差中位数 17 毫秒，最大 28 毫秒。未做人工按键手感测试。
- [漏按与复活](miss2.txt) 在第三个皇冠后故意漏按，通过 LevelUI.RevivePlayer 返回 77.8125 秒，继续到 81 秒。模板复活时宝石清零、消耗一顶皇冠。
- [预览采集](film.txt) 以固定时间步运行，每两帧取一次场景相机画面，按 30 fps 编码，配入原曲。视频不含屏幕叠加 UI。实时同步数据取自 real.txt。
- Unity 重建及复活、实时通关、采集与 FFmpeg 编码均退出 0。Unity 日志分别在 `/tmp/opencode/tenfold_1215/{miss2,real,film}/unity.log`。早期 build1 的 Speed 命名冲突已修复，miss1 对落水状态的判断已按模板的 Moving 分支更正。
