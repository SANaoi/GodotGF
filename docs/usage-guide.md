# 使用指南（Godot 4 + C#）

> 目标：把上游 `UnityGameFramework` 的用法一对一映射到本移植。
> 除特别说明外，API 名称与上游相同；差异只在"引擎对象"上（`GameObject` → `Node` 等）。

## 1. 启动框架

`project.godot` 里注册 autoload（demo 已经这么做）：

```ini
[autoload]
GameEntry="*res://Bootstrap.cs"
```

`Bootstrap.cs` 在 `_Ready` 里按顺序挂组件：

```csharp
public partial class Bootstrap : Node
{
    public override void _Ready()
    {
        var host = new GameEntryHost { Name = "GameEntryHost" };
        AddChild(host);

        host.AddChild(new BaseComponent());        // 必须最先：注册各类辅助器
        host.AddChild(new EventComponent());
        host.AddChild(new FsmComponent());
        host.AddChild(new ResourceComponent());
        // ... 其余组件
    }
}
```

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
// DRItem 由数据表生成器产出（见 docs/porting-matrix.md 的工具链计划）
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

## 11. 运行 demo

```powershell
# 构建
dotnet build samples/GodotDemo

# 编辑器打开
<Godot 4.8 mono> --path samples/GodotDemo --editor

# headless 验证（CI 可用）
<Godot 4.8 mono> --headless --path samples/GodotDemo --quit-after 150
```

预期输出（已验证）：

```
Game Framework Version: 2021.05.31
Bootstrap ready, registered components: 16
资源清单初始化完成：1 个资源，2 个资源组，内部资源版本 1。
LoadAsset success: Scenes/Main -> PackedScene (0.020s)
demo tick frame=120
```
