# 移植工程约定（架构说明）

本文件是后续所有模块实现的**规范**。新增/修改模块前先读。

## 1. 三层结构

```
GameFramework (netstandard2.1)        GodotGameFramework (Godot.NET.Sdk, net10.0)     GodotDemo (Godot project)
--------------------------------      ----------------------------------------      -------------------------
纯 C#，零引擎依赖                       Node 组件 + Godot API 适配                      场景、资源、玩法、数据表
GameFrameworkEntry.Update()           GameEntryHost._Process(delta) 驱动               autoload: GameFramework (Bootstrap.cs)
模块 Manager（19 个）                   各 XxxComponent 门面                              Procedures / 玩法脚本
```

### 为什么适配层是"单程序集"

`GodotGameFramework.dll` 里同时包含：
1. **核心库源码**（`src/GameFramework/**/*.cs` 通过 `<Compile Include>` 编入）；
2. **清单库源码**（`src/GodotGameFramework.Manifest/**/*.cs`）；
3. **适配层源码**（`src/GodotGameFramework/**/*.cs`）。

原因有两条，都是实测出来的：

* Godot 的构建管线解析不了**传递 `ProjectReference`**（`Godot -> Adapter -> Core` 会静默失败：
  `_GetProjectReferenceTargetFrameworkProperties` 无诊断地返回失败）；
* Godot 的 C# 脚本系统依赖 `Godot.SourceGenerators`，而它只随 `Godot.NET.Sdk` 提供。

独立工程 `src/GameFramework`、`src/GodotGameFramework.Manifest` 仍然保留：
前者给单元测试与 Unity 端复用，后者给清单工具与测试直接引用（都是「源码编入」而非项目引用，
避开上面第 1 条）。

### 解决方案文件（.sln）的边界

`GodotFramework.sln` 只包含**普通 SDK 工程**（core / tests / manifest / 工具）。
使用 Godot.NET.Sdk 的工程（`src/GodotGameFramework`、`samples/GodotDemo`）**不能**放进 .sln：
solution restore 阶段会无诊断失败。它们用 `dotnet build <csproj>` 单独构建，Godot 编辑器也是这样构建的。


### 为什么核心库保持零引擎依赖

上游 `EllanJiang/GameFramework` 本身就是引擎无关的（原始工程 `TargetFrameworkVersion v3.5`，无 `UnityEngine` 引用）。
本移植把核心库**原样迁移**到 `netstandard2.1`，因此：

* 每个模块的逻辑与上游逐行一致（保真度最高）；
* 同一份核心库既能给 Godot 用，也能给 Unity 用；
* 适配层是真正需要按引擎重写的部分，边界清晰。

> 结论：**核心库 = 直接源码移植（source port）**；**适配层 = 面向 Godot 的新实现**（架构参照 `UnityGameFramework.Runtime`）。

## 2. 组件生命周期（Godot 与 Unity 的差异）

### 2.1 三条实测结论（改代码前必须先看）

1. **适配层必须用 `Godot.NET.Sdk` 构建。**
   Godot 的 C# 脚本系统依赖 `Godot.SourceGenerators` 给每个 `Node` 子类生成 `ScriptPath` 与
   lifecycle trampoline。只有 Godot SDK 会引入这个生成器；用普通 `Microsoft.NET.Sdk` + `GodotSharp`
   包编译出来的类，在引擎里**收不到 `_Ready`/`_Process`**（现象：组件注册表永远是 null，且没有任何报错）。
2. **框架组件在 `Bootstrap._Ready()` 中按顺序代码装配。**
   `Bootstrap` 继承 `GameEntryHost` 并作为 autoload 挂在根节点；在 `_Ready()` 中 `AddChild` 添加的各组件子节点会同步执行各自 `_Ready()`，因此装配顺序即初始化顺序（`Base` 排在最前，`Procedure` 排在最后）。
3. **依赖其他组件的流程延迟到首帧启动。**
   Godot 的子节点 `_Ready` 先于父节点，且兄弟节点按场景顺序执行；`Procedure` 等一帧后再进入入口流程，
   因此流程使用组件时注册表已就绪。

### 2.2 对照表

| Unity | Godot 4 | 说明 |
| --- | --- | --- |
| `MonoBehaviour.Awake()` | `Node._Ready()`（子节点先于父节点） | 组件在此注册到 `GameEntry` |
| `MonoBehaviour.Update()` | `Node._Process(double delta)` | 每帧 |
| `MonoBehaviour.FixedUpdate()` | `Node._PhysicsProcess(double delta)` | 物理帧 |
| `MonoBehaviour.OnDestroy()` | `Node._ExitTree()` / `_Notification(NotificationPredelete)` | 注销 |
| `SceneManager.LoadScene` | `SceneComponent.LoadScene()`，实例化到 `SceneRoot` | 允许新旧场景短暂共存；加载成功后由流程卸载旧场景 |
| `DontDestroyOnLoad` | autoload（`project.godot` 的 `[autoload]`） | |
| `Application.Quit()` | `GetTree().Quit()` | |
| `Time.deltaTime` | `_Process` 的 `delta` | |

**生命周期约定**

1. `GameFramework`（`Bootstrap.cs`）以 autoload 单例存在，`GameEntryHost._Process` 驱动 `GameFrameworkEntry.Update`；
   静态组件查询 API 仍叫 `GameEntry`，例如 `GameEntry.GetComponent<ResourceComponent>()`。
