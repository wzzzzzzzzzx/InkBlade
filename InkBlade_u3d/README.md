# 《墨刃》Unity 工程

P0-01 工程版本为 `0.1.0`，使用 Unity 中国版 `2022.3.62f3c1`、内置渲染管线和 Input System `1.14.2`。包版本由 [manifest.json](Packages/manifest.json) 和 [packages-lock.json](Packages/packages-lock.json) 固定。[Unity 中国编辑器下载](https://unity.cn/tuanjie/releases) · [Input System 1.14 文档](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.14/manual/index.html)

[项目记忆](memory.md) · [快速回归](testing.md#快速回归) · [美术与手感复核](testing.md#美术与手感复核) · [P0 至 P3-01 审查](架构审查.md)

[版本表与恢复](record.md#版本管理方案) · [固定帧场景回归](testing.md#固定帧场景回归)

## 在 Mac 上打开

1. 在 Unity Hub 安装并激活 `2022.3.62f3c1`。Apple Silicon Mac 选 ARM64 编辑器。需要从 Mac 构建 Windows 包时，安装同版本的 Windows Build Support (Mono)。
2. 在 Hub 用 **Add project from disk** 添加 `InkBlade_u3d`，等待包导入和脚本编译。
3. 打开 [Entry.unity](Assets/Scenes/Entry.unity)，清空 Console，再进入 Play Mode。确认 Hierarchy 切到 `Practice`，Game 视图可见竹林、地面和角色，Console 无错误。
4. 单击 Game 视图，按 W、A、S、D 移动凌霜，松开后停在当前位置。停止播放，关闭并重新打开工程，重复第 3、4 步。

也可以直接打开 [Practice.unity](Assets/Scenes/Practice.unity) 编辑和运行练习场。正交相机在 `Main Camera` 上。把 Game 视图设为 16:9，然后在 Inspector 将相机的 **Size** 从 `3.6` 改为 `4.5` 并运行，观察可见范围，再把数值改回 `3.6`。

## D-01 精灵导入实验

打开 [SpriteImportLab.unity](Assets/Scenes/SpriteImportLab.unity)，将 Game 视图设为 **16:9** 后进入 Play Mode。相机内能看到竹林、地面和凌霜。选中 Hierarchy 中的 `Lingshuang`，在开启 **Gizmos** 的 Scene 视图中查看靴底的青色十字。

| 精灵 | 导入设置 | 排序图层 |
| --- | --- | --- |
| `BambooMoonBackdrop` | 竹林月夜原图的上部，Multiple，100 PPU | D-01 Background |
| `LingshuangIdle` | 凌霜待机原图，Single，256 PPU，保留 PNG 透明通道 | D-01 Character |
| `BambooMoonForeground` | 同一张竹林图底部 115 像素，Multiple，100 PPU | D-01 Foreground |

两张 PNG 沿用 C++ 归档的原始像素。出处为[凌霜待机图](../InkBlade_c++/assets/art/characters/lingshuang/sprites/body/idle_01.png)和[竹林月夜原图](../InkBlade_c++/assets/art/backgrounds/bamboo_moon/concept/bamboo_moon_background_concept.png)。

1. **排序对照。** 播放时选中 `Lingshuang`。在 **Sprite Renderer → Sorting Layer** 选 `D-01 Background`，将 **Order in Layer** 设为 `-1`。凌霜会被背景挡住。恢复 `D-01 Character` 和 `0` 后，角色重新出现。对照两次 Game 视图截图。
2. **锚点对照。** 停止播放，选中 [LingshuangIdle.png](Assets/Sprites/SpriteImportLab/LingshuangIdle.png)，在 **Sprite Editor** 里把 Pivot 临时设为 **Center** 并 **Apply**。保持场景中角色的 Transform 坐标，进入 Play Mode，观察站姿下沉和近景遮挡。停止播放后将 Pivot 恢复为 **Custom**，填入距左下角 `(381, 74)` 像素，或归一化坐标 `(0.49609375, 0.09635417)`，再 **Apply** 并复测。导入设置会保存到 `.meta`，实验结束请确认自定义锚点已恢复。

## 输入与构建

[InkBlade.inputactions](Assets/Input/InkBlade.inputactions) 的 `Gameplay` 动作表绑定了 WASD、Space、Shift、鼠标左键、G、F 和 V。[工程输入设置](Assets/Input/InkBladeSettings.asset)使用 Process Events In Fixed Update，按时间戳在 60 Hz 固定帧前分发事件。当前练习场使用 WASD 走位、Space 跳跃、Shift 闪避、左键平 A 或蓄力、G 振刀。

在 **File → Build Settings** 选择 **Windows, Mac, Linux**，将 **Target Platform** 切到所需平台，并在 **Scenes In Build** 中依次启用 `Entry` 和 `Practice`。Mac 本机验证可选 **Apple silicon**，Windows 构建选 **Intel 64-bit**。构建菜单读取当前平台设置，并使用这份场景列表。

| 目标 | 编辑器菜单 | 产物 |
| --- | --- | --- |
| macOS | InkBlade → Build → macOS | `Builds/macOS/InkBlade.app` |
| Windows x64 | InkBlade → Build → Windows x64 | `Builds/Windows/InkBlade.exe` 和同目录数据 |

Play Mode、打包和实机结果分别记入[测试记录](records/testing/2026-11.jsonl)。

## P0-02 职责与调参入口

| 职责 | 工程入口 |
| --- | --- |
| 场景、键鼠采集和画面反馈 | [Practice.unity](Assets/Scenes/Practice.unity)、[InkBlade.inputactions](Assets/Input/InkBlade.inputactions)、[PracticeMovement.cs](Assets/Scripts/PracticeMovement.cs) |
| 精灵导入与排序实验 | [SpriteImportLab.unity](Assets/Scenes/SpriteImportLab.unity) |
| 角色与武器的 Inspector 配置 | [角色资产](Assets/Data/Characters/)、[武器资产](Assets/Data/Weapons/) |
| 纯 C# 配置与后续战斗规则 | [InkBlade.Combat 程序集](Assets/Scripts/Combat/InkBlade.Combat.asmdef) |

Unity 侧管理场景、输入、画面、动画、音频和构建。规则程序集开启 **No Engine References**，目前提供独立的角色、武器定义和由两者组成的只读 `FighterLoadout`。状态、计时、资源、命中和胜负规则从各自的阶段接入这个程序集。

打开 `Practice`，在 Hierarchy 中选择 `Practice Loadout`。Inspector 里的 **Character** 和 **Weapon** 分别指向可编辑资产。场景启动时，组件把资产值读入 `PracticeLoadout.Loadout`，这一份数据在本次运行期间保持固定。初始搭配是凌霜和长剑。角色配置的生命上限、攻击系数取自 [P4 角色表](开发文档.md#p4--三名角色技能与战斗资源)，武器的普攻首段倍率取自 [P3 平 A 表](开发文档.md#平a与振刀)。

可在 Edit Mode 把 **Weapon** 换成 `Broadsword`。在武器资产中能看到首段倍率为 `1.3`，当前角色仍是凌霜。重新进入 Play Mode 后，同一练习场会读取新组合。实验后可把武器换回 `Longsword`。从 Project 窗口的 **Create → InkBlade** 菜单可创建新的角色或武器配置资产。

## P1-01 竹林练习场

在 [Practice.unity](Assets/Scenes/Practice.unity) 进入 Play Mode 后，A／D 控制左右，W／S 控制走向远处或近处。两键斜走的总速度与单键相同。朝向跟随最近一次横向输入，纯纵深移动和停下时保留朝向。素心固定在场内，供遮挡对照。

1. 按住四个方向直到角色分别停在四条边，再试 `W+D` 和 `S+A`。在 **Player → Practice Movement** 可查看速度与脚底坐标边界。
2. 凌霜靠近素心时，先按 W 走到远侧，再横向经过她。按 S 走到近侧，从反方向再经过一次。脚底越靠近画面下方，角色越靠前绘制。
3. 将 Game 视图依次切到 16:9、4:3 和宽屏比例。画面始终完整显示 16:9 场地，宽高比不同的窗口会在两侧或上下留边，移动提示贴在场地左上角。

场地采用 1280×720 参考构图，100 参考像素对应 1 世界单位。参考地面线在距底边约 150 像素处，世界 Y 为 `-2.10`。脚底可移动范围为 X `[-5.52, 5.52]`、Y `[-2.90, -1.70]`。`Practice.unity` 当前保存的 **Move Speed** 为 `4 单位/秒`。场地范围和速度可在场景中调节，走位规则由纯 C# 的 [ArenaMovement](Assets/Scripts/Combat/ArenaMovement.cs) 执行。场景沿用 D-01 的竹林与凌霜。遮挡参照使用重绘的[素心待机图](Assets/Sprites/Practice/SuxinIdle.png)，导入锚点为距左下角 `(496, 82)` 像素，PPU 为 `683`；[旧图](../InkBlade_c++/assets/art/characters/suxin/sprites/body/idle_01.png)仍保存在归档中。见[新旧图同镜头对照](records/testing/evidence/2026-11-23-suxin-idle.txt)。

如果要复做速度实验，先记下 **Move Speed** 的当前值，再进入 Play Mode 记录从同一起点到场地右边的用时。停止播放后把速度改为当前值的一半，重新进入 Play Mode 计时。实验结束后停止播放并恢复实验前的值。自动验证结果和三个窗口尺寸的截图见[验证记录](records/testing/evidence/2026-11-23-p1-01.txt)。

## P1-02 跳跃

在 [Practice](Assets/Scenes/Practice.unity) 的 Game 视图中按 **Space**。凌霜的身体抬升，地面阴影留在脚底投影处。继续按 WASD 可以移动地面投影。腾空时依旧按地面投影决定角色遮挡。地面移动默认播放六帧跑步循环，腾空切换跳跃立绘，落地缓冲持续 6 个逻辑帧。

跳跃由 [ArenaJump](Assets/Scripts/Combat/ArenaJump.cs) 每个固定帧推进。默认高度为 `2.00` 世界单位，对应 200 参考像素。在 60 Hz 下第 20 帧到达最高点，第 36 帧落地，全程约 `0.60` 秒。

1. 先走到远侧，松开 WASD 后按住 Space，观察跳一次并落回原地。走到近侧再试一次。
2. 空中松开 Space 再按下，观察当前轨迹继续。落地后松开并重新按下，开始下一跳。
3. 体验高度调参时，先记下 **Player → Practice Movement → Jump Height** 的当前值。停止播放，将 `2.00` 改为 `1.00` 后复测，观察最高点变化，结束后恢复原值。

计时、输入和遮挡结果见[自动验证记录](records/testing/evidence/2026-11-24-p1-02.txt)。

### 跑步动画回滚

停止 Play Mode，在 `Practice` 场景选中 **Player → Practice Movement**。默认勾选 **Use Six Frame Run**，每步「触地 → 承重 → 后蹬」停留 110、150、100 ms，左右两步合计 0.72 秒。取消勾选即恢复原来的 **Run First / Run Second** 两帧循环（8 张／秒）。保存场景即可保留选择。切换只影响跑步表现；原闪避图和位移、跳跃、闪避、脚底排序不变。

按住 A 或 D 观察跑步，再边走边按 Space、Shift，观察跑步与跳跃、闪避的切换。见[两套跑步模式的同镜头对照](records/testing/evidence/2026-11-26-lingshuang-six-run-cycle.txt)。复用骨架或生成新角色素材前读[素材生成记忆](ArtSource/素材生成记忆.md)。

## P1-03 闪避与体力

在 [Practice](Assets/Scenes/Practice.unity) 的 Game 视图中按左或右 **Shift**。与 WASD 同按时沿按键方向闪避，斜向的总距离同样是 `1.20` 单位。松开方向键再按 Shift 会向角色背后撤步，并保留原朝向。腾空时闪避沿地面投影移动，跳跃高度继续按独立的时序结算。

闪避持续 11 个逻辑帧，前 7 帧的半透明姿态对应无敌窗口，第 8 帧恢复普通状态透明度。位移在场地边界停止。体力上限为 100，每次闪避消耗 25。闪避最后一帧结束后等 30 帧（0.5 秒），随后每帧回 0.25 点，即每秒 15 点。练习场左上角显示实时体力。

1. 试 `W+D+Shift`，再松开方向键按 Shift，比较斜向闪避与后撤。长按 Shift 只触发一次，松开后可重新按下。
2. 观察体力下降。在恢复前用完体力后再按 Shift，角色会留在当前位置。贴边向外闪避时，脚底位置受场地边界限制。
3. 可在停止播放后选中 **Player → Practice Movement → Dodge action**。把 **Dodge Invulnerable Frames** 从 `7` 改为 `6` 或 `8` 做逐帧对照，完成后恢复原值。

[ArenaDodge](Assets/Scripts/Combat/ArenaDodge.cs) 提供无敌窗口状态。第 7／8 帧的受击对照见 P2-03。[P1-03 验证记录](records/testing/evidence/2026-11-24-p1-03.txt)

## D-02 长剑练习

1. 打开 [Entry](Assets/Scenes/Entry.unity) 进入 Play Mode。也可以直接播放 [Practice](Assets/Scenes/Practice.unity)。从出生点点一下鼠标左键，右上角显示 **MISS**，靶子仍有 **1000 HP**。
2. 按 **D** 向素心训练靶走，约一秒后松开，站在她左侧并面向她。点一下鼠标左键，凌霜挥剑，靶子闪红，右上角显示 **HIT -115**，靶子剩 **885 HP**。按 **S** 错开脚底纵深，再试一次会打空。轻点并松开会出一剑。长按后松手的操作见 P2-02。
3. 亲手调参时，先停止播放。在 Project 中选中 [Longsword.asset](Assets/Data/Weapons/Longsword.asset)，把 Inspector 中的 **First Normal Attack Multiplier** 从 `1` 改成 `1.2`。重新播放后按第 2 步打中一剑，核对 **HIT -138** 和 **862 HP**。长剑倍率提高 20%，所以单次扣血为 115 × 1.2 = 138。停止播放并将倍率恢复为 `1`。

首段普攻以 60 Hz 结算，起手 10 帧、判定 6 帧、后摇 20 帧，每剑最多击中一次。默认横向触及距离为 `1.52` 世界单位，脚底纵深容差为 `0.35`。训练靶归零后在下一逻辑帧回满，可继续攻击。此操作使用 `Practice Loadout` 中的长剑配置。

凌霜横斩用 [已验收素材](ArtSource/Characters/Lingshuang/Longsword/README.md) 的 6 张关键图和 7 张补间覆盖 18 个姿势槽。每槽播放两个逻辑帧，第 37 帧可以接段。可在 **Player → Practice Attack → Strike Frames** 查看顺序。

[新版复测记录](records/testing/evidence/2026-12-02-d-02-slash.txt) · [向右命中](records/testing/evidence/2026-12-02-d-02-slash-hit-right.png) · [向左命中](records/testing/evidence/2026-12-02-d-02-slash-hit-left.png) · [打空画面](records/testing/evidence/2026-12-02-d-02-slash-miss.png) · [首版验证记录](records/testing/evidence/2026-11-26-d-02.txt)

## P2-01 动作状态与计时

在 **Main Camera → Practice Viewport** 勾选 **Show Action State**，Game 视图左上角会显示当前动作、阶段和帧号。长剑首段第 1–10 帧为起手、第 11–16 帧为活跃、第 17–36 帧为后摇。每段对同一个目标结算一次，新动作的各段独立记录命中。

**Depth Reference → Practice Target → Refill After Knockdown** 默认开启。最后一击保留扣血提示，靶子在下一逻辑帧回到满血。要验收回合结束，可以关闭该选项，击倒后观察 **TARGET DOWN** 和凌霜收势后的 **Finished**，重新播放开始下一轮。

亲手验证距离时，从出生点按 D 约 0.9 秒，停在训练靶左侧。用默认 **Reach 1.52** 命中一剑，观察 **HIT -115**。停止播放后将 **Player → Practice Attack → Reach** 改为 **0.50**，再从同样的站位攻击，观察 **MISS**。完成后恢复 **1.52**。

[动作规则](Assets/Scripts/Combat/FighterActions.cs) · [分段判定](Assets/Scripts/Combat/ArenaAttackSegment.cs) · [复测记录](records/testing/evidence/2026-12-04-p2-01.txt) · [活跃帧截图](records/testing/evidence/2026-12-04-p2-01-active.png) · [回合结束截图](records/testing/evidence/2026-12-04-p2-01-round.png)

## P2-02 基础键鼠

| 操作 | 练习场反馈 |
| --- | --- |
| 地面轻点左键 | 松手出横斩。在横斩或返斩动作中再次轻点并松手，会在收招后自动接下一段。每段只缓存一次。收招后 30 帧（0.50 秒）内也能手动接段，过期后从横斩开始。 |
| 按住左键后松手 | 长剑以 0.5、1.0、1.5 秒进一、二、三档。达到门槛后松手释放最高到达档位。低于一档时按平 A 处理。 |
| Space 跳起后点左键 | 凌霜下劈，脚底投影继续按原跳跃轨迹计时。 |
| G | 振刀第 3–12 帧为有效窗口，之后卸架回到待机。 |
| 平 A、蓄力释放或跳 A 后摇期间按 Shift | 体力足够时闪避。落地收势也可用 Shift 取消。 |

在 **Main Camera → Practice Viewport** 勾选 **Show Action State**，便可看到动作帧和接段倒计时。靠近训练靶先轻点一剑，应扣 **115** 点。重新进入场景，原地按住左键直到显示二档再松手，应扣 **276** 点。再对照起手时按 Shift 和收势时按 Shift 的区别。

在 **Player → Practice Attack → Longsword Startup Advance** 可调整三段起手前移的总距离。横斩 **Slash Advance** 为 `0.08`，返斩 **Reverse Slash Advance** 为 `0.12`，重劈 **Heavy Chop Advance** 为 `0.18`，单位均为世界单位。朝向和场地边界决定实际位置变化，同纵深且在面前的训练靶会截停前移。可松开方向键，在空处完成三段普攻并对照 Player 的 X 坐标。

三段地面平 A 按美术预览的 ½× 播放，横斩 36 帧、返斩 32 帧、重劈 48 帧。起手前移、出剑、扣血和收势共用同一时序。剑光随出剑出现，蓄力时剑身聚光随档位增强，蓄力释放第 8 帧从默认姿势的剑尖位置发出剑气。起点按相对脚底的世界单位标定，缩放 Body 不改变判定。沿同一纵深与靶子拉开距离，按住左键 1.5 秒以上再松手，三级剑气接触靶子会扣血并显示 **HIT**。一次释放对同一靶最多扣一次血，剑气飞完且未命中才显示 **MISS**。振刀反击见 P2-03，F/V 的技能和大招在 P4 接入。

[回满与半速复测](records/testing/evidence/2026-12-06-practice-longsword.txt) · [普攻剑光](records/testing/evidence/2026-12-06-longsword-slash.png) · [蓄力聚光](records/testing/evidence/2026-12-06-longsword-charge.png) · [飞行剑气](records/testing/evidence/2026-12-06-longsword-sword-qi.png)

[输入规则](Assets/Scripts/Combat/WeaponInput.cs) · [验收记录](records/testing/evidence/2026-12-04-p2-02.txt) · [接段与前移复测](records/testing/evidence/2026-12-05-longsword-startup-advance.txt) · [二档蓄力](records/testing/evidence/2026-12-04-p2-02-charge.png) · [空中命中](records/testing/evidence/2026-12-04-p2-02-air.png) · [振刀](records/testing/evidence/2026-12-04-p2-02-parry.png)

## P2-03 攻防判定

在 **Main Camera → Practice Viewport** 勾选 **Show Combat Boxes**。青色显示受击框，橙色显示活跃的近身攻击框，紫色显示剑气前缘扫过的区间。地面的轮廓用于核对脚底纵深，抬高的轮廓用于看命中高度。

运行时在 **Depth Reference → Practice Target → Mode** 切换训练靶。它靠近玩家时按固定时序行动。

| 模式 | 练习方式 |
| --- | --- |
| Passive | 验证横斩、击退与剑气。默认横斩扣 115 点，击退 0.18 世界单位。 |
| Normal | 按住左键进一档后承受一剑，观察 **ARMOR** 与扣血。也可用 Shift 对照第 7 帧免伤和第 8 帧受击。 |
| Charge | 靶子提剑释放时按 G，观察 **PARRIED** 和自动反击。把 **Charge Tier** 设为 3，接一剑可观察击飞。 |
| Parry | 用平 A 打断架剑，或让蓄力释放落入架剑活跃帧，观察训练靶自动反击。 |
| Dodge | 对照无敌帧与后续活跃帧的命中结果。 |

训练靶默认在归零后的下一帧回满。关闭 **Refill After Knockdown** 后可验收倒地和回合结束。本场使用长剑规则和固定时序的训练靶。靶子的动作状态用 HUD 和颜色提示。

[攻防规则](Assets/Scripts/Combat/TrainingTarget.cs) · [验收记录](records/testing/evidence/2026-12-09-p2-03.txt) · [判定框](records/testing/evidence/2026-12-09-p2-03-boxes.png) · [振刀](records/testing/evidence/2026-12-09-p2-03-parry.png) · [护甲](records/testing/evidence/2026-12-09-p2-03-armor.png) · [击飞](records/testing/evidence/2026-12-09-p2-03-launch.png)

## P2-04 战斗数据与能量

Practice 的玩家和训练靶各自显示生命值和能量。对象开局满血、能量为 0。每 60 个有效逻辑帧自然增加 2 点能量，上限为 100。一次实际扣血给攻击方加 8 点、受击方加 5 点。护甲受击照常计入。训练靶自动回满时，自身能量重新从 0 开始累积。

大招经 `TrainingTarget.TryStartUltimate` 启动。当前状态允许，且能量达到 100 时，启动成功扣除 100 点。大招输入与角色能量修正在 P4 接入。

本阶段已自行验证纯 C# 规则，并用 Unity 的 30／60／120 Hz 渲染时间步运行同一固定帧输入序列。三组结果一致，接续 P3-01 时可使用同一套命中与能量规则。

[能量与扣血代码](Assets/Scripts/Combat/TrainingTarget.cs) · [验收记录](records/testing/evidence/2026-12-09-p2-04.txt) · [能量条截图](records/testing/evidence/2026-12-09-p2-04-energy.png) · [P3-01 条款](开发文档.md#p3--三种武器与连段)

## P3-01 三种武器与连段

停止播放，在 **Practice Loadout → Weapon** 选择 Longsword、Broadsword 或 DualBlades，再进入 Play Mode。选中 **Main Camera → Practice Viewport → Show Action State** 可查看武器名、阶段和帧号。

| 武器 | 平 A | 接段窗口 | 振刀 |
| --- | --- | --- | --- |
| 长剑 | 横斩 → 返斩 → 重劈 | 30 帧 | 10 帧，突刺反击 |
| 大刀 | 斜劈 → 砸地 | 15 帧，砸地可打到身侧和背后 | 8 帧，重劈反击 |
| 双刃 | 右斩 → 左斩 → 双斩 → 旋斩 → 穿刺 | 8 帧，穿刺默认前移 0.55 世界单位。反击或三级蓄力后可接首段 | 12 帧，交叉反击 |

三把武器都可以在非终段动作中轻点一次左键，收招后自动接下一段。同一段多点几次只缓存一次。可在大刀斜劈或双刃前四段的动作中试按，收招后也可在表中的窗口内手动接段。切换武器后，起始和收招后的待机使用凌霜的通用待机图。

在 Project 选中对应 **Weapon Tuning** 资产，可调整各段起手、活跃、后摇、范围、击退和姿势。首段伤害使用 **First Normal Attack Multiplier**，后续段使用 **Followup Multipliers**。长剑默认范围和起手前移沿用 **Player → Practice Attack** 的设置，各段可配置自己的范围。调整后重新进入 Play Mode 读取配置。

复做范围对照时选大刀，站在距靶约 1.1 世界单位处。用 **Normals → Element 0 → Reach** 的默认值 1.72 挥一剑，再停止播放改为 0.45 并从同一位置复测，最后恢复 1.72。大刀与双刃的架剑、反击复用各自已验收的持刀和攻击姿势。完整蓄力覆盖与特效属于 P3-02。

三把武器的连段与一档蓄力命中、待机切换和双刃导入配准已在 Play Mode 复测。

[武器配置代码](Assets/Scripts/Configuration/WeaponTuning.cs) · [初次规则验收](records/testing/evidence/2026-12-14-p3-01.txt) · [手测问题复测](records/testing/evidence/2026-12-14-p3-01-combo-and-pose.txt)
