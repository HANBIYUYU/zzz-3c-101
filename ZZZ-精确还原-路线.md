# ZZZ 3C 系统 · 精确还原路线

> 目标：**按原项目的架构、类名、数据流重写这套 3C 系统**，不是做一个「类似的」动作 demo。
>
> 与前一份《4 小时垂直切片》的区别：那份为了一个下午能跑，砍掉了 FSM、SO 数据层、Cinemachine、Timeline；这份不砍任何东西。

---

## 0. 先把代价摆在明面上

| 项 | 数字 |
|---|---|
| 原项目 C# 文件 | 100 个 |
| 代码行数 | 7,255 行 |
| 状态机状态（移动 + 连招） | 约 20 个 |
| ScriptableObject 数据类 | 13 个 |
| 动画资源 | 440 MB |
| 预估总工时 | **60–80 小时**（含调试，每周 10 小时 ≈ 2 个月） |

精确还原不是抄代码：**你要按原项目的类结构一个文件一个文件写出来**，每写一个都要知道它为什么存在。抄一遍 7000 行只会得到 7000 行看不懂的代码。

---

## 1. 必须先定的一个决定：编辑器版本

**结论：移植版（Unity 6.6），不换编辑器。**

> ⚠️ 本节已按实测改写。原先我写的「CM3 断裂式改动、逐行对照失效」**是错的**：Cinemachine 3.1.8 至今保留 `CinemachineVirtualCamera` / `CinemachineTransposer` / `CinemachineFramingTransposer` / `CinemachineCollider` / `CinemachineDollyCart` 等兼容类（在 `Runtime/Deprecated/`，`[Obsolete]` 是**警告不是错误**），`CinemachineStateDrivenCamera` 更是**完全没有废弃**。详见 §7.1 的实测证据。

移植版要改的只有三件事：

| 项 | 改动量 |
|---|---|
| `using Cinemachine;` → `using Unity.Cinemachine;` | 5 个相机文件各一行 |
| 字段名去掉 `m_` 前缀 | 少量 |
| 旧类产生的 Obsolete 警告 | 接受，先跑通 |

URP 层面：项目 100 个脚本里**没有任何一处使用 URP API**，代码零改动；材质 shader GUID 不变、Volume 后处理框架不变。实测 `URPGenshinToon` 在 URP 17.6 下无编译错误。

画面差异只来自 URP 管线资产的默认值（HDR / MSAA / Render Scale / 阴影距离 / 附加光数量），抄一遍参数即可对齐——不是「自动一样」，是「抄 6–8 个参数后一样」。

---

## 2. P0 · 环境复原（1 小时）

> ⚠️ **移植版修订**：本节按 2022.3 写的是「从原项目复制环境」；移植版改为**在当前 Unity 6 工程上补齐**，见文末 **§7.2**。

2022.3.62f3 没有 URP 3D 模板（只有 2D / 3D / Universal 2D），所以**不从模板建**，而是从原项目复制环境——这样包版本、层、标签、物理矩阵、URP 资产、材质、shader 全部与原件一致，这才是「精确」。

### 2.1 新建目录

```
F:\UnityPrograms\ZZZ-Rebuild
```

### 2.2 复制（**必须连 `.meta`**）

