# 从 0 到可玩：安比垂直切片（4 小时）

> 目标：**一个下午**，用最新版 Unity 从头做出「第三人称角色能跑、能转向、能打 3 段连击、有相机跟随和打击感」的可玩切片。
>
> 这份手册给的是**步骤 + 骨架 + 验收**。代码留了 TODO 的地方，需要你自己想清楚再写——那正是学习发生的地方。

---

## 0. 先说清楚范围

**这次能做完的（约 4 小时）**

- 新建 Unity 6 URP 工程
- 导入安比模型 + 动画
- 地面 + 光照 + 后处理
- 输入系统（移动 / 视角 / 冲刺 / 攻击）
- CharacterController 移动 + 相机相对转向
- Animator：Idle/Walk/Run 混合 + 3 段攻击
- 手写 3 段连击（含预输入）
- 第三人称轨道相机
- 顿帧 + 震屏

**这次不做的（以后每个约 1–2 小时）**

敌人 AI、切人系统、Timeline 大招、技能特效池、UI 血条、音频池。

> 参考项目 `zzzdemo-source-code-master` 全程**只读**，当答案册用。里面的代码不是教材（有 `Move（弃用）`、重复的 `CharacterCombo`、43 MB 没用的 Visual Scripting 节点库），学思路，别学组织方式。

---

## 0.5 这份手册和原项目的对应关系（出处对照）

每个说法都标了来源，四种关系：**照搬**（原样用原项目的）、**同构**（按原项目同类实现重写）、**简化**（原项目有更重的方案，本次裁剪）、**改名**（语义对应但命名不同）。

| 手册内容 | 原项目出处 | 关系 |
|---|---|---|
| 素材路径 `Modle\安比`、`Animation\安比` | 项目实际目录 | 照搬 |
| 移动 11 个 / 攻击 27 个 clip 的名字 | `安比移动.fbx.meta`、`安比攻击.fbx.meta` | 照搬 |
| `URPGenshinToon` 二次元描边 shader | `Assets\Shader\二次元\UnityGenshinToonShader-main`（guid `dbfab398…`） | 照搬 |
| 后处理 = SampleSceneProfile（Bloom/Vignette/MotionBlur/Tonemapping） | `NO1.unity` 的 Global Volume 引用的就是它 | 照搬 |
| 4 个输入动作 Move/Look/Sprint/Attack | `CharacterInput.inputactions` 的 15 个动作 | 改名：`Movement→Move`、`CameraLook→Look`、`Run→Sprint`、`L_AtK→Attack` |
| CharacterController + 手写速度 | README「CharacterController 下的 Move」 | 简化：去掉 `OnAnimationTranslation` 的根运动，手册里标注为调优项 |
| 手写第三人称相机（yaw/pitch/限角/距离/平滑） | `Cam\TP_CameraController.cs` | 同构 |
| 3 段连击用 `animator.Play()` | `PlayerComboStateMachine` + `IState` + `ScriptableObject` 连招数据 | 简化：把 FSM 压成 3 个状态 + 输入缓冲 |
| Cinemachine（切人 / 技能特写 / Dolly） | `CameraSwitcher.cs` + `Prefabs\镜头\*State-Driven Camera*` | 不在本次范围（第 11 节列为下一步） |

**为什么不直接抄原项目代码**：它是有 `Move（弃用）` 目录、同名类两份、43 MB 无用 Visual Scripting 数据的能跑但非教材工程；直接抄会在 4 小时里卡在 Cinemachine 2→3 的 API 断裂、FSM 十几个类互相引用、15 个输入动作配不齐上。**素材和配置照搬，代码按教学节奏重写。**

---

## 1. 建工程（15 分钟）

1. Unity Hub → New project
2. 编辑器选 **6000.6.9f1**（最新那个）
3. 模板选 **Universal 3D**（内部是 `com.unity.template.urp-blank` 17.2.6）
4. 路径：`F:\UnityPrograms\从零到一复刻绝区零3c系统`
5. 创建后，在 `Assets` 下建目录：

