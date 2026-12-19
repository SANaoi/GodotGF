# GodotFramework — GameFramework 的 Godot 4 / C# 移植

把 [EllanJiang/GameFramework](https://github.com/EllanJiang/GameFramework)（MIT）移植到 **Godot 4 + C#**，
并整合 [SANaoi/RE_BA](https://github.com/SANaoi/RE_BA)（Unity 端扩展项目）里可复用的玩法层基础设施。

**状态**：核心库 29 个模块全部移植并通过构建；适配层 21 个组件全部可用；
示例工程已在 **Godot 4.8 (.NET)** 中验证通过（21 个离线单元测试 + 16 项 Godot 运行时自检全绿）。
逐模块状态见 [docs/porting-matrix.md](docs/porting-matrix.md)。

```text
godotframework/
├─ src/
│  ├─ GameFramework/              引擎无关核心（netstandard2.1，可同时被 Godot / Unity 引用）
│  ├─ GodotGameFramework/         Godot 适配层（Node 组件；内含核心库源码，单 DLL 交付）
│  └─ GodotGameFramework.Manifest 资源清单模型 + 生成器（无 Godot 依赖，可单测）
├─ samples/GodotDemo/             可直接用 Godot 4 打开运行的轻量示例工程（< 150 KB 源码/场景）
├─ tests/GameFramework.Tests/     无第三方依赖的测试运行器（21 个测试）
├─ tools/                         ResourceManifestBuilder、DataTableGenerator、gen-datatables.cmd、verify.cmd
└─ docs/                          架构分析、RE_BA 分析、Godot 映射、移植矩阵、使用指南
```

## 主要特性

- **纯代码强类型启动装配**：Autoload 直接挂 `Bootstrap.cs`（继承 `GameEntryHost`），按初始化顺序装配 21 个组件；提供 `GameEntry.Event` / `GameEntry.Entity` / `GameEntry.UI` / `GameEntry.DataTable` 等静态快捷入口，以及 `SetProcedures<TEntrance>(...)`、`Set*Helper<THelper>()` 强类型注册 API。
- **数据表与枚举生成工具链**：运行 `tools\gen-datatables.cmd` 即可把 `DataTables/*.txt` 批量生成 `*.bytes`、`DR*.cs` 与 `*Id.cs` 枚举（如 `UIFormId.BagForm`），支持配置表驱动打开 UI（`GameEntry.UI.OpenUIForm(UIFormId.BagForm, userData)`）。
- **内置 13 窗口调试面板（`F1`）**：运行中按 `F1` 实时查看 `Console`、`Time`、`Procedure`、`Event`、`Data Node`、`FSM`、`Entity & UI`、`Reference Pool`、`Object Pool`、`Resource`、`System`、`Screen`、`Settings`（支持运行期调帧率、暂停、热切换中/英/日三语）。
- **清单驱动资源系统 + 开发期回退**：基于 `resource_manifest.json` + Godot `ResourceLoader`；开发模式（`OS.IsDebugBuild()`）下支持清单未登记资源自动按约定 `res://` 路径直读，Release 模式严格校验清单。

## 快速开始

```powershell
# 1) 构建
dotnet build GodotFramework.sln          # 核心库 + 测试 + 清单库 + 工具（含数据表生成器）
dotnet build src/GodotGameFramework      # Godot 适配层（Godot.NET.Sdk）
dotnet build samples/GodotDemo           # 示例工程

# 2) 运行离线单元测试
dotnet run --project tests/GameFramework.Tests
# => passed: 21, failed: 0

# 3) 批量生成数据表（修改 samples/GodotDemo/GameMain/DataTables/*.txt 后执行）
tools\gen-datatables.cmd

# 4) 一键完整验证（构建 + 21 个单测 + 16 项 Godot 运行时自检 + demo 冒烟）
tools\verify.cmd <godot-mono-console.exe>

# 5) 用 Godot 4.8 (.NET) 打开 samples/GodotDemo/project.godot 按 F5 运行
#    运行中按 F1 打开内置调试面板，WASD 移动 / Shift 奔跑 / Space 冲刺 / Q 瞄准 / F 拾取 / B 背包
```

### Demo 启动流程

Demo 以常驻空场景 `FrameworkRoot.tscn` 启动，Autoload `Bootstrap.cs` 按序装配 21 个框架组件后进入流程状态机：
`ProcedureLaunch` → `ProcedurePreload`（等待资源清单、预加载 `Item` / `UIForm` 数据表与默认语言字典）→ `ProcedureChangeScene`（加载菜单）→ `ProcedureMenu`（等待开始事件）→ `ProcedureChangeScene`（加载主关卡并卸载菜单）→ `ProcedureLevel`（动态生成玩家、旋转立方体与可拾取信封）。

```text
Bootstrap ready, BaseComponent registered: True
PROCEDURE Launch: game=0.1.0 framework=2021.05.31
PROCEDURE Preload: waiting resource manifest
物品数据表加载完成：Id=5000 NameKey=Item.Envelope Icon=Icons/Envelope
界面配置表加载完成：1 条记录
PROCEDURE Preload done: ready=True elapsed=0.001s
PROCEDURE ChangeScene: loading 'Scenes/Menu'
PROCEDURE ChangeScene: loaded 'Scenes/Menu' in 0.02s
PROCEDURE Menu: waiting for Start button
PROCEDURE ChangeScene: loading 'Scenes/Main'
PROCEDURE ChangeScene: loaded 'Scenes/Main' in 0.02s
PROCEDURE ChangeScene: unloaded 'Scenes/Menu'
PROCEDURE Level: gameplay scene is active
实体 1001 OnShow，节点=CubeEntity
```

## 版本与目标框架

| 组件 | 值 | 由谁控制 |
| --- | --- | --- |
| 核心库目标框架 | `netstandard2.1` | `Directory.Build.props` 的 `GameFrameworkTargetFramework` |
| 适配层目标框架 | `net10.0` | `GodotAdapterTargetFramework` |
| GodotSharp / Godot.NET.Sdk | `4.8.0` | `GodotSharpVersion` / 适配层 csproj |
| 验证用引擎 | Godot 4.8.0 (.NET) | — |

使用 Godot 4.5.x（.NET 8）时，把 `Directory.Build.props` 改为：

```xml
<GameFrameworkTargetFramework>net8.0</GameFrameworkTargetFramework>
<GodotAdapterTargetFramework>net8.0</GodotAdapterTargetFramework>
<GodotSharpVersion>4.5.2</GodotSharpVersion>
```

并把 `src/GodotGameFramework/GodotGameFramework.csproj` 的 `Godot.NET.Sdk/4.8.0` 改成 `4.5.2`。
适配层只使用 Godot 4.2 以来长期稳定的 API，降版本一般不需要改代码。

## 文档

- [docs/analysis-gameframework.md](docs/analysis-gameframework.md)：上游框架架构分析（模块、规模、依赖、设计模式）
- [docs/analysis-re-ba.md](docs/analysis-re-ba.md)：RE_BA 到底扩展了什么，可整合性结论
- [docs/godot-mapping.md](docs/godot-mapping.md)：Unity → Godot 映射决策表（含踩坑记录）
- [docs/architecture.md](docs/architecture.md)：本移植的工程约定与生命周期约束
- [docs/resource-design.md](docs/resource-design.md)：资源系统替换设计
- [docs/porting-matrix.md](docs/porting-matrix.md)：逐模块移植状态、保真度、验证记录
- [docs/coding-standards.md](docs/coding-standards.md)：架构分层、实体/UI/事件/引用池防泄漏与命名规范
- [docs/usage-guide.md](docs/usage-guide.md)：Godot 中使用各模块的示例代码

## 许可

- 本项目遵循 [MIT License](LICENSE)。
- 核心库派生自 [EllanJiang/GameFramework](https://github.com/EllanJiang/GameFramework)，保留原始版权声明（见 [src/GameFramework/LICENSE.md](src/GameFramework/LICENSE.md)）。
