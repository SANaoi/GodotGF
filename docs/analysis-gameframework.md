# GameFramework 架构分析

> 分析对象：`EllanJiang/GameFramework`（核心库，MIT）+ `EllanJiang/UnityGameFramework`（Unity 适配层）。
> 分析方式：源码通读 + 逐模块统计 + 依赖梳理；统计数字来自 `ref/GameFramework` 的 HEAD 版本。

## 1. 规模与分层

| 层 | 位置 | 文件 | 行数 | 依赖 |
| --- | --- | --- | --- | --- |
| 核心库 | `GameFramework/` | 330 | 52,315 | 纯 C#（无 `UnityEngine` 引用） |
| Unity 适配层 | `UnityGameFramework/Scripts/Runtime` | 215 | ~19,000 | UnityEngine + 核心库 |
| Unity 编辑器工具 | `UnityGameFramework/Scripts/Editor` | 73 | ~9,900 | UnityEditor |

关键事实：**核心库完全引擎无关**。原工程 `TargetFrameworkVersion v3.5`、零 `UnityEngine` 引用，
所有 Unity 相关的活（AssetBundle、场景、音频、UI、网络实现）都在适配层。
这正是本移植能把核心库原样搬到 Godot 的前提。

### 1.1 模块规模（核心库）

| 模块 | 文件 | 行数 | 说明 |
| --- | --- | ---: | --- |
| Resource | 106 | 12,759 | 资源清单、依赖、加载代理、更新/校验/应用 |
| ObjectPool | 9 | 3,220 | 对象池 + 自动释放 |
| Utility | 15 | 3,088 | Text/Json/Converter/Path/Marshal/Verifier/Assembly |
| Entity | 16 | 2,916 | 实体、实体组、实体逻辑 |
| Sound | 18 | 2,844 | 声音组、代理、音频参数 |
| UI | 15 | 2,710 | UI 组、UI 表单、深度/遮挡 |
| Log | 3 | 2,523 | 日志门面（`[Conditional]`，编译期裁剪） |
| FileSystem | 12 | 2,370 | 自研文件系统（分块 + 字符串池） |
| Network | 22 | 2,361 | TCP 频道、心跳、粘包/分包 |
| Download | 17 | 2,059 | 下载代理、断点续传、重试 |
| Base | 10 | 1,999 | 模块入口、链表、多值字典、序列化基类 |
| Localization | 4 | 1,702 | 字典解析、17 个 GetString 重载 |
| DataTable | 7 | 1,583 | 二进制行表、行解析 |
| Fsm | 6 | 1,387 | 有限状态机 |
| WebRequest | 12 | 1,379 | HTTP 请求代理 |
| Scene | 8 | 1,020 | 场景加载/卸载 |
| DataProvider | 8 | 986 | 数据提供者（DataNode 的补充） |
| Setting | 3 | 847 | 设置存储 |
| DataNode | 4 | 834 | 树形数据结点 |
| TaskPool | 6 | 759 | 任务池（线程池封装） |
| Config | 4 | 645 | 文本/二进制配置解析 |
| Debugger | 5 | 547 | 调试器窗口管理 |
| ReferencePool | 4 | 511 | 引用池 |
| EventPool | 4 | 363 | 事件池 |
| Procedure | 3 | 310 | 流程（游戏状态机） |
| Event | 3 | 221 | 事件管理器（线程安全队列） |
| Variable | 2 | 123 | 变量基类 `Variable` / `Variable<T>` |
| DataStruct | 1 | 121 | 数据结构辅助 |
| Version | 2 | 95 | 版本号门面 |

## 2. 模块机制

### 2.1 模块注册与轮询

```csharp
GameFrameworkEntry.GetModule<IResourceManager>()   // 接口 -> 反射构造 GameFramework.ResourceManager
GameFrameworkEntry.Update(elapseSeconds, realElapseSeconds)  // 按 Priority 顺序轮询
GameFrameworkEntry.Shutdown()                      // 逆序关闭，最后清引用池/日志
```

* 模块类型名约定：`I{Name}Manager` → `GameFramework.{Name}.{Name}Manager`，靠 `Type.GetType` 反射创建。
* `GameFrameworkModule.Priority` 决定轮询顺序；关闭时**逆序**，保证依赖方先关。
* 这意味着：**新增模块不需要改入口代码**，只需接口 + 实现类命名规范。

### 2.2 三层结构：Manager / Agent / Helper

几乎所有模块都是同一个骨架：

```
XxxManager（核心逻辑、状态机、调度）
  ├── XxxAgent（单个任务/对象的状态机）
  └── IXxxHelper（引擎相关能力，由适配层提供）
```

例：`ResourceManager`（清单/依赖/更新）→ `ResourceLoader`/`ResourceAgent`（加载任务）→
`IResourceHelper` + `ILoadResourceAgentHelper`（读文件、解析、释放）；
`SoundManager` → `SoundAgent` → `ISoundAgentHelper`；
`DownloadManager` → `DownloadAgent` → `IDownloadAgentHelper`。