```
Assets/_Project/
├── Art/Anby/          # 模型、动画、材质
├── Input/             # .inputactions
├── Scenes/            # 场景
├── Scripts/           # 代码
└── Settings/          # 材质、后处理
```

> 下划线开头的 `_Project` 是社区习惯：把自己做的东西和最外层第三方资源分开。

6. 版本管理（可选但强烈建议）：在工程根目录 `git init`，`.gitignore` 用 `Unity` 模板（`Library/`、`Temp/`、`Logs/`、`obj/` 都不能提交）。

**验收**：Hub 里能看到这个工程，打开后 Console 无红色报错。

---

## 2. 导入素材（20 分钟）

只复制**两个文件夹**，必须连 `.meta` 一起复制（`.meta` 里存着 GUID，动画和材质的引用全靠它）：

```
源：F:\UnityPrograms\zzzdemo-source-code-master\Assets\Modle\安比
目标：F:\UnityPrograms\从零到一复刻绝区零3c系统\Assets\_Project\Art\Anby\Model

源：F:\UnityPrograms\zzzdemo-source-code-master\Assets\Animation\安比
目标：F:\UnityPrograms\从零到一复刻绝区零3c系统\Assets\_Project\Art\Anby\Animation

源：F:\UnityPrograms\zzzdemo-source-code-master\Assets\Shader\二次元\UnityGenshinToonShader-main
目标：F:\UnityPrograms\从零到一复刻绝区零3c系统\Assets\_Project\Art\Anby\Shader
```

第三个是**漏不得的**：安比那 5 个材质用的不是 URP 内置 Lit，而是这个自定义二次元描边 shader（`URPGenshinToon`）。不拷过来，材质会找不到 shader 直接变粉。

**不要**复制 `Library`、`ProjectSettings`、`Packages`，也不要复制 Prefabs（那些预制体引用的是旧脚本，过来就是一堆 Missing Script）。

复制完切回 Unity 等导入。**不要改 Rig 设置**——`.meta` 里已经是 **Generic**（不是 Humanoid，ZZZ 提取资源基本都是 Generic），改了反而会出问题。

**验收**：`Assets/_Project/Art/Anby/Model/安比.fbx` 能展开，里面有 `Anbi_Body_D.png` 等贴图；展开 `Animation/安比移动.fbx` 能看到 `Avatar_Female_Size02_Anbi_Ani_Idle` 等 11 个 clip。

### 可能遇到的问题：模型是粉红色

说明材质用的还是旧 URP 的 shader。选中 `Model/安比/Tex/Materials/` 里的每个 `.mat` → Inspector 顶部 Shader 改成 **Universal Render Pipeline/Lit**，再把对应贴图指回去（`_BaseMap`）。

---

## 3. 场景（20 分钟）

1. `File > New Scene`，保存为 `_Project/Scenes/Slice.unity`
2. 删掉默认的 Main Camera（我们后面自己建），保留 Directional Light
3. 建地面：`GameObject > 3D Object > Plane`，Scale 设 `(3, 1, 3)`（30×30 米），材质新建一个灰色
4. 光照：Directional Light 旋转 `(50, -30, 0)`，强度 1
5. 后处理：
   - 建空物体 `PostFX`，加 `Volume` 组件，Mode = Global，新建 Profile
   - Add Override → `Bloom`、`Tonemapping`（ACES）、`Vignette`，各给一点值
6. 渲染管线不用管。Unity 6 的模板把 URP 资产配在 **Project Settings > Quality** 的每个画质等级上（`PC_RPAsset` / `Mobile_RPAsset`），Project Settings > Graphics 里的「Default Render Pipeline」为空是**正常的**，它不是唯一来源。

**验收**：Scene 视图里能看到一块灰色地面和一个有明暗的光照，不是纯灰平涂；选中 `Global Volume`，Volume 组件的 **Profile 不为空**，点开能看到 Bloom / Tonemapping / Vignette 三条 Override。

---

## 4. 输入系统（30 分钟）

这一步是本项目里 Unity 和 Godot 差别最大的地方，值得慢一点。

