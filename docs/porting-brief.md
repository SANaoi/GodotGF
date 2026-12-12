# 模块移植作业书（给移植者/子代理的规范）

本文件是 `docs/architecture.md` 的配套执行清单。移植任何一个模块，按本清单走。

## 1. 输入

| 输入 | 位置 |
| --- | --- |
| 上游适配层实现（Unity，参照物） | `ref/UnityGameFramework/Scripts/Runtime/<Module>/` |
| 上游核心接口（必须实现的契约） | `src/GameFramework/<Module>/I<Module>Manager.cs` |
| 上游模块文档与示例 | `ref/UnityGameFramework/README.md`、`ref/GameFramework/README.md` |
| 本仓库约定 | `docs/architecture.md` |
| 已完成范例 | `src/GodotGameFramework/Base/`、`src/GodotGameFramework/Event/EventComponent.cs` |

## 2. 产出

1. `src/GodotGameFramework/<Module>/` 下的组件与辅助器；
2. 若模块有事件参数，逐个补 `EventArgs` 类（字段与上游一致）；
3. 模块内每个公开成员都要有中文 XML 注释；
4. 在 `docs/porting-matrix.md` 里补一行状态（A/B/C/D + 缺失项）。

## 3. 硬性约定

```csharp
//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework.Xxx;
using Godot;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// Xxx 组件。
    /// </summary>
    public sealed partial class XxxComponent : GameFrameworkComponent
    {
        private IXxxManager m_XxxManager = null;

        /// <summary>组件初始化（等价上游 Awake）。</summary>
        protected override void OnGameFrameworkComponentInit()
        {
            m_XxxManager = GameFrameworkEntry.GetModule<IXxxManager>();
            if (m_XxxManager == null)
            {
                Log.Fatal("Xxx manager is invalid.");
                return;
            }
        }
    }
}
```

* **类必须是 `partial`**：Godot 源生成器（`Godot.SourceGenerators`）要求所有继承 `GodotObject` 的类型是 partial，否则构建时报 GD0001。
* 命名空间固定 `GodotGameFramework.Runtime`。
* 使用 `_Ready` 时不要覆盖 `GameFrameworkComponent._Ready`，改写 `OnGameFrameworkComponentInit`。
* Unity 的 `[SerializeField]` → Godot 的 `[Export]`；`Awake` → `OnGameFrameworkComponentInit`；`Start` → `_Ready` 之后自行用标志位做一次性初始化；`Update` → `_Process(double delta)`。
* Unity 事件（`UnityEvent<...>` + `xxxEventArgs`）→ C# 事件：`public event EventHandler<XxxEventArgs> Xxx;`，`EventArgs` 类字段与上游一致。
* Unity 协程 → Godot 用 `async` + `ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame)`，或状态机轮询。
* 日志一律走 `Log.Info/Warning/Error/Fatal`，不要直接 `GD.Print`（Debugger 面板依赖统一入口）。
* 路径一律用 `PathUtil`，不要硬编码 `res://`。
* 线程回调一律 `MainThreadDispatcher.Enqueue(...)`。
* 不要改 `src/GameFramework/`（核心库视为第三方、不修改），除非作业书明确要求。
* 不要改其他模块目录下的文件。

## 4. 命名对照

| 上游 | 本移植 |
| --- | --- |
| `UnityGameFramework.Runtime` | `GodotGameFramework.Runtime` |
| `UnityEngine.Object` | `GodotObject` |
| `GameObject` | `Node` |
| `Transform` | `Node3D` / `Node2D`（按 3D/2D 区分） |
| `AssetBundle` | Godot `Resource` / `.pck` 挂载（见 architecture.md 第 5 节） |
| `PlayerPrefs` | `ConfigFile` 或 `user://settings.cfg` |
| `JsonUtility` | `System.Text.Json`（`DefaultJsonHelper`） |
| `UnityWebRequest` | `HttpRequest`（Node 子节点） |
| `WWW` | `HttpClient`（BCL） |
| `AudioSource` / `AudioClip` | `AudioStreamPlayer` / `AudioStream` |
| `Canvas` / `RectTransform` | `CanvasLayer` / `Control` |
| `SceneManager` | `SceneTree` |
| `Application.Quit` | `GetTree().Quit` |
| `Time.deltaTime` | `_Process` 的 `delta` |

## 5. 验收

```powershell
dotnet build src/GodotGameFramework -v q       # 0 error
dotnet run --project tests/GameFramework.Tests # 已有测试必须全绿
```

需要在报告里给出：

1. 新增文件清单；
2. 上游公开 API 对照表（上游成员 → 本移植成员），标明缺失项及原因；
3. 保真度等级（A/B/C/D）与已知限制。
