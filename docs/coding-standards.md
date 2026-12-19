# GodotGF 架构与代码规范（Coding Standards）

本规范用于约束 `samples/GodotDemo/GameMain`（以及基于本框架开发的业务项目）的底层模型与编码风格，便于 AI 协作生成与人工 Code Review。所有规范均参照 `EllanJiang/GameFramework` 与 `SANaoi/RE_BA` 并结合 Godot 4 / C# 特性落地。

---

## 1. 四层职责边界（核心铁律）

| 层级 | 负责什么 | **严禁**做什么 |
| :--- | :--- | :--- |
| **Procedure（流程层）** | 场景切换、全局数据表与字典预加载、创建/托管/回收 `LevelControl`、打开/关闭顶级菜单 | 写具体玩法细节、直接操作场景内部子节点或 UI 控件 |
| **Data / Model（纯 C# 数据层）** | 背包（`PlayerInventory`）、攻击者参数（`AttackerData`）、`EntityData` 等纯数据与变更事件 | 继承 `Node`、直接引用 Godot 场景树节点 |
| **Logic（逻辑层：`EntityLogicBase` / `GodotUIFormBase` / `FsmState`）** | 业务规则、状态机、响应框架事件、驱动表现层 | 硬编码出生坐标/路径、跨模块使用 `GetNode("../...")` 抓取其他节点 |
| **Actor / View（Godot 表现层）** | 物理移动（`CharacterBody3D`）、碰撞检测、射线起点 `Marker3D`、材质/动画/粒子表现、UI 布局 | 持有核心业务数据、直接修改其他实体的状态或直接操作 `GameEntry` 全局流程 |

> 禁止在关卡场景（如 `Main.tscn`）里挂载“上帝脚本”（如旧版 `GameMainController`），关卡生命周期统一由 `ProcedureLevel` → `LevelControl` 托管。

---

## 2. 实体（Entity）统一规范

- **统一使用 `EntityData` 传参**：所有 `ShowEntity` 调用必须传入继承自 `EntityData`（实现 `IReference`）的参数对象（`EntityDataPlayer`、`EntityDataItem`、`EntityDataProjectile`、`EntityDataTargetable` 等），严禁在 `EntityLogic` 中硬编码出生坐标。
- **统一基类**：
  - 普通实体继承 `EntityLogicBase : EntityLogic, IPause`（自动绑定 `EventSubscriber`、设置位姿、回收 `EntityData` 与事件订阅）；
  - 可受击/有血量的实体继承 `EntityTargetableBase : EntityLogicBase`（实现 `HP` / `MaxHP` / `IsDead` / `TakeDamage` / `Dead`）。
- **帧回调二选一**：
  - **普通逻辑 / 计时 / 非物理表现** → 统一重写 `protected override void OnUpdate(float elapseSeconds, float realElapseSeconds)`（自动受 `BaseComponent.GameSpeed` 暂停控制）；
  - **涉及物理移动或射线步进（`MoveAndSlide` / `IntersectRay`）** → 统一重写 `protected override void OnPhysicsProcess(double delta)`。
- **同帧隐藏防重入**：不要在 `ShowEntitySuccess` 的同一帧直接同步调用 `HideEntity`；应通过 `HideEntityInLevelEventArgs` 或在下一帧统一回收。

---

## 3. UI 统一规范

- **配置表驱动**：所有菜单、弹窗、HUD 必须先登记在 `GameMain/DataTables/UIForm.txt`，运行 `tools\gen-datatables.cmd` 生成 `DRUIForm.cs`、`UIFormId.cs`、`UIForm.bytes`，再通过 `GameEntry.UI.OpenUIForm(UIFormId.Xxx, userData)` 打开。
- **禁止场景裸挂业务 UI**：菜单与 HUD 不再直接挂在 `Menu.tscn` / `Main.tscn` 根节点上，统一作为独立 `Assets/UI/XxxForm.tscn` 由 `UIFormLogic` 驱动。
- **统一基类**：所有界面逻辑继承 `GodotUIFormBase : UIFormLogic`，内置 `EventSubscriber`、多语言热刷新回调 `RefreshLocalization()`、`GetControl<T>(path)` 与 `CloseForm()`。
- **窗口栈与输入锁**：会锁定玩法输入、需要显示鼠标光标或支持 `Esc` 关闭的界面，必须在 `OnOpen` 调用 `UIWindowController.RegisterForm(...)`，在 `OnClose` 调用 `UIWindowController.UnregisterForm(...)`。