1. `Assets/_Project/Input` 右键 → `Create > Input Actions`，命名 `PlayerInput`
2. 双击打开，把默认的 Action Map 改名 `Player`
3. 建 4 个 Action：

| Action | 类型 | 绑定 |
|---|---|---|
| Move | Value / Vector2 | 2D Vector Composite：WASD |
| Look | Value / Vector2 | Mouse → Delta |
| Sprint | Button | Left Shift |
| Attack | Button | Mouse Left Button |

4. 保存（右上角 Save Asset）

> **Godot 对照**：这相当于 `Project Settings > Input Map`，但多了「Action → Binding」两层，好处是一个动作可以挂键盘 + 手柄 + 触屏而不改代码。

### 骨架 1：InputReader.cs

作用：把 Input System 的细节挡在门外，其他脚本只跟这个类打交道。

```csharp
using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class InputReader : MonoBehaviour
{
    [SerializeField] private InputActionAsset actions;

    public Vector2 Move { get; private set; }
    public Vector2 Look { get; private set; }
    public bool Sprint { get; private set; }

    /// 攻击按下时触发一次（不是每帧）
    public event Action AttackPressed;

    private InputAction _move, _look, _sprint, _attack;

    private void Awake()
    {
        var map = actions.FindActionMap("Player", true);
        _move   = map.FindAction("Move", true);
        _look   = map.FindAction("Look", true);
        _sprint = map.FindAction("Sprint", true);
        _attack = map.FindAction("Attack", true);

        _attack.performed += _ => AttackPressed?.Invoke();
    }

    private void OnEnable()  => actions.FindActionMap("Player").Enable();
    private void OnDisable() => actions.FindActionMap("Player").Disable();

    private void Update()
    {
        // TODO: 把 Move / Look 读成 Vector2，Sprint 用 IsPressed()
        // 提示：ReadValue<Vector2>()
    }
}
```

**要你自己想清楚的两件事**

- 为什么 `Attack` 用 `performed` 事件而不是每帧读 `IsPressed()`？（提示：连点 vs 按住）
- `Awake` 里 `FindAction` 传 `true` 是什么意思？（找不到就抛异常，比运行时空引用好排查）

**验收**：把 InputReader 挂到一个空物体上，Actions 字段拖入 `PlayerInput` 资产，进 Play，在 `Update` 里 `Debug.Log(Move)`，按 WASD 能看到数值变化。

---

## 5. 移动（45 分钟）

1. 把 `安比.fbx` 拖进场景，位置归零
2. 选中它，Add Component → `CharacterController`：Center `(0, 1, 0)`，Height `1.8`，Radius `0.3`
3. 加 `InputReader`、`PlayerMotor` 组件（InputReader 的 actions 拖入资产）
4. 建个空物体 `CameraPivot`，放角色头部高度，跟着角色走（简单起见先设成角色的子物体，位置 `(0, 1.6, 0)`）

### 骨架 2：PlayerMotor.cs

```csharp
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMotor : MonoBehaviour
{
    [SerializeField] private InputReader input;
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private float walkSpeed = 2f;
    [SerializeField] private float runSpeed   = 6f;
    [SerializeField] private float turnSpeed  = 12f;
    [SerializeField] private float gravity    = -20f;

    private CharacterController _cc;
    private float _verticalVelocity;

    public float CurrentSpeed { get; private set; }
    public bool MovementLocked { get; set; }   // 攻击时由 PlayerCombat 置 true

    private void Awake() => _cc = GetComponent<CharacterController>();

    private void Update()
    {
        Vector3 moveDir = Vector3.zero;
        float targetSpeed = 0f;

        if (!MovementLocked && input.Move.sqrMagnitude > 0.01f)
        {
            // TODO: 用 cameraPivot 的前/右方向把输入的 (x, y) 转成世界方向
            // 关键：投影到水平面（ProjectOnPlane），否则角色会朝着天上走
            // 然后：目标速度 = Sprint ? runSpeed : walkSpeed
            // 然后：用 Quaternion.LookRotation + Slerp 转向
        }

        // 速度平滑，避免瞬间起步
        CurrentSpeed = Mathf.Lerp(CurrentSpeed, targetSpeed, 10f * Time.deltaTime);

        // 重力
        if (_cc.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
        _verticalVelocity += gravity * Time.deltaTime;

        // TODO: 用 _cc.Move 把「水平速度 + 垂直速度」推进去
    }
}
```

