# Tenfold · 十周年关卡

跳舞的线十周年纪念关卡《十年潮生 / Tenfold》的独立 Unity 工程。

## 来源

从 `/home/meny/Code/DLMTP-Template`（共舞的线官方模板，DLMTP 关卡源工程）中抽离：

- 关卡：`Assets/Levels/Tenfold/`（场景 `Tenfold.unity`，含 `Editor/` 下的构建/评审脚本、Haru 系列素材、材质、Shader、音频）
- 工具：`Tools/Tenfold/`（曲谱/MIDI 生成脚本、Transcription.md、Loong 墨迹生成等）
- 交付物：`Deliveries/` 下的 `Tenfold-*` 目录（各轮视频、截图、曲谱包；`Tenfold-Final-20261219` 为最终交付）

工程骨架（`Assets/#Template`、`Assets/Plugins`、`Assets/Resources`、`Packages`、`ProjectSettings`）与原模板保持一致，所以场景中引用的模板脚本与预制体（Player、CameraFollower、KeyBoardManager、Jump、KillPlayer、Gem、CrownCheckpoint、Pyramid、MainPlayer.mat、Default.lighting 等）无需改动即可使用。

## 打开方式

- Unity：`6000.3.23f1`（见 `ProjectSettings/ProjectVersion.txt`）
- 同一时间只能有一个 Unity 进程打开同一工程；本机若已打开 DLMTP-Template，请等它空闲再打开这里。
- 场景：`Assets/Levels/Tenfold/Tenfold.unity`。编辑器构建入口在 `Assets/Levels/Tenfold/Editor/`（`TenfoldBuilder.cs`、`TenfoldReview.cs` 等）。

## 与 DLMTP-Template 的关系

- 原工程已移除 `Assets/Levels/Tenfold`、`Tools/Tenfold`，并从 `ProjectSettings/EditorBuildSettings.asset` 的构建场景列表中去掉 `Tenfold.unity`。
- 原工程内其它关卡（Canterlot、DistortedFate、Daylight 等）不受影响。
- 后续若要再回到模板工程，按上面的依赖清单把 `Assets/Levels/Tenfold` 复制回去并重新加入构建列表即可；模板本身没有对 Tenfold 的反向引用。

## 注意

- `Assets/Levels/Tenfold/TenfoldPost.asset` 中若干 PostProcessing profile 引用的 GUID 在原模板里也不存在（历史遗留），不影响打开；后续迭代时可重新指定。
- `Deliveries/` 交付物目录共约 2.2G，已纳入版本库；其中 7 个原视频（单个 100–251 MB）超过 GitHub 100 MB 文件限制，已无损分段为 `<名称>.partNN.mp4`（每段 ≤ 41 MB），拼接即可还原：`cat Decade.part*.mp4 > Decade.mp4`。
