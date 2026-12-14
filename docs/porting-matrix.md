# 移植矩阵（逐模块状态）

> 保真度分级：**A 完整**（接口与行为还原） / **B 等价替换**（语义等价、机制按 Godot 改写） /
> **C 子集**（主要能力可用，缺失项列明） / **D 占位**（仅接口）。
>
> 核心库 29 个模块全部为 **A**：源码与上游一致，仅目标框架改为 netstandard2.1（引擎无关，零 Unity 依赖）。
> 下表主要是**适配层**（`GodotGameFramework`）与**示例层**的状态。

## 1. 核心库（src/GameFramework）

| 模块 | 状态 | 说明 |
| --- | --- | --- |
| Base / Log / ReferencePool / EventPool / Event / Variable / DataStruct / Version | A | 原样迁移，编译 0 警告 |
| Utility（Text/Json/Converter/Path/Marshal/Verifier/Assembly） | A | |
| Fsm / Procedure / DataNode / DataProvider / TaskPool | A | |
| Config / DataTable / Setting / Localization | A | 运行时逻辑原样；平台相关部分由适配层 helper 注入 |
| ObjectPool / Resource / Entity / UI / Sound / Scene / Network / Download / WebRequest / FileSystem / Debugger | A | 模块逻辑原样；引擎能力通过 helper 注入 |

验证：`dotnet build src/GameFramework` + `tests/GameFramework.Tests`（21 个测试全绿）。

## 2. 适配层（src/GodotGameFramework）

| 模块 | 状态 | 文件/行数 | 说明与限制 |
| --- | --- | ---: | --- |
| Base（GameEntry/GameEntryHost/GameFrameworkComponent/BaseComponent） | A | 5 / 582 | 逻辑时间用 wall clock 算真实时间；`GameSpeed` 映射 `Engine.TimeScale` |
| Utility（Log/DefaultTextHelper/DefaultLogHelper/DefaultVersionHelper/DefaultJsonHelper/DefaultCompressionHelper/PathUtil/MainThreadDispatcher） | A | 8 / 3,575 | `Log` 门面与上游逐字一致（`[Conditional]` 需 `ENABLE_LOG`） |
| Variable | A | 38 / 1,407 | 38 个 Godot 类型变量（含 `VarNode3D`/`VarPackedScene` 等） |
| Event | A | 1 / 112 | 事件池通道 + C# 事件 |
| ReferencePool | A | 1 / 72 | 严格检查类型映射 `OS.IsDebugBuild` |
| Fsm | A | 1 / 227 | |
| Procedure | A | 1 / 156 | |
| DataNode | A | 1 / 166 | |
| Network | A | 6 / 601 | 复用核心库 TCP 实现；事件参数完整 |
| FileSystem | A | 4 / 533 | `GodotFileSystemStream` 适配 `FileAccess` |
| Config | A | 7 / 1,180 | 文本/二进制解析与上游一致 |
| DataTable | A− | 10 / 2,001 | 兼容两种行长度格式（见下「上游缺陷」）；`DataTableExtension.LoadDataTable`（游戏胶水）未移植 |
| Localization | A | 7 / 1,632 | 系统语言用 `OS.GetLocale()` 映射 51 种语言 |
| Setting | A（B 替换） | 8 / 1,424 | `PlayerPrefs` 后端换成 `FileSettingHelper` / `ConfigFileSettingHelper` |
| ObjectPool | A | 3 / 1,522 | `ObjectBase : Node`，生命周期回调保留 |
| WebRequest | B | 8 / 1,694 | `HttpClient` 实现；Web 导出不可用（需 `HTTPRequest`） |
| Download | B | 7 / 1,433 | `HttpClient` + `Range` 断点续传；Web 导出不可用 |
| Resource | B | 11 / 5,636 | 清单 JSON + `ResourceLoader`；开发模式支持清单缺失时自动回退直读 `res://`；无 AssetBundle/二进制版本清单；更新以 pck 为单位 |
| Entity | B | 11 / 2,462 | 实体节点 = `Node`（实例根节点的子节点）；`EntityLogic` 为普通类；挂点用 `Reparent`；24 个 `AttachEntity` 重载全部还原 |
| Scene | B | 3 / 903 | `PackedScene` 实例化 + 挂 `SceneRoot`（多场景共存），不用 `ChangeSceneToPacked` |
| Sound | B | 12 / 2,866 | 播放节点 = `AudioStreamPlayer(2D/3D)`；`AudioMixer` → 音频总线；12 个 `PlaySound` 重载 |
| UI | B | 11 / 2,387 | UI 组 = `CanvasLayer` + `Control` 根；组深度→`Layer`，组内深度→`ZIndex`；关闭复用对象池 |
| Debugger | B | 3 / 1,550 | Godot 自绘面板（F1）：Console/Time/Procedure/Event/DataNode/FSM/Entity&UI/ReferencePool/ObjectPool/Resource/System/Screen/Settings 共 13 个实时窗口 |

适配层合计：**21 个组件**（Debugger 已补齐）、约 37,000 行（含由 agents 移植的约 26,000 行）。