**要想清楚的**

- 为什么转向用 `Quaternion.Slerp` 而不是直接 `transform.forward = moveDir`？（瞬间转身会很生硬）
- 为什么 `isGrounded` 时要给一个 `-2f` 的垂直速度？（防止在斜坡上弹跳 / 悬空判定抖动）

**验收**：WASD 能让安比移动、转向，松开立刻停；Shift 明显更快；掉下地面（把 Plane 移走）会下落。

---

## 6. 动画（40 分钟）

### 6.1 建 Animator Controller

1. `_Project/Art/Anby` 右键 → `Create > Animation > Animator Controller`，命名 `Anby`
2. 选中场景里的安比 → Animator 组件的 Controller 拖入 `Anby`
3. 双击打开 Animator 窗口，Parameters 加三个：

| 参数 | 类型 |
|---|---|
| Speed | Float |
| Attack | Trigger（本手册的写法其实用不到，可先不加） |
| ComboIndex | Int |

4. 建一个 **Blend Tree**（Locomotion），双击进去：
   - Blend Type 选 **1D**，Parameter 选 `Speed`
   - 加 3 个 Motion：`Ani_Idle` 阈值 0、`Ani_Walk` 阈值 2、`Ani_Run` 阈值 6
5. 回到基础层，把 Locomotion 设为默认状态

> 动画 clip 在 `Animation/安比移动.fbx` 里：展开 FBX，把 `Avatar_Female_Size02_Anbi_Ani_Idle` 直接拖到 Blend Tree 的 Motion 槽位。

6. **Loop Time**：选中 Idle / Walk / Run 三个 clip，Inspector 里勾上 `Loop Time`（否则只播一次）

### 6.2 建攻击状态

在 Animator 里再建 3 个状态：`Attack1`、`Attack2`、`Attack3`，Motion 分别放：

```
Avatar_Female_Size02_Anbi_Ani_Attack_Normal_01
Avatar_Female_Size02_Anbi_Ani_Attack_Normal_02
Avatar_Female_Size02_Anbi_Ani_Attack_Normal_03
```

**不要连任何 transition。**

> 这是本手册刻意做的教学选择：Animator 的连线适合「状态多、条件复杂」的情况，但 3 段连击是确定性流程，**代码直接 `animator.Play("Attack1")` 更清晰、更好调**。参考项目用了重型状态机，那是为了扩展性，不是唯一解。

### 骨架 3：PlayerAnimator.cs

```csharp
using UnityEngine;

public class PlayerAnimator : MonoBehaviour
{
    private static readonly int SpeedHash = Animator.StringToHash("Speed");

    [SerializeField] private Animator animator;
    [SerializeField] private PlayerMotor motor;

    private void Update()
    {
        // TODO: 把 motor.CurrentSpeed 写给 Speed 参数
    }

    public void PlayAttack(int index)
    {
        // TODO: animator.Play("Attack" + index, 0, 0f)
        // 第三个参数 0f 表示从第 0 秒开始播
    }

    public void PlayLocomotion(float fade = 0.15f)
    {
        animator.CrossFade("Locomotion", fade);
    }

    public AnimatorStateInfo CurrentState => animator.GetCurrentAnimatorStateInfo(0);
}
```

**验收**：进 Play，拖动 Speed 参数滑块，安比在 Idle/Walk/Run 之间平滑切换；手动调 `animator.Play("Attack1")` 能播攻击。

---

## 7. 三段连击（50 分钟）

这是整个下午最有价值的部分：**输入缓冲 + 连段窗口**。

### 骨架 4：PlayerCombat.cs