2. 每个 `GameFrameworkComponent` 在 `_Ready` 中 `GameEntry.RegisterComponent(this)`；`_ExitTree` 中 `UnregisterComponent(this)`。
3. 组件之间的依赖不要用 `[RequireComponent]`，用 `GameEntry.GetComponent<T>()` 在 `_Ready` 之后解析。
4. 逻辑时间 `elapseSeconds` = `_Process` 的 `delta`（受 `Engine.TimeScale` 影响）；
   真实时间 `realElapseSeconds` 由 `GameEntryHost` 用 `Time.GetTicksUsec()` 单独测量。
5. 框架日志在 `GameEntryHost._EnterTree` 里就装一个默认 `ILogHelper` 兜底，
   否则 `BaseComponent` 初始化之前的日志会被静默丢弃。


## 3. 命名与目录约定

适配层命名空间统一 `GodotGameFramework.Runtime`，目录与核心模块同名：

```
src/GodotGameFramework/
├─ Base/            GameEntry, GameFrameworkComponent, BaseComponent
├─ Utility/         Log, Helper, UnityExtension 的 Godot 版
├─ Config/          ConfigComponent, DefaultConfigHelper
├─ DataNode/        DataNodeComponent
├─ DataTable/       DataTableComponent, DataTableHelperBase
├─ Debugger/        DebuggerComponent（Godot 自绘面板）
├─ Download/        DownloadComponent, HTTPRequest 代理
├─ Entity/          EntityComponent, Entity, EntityLogic
├─ Event/           EventComponent
├─ FileSystem/      FileSystemComponent
├─ Fsm/             FsmComponent
├─ Localization/    LocalizationComponent
├─ Network/         NetworkComponent
├─ ObjectPool/      ObjectPoolComponent
├─ Procedure/       ProcedureComponent
├─ ReferencePool/   ReferencePoolComponent
├─ Resource/        ResourceComponent + Godot 资源管理器
├─ Scene/           SceneComponent
├─ Setting/         SettingComponent
├─ Sound/           SoundComponent, SoundAgent
├─ UI/              UIComponent, UIForm, UIGroup
├─ Variable/        VarXxx（Godot 类型变量）
└─ WebRequest/      WebRequestComponent
```

* 公开 API 尽量与 `UnityGameFramework.Runtime` 同名同形（`GameEntry.GetComponent<EntityComponent>()`、`EntityComponent.ShowEntity(...)`），
  便于对照上游文档与 `GameMain` 示例迁移。
* 事件：上游用 `UnityEvent` + `xxxEventArgs`；本移植用 **C# 事件**（`public event EventHandler<ShowEntitySuccessEventArgs> ShowEntitySuccess`），
  `xxxEventArgs` 类保持同名同字段。这样更符合 .NET 习惯，也避免 Godot 信号与 C# 泛型事件混用的复杂度。
* 注释与日志文案沿用中文，保留上游“为什么这么做”的设计意图。

## 4. 线程与异步

核心库内部有 `TaskPool`，部分回调可能在线程池线程上抛出。Godot 的 `Node` API **不是线程安全的**，因此：

* 适配层所有“回到主线程”的动作走 `MainThreadDispatcher.Enqueue(Action)`；
* `MainThreadDispatcher` 是 `GameEntry` 内的一个队列，在 `_Process` 中排空；
* 资源加载用 `ResourceLoader.LoadThreadedRequest` + `_Process` 轮询，或 `Task.Run` + dispatcher 回主线程。

原则：**任何 Godot 对象（Node/Resource/RefCounted）只能在主线程创建或访问**。

## 5. 资源系统（Godot 与 Unity 的差异）

上游资源系统围绕 AssetBundle + 版本清单（`GameFrameworkVersion.dat`）构建。
Godot 的对应物是 **导出后的 `.pck` + `res://` 路径**，没有“把一堆资产打进 bundle 再按名字取”的概念。
因此本移植采用**清单（manifest）+ Godot ResourceLoader** 方案，实现 `IResourceManager` 的全部对外能力：

| 能力 | 上游实现 | 本移植 |
| --- | --- | --- |
| 按名字加载资源 | `LoadAsset(name, type)` → AssetBundle | manifest: `name → res://path`，`ResourceLoader.LoadThreadedRequest` |
| 资源依赖 | 版本清单内记录的 bundle 依赖 | manifest 中的 `dependencies` 显式声明，加载时先递归加载依赖 |
| 资源组 | `ResourceGroup` | 同名保留，manifest 中声明分组 |
| 引用计数卸载 | `UnloadAsset` + bundle ref count | `GodotObject` 引用计数 + 组内计数 |
| 更新/校验/下载 | 版本清单 + 断点续传 | `user://` 覆盖 pck：`ProjectSettings.LoadResourcePack()`，可选 HTTP 下载 `.pck` |
| 编辑期直接加载 | Editor 模式 | `res://` 直读 |

不提供的部分（会在 `docs/porting-matrix.md` 写明）：AssetBundle 打包器、`ResourceBuilder` 编辑器工具链、二进制版本清单格式。
配套提供 `tools/GodotResourceManifest` 控制台工具，扫描资源目录生成 manifest JSON。

## 6. 保真度分级

`docs/porting-matrix.md` 用以下等级描述每个模块：

* **A 完整**：接口与行为都还原，含边界情况。
* **B 等价替换**：语义等价，但底层机制按 Godot 改写（如资源系统、音频、网络）。
* **C 子集**：主要能力可用，部分上游能力缺失（明确列出缺失项）。
* **D 占位**：仅有接口与文档，功能未实现（尽量不出现）。

## 7. 测试约定

`tests/GameFramework.Tests` 是**无第三方依赖**的控制台测试运行器（离线环境下无法 restore xunit）。
每个模块至少覆盖：正常路径、边界、异常。

```csharp
TestRunner.Run("DataTable/Parse", () => { ... Assert.Equal(1, x); });
```
