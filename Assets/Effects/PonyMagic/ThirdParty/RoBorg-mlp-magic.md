# RoBorg mlp-magic 来源记录

## 来源

- 仓库：https://github.com/RoBorg/mlp-magic.git
- 提交：`74f1c931089cce507e2e8b60608453c09453375e`
- 上游 README：`README.upstream.md`，按该提交原样保存
- 上游 README SHA-256：`ee8c489d196a53edf43234bafa1c600d86edb94d4d9d8e64d225ce5679b86e51`

## 导入范围

导入目标为 `Assets/RoBorg/MlpMagic`，共 35 个文件，保持上游相对路径与文件字节内容，并保留对应 Unity `.meta` 文件：

- `Scripts`：`CameraEffect.cs`、`MaskCamera.cs`
- `Shaders`：`Composite`、`DepthBuffer`、`Glow`、`Replace`、`Replaceable`、`Transform`
- `Materials`：`Sparkle.mat`
- `Textures`：`sparkle-1.png`、`sparkle-2.png`、`sparkle-3.png`
- `Examples`：`magic.png`、`magic2.png`
- 上述目录及文件的 Unity `.meta` 文件

导入时排除 Demo 场景、Luna 资源、`MagicGlow.mat`、`Rotate.cs`、`example.jpg`、其他 Examples 资源、ProjectSettings 和 Packages。

## 本项目中的归属与派生使用

默认 PonyMagic 屏幕空间路径以原样 vendor `Transform` 配合本项目派生 shader `DLMTP/PonyMagic/RoBorgGlowCompat` 为目标。派生 shader 位于：

- `Assets/Effects/PonyMagic/Shaders/PonyMagicRoBorgGlowCompat.shader`
- 上游来源：`Assets/RoBorg/MlpMagic/Shaders/Glow.shader`
- 上游仓库：`https://github.com/RoBorg/mlp-magic.git`
- 上游提交：`74f1c931089cce507e2e8b60608453c09453375e`
- 上游原始 shader 名称：`Hidden/MlpMagic/Glow`
- 本地派生 shader 名称：`DLMTP/PonyMagic/RoBorgGlowCompat`

P0 派生差异只有以下内容，glow 算法、`0.02` 宽度、mip 搜索、结构体布局和精度类型均未改变：

1. 增加本项目来源/P0 说明头。
2. 将 shader 名称从 `Hidden/MlpMagic/Glow` 改为 `DLMTP/PonyMagic/RoBorgGlowCompat`。
3. 增加 `#pragma target 3.0`。
4. `_MaskDepthBuffer` 的 `tex2D` 改为显式 LOD 0 的 `tex2Dlod`。
5. `_SceneDepthBuffer` 的 `tex2D` 改为显式 LOD 0 的 `tex2Dlod`。
6. `_MagicGradientTex` 的 `tex2D` 改为显式 LOD 0 的 `tex2Dlod`。

原始 `Assets/RoBorg/MlpMagic/Shaders/Glow.shader` 和对应 `.meta` 继续保留，作为上游来源与对照，不被派生版覆盖。原始 Glow SHA-256 保持 `f1421852d88894ebe6ca8782ff953ad960ddb9ac9158f26e4a4f57f6cb61aee5`，兼容派生版 SHA-256 为 `af152a637b376d355bee051b0f72e775ac02b295c6ccb13c60897807d77d4cd6`。

2026-11-29 的最终 aggregate 已完成 Editor/Built-in 验收：

- 证据目录：`/tmp/opencode/pony_magic_roborg_compat_p0_aggregate_20261129_1710_2747074`
- wrapper/Unity 退出码：`0/0`；`report.json pass=true`
- Integration：`usesRoBorgGlowCompat=true`，active Glow shader 名称为 `DLMTP/PonyMagic/RoBorgGlowCompat`
- Shader 编译：0 error；兼容派生 Glow 保留 1 条 line 174 `getDistance` potentially uninitialized warning，来自上游算法代码
- 独立审计：受保护文件 `107/107`、vendor 导入 `35/35`
- 任务报告：`FINAL_REPORT.md`

该验收只覆盖当前静态 Mesh / Built-in Editor `Camera.Render` 路径；Play Mode、Standalone 和未测试平台不能据此宣称通过。

## 许可证状态

该提交的上游根目录未提供 `LICENSE`、`LICENSE.md` 或 `LICENSE.txt`。本记录只陈述这一事实，不据此推断任何授权、许可或再分发条件。
