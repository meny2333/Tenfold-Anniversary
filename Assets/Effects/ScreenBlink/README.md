# Screen Blink 测试场景

这是一个可播放的屏幕眨眼测试场景，效果由相机上的 `ScreenBlinkController` 实现，环境与 UGUI 控件在 Play 时由 `ScreenBlinkDemoBootstrap` / `ScreenBlinkDemoUI` 生成。

## 打开与操作

- 场景：`Assets/Effects/ScreenBlink/Demo/ScreenBlinkDemo.unity`
- 打开场景后按 Play。默认开启自动眨眼；`AUTO CYCLE` 切换自动/手动，`BLINK ONCE` 触发一次眨眼，`SLOW-MO` 切换 0.25x 慢速，`CLOSURE` 滑块直接控制眼睑闭合。
- 手动把滑块拉到全闭时控件会保留，便于拖回；自动眨眼全闭时控件立即隐藏，睁开后恢复。

## 菜单

- `Tools/Screen Blink/Build Demo Scene`：重建完整演示场景（builder 会生成大房间和 UGUI 层级）。
- `Tools/Screen Blink/Render Verification`：运行 Editor 离屏像素/时序验收；实际菜单名为 `Render Verification`。

## 来源

- 上游：`Sajmon101/Eye-Shader`，MIT License，固定提交 `26be11b6970a520d3ba5c1c2b20181dd18b78f04`。
- 来源与许可证记录：`ThirdParty/Eye-Shader/SOURCE.md`、`LICENSE.txt`，上游摘录为 `Wirl.upstream.txt`、`AddWirl.upstream.txt`。

## 验收状态

离线 runtime/editor C# 编译已通过（exit 0，产物在 `/tmp/opencode/screen_blink_finalize_*/`）。**Unity 运行、Play Mode 和 Camera.Render 像素验收尚未执行、未验收**：当前环境 Unity 启动被许可证/readonly database/display 阻塞，不能用离线编译或对象数量替代运行时证据。
