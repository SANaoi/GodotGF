# 使用指南（Godot 4 + C#）

> 目标：把上游 `UnityGameFramework` 的用法一对一映射到本移植。
> 除特别说明外，API 名称与上游相同；差异只在"引擎对象"上（`GameObject` → `Node` 等）。

## 1. 启动框架

`project.godot` 里注册 autoload（demo 已经这么做）：

```ini
[autoload]
GameFramework="*res://Bootstrap.cs"
```

`Bootstrap.cs` 继承 `GameEntryHost`，作为框架唯一 autoload 入口，在 `_Ready()` 中按初始化顺序以强类型代码装配全部组件（`Base` 最先，`Procedure` 最后），无需维护 21 个场景节点或壳脚本。

- **配置流程**：调用 `procedure.SetProcedures<ProcedureLaunch>(typeof(ProcedureLaunch), ...)`；
- **替换辅助器**：调用强类型泛型方法，如 `localization.SetLocalizationHelper<XmlLocalizationHelper>()`、`baseComponent.SetLogHelper<MyLogHelper>()`；
- **配置实体/界面/声音组**：直接向 `entity.EntityGroups.Add(new EntityGroupSetting(...))` 添加。

运行时可在 Scene 面板切换到 **Remote** 查看 `GameFramework` 及其所有组件子节点。`Procedure` 会延迟一帧再启动入口流程，确保所有组件注册完成。

之后任何脚本都可以：

```csharp
EventComponent events = GameEntry.GetComponent<EventComponent>();
ResourceComponent resource = GameEntry.GetComponent<ResourceComponent>();
```

## 2. 日志

```csharp
Log.Info("Game Version: {0}", Version.GameVersion);   // 走 GameFrameworkLog -> DefaultLogHelper -> GD.Print
Log.Warning("hp low: {0}", hp);
Log.Error("load failed: {0}", assetName);
```

> `Log.*` 带 `[Conditional("ENABLE_LOG")]`：没有定义该符号时调用会被编译器**完全删除**。
> 本仓库在 `Directory.Build.props` 默认定义，发布时去掉即可。

## 3. 事件

```csharp
// 定义事件参数（记得 Clear 复位所有字段，否则引用池复用会串数据）
public sealed class PlayerDeadEventArgs : GameEventArgs
{
    public static readonly int EventId = typeof(PlayerDeadEventArgs).GetHashCode();
    public override int Id => EventId;
    public int KillerId { get; private set; }

    public static PlayerDeadEventArgs Create(int killerId)
    {
        var e = ReferencePool.Acquire<PlayerDeadEventArgs>();
        e.KillerId = killerId;
        return e;
    }

    public override void Clear() => KillerId = 0;
}

// 订阅 / 取消
events.Subscribe(PlayerDeadEventArgs.EventId, OnPlayerDead);
events.Unsubscribe(PlayerDeadEventArgs.EventId, OnPlayerDead);

// 抛出（默认下一帧分发，线程安全）
events.Fire(this, PlayerDeadEventArgs.Create(1001));
// 立即分发（非线程安全）
events.FireNow(this, PlayerDeadEventArgs.Create(1001));
```

## 4. 资源

### 4.1 生成清单

```powershell
dotnet run --project tools/ResourceManifestBuilder -- `
    samples/GodotDemo/Assets res://Assets samples/GodotDemo/resource_manifest.json `
    --version 0.1.0 --internal-version 1 --include .tscn,.tres,.png,.ogg
```

清单是「资源名 → 路径 + 依赖 + 分组」的 JSON，运行时由 `ResourceComponent` 读取。

### 4.2 加载资源

```csharp
var resource = GameEntry.GetComponent<ResourceComponent>();

resource.LoadAsset("UI/Form/BagForm", typeof(PackedScene),
    new LoadAssetCallbacks(
        (assetName, asset, duration, userData) =>
        {
            var scene = (PackedScene)asset;
            AddChild(scene.Instantiate());
        },
        (assetName, status, error, userData) => Log.Error("load {0} failed: {1}", assetName, status)));

