# PonyMagic 边缘湍流效果

面向静态 `MeshFilter` 网格的可复用魔法效果。默认 `ScreenSpace` 路径定义为 RoBorg mlp-magic 的原样 `Transform` 加本项目兼容派生版 `Glow`：`DLMTP/PonyMagic/RoBorgGlowCompat`。`PonyMagicRoBorgBridge` 负责 mask/深度数据适配、全模型 body 覆盖和最终合成；上游原始 `Hidden/MlpMagic/Glow` 仍保留且不改写。`LegacyFresnel` 继续作为旧 Fresnel 网格轮廓的兼容模式。

当前适用范围仍是静态 Mesh 与 Built-in Render Pipeline。Play Mode 和 Standalone 构建尚未测试。2026-11-29 的最终 aggregate 已完成 Editor/Built-in `Camera.Render` 验收：wrapper/Unity 退出码均为 `0`，`report.json pass=true`，build/reuse/harmony/occlusion/upstream/integration 均为 true。该结论不外推到 Play Mode、Standalone 或未测试平台。旧实现的验证记录仍不作为本次 RoBorg 路径的验收结果。

整模型 body 覆盖和边缘湍流由屏幕空间路径生成，不会把模型本身变成 BillBoard，也不等同于完整 Toon 材质。现有 Standard 测试材质只用于验证接入与渲染链路，不能当作完整 Toon 材质方案。`BillBoard` 附加层的主作用仅是能量碎片：通用 `PonyMagicEdge.prefab` 当前默认 `6`，整组 `PonyMagicHarmony.prefab` 当前默认 `0`。若最终资产默认值发生变化，以最终资产为准。

## 快速查看

- 单 Mesh：`Assets/Effects/PonyMagic/Demo/PonyMagicEdgeDemo.unity`
- 和谐之元整组：`Assets/Effects/PonyMagic/Demo/PonyMagicHarmonyDemo.unity`
- 通用 Prefab：`Assets/Effects/PonyMagic/Prefabs/PonyMagicEdge.prefab`
- 整组 Prefab：`Assets/Effects/PonyMagic/Prefabs/PonyMagicHarmony.prefab`

进入 Play Mode 或据此判定通过前，应先查看当前 build 的 shader 编译和 `Camera.Render` 报告。

## RoBorg 接入

默认 `Render Mode=ScreenSpace`、`Use RoBorg Glow=true`。实际接入关系如下：

1. `Hidden/MlpMagic/Transform`：保持 vendor 原样，用于 mask 与 mask depth 的同步扭曲。
2. `DLMTP/PonyMagic/RoBorgGlowCompat`：由上游 `Hidden/MlpMagic/Glow` 按 P0 兼容改动派生，生成 glow 结果；adapter 固定 `_UseInnerGradient=0`。原始 `Hidden/MlpMagic/Glow` 仍保留在 vendor 目录，但不再是默认目标路径。
3. `DLMTP/PonyMagic/RoBorgBridge`：将 R 通道 coverage、G 通道 linear eye depth 转换为上游所需的二值 mask 与 raw depth；复制场景 raw depth；最后把上游 `_GlowTex` 与全模型 body 覆盖按预乘 alpha 合成。

Bridge 的四个 pass 依次为：

- Pass 0：旧 `_MagicMask`/`_MainTex` 转为白/黑 mask。
- Pass 1：同一 mask 的深度转为 raw depth。
- Pass 2：复制 `_CameraDepthTexture` 的 raw depth。
- Pass 3：合成上游 glow 与全模型 body，并使用未扭曲 mask depth 做额外遮挡保护。

上游 `CameraEffect.cs`、`MaskCamera.cs` 仅作为来源参考保留，未直接挂载到运行场景。上游流程依赖 `Magic=True` 材质或 replacement-shader 路径，而当前组件要支持任意静态 `MeshFilter`，不能要求用户替换原材质；同时多相机 RenderTexture 的尺寸变化、注册和释放由 adapter 统一管理。因此目标运行结构由 adapter 组织 vendor Transform、兼容派生 Glow 和 bridge。

## 目标绑定

ScreenSpace 和 LegacyFresnel 都以静态 `MeshFilter.sharedMesh` 为目标。默认 `Auto Find Target` 会从组件自身及子层级收集有效的 `MeshFilter` / `MeshRenderer`，并保持自动 Cube 换 Mesh 和整组目标的行为：

- 自动目标发现和 `includeChildMeshes=true` 的默认行为不变。
- `SetTargetRoot(Transform)` 用于整组目标；`BoundTargetMeshCount` 返回当前绑定数量。
- `SetTarget(...)` 用于显式单 Mesh；不需要再次调用 `Rebuild()`。
- 整组路径的 `BoundTargetRenderer` 可能为 `null`，应以 `BoundTargetMeshCount` 和实际渲染结果判断。
- 源对象的 `sharedMesh`、`sharedMaterial` 和材质颜色不会被改写。
- `SkinnedMeshRenderer` 尚未纳入当前路径；动画目标需要先转换为静态 Mesh。

效果组件自身或子层级中放置静态 `MeshFilter` / `MeshRenderer` 即可；不需要额外生成 `PonyMagic_Edge_Layer_*` 轮廓层。

## 当前参数映射

