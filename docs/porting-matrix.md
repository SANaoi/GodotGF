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
| Resource | B | 11 / 5,636 | 清单 JSON + `ResourceLoader`；无 AssetBundle/二进制版本清单；更新以 pck 为单位 |
| **Entity** | **未移植** | — | 待办（下一轮） |
| **UI** | **未移植** | — | 待办（下一轮） |
| **Sound** | **未移植** | — | 待办（下一轮） |
| **Scene** | **未移植** | — | 待办（下一轮） |
| **Debugger** | **未移植** | — | 待办（下一轮，Godot 自绘面板） |

适配层合计：17 个组件、约 24,000 行（含由 agents 移植的 17,000 行）。

### 上游缺陷（移植时修正，勿照抄）

1. **DataTable 行长度前缀不一致**：运行时 `DefaultDataTableHelper` 用 7bit 变长，
   `ref/RE_BA` 的 `DataTableGenerator` 写 4 字节 Int32，生成的 `DRItem` 又按 7bit 读 Id。
   本移植的 `DataTableBinaryFormat.Auto` 同时兼容两者。
2. `Log` 的 `[Conditional("ENABLE_LOG")]` 意味着**没定义符号时日志调用被编译器删除**，
   Unity 侧靠 Scripting Define Symbols。本仓库在 `Directory.Build.props` 里默认定义
   `ENABLE_LOG`，发布时可去掉。

## 3. 示例层（samples/GodotDemo）

| 内容 | 状态 |
| --- | --- |
| Godot 4.8 工程（`project.godot`、autoload `Bootstrap`、主场景） | ✅ 可运行 |
| 16 个组件挂载并初始化 | ✅ 启动日志确认 |
| 事件收发（每 30 帧 Fire，下一帧回调） | ✅ |
| 资源清单生成（`tools/ResourceManifestBuilder`）+ 按名字加载 `PackedScene` | ✅ `LoadAsset success: Scenes/Main -> PackedScene` |
| 数据表 / 本地化 / 设置 / 背包（RE_BA 玩法整合） | 待办 |

## 4. 验证记录

```text
# 核心库 + 适配层构建
dotnet build src/GameFramework                 → 0 warning, 0 error (netstandard2.1)
dotnet build src/GodotGameFramework            → 0 error (Godot.NET.Sdk 4.8, net10.0)

# 测试
dotnet run --project tests/GameFramework.Tests → passed: 21, failed: 0

# Godot 4.8 运行时（headless）
Godot_v4.8-stable_mono_win64 --headless --path samples/GodotDemo --quit-after 150
  Game Framework Version: 2021.05.31
  Game Version: 0.1.0 (1)
  Godot Version: 4.8-stable (official)
  .NET Version: 10.0.7
  Bootstrap ready, registered components: 16
  资源清单初始化完成：1 个资源，2 个资源组，内部资源版本 1。
  LoadAsset success: Scenes/Main -> PackedScene (0.020s)
  demo tick frame=120
```

## 5. RE_BA 整合计划

见 `docs/analysis-re-ba.md`。落地顺序：

1. **数据表工具链**（`DataTableGenerator` 改写为 `tools/DataTableGenerator`，读 CSV → `DRxxx.cs` + `.bytes`）；
2. **背包/拾取**（`PlayerInventory` + Godot `Control` 版格子 UI + `PickupItemEventArgs`）；
3. **玩家 FSM**（Idle/Move/Run/Dash/Aim/Normal/Shoot）；
4. **Procedures 启动链**（Launch → Preload → ChangeScene → Menu → Level）；
5. **三语本地化**（字典 + 语言切换事件）；
6. **UI 框架层**（`UIFormLogic` → Godot `Control` 版 `GodotForm`，窗口栈）。