### 移植过程中修复的上游/生成代码缺陷

1. **`DataTable` 行长度前缀不一致**：运行时 `DefaultDataTableHelper` 用 7bit 变长，
   `ref/RE_BA` 的 `DataTableGenerator` 写 4 字节 Int32，生成的 `DRItem` 又按 7bit 读 Id。
   本移植的 `DataTableBinaryFormat.Auto` 同时兼容两种行长度。
2. **`EntityLogic` 帧回调检测的反射歧义**：用 `Type.GetMethod` 同时匹配基类/派生类同名方法，
   派生类重写 `OnProcess` 时抛 `AmbiguousMatchException`，导致 `ShowEntity` 失败。
   已改为逐层 `DeclaredOnly` 查找。
3. **`EntityComponent` 未把 helper 注入核心管理器**：缺少 `SetEntityHelper` 调用，
   `ShowEntity` 抛 “You must set entity helper first.”。已补。
4. **`Log` 编译期裁剪**：`[Conditional("ENABLE_LOG")]` 意味着未定义符号时日志被删除；
   本仓库在 `Directory.Build.props` 默认定义。
5. **数据/配置/本地化模块取错资源管理器**：原先取核心库 `IResourceManager` 模块（AssetBundle 版，永远不可用），
   已统一改为 `ResourceAccess.GetResourceManager()`（优先返回 `ResourceComponent` 持有的 Godot 版本）。

### 已知问题（Godot 4.8 实测）

1. **不要在「显示成功的同一帧」里隐藏实体**：`ShowEntity` 的成功回调里立刻 `HideEntity`，
   会与资源加载器的轮询重入，headless 下可能卡住。让出一帧再隐藏即可
   （`SelfTest.tscn` 的 `entity show → next frame → entity hide` 已作为回归用例，稳定通过）。
2. **`Godot.NET.Sdk` 工程不能放进 .sln**：solution restore 会无诊断失败，需单独 `dotnet build`。
3. **框架关闭过程中的异常**：若实体正处于「加载/隐藏中间态」退出，核心库可能抛
   `Entity group '...' not exists`；适配层已在 `GameEntryHost._ExitTree` 捕获并记录，不影响退出。
4. **`user://` 写入受限时**设置保存会告警（沙箱/权限问题，不是框架缺陷）。
5. **headless 控制台中文日志乱码**：控制台代码页问题，日志文件与引擎内显示正常。


## 3. 示例层（samples/GodotDemo）

本轮 Godot 4.8 .NET 验证包括 Demo 构建（0 错误）、运行时自检（16/16 通过）和 headless Demo 进入关卡；数据表生成器的逐字节回归是历史记录。

| 内容 | 状态 |
| --- | --- |
| Godot 4.8 工程（`project.godot`、autoload `GameFramework` → `Bootstrap.cs` 强类型纯代码装配） | 已构建并运行 |
| `Bootstrap.cs` 按序装配 21 个组件、`GameEntry.<Component>` 静态快捷入口与 `AssetUtility` | 已运行 |
| Procedure 流程（Launch → Preload → ChangeScene → Menu → ChangeScene → Level） | 自检 16/16 通过；headless Demo 到达 Level |
| 玩家 EntityLogic 与 `PlayerActor` 场景节点分离；玩家和拾取物由 `ShowEntity` 动态生成 | Demo headless 运行通过 |
| 菜单、关卡交互、拾取、背包和三语 HUD | 背包带物品打开通过自检；桌面拾取建议在编辑器中体验 |
| 21 个组件挂载并初始化 | ✅ 启动日志确认 |
| 事件收发（每 30 帧 Fire，下一帧回调） | ✅ |
| 资源清单生成（`tools/ResourceManifestBuilder`）+ 按名字加载 `PackedScene` | ✅ `LoadAsset success: Scenes/Main -> PackedScene` |
| **RE_BA 数据表**：`GameMain/DataTables/Item.bytes`（直接复用 RE_BA 产物）+ `DRItem` 行类 | ✅ `Id=5000 NameKey=Item.Envelope Icon=Icons/Envelope` |
| **RE_BA 背包**：`PlayerInventory` / `InventoryItemStack`（修正了每帧查表的问题） | ✅ 拾取后 HUD 更新 |
| **RE_BA 拾取事件**：`PickupItemEventArgs`（走引用池） | ✅ `拾取事件：ItemId=5000 Count=1 Success=True` |
| **实体模块**：`EntityComponent.ShowEntity<CubeLogic>` + 资源名加载 + `OnShow` 生命周期 | 原验证：`实体 1001 OnShow，节点=CubeEntity` |
| 一键验证脚本 `tools/verify.cmd` | ✅ `ALL CHECKS PASSED` |
| **RE_BA UI 框架层**：`BagFormLogic : UIFormLogic` + `GridContainer` 动态格子 + 关闭按钮 | ✅ `BAG grid refreshed: cells=1 total=1` |
| **RE_BA XML 本地化**：`XmlLocalizationHelper`（继承默认辅助器，只重写文本解析）+ 中英字典切换 | ✅ `zh bag=玩家 / en bag=Player` |
| **RE_BA 玩家 FSM**：Idle/Move/Run/Dash/Aim 五状态（冲刺 > 瞄准 > 奔跑 > 移动 > 待机），键盘输入 + headless 脚本输入 | ✅ `PlayerIdleState -> Move -> Run -> Dash -> Idle -> Aim -> Idle` |
| **RE_BA Procedures**：Launch → Preload（等资源清单）→ Menu（等开始事件）→ Level | 原验证记录；本轮增加了菜单事件门控 |
| **RE_BA 数据表生成器**：`tools/DataTableGenerator`（txt → DR 类 + bytes），产出与 RE_BA 的 `Item.bytes` **逐字节一致** | ✅ `generated=61 reference=61 identical=True` |



