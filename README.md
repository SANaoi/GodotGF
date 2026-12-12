# GodotFramework — GameFramework 的 Godot 4 / C# 移植

本仓库把 [EllanJiang/GameFramework](https://github.com/EllanJiang/GameFramework)（MIT）移植到 **Godot 4 + C#**，
并整合了 [SANaoi/RE_BA](https://github.com/SANaoi/RE_BA)（Unity 端扩展项目）里有价值的玩法实现。

```
godotframework/
├─ src/
│  ├─ GameFramework/            引擎无关核心（netstandard2.1，可同时被 Godot / Unity 引用）
│  └─ GodotGameFramework/       Godot 适配层（Node 组件，等价于 UnityGameFramework.Runtime）
├─ samples/
│  └─ GodotDemo/                可直接用 Godot 4 打开运行的示例工程（含 RE_BA 玩法整合）
├─ tests/
│  └─ GameFramework.Tests/      无第三方依赖的测试运行器
├─ tools/                       构建 / 参考仓库 / 数据表生成等脚本
├─ docs/                        分析、映射、移植矩阵
└─ ref/                         （gitignore）上游参考仓库
```

## 快速开始

```powershell
# 1) 拉取上游参考仓库（仅分析用）
./tools/bootstrap-refs.ps1

# 2) 离线构建（本机已验证）
dotnet build GodotFramework.sln

# 3) 运行测试
dotnet run --project tests/GameFramework.Tests

# 4) 用 Godot 4 打开 samples/GodotDemo/project.godot
```

### 版本说明

| 组件 | 版本 | 备注 |
| --- | --- | --- |
| 核心库目标框架 | `netstandard2.1` | 由 `Directory.Build.props` 的 `GameFrameworkTargetFramework` 控制 |
| Godot 适配层目标框架 | `net10.0` | 由 `GodotAdapterTargetFramework` 控制 |
| GodotSharp | `4.8.0` | 由 `GodotSharpVersion` 控制 |
| 验证用引擎 | Godot 4.8.0 (.NET) | 见 `docs/porting-matrix.md` |

如果使用 Godot 4.5.x（.NET 8），把 `Directory.Build.props` 中改为：

```xml
<GameFrameworkTargetFramework>net8.0</GameFrameworkTargetFramework>
<GodotAdapterTargetFramework>net8.0</GodotAdapterTargetFramework>
<GodotSharpVersion>4.5.2</GodotSharpVersion>
```

适配层代码刻意只使用 Godot 4.2 以来长期稳定的 API，因此降低版本通常不需要改代码。

## 文档

- [docs/analysis-gameframework.md](docs/analysis-gameframework.md)：上游框架架构分析（模块、依赖、设计模式、组件生命周期）
- [docs/analysis-re-ba.md](docs/analysis-re-ba.md)：RE_BA 到底扩展了什么，可整合性结论
- [docs/godot-mapping.md](docs/godot-mapping.md)：Unity → Godot API 映射决策表
- [docs/porting-matrix.md](docs/porting-matrix.md)：逐模块移植状态与保真度说明
- [docs/architecture.md](docs/architecture.md)：本移植的工程约定（新增模块请先读这个）
- [docs/usage-guide.md](docs/usage-guide.md)：在 Godot 中使用各模块的示例代码

## 许可

- 核心库派生自 GameFramework，遵循 MIT，保留原始版权声明（见 `src/GameFramework/LICENSE.md`）。
- 适配层与示例为本移植新增，同样以 MIT 发布。