| 复制 | 源 | 说明 |
|---|---|---|
| 包清单 | `zzzdemo...\Packages\` | 整个目录，锁死版本 |
| 工程设置 | `zzzdemo...\ProjectSettings\` | 层、标签、物理、PlayerSettings |
| 美术 | `Assets\Animation\` (440 MB) | 动画 |
| | `Assets\Modle\` (95 MB) | 模型 |
| | `Assets\Audio\` (38 MB) | 音频 |
| | `Assets\Third Parts\` (184 MB) | VFX / UI 包 |
| | `Assets\Font\` | 字体 |
| | `Assets\Shader\` | 含 `URPGenshinToon` |
| | `Assets\TextMesh Pro\` | TMP 资源 |
| | `Assets\Fog\` | 大气雾 |
| | `Assets\Setting\`、`Assets\Settings\` | 含 URP 管线资产、后处理 profile |

### 2.3 不复制（这些是你后面要自己重建的）

| 不复制 | 原因 |
|---|---|
| `Assets\Scripts\` | **全部代码由你写** |
| `Assets\Prefabs\` | 引用旧脚本，过来就是 Missing Script |
| `Assets\Scenes\` | 场景要自己搭 |
| `Assets\TimeLine\` | 演出资产，P11 重建 |
| `Assets\Editor\` | 两个编辑器工具引用运行时脚本，P12 再写 |
| `Assets\Unity.VisualScripting.Generated\` | 43 MB 过期节点库，让 Unity 自己重建 |
| `Library\`、`Logs\`、`Temp\` | 缓存 |

### 2.4 验收

- 用 2022.3.62f3 打开，Console 无红色报错
- `Project Settings > Tags and Layers` 里能看到 `Ground / Wall / Player / Enemy / Environment / Post_Process`
- 空场景能进 Play

---

## 3. 十四个阶段（按依赖排序）

每阶段的「原项目文件」就是你写作时的参照物。**建议顺序：先读完全部相关文件 → 关掉 → 自己默写 → 卡住了再回头看**。

### P1 · 输入层（2 小时）

| 原项目文件 | 要点 |
|---|---|
| `Assets\Scripts\Input\CharacterInput.inputactions` | 2 个 Map / 17 个 Action |
| `Input\CharacterInput.cs`、`CharacterInputSystem.cs` | 生成类 + 封装层 |

**验收**：15 个动作全部能在 Console 打出值；切人技能（SwitchSkill 的 L/R）也通。

**坑**：`CharacterInput.inputactions` 的 Map 名是 `Player` 和 `SwitchSkill`，代码里 `FindAction("Player/Movement")` 的路径必须一致。

### P2 · 移动基座（3 小时）

| 原项目文件 | 要点 |
|---|---|
| `Character\Base\CharacterMoveControllerBase.cs` | 根运动 + 位移抽象基类 |
| `FSM\Characters\Player\Player.cs` | 角色总入口，持有两个状态机 |
| `FSM\Characters\Player\State Machine\OnAnimationTranslation.cs` | 动画驱动位移 |
| `...\OnAnimationExitEvent.cs` | 动画事件出口 |

**验收**：角色沿动画的根运动移动，转向跟随。

**坑**：根运动与 CharacterController 混用时，位移要乘 `Time.deltaTime` 且在 `OnAnimatorMove` 里取 `deltaPosition`。

### P3 · FSM 内核（2 小时）

| 原项目文件 | 要点 |
|---|---|
| `FSM\StateMachine\IState.cs` | 泛型接口 `IState<TOwner>` |
| `FSM\StateMachine\StateMachine.cs` | 泛型基类，缓存状态字典 |

**验收**：写一个两状态的最小示例能切换（别接角色，单独测）。

**坑**：原项目用 `Dictionary<Type, IState>` 缓存，`ChangeState` 里做 `OnExit/OnEnter` 顺序，顺序错了会出现一帧的状态残留。

### P4 · 移动状态机（6 小时）

| 原项目文件 | 状态 |
|---|---|
| `...\State Machine\Movement\PlayerMovementStateMachine.cs` | 主机 |
| `States\PlayerMovementState.cs`、`PlayerMovementNullState.cs` | 基类 / 空状态 |
| `States\GroundStates\PlayerIdlingState.cs` | 待机 |
| `...\GroundStates\Moving\PlayerWalkingState.cs` | 走 |
| `...\PlayerRunningState.cs` / `PlayerSprintingState.cs` | 跑 / 冲刺 |
| `...\PlayerDashingState.cs` / `PlayerDashBackingState.cs` | 闪避 |
| `...\PlayerReturnRunState.cs` | 收招回跑 |
| `...\PlayerOnSwitchState.cs` / `PlayerOnSwitchOutState.cs` | 切人进出 |
| `Data\States\PlayerStateReusableDate.cs`、`PlayerComboReusableData.cs` | 复用数据 |

**验收**：Idle ↔ Walk ↔ Run ↔ Sprint ↔ Dash 全通，手感参数可在 SO 里调。

### P5 · 数据层（ScriptableObject）（4 小时）

| 原项目文件 |
|---|
| `...\Data\ScriptableObject\PlayerData\PlayerSO.cs` |
| `PlayerIdleData.cs` / `PlayerMovementData.cs` / `PlayerRotationDate.cs` |
| `Grounded\Moveing\PlayerWalkData.cs` / `PlayerRunData.cs` / `PlayerSprintData.cs` / `PlayerDashData.cs` / `PlayerReturnRunData.cs` |
| `Comboed\Combo\PlayerComboData.cs` / `PlayerComboSOData.cs` / `PlayerEnemyDetectionData.cs` |
| `Data\PlayerCameraRecenteringData\PlayerCameraRecenteringData.cs` |

**验收**：6 个角色的 `Player(xxx).asset` 能建出来（对应 P0 复制来的 `Assets\ScriptableObject` 目录结构）。

### P6 · 连招状态机（6 小时）

| 原项目文件 |
|---|
| `FSM\...\State Machine\Combo\CharacterComboBase.cs`、`CharacterCombo.cs` |
| `PlayerComboStateMachine.cs`、`States\PlayerComboState.cs` |
| `States\ComboStates\PlayerATKIngState.cs`、`PlayerSkillState.cs`、`PlayerNullState.cs` |
| `ScriptableObject\ComboData\ComboData.cs`、`ComboContainerData.cs` |
| 9 套资产：每角色 `Normal_1..5 / Skill / Rush_ATK / FinishSkill / QTE` |

**验收**：安比 5 段普攻 + 技能派生 + 输入缓冲 + 打断，数据全部来自 SO。

### P7 · 工具层（6 小时）

| 原项目文件 | 用途 |
|---|---|
| `Tool\Unilts\Tools\Singleton\Singleton.cs`、`SingletonNonMono.cs` | 单例 |
| `Tool\TimerManager\GameTimer.cs`、`TimerManager.cs` | 计时器 |
| `Tool\EventManager\GameEventsManager.cs`、`CharacterEventHandler.cs` | 事件总线 |
| `Tool\BindableProperty\BindableProperty.cs` | 数据绑定 |
| `Tool\GameBlackboard\GameBlackboard.cs` | 共享数据 |
| `Tool\Unilts\ExpandClass\ExpandClass.cs`、`DevelopmentToos.cs` | 扩展方法 |
| `Tool\VFX_Tool\CameraHitFeel.cs`、`VFXManager.cs` | 顿帧 / 震屏 / 特效全局 |

**验收**：攻击命中能触发事件 → 顿帧 + 震屏 + 特效播放。

### P8 · 血量与受击（3 小时）

`Health\CharacterHealthBase.cs`、`CharacterHealthData.cs`、`CharacterHealthInfo.cs`、`CharacterHeath.cs`

**验收**：扣血、受击动画、死亡事件。

### P9 · 相机（6 小时）

| 原项目文件 | 用途 |
|---|---|
| `Cam\TP_CameraController.cs`、`TP_CameraController_Pus.cs` | 第三人称主相机 |
| `Cam\Camera\CameraController.cs`、`CharacterEasyMove.cs` | 轨道相机变体 |
| `Cam\CameraRecentering\PlayerCameraUtility.cs` | 镜头回正 |
| `Cam\Camera_ZoomController.cs`、`CameraHideCursor.cs` | 缩放 / 光标 |
| `Cam\CameraSwitcher.cs` | **Cinemachine 切人 / 技能镜头切换** |
| `Prefabs\镜头\*.prefab` | 9 个相机预制体（全局第三人称、切人、各角色 State-Driven / Dolly） |

**验收**：能自动切到「安比大招 State-Driven 相机」再切回；移动时镜头水平居中。

### P10 · 切人（4 小时）

`Character\SwitchCharacter\SwitchCharacter.cs` + P4 的 `PlayerOnSwitchState` / `PlayerOnSwitchOutState` + `UI\SwitchTime\SwitchTimeUI.cs`

**验收**：1/2/3 切人，切人时有镜头移动 + 语音 + 入场动画。

### P11 · Timeline 演出（4 小时）

`Tool\TimelineManager\TimelineItem.cs`、`TimelineManager.cs` + 8 条 playable（`安比大招轨道动画`、`可琳连携轨道动画` 等）

**验收**：按 Q 播完一次大招特写。

### P12 · 音效 / 特效池（5 小时）

`Tool\PoolManager\GamePoolManager.cs`、`PoolItemBase.cs`、`SFX_PoolManager\*`、`VFX_PoolManager\*`、`AudioManager\AudioSO\*`、`Assets\Editor\CreateSoundPoolItem.cs`、`CreateComboPoolTool.cs`

**验收**：连招每段有音效；特效从池里取，不 GC。

### P13 · 敌人 AI + UI（5 小时）

`AI\CharacterManager.cs`、`UI\UIManager.cs`、`IUI.cs`、`StateBar\*`、`CountDown\*`

**验收**：敌人能被锁定、扣血、死亡；血条跟随。

### P14 · 收尾（3 小时）

打包、Profiler、Frame Debugger、整理目录。

---

## 4. 怎么判断「还原正确」

| 检查点 | 对照方法 |
|---|---|
| 文件数与类名 | 你的 `Scripts` 目录应该和原项目**一一对应**（可以少，不能多出没来历的类） |
| 状态数 | 移动 10 个 + 连招 4 个 |
| SO 资产数 | 每角色 9 套 ComboData + 1 个 ComboContainer |
| 命名空间 | `GGG.Tool`、`TPS`、`HuHu` 等原项目用的命名空间，能对上就说明结构对 |
| 行为 | 用原项目跑一遍对照：同样的输入 → 同样的表现 |

---

## 5. Godot 对照（保留）

| Godot | Unity / 本项目 |
|---|---|
| Scene / instantiate | Prefab |
| 自定义 Resource | ScriptableObject（P5 就是整个数据层） |
| `_process` / `_physics_process` | `Update` / `FixedUpdate` / `OnAnimatorMove` |
| AnimationTree 状态机 | **本项目不用 Animator 状态机做逻辑**，用 C# 的 `IState`/`StateMachine`，Animator 只负责播片段 |
| InputMap | Input Actions（P1） |
| Autoload + signal | EventManager / GameBlackboard（P7） |
| Camera2D / 插件相机 | Cinemachine 2.x（P9） |
| AnimationPlayer 时间轴 | Timeline（P11） |

---

## 6. 节奏建议

- 每个阶段单独开一次会话，**先读原项目文件，再关掉自己写**
- 每阶段结束提交一次 commit，message 写「P3: FSM core」
- 卡住超过 20 分钟就贴报错，不要硬磕
- 建议顺序不要改：P4/P5 互相依赖，P6 依赖 P3+P5，P9 必须在 P10 之前

---

## 7. 移植版调整（2026-11-29 修订）

### 7.1 实测结论（Cinemachine 3.1.8 源码 + URP 17.6 + 你的工程日志）

| 检查项 | 结论 | 证据 |
|---|---|---|
| `CinemachineVirtualCamera` 是否还在 | **在**，`[Obsolete]` 警告级 | `Runtime/Deprecated/CinemachineVirtualCamera.cs` |
| `CinemachineTransposer` / `FramingTransposer` / `Collider` / `DollyCart` | **都在** `Runtime/Deprecated/` | 同上目录 |
| `CinemachineStateDrivenCamera` | **未废弃**，正常支持 | `Runtime/Behaviours/`，继承 `CinemachineCameraManagerBase` |
| `CinemachineBrain` / `CinemachinePOV` / `CinemachineInputProvider` / `CinemachineImpulseSource` | **都在** | 已逐个确认 |
| `GetCinemachineComponent<T>()` | **仍在** | CM3 自己的升级工具都在用 |
| 命名空间 | `Cinemachine` → `Unity.Cinemachine` | 兼容类也在新命名空间 |
| 官方迁移文档 | 升级后「should more or less run as before, using the obsolete classes」 | `Documentation~/CinemachineUpgradeFrom2.md` |
| 项目代码用到的 CM API | 5 个文件：`CameraSwitcher.cs`、`Camera_ZoomController.cs`、`PlayerCameraUtility.cs`、`SwitchCharacter.cs`、`CameraHitFeel.cs` | 全量扫描 |
| 项目代码用到的 URP API | **0 处** | 全量扫描 100 个脚本 |
| `URPGenshinToon` 在 URP 17.6 | 无编译错误 | 工程 `Editor.log` 搜索 0 命中 |

**注意**：官方文档同时提醒「兼容类可能在未来版本移除」，并建议尽快迁到 `CinemachineCamera` 新 API。所以策略是：**先用兼容类跑通并逐行对照，全部完成后再决定是否迁移**。

### 7.2 P0（移植版）

在现有工程 `F:\UnityPrograms\从零到一复刻绝区零3c系统` 上继续，不新建。

1. **补齐素材**（连 `.meta` 从原项目复制）：`Audio`、`Third Parts`、`Font`、`Fog`、`Setting`、`Settings`、`TextMesh Pro`（`Shader` 与 `Modle\安比`、`Animation\安比` 已拷）
2. **装包**（Package Manager → Add package by name）：
   - `com.unity.cinemachine` → 3.1.8
   - `com.unity.timeline` → Unity 6 对应版本
   - TMP 已并入 `com.unity.ugui 2.6`，不用单独装
3. **补工程设置**：从原项目复制 `ProjectSettings/TagManager.asset`（层：`Ground / Wall / Player / Enemy / Environment / Post_Process`）
4. **对齐 URP 参数**（决定画面是否「一样」）：对照原项目 `URP-Balanced.asset` / `URP-HighFidelity.asset`，把 HDR、MSAA、Render Scale、阴影距离与级联、附加光数量抄到你工程当前画质等级的 `PC_RPAsset`
5. **验收**：Console 无红错；空场景进 Play 正常

### 7.3 P9（相机）策略

- 代码按 CM2 写法写（`CinemachineVirtualCamera`、`CinemachineStateDrivenCamera`、`GetCinemachineComponent`），头部加 `using Unity.Cinemachine;`
- 出现 Obsolete 警告属正常，先跑通逻辑
- 9 个相机预制体**直接在 CM3 编辑器里搭**（你不是从 CM2 数据迁移，不需要跑 Upgrader）
- 全部阶段完成后，再评估是否把相机迁到 `CinemachineCamera` + `CinemachineFollow` 新 API

### 7.4 工时

| 项 | 2022.3 版 | 移植版 |
|---|---|---|
| 环境准备 | 1 h（重建） | 0.5 h（补素材 + 装包） |
| 相机阶段 | 6 h | 7 h（+1 h 处理 CM 差异与参数对齐） |
| 合计 | 60–80 h | **60–80 h**（基本持平） |

### 7.5 对照方式（移植版唯一真正损失的东西）

| 阶段 | 能否逐行对照原项目 |
|---|---|
| P1–P8、P10–P14 | ✅ 可以，这些代码不碰 CM / URP API |
| P9 相机 | ⚠️ 只能按「行为 + 参数」对照，`using` 与字段名有机械差异 |

原项目用 2022.3 跑起来当视觉基准，效果对齐随时可比。
