# Unity → Godot 映射决策

> 本文件记录移植时**实际做出**的映射决策，以及每个决策背后的原因。
> 不是"能对上就行"的对照表——Godot 有些概念没有对应物，硬套会破坏框架语义。

## 1. 工程与构建

| 主题 | Unity 做法 | Godot 做法 | 原因 |
| --- | --- | --- | --- |
| 核心库 | `GameFramework.dll`（net3.5） | `src/GameFramework`（netstandard2.1）+ 源码编入适配层程序集 | Godot 构建管线解析不了传递 `ProjectReference` |
| 适配层程序集 | `UnityGameFramework.Runtime`（MonoBehaviour 组件） | `GodotGameFramework`（Node 组件，**必须用 `Godot.NET.Sdk`**） | 只有 Godot SDK 会引入 `Godot.SourceGenerators`，缺少它则组件收不到 `_Ready`/`_Process`（实测） |
| 逻辑入口 | `GameFramework` 预制体 + `BaseComponent.Update` | autoload `GameFramework`（`Bootstrap.cs`，继承 `GameEntryHost`）用 `_Process` 驱动 `GameFrameworkEntry.Update` | autoload 跨场景存活，等价于 `DontDestroyOnLoad` |
| 组件树构建 | 编辑器里拖组件 | 在 `Bootstrap._Ready()` 中以强类型代码按顺序 `AddChild` 装配各组件 | 避免维护大量场景节点与壳脚本，IDE 自动补全和重构；`Procedure` 首帧延迟启动 |
| 编辑器工具 | `UnityEditor` 扩展（ResourceBuilder/DataTableGenerator） | 独立 .NET 控制台工具（`tools/`） | 不依赖编辑器，可进 CI，离线可测 |

## 2. 生命周期（最容易踩坑）

| Unity | Godot | 差异与结论 |
| --- | --- | --- |
| `Awake` | `_Ready`（子节点先于父节点） | 组件在 `_Ready` 注册到 `GameEntry` |
| `Start` | `_Ready` 之后 | 上游用 `Start` 解决"兄弟组件 Awake 顺序"，Godot 里 `_Ready` 同步触发，**在 `_Ready` 里 AddChild 的节点会立刻 `_Ready`**，所以顺序可控 |
| `Update` | `_Process(double delta)` | delta 已被 `Engine.TimeScale` 缩放 |
| `FixedUpdate` | `_PhysicsProcess` | |
| `OnDestroy` | `_ExitTree` / `QueueFree` | |
| `Time.deltaTime` | `delta` | |
| `Time.unscaledDeltaTime` | 自己用 `Time.GetTicksUsec()` 算 | Godot 的 `_Process` delta 已被缩放，真实时间要单独计时 |

**两条硬约束（实测得出）**：

1. 在 autoload 的 `_EnterTree` 里 `AddChild` 的子节点，`_Ready` 会被推迟到整棵树就绪之后，
   父节点 `_Ready` 时拿不到它们 → **组件树必须在 `_Ready` 里构建**。
2. 在 `_Ready` 里 `AddChild` 的节点，`_Ready` 是**同步**调用的 → 构建顺序即初始化顺序。

## 3. 类型与 API

