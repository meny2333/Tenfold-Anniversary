# Canterlot Agent Coordination

This project is being repaired through parallel Codex sessions. The primary agent is a coordinator only: it assigns work, monitors agents, controls Unity process serialization, and reports evidence. It must not directly edit implementation files for the active Canterlot task.

> **用户决定（2026-12-06，本任务生效）**：Canterlot 验收任务改由单一会话直接实现。对本次任务，上面「coordinator only / must not directly edit implementation files」以及下文第 1 条、第 3 条的「designated build owner」、Task Boundaries 中按角色限制写入的条款**暂停执行**；执行会话可以直接修改实现文件、运行 `UnityDLMTP`、做验收，不需要再向用户或转述会话申请授权。其余约束继续有效：一次只跑一个 `UnityDLMTP`、保护 `Assets/#Template` 等受保护内容、不覆盖已有证据、截图 900px 且 <1MB。其他任务不受本段影响。

## Shared Workspace

- Project root: `/home/meny/Code/DLMTP-Template`
- Unity executable: `/home/meny/Unity/Hub/Editor/6000.3.23f1/Editor/UnityDLMTP`
- Reference source: `/run/media/meny/HIKSEMI/lose/canterlot_project/canterlot_game.blend`
- Reference video: `/run/media/meny/HIKSEMI/lose/canterlot_project/renders/canterlot_720p30_20261007_withaudio.mp4`

## Coordination Rules

1. The primary agent only dispatches, monitors, and validates reported evidence. It does not make implementation edits for this task.
2. Codex sessions must work from the project root and must state `pwd` before editing.
3. Never run two `UnityDLMTP` processes at once. Static audits may run in parallel; clean builds, scene generation, and runtime reviews are serialized through one designated build owner.
4. Before a Unity run, use `pgrep -x UnityDLMTP`; do not use a broad command-line match that catches the checking shell itself.
5. Do not reset, revert, or delete unrelated user changes. Do not overwrite existing evidence; write new evidence under `/tmp/opencode/` with a distinct task name.
6. Every implementation task must report changed files, command exit codes, log paths, and visual evidence. Screenshots supplied for review must be resized to 900px wide and remain below 1 MB.
7. A claim is not accepted from object counts alone. Camera.Render pixels, exact frame/time mapping, or a reproducible runtime assertion is required.
8. User hard constraint: do not modify original template code, including `Assets/#Template/**`, the original NoteReader, or template editing tools. Do not modify Player, input, AutoPlay, Guidance, or level-state flow for this level. Prefer the original components and this level's scene configuration. The only current exception is to precisely revert this round's known `SetAutoPlay` and `ChartTurnTrack` changes to their verified backups; no future change to those files is allowed without explicit user authorization.

## Task Boundaries

- **Camera owner**: may edit only camera cut/correction/review files. Must preserve the Blender cut at source frame 2012 -> Unity `67.033333s`, verify user frame 4077 (`67.95s`), and protect the 100s `CamFollow_Base` pose.
- **Subtitle owner**: may edit only `CanterlotSubtitles.cs`, `CanterlotSubtitleBuilder.cs`, `CanterlotObjectiveReview.cs`, and a subtitle-only diagnostic. Must guarantee one presenter, active-camera binding, and visible unoccluded 6815 text in the final Camera.Render image.
- **Evidence owner**: read-only for implementation files. It audits 6000 M5 tail pixels, 7353 printed-image pixels, and existing material/shader evidence. It may add a separate diagnostic only when requested and must not start Unity while the build owner is active.
- **Harmony owner**: read-only unless explicitly reassigned. It audits the independent D rig, six sectors/gems, closed rim/center, source-object suppression window, and Player-bound beam endpoint tests.
- **Build owner**: the only session allowed to run clean `CanterlotCinematicBuilder.Build`, `CanterlotObjectiveReview.Run`, `CanterlotCameraBoundaryReview.Run`, or `RunProbeTask2`. It must wait for all other Unity processes to exit and publish the resulting logs.

## Magic Effect Color

- 所有魔法能量及光效统一使用粉色，默认色值 `#FF80BF`；新增或修改的魔法光束、光晕、粒子、魔法边缘和照片魔法效果均须遵循。
- 白色闪白转场除外；不得为统一魔法颜色而改变照片、宝石、建筑等实体固有色，或受保护的 M5／照片材质映射。

## Protected Results

- Do not modify `CanterlotCamFollow.anim`, `CanterlotExposure.anim`, `burn_curves.json`, or the established M5 tail/photo material mappings without direct evidence.
- Preserve the protected probe points `60/68/100/123/152/155` within the active task tolerance.
- Cloth remains a source-data blocker unless a matching Blender cache/version is found; do not fake Cloth with exposure, tint, or hidden objects.