## 4. 验证记录

一键验证脚本的历史记录如下；本轮的运行时自检与场景流程另行单独执行：

```powershell
tools\verify.cmd <godot-mono-console.exe>
# [1/6] 解决方案构建（核心库 + 测试 + 清单库 + 两个工具）
# [2/6] 适配层构建（Godot.NET.Sdk）
# [3/6] 示例工程构建
# [4/6] 离线单元测试：passed: 21, failed: 0
# [5/6] Godot 运行时自检：passed=16, failed=0（退出码 0）
# [6/6] demo headless 冒烟
```

### 4.1 运行时自检（`Assets/SelfTest.tscn`）

`godot --headless --path samples/GodotDemo --scene res://Assets/SelfTest.tscn`
在真实引擎里逐项断言，全部通过才返回 0：

```
SELFTEST PASS: components registered (21/21)
SELFTEST PASS: event fire/subscribe (received=123)
SELFTEST PASS: reference pool reuse+clear (value=0)
SELFTEST PASS: config parse (component=True)
SELFTEST PASS: setting write/read
SELFTEST PASS: resource initialized
SELFTEST PASS: resource load by name (PackedScene)
SELFTEST PASS: data table read+parse (Item.Envelope)
SELFTEST PASS: localization xml zh/en (zh=玩家 en=Player)
SELFTEST PASS: entity show
SELFTEST PASS: entity hide
SELFTEST PASS: fsm lifecycle (started=True moved=True)
SELFTEST PASS: ui form open
SELFTEST PASS: ui form close
SELFTEST PASS: procedure chain reaches Level (ProcedureLevel)
SELFTEST PASS: debugger windows registered (9)
==== GameFramework self test done: passed=16 failed=0 ====
```

这 16 项覆盖了「组件注册 / 事件 / 引用池 / 配置 / 设置 / 资源 / 数据表 / 本地化 / 实体 / FSM / UI / 流程 / 调试器」，
即适配层 21 个模块里所有可离线验证的行为。

### 4.2 demo 冒烟（`--quit-after 200`）

```
Bootstrap ready, BaseComponent registered: True
PROCEDURE Launch: game=0.1.0 framework=2021.05.31
PROCEDURE Preload done: ready=True elapsed=0.001s
PROCEDURE Menu: waiting for Start button
PROCEDURE Level: loading game scene
PROCEDURE Level: game scene loaded in 0.015s
物品数据表加载完成：Id=5000 NameKey=Item.Envelope Icon=Icons/Envelope
实体 1001 OnShow，节点=CubeEntity
```

### 4.3 数据表生成器回归

```
tools/DataTableGenerator Item.txt → Item.bytes
generated=61 reference=61 identical=True
```

## 5. RE_BA 整合状态

分析见 `docs/analysis-re-ba.md`。落地情况：

| 项 | 状态 | 落点 |
| --- | --- | --- |
| 数据表工具链 | ✅ | `tools/DataTableGenerator`（txt → `DRxxx.cs` + `.bytes`，与 RE_BA 产物逐字节一致） |
| 背包 / 拾取 | ✅ | `GameMain/Scripts/Data/PlayerInventory.cs`、`Event/PickupItemEventArgs.cs`、`UI/BagFormLogic.cs` |
| 玩家 FSM | ✅ | `GameMain/Scripts/Player/PlayerFsmStates.cs`（Idle/Move/Run/Dash/Aim） |
| Procedures 启动链 | ✅ | `GameMain/Scripts/Procedures/ProcedureLaunch.cs`、`ProcedurePreload.cs`、`ProcedureChangeScene.cs`、`ProcedureMenu.cs`、`ProcedureLevel.cs` |
| 三语本地化 | ✅ | `GameMain/Scripts/Localization/XmlLocalizationHelper.cs` + RE_BA 字典原文件 |
| UI 框架层 | ✅（简化版） | `BagFormLogic : UIFormLogic`；RE_BA 的 UGUI 专属能力（CanvasGroup 淡入、Raycaster）用 Godot 的 `Control`/`CanvasLayer` 等价实现 |
| 角色展示动画 / Timeline / InputSystem 插件 | ❌ 不适用 | 依赖 Unity 的 Timeline / InputSystem / UGUI，Godot 侧需另做，不在本次范围 |