// 卸载
resource.UnloadAsset(scene);
```

### 4.3 依赖与分组

* 依赖在清单里声明（`dependencies`），加载时自动递归加载；
* 分组（`groups`）对应上游 `ResourceGroup`，用于统计与批量卸载：

```csharp
IResourceGroup group = resource.GetResourceGroup("UI");
Log.Info("ui assets: {0}", group.TotalCount);
```

## 5. 数据表

```csharp
// DRItem 由数据表生成器产出（见下方工具用法）
IDataTable<DRItem> table = GameEntry.GetComponent<DataTableComponent>()
    .GetDataTable<DRItem>();

DRItem item = table.GetDataRow(5000);
Log.Info("item: {0}", item.NameKey);
```

二进制格式：`[行长度][行内容]...`；行长度同时兼容 7bit 变长与 4 字节 Int32（`DataTableBinaryFormat.Auto`）。

## 6. 配置 / 设置 / 本地化

```csharp
var config = GameEntry.GetComponent<ConfigComponent>();
config.ReadData("Configs/Game", OnConfigLoaded);   // key=value 文本或二进制

var setting = GameEntry.GetComponent<SettingComponent>();
setting.SetInt("Graphics/Quality", 3);
setting.Save();

var localization = GameEntry.GetComponent<LocalizationComponent>();
localization.Language = Language.ChineseSimplified;
string text = localization.GetString("Item.Envelope.Name");
```

## 7. 状态机与流程

```csharp
var fsm = GameEntry.GetComponent<FsmComponent>().CreateFsm(this, new IdleState(), new MoveState());
fsm.Start<IdleState>();
```

流程（Procedure）用于「启动 → 检查更新 → 预加载 → 主菜单 → 关卡」这类全局状态：

```csharp
var procedure = GameEntry.GetComponent<ProcedureComponent>();
procedure.StartProcedure<ProcedureLaunch>();
```

## 8. HTTP 与下载

```csharp
var web = GameEntry.GetComponent<WebRequestComponent>();
web.AddWebRequest("https://example.com/api/ping", new WebRequestCallbacks(OnSuccess, OnFailure));

var download = GameEntry.GetComponent<DownloadComponent>();
download.AddDownload("patch", "https://example.com/patch.pck", userData: null);  // 支持 Range 断点续传
```

## 9. 对象池

```csharp
public partial class Bullet : ObjectBase        // ObjectBase : Node
{
    protected override void OnSpawn() { Visible = true; }
    protected override void OnUnspawn() { Visible = false; }
}

var pool = GameEntry.GetComponent<ObjectPoolComponent>()
    .CreateSingleSpawnObjectPool<Bullet>("Bullets", 64, 60f);
Bullet bullet = pool.Spawn<Bullet>();   // 需要游戏侧提供 Spawn 逻辑
bullet.Release();
```

## 10. 线程注意事项

核心库的 `TaskPool`、文件读取、下载回调可能落在**线程池线程**上。
Godot 的对象只能在主线程创建/访问，所以：

* 适配层内部已把所有回调包进 `MainThreadDispatcher`；
* 自己写的异步代码也请使用 `MainThreadDispatcher.Enqueue(() => { ... })` 回到主线程。

## 11. 数据表生成器（RE_BA 工具链的 .NET 重写）

```powershell
# 一键批量把 samples/GodotDemo/GameMain/DataTables/*.txt 生成为 *.bytes + DR*.cs + *Id.cs（含 AssetName 列的表）
tools\gen-datatables.cmd

# 也可手动指定输入、代码目录、二进制目录和 --enum
dotnet run --project tools/DataTableGenerator -- `
    samples/GodotDemo/GameMain/DataTables `
    samples/GodotDemo/GameMain/DataTables `
    GodotDemo.GameMain `
    --code-dir samples/GodotDemo/GameMain/Scripts/DataTable `
    --bytes-dir samples/GodotDemo/GameMain/DataTables `
    --enum
```

生成的 `DRxxx` 继承 `DataRowBase`，重写文本和二进制两种 `ParseDataRow`；带 `AssetName` 列的表（如 `UIForm.txt`）还会自动生成 `UIFormId` 枚举，业务代码可直接 `GameEntry.UI.OpenUIForm(UIFormId.BagForm, userData)`。

## 12. 状态机与流程（RE_BA 玩法层）

```csharp
// 玩家状态机：Finite State Machine 复用框架 FsmComponent
IFsm<PlayerLogic> fsm = fsmComponent.CreateFsm("Player", this,
    new PlayerIdleState(), new PlayerMoveState(), new PlayerRunState(),
    new PlayerDashState(), new PlayerAimState());