```csharp
using UnityEngine;

public class PlayerCombat : MonoBehaviour
{
    [SerializeField] private InputReader input;
    [SerializeField] private PlayerMotor motor;
    [SerializeField] private PlayerAnimator anim;

    [Header("连段窗口（占动画时长的比例）")]
    [SerializeField] private float windowStart = 0.45f;
    [SerializeField] private float windowEnd   = 0.85f;
    [SerializeField] private int   maxCombo    = 3;

    private bool _attacking;
    private int  _comboIndex;
    private bool _buffered;     // 玩家在窗口内又按了一次
    private bool _windowOpen;

    private void OnEnable()  => input.AttackPressed += OnAttack;
    private void OnDisable() => input.AttackPressed -= OnAttack;

    private void OnAttack()
    {
        if (!_attacking)
        {
            StartAttack(1);
        }
        else if (_windowOpen && _comboIndex < maxCombo)
        {
            _buffered = true;   // 预输入：先记下来，等当前段打完
        }
    }

    private void StartAttack(int index)
    {
        _attacking  = true;
        _comboIndex = index;
        _buffered   = false;
        _windowOpen = false;

        motor.MovementLocked = true;
        anim.PlayAttack(index);

        // TODO: 打击感 —— 在这里调相机的 Shake 和 HitStop（第 9 节）
    }

    private void Update()
    {
        if (!_attacking) return;

        var state = anim.CurrentState;

        // 已经切回移动状态了
        if (!state.IsTag("Attack"))
        {
            EndAttack();
            return;
        }

        float t = state.normalizedTime % 1f;

        // TODO: 进入连段窗口时把 _windowOpen 置 true
        // TODO: 窗口内缓冲到了，且还有下一段 → StartAttack(_comboIndex + 1)
        // TODO: 动画播完（normalizedTime >= 0.98）且没有缓冲 → EndAttack()
    }

    private void EndAttack()
    {
        _attacking  = false;
        _comboIndex = 0;
        _windowOpen = false;
        _buffered   = false;
        motor.MovementLocked = false;
        anim.PlayLocomotion();
    }
}
```

**必须做的配套**：给 Attack1/2/3 三个状态在 Animator 里加 Tag，标签名 `Attack`（Inspector 顶部的 Tag 下拉 → Add Tag）。否则 `state.IsTag("Attack")` 永远 false。

**要想清楚的**

- 为什么要有「缓冲」？如果只在窗口内直接切下一段，玩家提前 0.1 秒按就丢了——这就是「手感差」的根源
- 为什么攻击要锁移动？为什么不是全锁死（参考项目里有「可移动攻击」的状态）

**验收**：连点左键能打出 1→2→3 段；打完后回到 Idle；第 3 段结束后再点从第 1 段重新开始；攻击中按 WASD 不会位移。

---

## 8. 第三人称相机（30 分钟）

不引入 Cinemachine——Unity 6 里 Cinemachine 3 的 API 和旧教程差别很大，先手写一个，理解原理后再换插件。

1. 建空物体 `Main Camera`，加 `Camera` 组件，再挂 `ThirdPersonCamera`
2. CameraPivot 拖入（角色身上那个头部点）

### 骨架 5：ThirdPersonCamera.cs

```csharp
using UnityEngine;

public class ThirdPersonCamera : MonoBehaviour
{
    [SerializeField] private Transform target;        // CameraPivot
    [SerializeField] private InputReader input;
    [SerializeField] private float sensitivity = 0.15f;
    [SerializeField] private float distance    = 3.5f;
    [SerializeField] private float shoulder    = 0.6f;
    [SerializeField] private float minPitch    = -30f;
    [SerializeField] private float maxPitch    = 60f;
    [SerializeField] private LayerMask collisionMask;

    private float _yaw, _pitch = 10f;

    private void LateUpdate()
    {
        // TODO: 用 input.Look 累加 _yaw / _pitch，_pitch 用 Clamp 限制
        // TODO: 算出相机想要在的位置：pivot - forward*distance + right*shoulder
        // TODO: 用 Physics.Linecast 从 pivot 向目标位置检测，被墙挡住就把相机拉近
        // TODO: 设置 transform.position / rotation
    }
}
```

**要你注意的**

