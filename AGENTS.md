# 墨刃工作区

- **Unity 编码前**，先完整阅读 [项目记忆](InkBlade_u3d/memory.md)，再定位[开发文档](InkBlade_u3d/开发文档.md)的阶段和条款编号。按基线顺序实现与验收。涉及基线变更时，先按文档的变更规则取得用户确认。
- **Unity 实现**放在 `InkBlade_u3d/`。涉及旧版行为或素材时，从 `InkBlade_c++/` 查阅原始依据。
- **审查与回归**按[审查和验收流程](InkBlade_u3d/testing.md#审查和验收流程)选择检查。工程约定和条款行为分别审查，涉及规则、配置或角色图时可从工作区根运行 `python3 InkBlade_u3d/Tools/check.py`。区分自动回归、场景验证和用户手测。
- **完成验证后**，按[测试记录](InkBlade_u3d/testing.md)的格式追加结果和证据。动手实验后更新[学习笔记](InkBlade_u3d/learning.md)，里程碑结束后写[复盘](InkBlade_u3d/retrospective.md)。
- **确认会影响后续编码的决定后**，更新[项目记忆](InkBlade_u3d/memory.md)的对应条目并追加决策记录。