RoBorg 路径下，Inspector 参数到 vendor Transform 的当前映射为：

- `Speed` → `_Speed = speed * 12`
- `Noise Scale` → `_Frequency = noiseScale * 10`
- `Screen Breakup` → `_Amplitude = screenBreakup * 0.01`

上游 Glow 的 `glowWidth` 固定为 `0.02`，当前没有对应的 Inspector 宽度控制。`Screen Edge Width`、`Screen Edge Softness`、`Screen Noise Scale`、`Screen Filament Density` 和 `Screen Filament Width` 等旧 ScreenEdge 参数只对 `useRoBorgGlow=false` 的旧回退路径有效，不会改变 RoBorg Transform/Glow 的轮廓宽度或噪声采样。

RoBorg 路径仍使用以下通用参数：

- `Magic Color`、`Hot Color`：生成渐变并控制主体/高光颜色。
- `Intensity`、`Opacity`：整体强度与透明度。
- `Body Opacity`：bridge 的全模型 body 覆盖强度，默认 `0.28`。
- `Body Intensity`：body 内部亮度，默认 `0.35`。
- `Mask Depth Bias`：body 和额外遮挡保护的深度偏移。

`Billboard Count`、`Billboard Size` 和 `Billboard Spill` 只控制可选的 BillBoard 能量碎片；将 `Billboard Count` 设为 `0` 可关闭该附加层。BillBoard 不属于上游 Glow 本体，也不负责整模型覆盖或边缘湍流。

## 运行接口

运行时批量配置保持原接口：

```csharp
effect.Configure(
    primaryColor,
    highlightColor,
    strength,
    width,
    animationSpeed,
    noiseScale,
    seed);
```

主要操作与状态：

- 操作：`SetTarget(...)`、`SetTargetRoot(Transform)`、`Configure(...)`、`SetIntensity(float)`、`Rebuild()`。
- 状态：`IsBuilt`、`ActiveLayerCount`、`BoundTargetRenderer`、`BoundTargetMeshCount`、`UsesRoBorgGlow`。
- RoBorg shader 状态：`ActiveRoBorgTransformShaderName`、`ActiveRoBorgGlowShaderName`、`ActiveRoBorgBridgeShaderName`。

`ActiveLayerCount` 在 ScreenSpace 模式中应为 `0`。相机禁用、销毁或分辨率变化时，adapter 负责移除 CommandBuffer、重建或释放自有 RenderTexture，并保持多实例隔离。

## 当前验收状态

RoBorg P0 路径已完成 **Editor/Built-in 本轮验收**，最终证据目录为：

- `/tmp/opencode/pony_magic_roborg_compat_p0_aggregate_20261129_1710_2747074`
- `EXIT_CODES.json`：wrapper `0`、Unity `0`、aggregate `true`
- `report.json`：`pass=true`；build/reuse/harmony/occlusion/upstream/integration 全部为 true
- P0 Reuse：`returnVsCubeChangedPixels=0`，`autoDetectPass=true`，`billboardPass=true`，`cleanupComplete=true`
- Integration：`usesRoBorgGlowCompat=true`、active Glow shader 为 `DLMTP/PonyMagic/RoBorgGlowCompat`、serialized references 与 active shader names 均匹配
- Shader：0 error；兼容派生 Glow 保留 1 条来自上游代码的 line 174 `getDistance` potentially uninitialized warning
- 独立哈希：受保护文件 `107/107`，vendor 导入 `35/35`
- Harmony body coverage：`30984/31054 = 99.7746%`，方法为 mask R > 127、3px 半径 7x7 全真腐蚀、RGB 最大通道差 >= 8
- 900px 视觉证据：`evidence900/`，6 张图像，均宽 900 且低于 1 MB
- 独立审计：`MAGIC_USAGE_DOCS_INDEPENDENT_AUDIT.md`
- 完整任务报告：`FINAL_REPORT.md`

以下边界仍未覆盖：Play Mode、Standalone、动态 `SkinnedMeshRenderer`、未测试平台，以及把 Editor `Camera.Render` 结果当作完整 Toon 材质验收。此前旧 ScreenSpace/Fresnel 实现的报告、像素数和 CLI 结果也不作为本次 RoBorg 接入的通过证据。

## 相关资源

- 组件与 adapter：`Assets/Effects/PonyMagic/Runtime/PonyMagicEdgeEffect.cs`
- Builder：`Assets/Effects/PonyMagic/Editor/PonyMagicBuilder.cs`
- RoBorg bridge：`Assets/Effects/PonyMagic/Shaders/PonyMagicRoBorgBridge.shader`
- Vendor Transform：`Assets/RoBorg/MlpMagic/Shaders/Transform.shader`
- 兼容派生 Glow：`Assets/Effects/PonyMagic/Shaders/PonyMagicRoBorgGlowCompat.shader`
- 原始 Vendor Glow（保留、非默认）：`Assets/RoBorg/MlpMagic/Shaders/Glow.shader`
- 来源与导入记录：`Assets/Effects/PonyMagic/ThirdParty/RoBorg-mlp-magic.md`
- 上游 README：`Assets/Effects/PonyMagic/ThirdParty/README.upstream.md`
- 可选 BillBoard shader：`Assets/Effects/PonyMagic/Shaders/PonyMagicBillboard.shader`