| Unity | Godot | 备注 |
| --- | --- | --- |
| `GameObject` | `Node` | |
| `Transform` | `Node3D` / `Node2D` | 2D/3D 分离 |
| `Vector2/3/4`、`Quaternion`、`Color`、`Rect` | `Vector2/3/4`、`Quaternion`、`Color`、`Rect2` | 已提供 38 个 `VarXxx` |
| `Object.Destroy` | `Node.QueueFree()` / `GodotObject.Dispose()` | |
| `Instantiate(prefab)` | `PackedScene.Instantiate()` | |
| `Resources.Load` | `ResourceLoader.Load` / `LoadThreadedRequest` | |
| `AssetBundle` | `.pck` + 资源清单 | Godot 无 bundle |
| `TextAsset` | `FileAccess` 读文本 / `Resource` | |
| `PlayerPrefs` | `ConfigFile` + `user://*.cfg` | |
| `JsonUtility` | `System.Text.Json` | 默认 `IncludeFields=true` 兼容 JsonUtility 风格 |
| `UnityWebRequest` / `WWW` | `System.Net.Http.HttpClient` | 后台线程 + `MainThreadDispatcher` 回主线程 |
| `AudioSource` / `AudioClip` | `AudioStreamPlayer` / `AudioStream` | 3D 用 `AudioStreamPlayer3D` |
| `Canvas` / `RectTransform` | `CanvasLayer` / `Control` | |
| `SceneManager.LoadScene` | `SceneComponent.LoadScene` + `SceneRoot` | additive load；由 `ProcedureChangeScene` 在成功后卸载旧场景 |
| `Application.Quit` | `SceneTree.Quit` | |
| `Application.targetFrameRate` | `Engine.MaxFps` | |
| `Time.timeScale` | `Engine.TimeScale`（必须 > 0） | 暂停时用 `0.0001` 近似，`IsGamePaused` 表达真实语义 |
| `Application.runInBackground` | `OS.LowProcessorUsageMode`（取反） | |
| `Screen.sleepTimeout` | `DisplayServer.ScreenSetKeepOn` | |
| `Screen.dpi` | `DisplayServer.ScreenGetDpi` | |
| `Debug.Log*` | `GD.Print` / `GD.PushWarning` / `GD.PrintErr` | 统一走 `Log` 门面 |
| `UnityEvent` | C# `event EventHandler<T>` | 见下 |
| `[SerializeField]` | `[Export]` | 只支持 Variant 兼容类型 |
| `MonoBehaviour` | `Node` | 类必须 `partial`（源生成器要求） |

## 4. 事件模型

上游组件用 `UnityEvent<XxxEventArgs>` + 事件池（`EventComponent.Fire`）双通道。
本移植统一为 **C# 事件**：

```csharp
public event EventHandler<ShowEntitySuccessEventArgs> ShowEntitySuccess;
```

原因：
1. Godot 的 C# 信号（`[Signal]`）不支持泛型委托，也不支持 `EventHandler<T>`；
2. C# 事件是 .NET 原生习惯，调试器/IDE 支持更好；
3. 事件池通道仍然保留（`EventComponent` 原样移植），需要全局解耦时继续用它。

`XxxEventArgs` 的字段与上游一致，因此迁移代码时只需要把 `+=` 的目标从 UnityEvent 换成 C# 事件。

## 5. 资源系统

见 `docs/resource-design.md`。一句话：**JSON 清单（资源名 → 路径/依赖/分组）+ `ResourceLoader`**，
实现 `IResourceManager` 全部对外成员；热更新以 `.pck` 为单位（`ProjectSettings.LoadResourcePack`）。

## 6. 网络与文件

* 核心库 `NetworkManager` 自带 `System.Net.Sockets` 的 TCP 实现 → **直接可用**，适配层只做组件门面 + 事件转发。
* `FileSystem` 模块的自研文件系统（块表 + 字符串池）与引擎无关 → 直接用；
  适配层提供 `GodotFileSystemStream`（把 Godot `FileAccess` 适配成 `FileSystemStream`）。
* 下载/HTTP 用 BCL `HttpClient`：桌面/移动可用；**Web 导出不支持**（需要换 `HTTPRequest` 节点），
  已在 `Download`/`WebRequest` 模块的限制里写明。

## 7. 未映射/不适用

| Unity 特性 | 处理 |
| --- | --- |
| `AssetBundle` 打包器、二进制版本清单 | 不移植（Godot 无对应物），用清单 + pck 替代 |
| `PlayerPrefs` | 不移植，用 `FileSettingHelper` / `ConfigFileSettingHelper` |
| `UnityEditor` 工具链 | 不移植，改写成独立工具或 Godot 编辑器插件 |
| `FindObjectsOfType` 等场景查询 | 用 `GetTree().GetNodesInGroup` / 信号替代 |
| `ScriptableObject` 配置资产 | 用 `Resource` 或 JSON/二进制配置 |
