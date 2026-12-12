# GodotFramework — GameFramework 的 Godot 4 / C# 移植

把 [EllanJiang/GameFramework](https://github.com/EllanJiang/GameFramework)（MIT）移植到 **Godot 4 + C#**，
并整合 [SANaoi/RE_BA](https://github.com/SANaoi/RE_BA)（Unity 端扩展项目）里可复用的玩法层实现。

**状态**：核心库 29 个模块全部移植并通过构建；适配层 21 个组件全部可用；
示例工程已在 **Godot 4.8 (.NET)** 中实际启动、注册组件、收发事件、按名字加载资源。逐模块状态见
[docs/porting-matrix.md](docs/porting-matrix.md)。

```
godotframework/
├─ src/
│  ├─ GameFramework/              引擎无关核心（netstandard2.1，可同时被 Godot / Unity 引用）
│  ├─ GodotGameFramework/         Godot 适配层（Node 组件；内含核心库源码，单 DLL 交付）
│  └─ GodotGameFramework.Manifest 资源清单模型 + 生成器（无 Godot 依赖，可单测）
├─ samples/GodotDemo/             可直接用 Godot 4 打开运行的示例工程
├─ tests/GameFramework.Tests/     无第三方依赖的测试运行器（21 个测试）
├─ tools/                         ResourceManifestBuilder、DataTableGenerator、ApiProbe、变量生成器、参考仓库脚本
├─ docs/                          架构分析、RE_BA 分析、Godot 映射、移植矩阵、使用指南
└─ ref/                          （gitignore）上游参考仓库
```

## 快速开始

```powershell
# 1) 拉取上游参考仓库（仅分析用，可跳过）
./tools/bootstrap-refs.ps1

# 2) 构建（离线可完成：NuGet 源已指向本地 packages/）
dotnet build GodotFramework.sln          # 核心库 + 测试 + 清单库 + 工具（含数据表生成器）
dotnet build src/GodotGameFramework      # Godot 适配层（Godot.NET.Sdk）
dotnet build samples/GodotDemo           # 示例工程

# 3) 测试
dotnet run --project tests/GameFramework.Tests
# => passed: 21, failed: 0

# 4) 一键验证（构建 + 21 个单测 + 16 项运行时自检 + demo 冒烟）
tools\verify.cmd <godot-mono-console.exe>

# 5) 用 Godot 4.8 (.NET) 打开 samples/GodotDemo/project.godot，或单独跑自检
<godot-mono> --headless --path samples/GodotDemo --scene res://Assets/SelfTest.tscn
<godot-mono> --headless --path samples/GodotDemo --quit-after 150
```

### 已验证的输出

```
Game Framework Version: 2021.05.31
Game Version: 0.1.0 (1)
Godot Version: 4.8-stable (official)
.NET Version: 10.0.7
Bootstrap ready, registered components: 21
资源清单初始化完成：2 个资源，3 个资源组，内部资源版本 1。
LoadAsset success: Scenes/Main -> PackedScene (0.015s)
物品数据表加载完成：Id=5000 NameKey=Item.Envelope Icon=Icons/Envelope
拾取事件：ItemId=5000 Count=1 Success=True
实体 1001 OnShow，节点=CubeEntity
LOCALIZATION zh loaded=True bag=玩家 start=开始
LOCALIZATION en loaded=True bag=Player start=Start
BAG grid refreshed: cells=1 total=1
PROCEDURE Launch: game=0.1.0 framework=2021.05.31
PROCEDURE Preload done: ready=True elapsed=0.017s
PROCEDURE Menu: ready
PROCEDURE Level: enter level (chain finished)
玩家状态： -> PlayerIdleState / Move / Run / Dash / Idle / Aim / Idle
demo tick frame=120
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
- [docs/architecture.md](docs/architecture.md)：本移植的工程约定与三条硬约束
- [docs/resource-design.md](docs/resource-design.md)：资源系统替换设计
- [docs/porting-matrix.md](docs/porting-matrix.md)：逐模块移植状态、保真度、验证记录
- [docs/usage-guide.md](docs/usage-guide.md)：Godot 中使用各模块的示例代码

## 许可

- 核心库派生自 GameFramework，遵循 MIT，保留原始版权声明（见 `src/GameFramework/LICENSE.md`）。
- 适配层、示例、工具为本移植新增，同样以 MIT 发布。
