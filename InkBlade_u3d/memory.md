# 《墨刃》项目记忆

Unity 编码前读完本页，再定位[开发文档](开发文档.md)的阶段和条款。操作步骤看[工程说明](README.md)，历史参数与素材映射按需查[接入备忘](接入备忘.md)。

## 当前接续

- **截至 2026-12-14，P3-01 待手测复核。** 修复后的 [Play Mode 回归](records/testing/evidence/2026-12-14-p3-01-combo-and-pose.txt)已通过。上次用户手测 `TEST-P3-01-HANDS-ON` 仍记为失败。按[换装步骤](README.md#p3-01-三种武器与连段)复核通用待机、大刀两段、双刃五段、跑停身高及蓄力命中，复用原 ID 追加结果。
- 接下来按 [P3-02](开发文档.md#蓄力)核对三档提示、移速、护甲、覆盖与位移。大刀和双刃蓄力图已绑定，独立特效与完整判定待验。[高风险复核](架构审查.md#复核进展)已覆盖固定帧输入和剑气。保留 v1.5 玩法。
- [D-03 双端构建](records/testing/evidence/2026-12-03-d-03-build-source.txt)及实机有独立记录。旧迁移包与各阶段手测按[测试记录](testing.md)逐 ID 查最新状态，不用新包或自动结果覆盖。
- [版本表](record.md#版本管理方案)中的 `unity-v0.1.0` 是修复前快照。[GitHub 匿名克隆验证](records/testing/evidence/2026-12-15-github-restore.txt)已通过。接续使用 main，恢复前核对提交号与标签。

## 当前约定

- 主工程在 `InkBlade_u3d/`。按 v1.5 和 P0–P9 顺序推进，每个里程碑应能亲手复现。改基线先列条款、原因、效果、受影响阶段及测试，取得用户确认后再改版本。
- 工程 `0.1.0` 锁定 Unity 中国版 `2022.3.62f3c1`、内置渲染管线、Input System `1.14.2`、2D Sprite `1.0.0`。桌面使用 Mono，场景顺序为 Entry → Practice。macOS、Windows x64 分别记录构建和实机运行。
- [InkBlade.Combat](Assets/Scripts/Combat/InkBlade.Combat.asmdef) 保持纯 C#、60 Hz、无引擎引用。Unity 采集输入、呈现场景并构建。角色与武器分开调参，停止播放后修改、重进验证。只读 Loadout 与其他字段的读取时机见[审查](架构审查.md#standards)。
- `Player` 脚底决定位置和排序，Y 越小越靠前，`Body` 显示高度。1280×720 参考构图，100 参考像素为 1 世界单位。素材 PPU 单独校准。
- [WeaponInput](Assets/Scripts/Combat/WeaponInput.cs) 处理三把武器 3／2／5 段、30／15／8 帧手动窗口和每个非终段一次点按缓存。[TrainingTarget](Assets/Scripts/Combat/TrainingTarget.cs) 统一处理受击和能量。训练靶默认倒地后下一逻辑帧回满。
- 旧版默认入口为 [main_win32.cpp](../InkBlade_c++/src/main_win32.cpp)。引用旧数值时核对 `Characters`、`Weapons`、`WeaponTunings` 及其调用处。`config/` 下的 JSON 随包复制。
- 临时 Unity 工程随本次验证清理。先把结果和必要证据归档到主工程，再确认验证进程已结束，按完整路径移除 Hub 入口并删除本次创建的临时工程目录。最后核对这些入口和目录已移除。
- P2-04 使用 [Input Settings](Assets/Input/InkBladeSettings.asset) 的固定帧更新，保留同帧按钮顺序。剑气从[纯 C# 轨迹](Assets/Scripts/Combat/LongswordSwordQi.cs)的世界坐标起点发出，不读取 Body 缩放。变更后运行[场景回归](testing.md#固定帧场景回归)。

## 已验收素材接入

- 生成人物待机、跑步或复用骨架先读[素材生成记忆](ArtSource/素材生成记忆.md)。接入动作读[逐套映射与锚点](接入备忘.md#已验收素材接入)。画面锚点用于取样与特效定位，命中框、反击窗口与击退参数按规则配置。
- 保留六帧跑步和通用待机。长剑地面每个姿势槽占两个逻辑帧，空中图避免重复抬升。大刀用 V3，双刃原稿 193 PPU、运行时 170 PPU，腾空图已有高度偏移。

## 决策记录

按主题查原始 DEC 编号。箭头表示明确替代关系，阶段内增补按日期对照基线。

| 范围 | 决定与索引 |
| --- | --- |
| [11 月 · 工程](records/decisions/2026-11.jsonl) | DEC-001 至 003 基线、双端与记录。DEC-004 → DEC-005 编辑器。DEC-006 分层。DEC-008 临时工程。 |
| [11 月 · 练习场](records/decisions/2026-11.jsonl) | DEC-007 构图。DEC-009 跳跃。DEC-010 → DEC-012 跑步。DEC-011 闪避。DEC-013 早期练习靶。 |
| [12 月 · P2](records/decisions/2026-12.jsonl) | DEC-014 至 016 攻防素材与动作。DEC-017 → DEC-018 接段与前移。DEC-019 至 022 半速、回满、剑气、受击与能量。 |
| [12 月 · P3](records/decisions/2026-12.jsonl) | DEC-023 至 025 大刀、双刃与蓄力素材。DEC-026 至 027 共用输入、待机及配准。DEC-028 审查和回归流程。DEC-029 [公开仓库与版本标签](record.md#版本管理方案)。DEC-030 固定帧输入与剑气轨迹。 |

确认后原地更新对应约定，并在[决策目录](records/decisions/)追加一行。字段为 `id`、`date`、`decision`、`reason`，可附 `refs`。新决定取代旧决定时用 `supersedes` 指向旧 ID。相关取舍也可关联[复盘](retrospective.md)。

## 记录约定

各类记录存于 `records/<类别>/YYYY-MM.jsonl`，按 `date`（`YYYY-MM-DD`）归入对应月份。UTF-8，每行一个 JSON 对象，末尾保留换行。详细证据用 `refs` 数组引用，相对路径以 `InkBlade_u3d/` 为起点。

按[审查和验收流程](testing.md#审查和验收流程)选择回归范围。动手实验写[学习笔记](learning.md)，里程碑结束写[复盘](retrospective.md)，临时问题记[开发记录](record.md)。