fsm.Start<PlayerIdleState>();

// 启动流程链：ProcedureComponent 负责创建/切换，流程里用 ChangeState<T> 推进
procedure.SetAvailableProcedureTypeNames(
    "GameMain.ProcedureLaunch", "GameMain.ProcedurePreload",
    "GameMain.ProcedureChangeScene", "GameMain.ProcedureMenu",
    "GameMain.ProcedureLevel");
procedure.SetEntranceProcedureTypeName("GameMain.ProcedureLaunch");
```

状态/流程类都继承框架基类（`FsmState<T>` / `ProcedureBase`），
游戏程序集里重写生命周期要用 `protected override`（基类是 `protected internal`）。

## 13. 调试器

游戏内按 **F1** 打开调试面板，包含：Console（最近 200 条日志）、Time/FPS、Procedure（当前流程和已运行时间）、System、Screen、
Reference Pool、Object Pool、Resource、Settings（主音量/静音/暂停/帧率/语言）。
日志来源是 `LogHistory` 环形缓冲——Godot 没有全局日志回调，所以在 `DefaultLogHelper` 出口处记录。

## 14. 运行 demo

```powershell
# 构建
dotnet build samples/GodotDemo

# 编辑器打开
<Godot 4.8 mono> --path samples/GodotDemo --editor

# headless 验证（CI 可用）
<Godot 4.8 mono> --headless --path samples/GodotDemo --quit-after 150
```

### Demo 流程

项目主场景是常驻的 `FrameworkRoot.tscn`。正常启动时，`ProcedurePreload` 准备好资源清单后，交给 `ProcedureChangeScene` 通过 `SceneComponent` 加载菜单，再进入 `ProcedureMenu`。
点击 Start 后，菜单流程请求加载 `Scenes/Main`；新场景实例化成功后，切换流程卸载旧菜单，再进入 `ProcedureLevel`。场景请求把目标场景和目标流程写入 `DataNodeComponent`，切换器统一执行加载、卸载和流程切换。
`SelfTest.tscn` 不需要特殊跳过逻辑：它作为当前测试场景留在引擎根节点，菜单和关卡则由 `SceneComponent` 挂在自己的 `SceneRoot` 下。
主关卡由 `EntityComponent.ShowEntity` 动态生成 Cube、Player 和可拾取信封。玩家逻辑是框架 `EntityLogic`，
Godot 的 `PlayerActor` 场景节点负责物理与外观。靠近信封按 **F** 拾取，按 **B** 打开背包；按 **F1** 查看当前 Procedure。

桌面运行时玩家输入为 WASD 移动、Shift 奔跑、Space 冲刺、Q 瞄准。Headless 运行使用脚本输入，并自动从菜单进入关卡。

仓库根目录提供 `.vscode/tasks.json` 和 `.vscode/launch.json`。安装 VS Code 的 C# 扩展，设置 `GODOT4` 环境变量指向 Godot .NET 编辑器，再从仓库根目录打开项目，按 **F5** 即可先构建再启动调试。

正常启动并点击 Start 后，关键日志顺序如下（加载耗时因运行环境而异）：

```
Bootstrap ready, BaseComponent registered: True
PROCEDURE Launch: game=0.1.0 framework=2021.05.31
PROCEDURE Preload done: ready=True elapsed=0.001s
PROCEDURE ChangeScene: loading 'Scenes/Menu'
PROCEDURE ChangeScene: loaded 'Scenes/Menu' in ...s
PROCEDURE Menu: waiting for Start button
PROCEDURE ChangeScene: loading 'Scenes/Main'
PROCEDURE ChangeScene: loaded 'Scenes/Main' in ...s
PROCEDURE ChangeScene: unloaded 'Scenes/Menu'
PROCEDURE Level: gameplay scene is active
物品数据表加载完成：Id=5000 NameKey=Item.Envelope Icon=Icons/Envelope
```