---

## 4. 事件与引用池防泄漏铁律（Review 必查项）

- **订阅必须成对**：
  - 优先使用 `EntityLogicBase` / `GodotUIFormBase` / `LevelControl` 内置的 `EventSubscriber`，在 `OnHide` / `OnClose` / `Clear` 中统一 `UnsubscribeAll()` 并释放；
  - 对 C# 事件（如 `ShowEntitySuccess`、`BodyEntered`、`Inventory.Changed`）必须在对应的 `OnHide` / `OnClose` / `_ExitTree` 中显式 `-=` 退订，**严禁对池化复用对象绑定匿名 Lambda**。
- **引用池规范**：所有 `GameEventArgs`、`EntityData`、`AttackerData`、`LevelControl` 以及可复用 FSM 状态类必须实现 `IReference`，提供静态工厂 `Create(...)`（内部 `ReferencePool.Acquire<T>()`）与完整重置方法 `Clear()`，严禁直接 `new`。
- **适配层释放**：事件参数或内部包装对象（如 `ShowEntityInfo`、`LoadResourceAgentHelper*EventArgs`）必须在派发 `finally` 块中 `ReferencePool.Release(...)`。

---

## 5. 零魔法字符串、配置表与快捷入口

- **零魔法字符串**：场景、实体、UI 路径统一通过 `AssetUtility` 或配置表枚举（`SceneId`、`UIFormId`、`EntityId`）获取。
- **生成目录禁止手改**：`GameMain/Scripts/DataTable/` 与 `GameMain/DataTables/*.bytes` 由 `tools\gen-datatables.cmd` 自动生成，修改数据结构只能改 `.txt` 后重跑脚本。
- **组件统一用快捷入口**：一律使用 `GameEntry.Event`、`GameEntry.Entity`、`GameEntry.UI`、`GameEntry.DataTable`、`GameEntry.Fsm`、`GameEntry.DataNode`、`GameEntry.Localization`、`GameEntry.Resource`，不再手写 `GameEntry.GetComponent<T>()`。

---

## 6. 固定目录与命名约定

### 6.1 目录结构（`samples/GodotDemo/GameMain/Scripts/`）
- `Definition/`：`CampType`、`Constant`、`PlayerConstantData`、`IPause`
- `Data/`：纯 C# 数据模型（`PlayerInventory`、`AttackerData`）
- `DataTable/`：自动生成的 `DRXxx` 与 `XxxId` 枚举
- `Entity/Data/`：`EntityData` 及其子类
- `Entity/Logic/`：`EntityLogicBase`、`EntityTargetableBase`、`PlayerLogic`、`CubeLogic`、`ItemLogic`、`ProjectileLogic`、`ProjectileRifleLogic`、`ParticleAutoHideLogic`
- `Actor/`：Godot 物理与表现节点（`PlayerActor`、`PlayerCameraRig`）
- `Input/`：输入抽象（`PlayerInput`）
- `FSM/MoveState/`、`FSM/ShootState/`：玩家双并行有限状态机状态
- `Level/`：`LevelControl`
- `Procedures/`：`ProcedureXxx`
- `UI/`：`GodotUIFormBase`、`UIWindowController`、`XxxFormLogic`
- `Event/`：`EventSubscriber`、`XxxEventArgs`
- `Localization/`：`XmlLocalizationHelper`
- `Utility/`：`AssetUtility`、`GameExtensions`、`TypeUtility`

### 6.2 命名规范
- 私有实例字段：`m_PascalCase`
- 私有静态字段：`s_PascalCase`
- 常量、属性、方法、枚举成员：`PascalCase`
- 类型后缀：`ProcedureXxx`、`DRXxx`、`XxxData`、`XxxLogic`、`XxxActor`、`XxxFormLogic`、`XxxEventArgs`、`XxxState`