- 为什么是 `LateUpdate` 而不是 `Update`？（角色在 Update 里动完了，相机再跟，否则会抖）
- 为什么相机位置要向左/右偏一点（`shoulder`）？（第三人称越肩视角，角色不挡准心）

**验收**：鼠标能转视角，上下有角度限制；角色走到墙后，相机会自动拉近而不是穿墙。

---

## 9. 打击感（25 分钟）

两个最小但效果明显的技巧。

### 骨架 6：HitStop.cs

```csharp
using System.Collections;
using UnityEngine;

public static class HitStop
{
    public static void Do(MonoBehaviour runner, float duration)
    {
        runner.StartCoroutine(Run(duration));
    }

    private static IEnumerator Run(float duration)
    {
        // TODO: Time.timeScale = 0 → 等待真实时间 → 恢复 1
        // 提示：用 WaitForSecondsRealtime，不能用 WaitForSeconds
    }
}
```

在 `PlayerCombat.StartAttack` 里调用：

```csharp
HitStop.Do(this, 0.05f);
cameraShake.Shake(0.15f, 0.1f);
```

`ThirdPersonCamera` 里加个公开方法 `Shake(float strength, float duration)`，在 `LateUpdate` 里给位置叠一个随机偏移，随剩余时间衰减。

**要想清楚的**

- 为什么顿帧用 `Time.timeScale = 0` 会影响所有物体（包括 UI 动画、音效），实际项目里怎么规避？（提示：参考项目的 `CameraHitFeel` 用了更细粒度的方案）

**验收**：每次攻击命中瞬间，画面定格约 0.05 秒 + 相机轻微抖动，手感明显变「重」。

---

## 10. 最终验收清单

进 Play 模式，逐条打勾：

- [ ] WASD 移动，安比朝移动方向平滑转身
- [ ] Shift 冲刺，Walk/Run 动画切换自然，不滑步
- [ ] 鼠标转视角，角度有限制
- [ ] 左键连点打出 3 段攻击，段与段之间有衔接
- [ ] 攻击时不能移动，打完自动回到移动
- [ ] 攻击瞬间有顿帧 + 震屏
- [ ] 走到墙边相机自动拉近
- [ ] `File > Build Settings > Build` 能打出一个能跑的 exe

全部打勾，这个切片就完成了。**这就是「从 0 到 1」的完整一圈**：工程 → 素材 → 场景 → 输入 → 移动 → 动画 → 战斗 → 相机 → 手感 → 打包。

---

## 11. 下一步（每个约 1–2 小时）

按依赖顺序，参考项目里对应的实现：

| 下一关 | 参考文件 |
|---|---|
| 敌人 AI + 受击 | `Assets/Scripts/AI/CharacterManager.cs`、`Health/*` |
| 切人系统 | `Character/SwitchCharacter/SwitchCharacter.cs` |
| 技能与连招数据化（ScriptableObject） | `ScriptableObject/ComboData/*` |
| Timeline 大招特写 | `Assets/TimeLine/*.playable` |
| 音效 / 特效对象池 | `Tool/PoolManager/*` |
| UI 血条与倒计时 | `UI/*` |

---

## 附录：常见坑

| 现象 | 原因 | 处理 |
|---|---|---|
| 模型全粉 | 材质还是旧 URP shader | 材质 Shader 改 `Universal Render Pipeline/Lit`，重指贴图 |
| 动画不播放 | clip 没 Loop Time / Avatar 不匹配 | 勾 Loop Time；检查 Animator 的 Avatar 是安比的 |
| 角色滑步 | 动画位移和移动速度不匹配 | 调 Blend Tree 阈值；或开 `applyRootMotion` 用动画驱动 |
| 输入没反应 | Action Map 没 Enable | `InputReader.OnEnable` 里 Enable；或 Player Input 组件的 Default Map 设成 Player |
| 转视角抖 | 相机在 Update 里跟 | 改成 LateUpdate |
| 攻击后卡住 | 没触发 EndAttack | 检查 Attack 状态的 Tag 是否加了 |
| 顿帧后一切变慢 | timeScale 没恢复 | 用协程 + WaitForSecondsRealtime 恢复 |