**这是移植时最重要的抽象**：适配层只要实现 helper 接口，模块逻辑可以 100% 复用。

### 2.3 对象池体系

* `ReferencePool`：无 GC 的临时对象复用（`IReference`），线程安全，严格模式可查泄漏。
* `EventPool`：事件参数池（`GameEventArgs` 必须实现 `Clear`）。
* `ObjectPool`：`ObjectBase` 对象的池，支持容量/过期/优先级/自动释放，内部用 `GameFrameworkLinkedList` 按优先级排序。
* `TaskPool`：线程池封装，`TaskPool.Update` 负责把完成回调投递回主线程（Unity 侧靠 `Update`）。

### 2.4 资源系统（最复杂的模块）

```
AssetName
  └─ 版本清单（PackageVersionList / UpdatableVersionList / LocalVersionList）
       ├─ Resource（Name/Extension/LoadType/Length/HashCode）
       │    └─ 位于 FileSystem（自研 .dat：块表 + 字符串池）
       └─ 依赖资源索引 → 递归加载
```

三种模式：`Package`（随包）、`Updatable`（可更新）、`UpdatableWhilePlaying`（边玩边下）。
流程：`InitResources` → `CheckResources` → `UpdateVersionList` → `UpdateResources` → 加载/卸载；
`VerifyResources` 做 CRC 校验，`ApplyResources` 应用资源包。

**关键的引擎耦合点只有两个 helper**：读文件字节、把字节变成引擎对象。
Godot 没有 AssetBundle（资源是独立文件、热更新单位是 `.pck`），所以本移植把这一层换成
「JSON 清单 + `ResourceLoader`」，详见 `docs/resource-design.md`。

### 2.5 事件系统

* `EventManager.Fire` 是**线程安全 + 延迟一帧**（内部 `GameFrameworkMultiDictionary` + 队列），
  `FireNow` 立即分发。
* 事件参数走 `ReferencePool`，所以 `Clear()` 必须把字段复位——这是使用框架最容易踩的坑。
* 所有模块的 `XxxEventArgs` 都实现 `GameEventArgs`，因此可以统一被事件系统承载。

### 2.6 数据驱动

| 模块 | 格式 | 用途 |
| --- | --- | --- |
| DataTable | 二进制（行长度前缀 + 行内容），由 `DataTableGenerator` 生成 `DRxxx` 类 | 大量静态配置（道具、角色、场景） |
| Config | 文本 `key=value` 或二进制 | 少量运行期配置 |
| Setting | `"GFS"` 头的自定义二进制（或 PlayerPrefs） | 玩家设置 |
| Localization | 制表符/逗号分隔的字典文本 | 多语言 |
| DataNode | 内存树（`Variable` 值） | 运行期数据挂载 |

注意（实测结论）：DataTable 的「行长度前缀」在上游运行时代码里是 **7bit 变长**，
但 `ref/RE_BA` 的生成器写的是 **4 字节 Int32**，两者不一致；本移植的解析器同时兼容两种
（`DataTableBinaryFormat.Auto`）。

### 2.7 生命周期

```
BaseComponent.Awake → 注册 Text/Version/Log/Compression/Json 辅助器
BaseComponent.Update → GameFrameworkEntry.Update(deltaTime, unscaledDeltaTime)
BaseComponent.OnDestroy → GameFrameworkEntry.Shutdown
```

其它组件的 `Awake` 只做「拿模块引用」，`Start` 才做真正的初始化（此时兄弟组件都已 Awake）。
这个顺序在 Godot 里需要重新设计，见 `docs/godot-mapping.md`。

## 3. 设计模式总结

| 模式 | 出现位置 | 作用 |
| --- | --- | --- |
| 门面 + 反射注册 | `GameFrameworkEntry`、`GameEntry` | 解耦模块获取，允许按需创建 |
| 模板方法 | `GameFrameworkModule`、`FsmState<T>`、`ProcedureBase` | 固定生命周期，子类填行为 |
| 代理/状态机 | `ResourceAgent`、`SoundAgent`、`DownloadAgent` | 把异步任务拆成可轮询的状态 |
| 策略/辅助器 | 所有 `I*Helper` | 隔离引擎差异，本移植的落点 |
| 对象池 | ReferencePool/EventPool/ObjectPool | 减少 GC、稳定帧率 |
| 回调 + 事件双通道 | 加载类 API | 调用方既能拿回调也能全局监听 |
| 编译期裁剪 | `Log.Debug/Info/...` 的 `[Conditional]` | 发布包零日志开销 |

## 4. 对本移植的启示

1. **核心库必须原样保留**——它已经把「引擎无关」做得很彻底，重写只会引入偏差。
2. **适配层是真正的工作量**，且要按 Godot 的模型重新设计（Node 生命周期、资源、UI、音频、网络）。
3. **helper 接口是移植契约**：拿到上游 helper 接口，逐个用 Godot API 实现即可。
4. **坑点集中在生命周期与线程**：Unity 的 `Awake/Start/Update` 顺序在 Godot 里不成立，
   核心库的 `TaskPool` 回调也会落在非主线程。
