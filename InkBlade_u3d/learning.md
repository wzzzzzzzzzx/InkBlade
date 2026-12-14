# 《墨刃》Unity 学习笔记

在[学习目录](records/learning/)按[记录约定](memory.md#记录约定)记录动手实验。写明 `id`、`date`、`phase`、`topic`、`status`（待实践／已实践）和 `goal`。完成后复用实验 ID 追加 `version`、`steps`、`observation`（现象及解释）、`reproduction`（能否独立复做），有依据或疑问时补 `refs` 或 `next`。

## 入门概念

- **Scene** 保存场景对象。用竹林背景、角色和相机搭一个练习场。
- **GameObject / Component** 表示对象及其能力。给角色添加 Sprite Renderer，观察游戏视图的变化。
- **Inspector** 查看并修改选中项的属性。改角色渲染层级或移动速度，运行后对照。
- **Sprite** 是用于显示 2D 图像的资源。导入透明角色 PNG，检查轮廓与脚底锚点。
- **Prefab** 保存可复用的对象及组件配置。修改预制件，观察多个场景中的实例。
- **Build Settings** 管理平台和构建设置。将同一场景加入 Windows 和 macOS 构建，比较运行结果。

[Unity Learn · 2D Essentials](https://learn.unity.com/pathway/unity-essentials/unit/2d-essentials) · [精灵导入](https://docs.unity3d.com/2022.3/Documentation/Manual/TextureTypes.html) · [构建设置](https://docs.unity3d.com/2022.3/Documentation/Manual/BuildSettings.html)
