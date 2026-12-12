# 资源模块（Godot）设计说明

> 对应上游 `GameFramework.Resource` 模块 + `UnityGameFramework.Runtime.Resource` 适配层。
> 本文件是 `ResourceComponent` 实现者的设计输入，也是后续维护者的原理说明。

## 1. 为什么不能照搬上游

上游资源系统的模型是 **AssetBundle**：

```
AssetName --版本清单--> Resource(Name/Extension/LoadType) --位于--> FileSystem(.dat, 内含若干资源块)
                                            |
                                            └-- 依赖其它 Resource
```

关键点：`PackageVersionList.Resource` / `UpdatableVersionList.Resource` **没有** `relativePath` 字段，
即"资源一定被打进某个 FileSystem（相当于 AssetBundle）"，加载时是把 bundle 字节读进内存再 `AssetBundle.LoadFromMemory`。

Godot 没有等价物：

* Godot 的资产是**独立文件**（`.tscn` / `.tres` / 导入后的 `.ctex` 等），由引擎的资源导入管线处理；
* 只有 `ResourceLoader.Load(path)` 这种按**路径**加载的 API，没有"从内存字节创建场景/纹理"的通用 API；
* 热更新的单位是 **.pck**（`ProjectSettings.LoadResourcePack`），不是单个资源。

因此资源模块采用 **清单（manifest）+ ResourceLoader** 的等价实现，并保留上游对外接口
（`IResourceManager` 的全部成员、事件、回调签名），让调用方代码基本不用改。

## 2. 架构

```
ResourceComponent (Node, 门面)
   └── GodotResourceManager (实现 IResourceManager)
          ├── ResourceManifest        清单：资源名 → 路径/依赖/分组/类型
          ├── ResourceLoaderAdapter   ResourceLoader.LoadThreaded* 封装 + 主线程回调
          └── ResourceGroup           分组统计与批量卸载
```

### 2.1 清单格式（`ResourceManifest`，JSON）

配套工具 `tools/ResourceManifestBuilder`（纯 .NET 控制台，不依赖 Godot）扫描资源目录生成：

```json
{
  "applicableGameVersion": "0.1.0",
  "internalResourceVersion": 1,
  "currentVariant": "",
  "assets": [
    {
      "name": "UI/Form/MenuForm",
      "path": "res://Assets/UI/Form/MenuForm.tscn",
      "type": "PackedScene",
      "groups": ["UI"],
      "dependencies": ["UI/Form/CommonButton"]
    }
  ],
  "groups": [
    { "name": "UI", "assets": ["UI/Form/MenuForm"] }
  ]
}
```

* `name` 与上游 `assetName` 完全等价（用 `/` 分隔的虚拟路径，不带扩展名）。
* `path` 是 Godot 路径（`res://` 或 `user://`）。
* `dependencies` 对应上游版本清单中的依赖资源，加载时会先递归加载（并发 + 引用计数）。
* `groups` 对应上游 `ResourceGroup`，用于 `GetResourceGroup`/批量卸载/更新统计。

### 2.2 加载流程（与上游语义对齐）

1. `LoadAsset(assetName, ...)`：查清单 → 若未加载，先递归加载依赖（每个依赖同样走本流程）→ `ResourceLoader.LoadThreadedRequest(path, typeHint)`；
2. 每帧在 `_Process` 中 `ResourceLoader.LoadThreadedGetStatus` 轮询，`Loaded` 后 `LoadThreadedGet` 取对象；
3. 引用计数 +1，记录到 `ResourceGroup`；
4. 触发 `LoadAssetCallbacks.LoadAssetSuccessCallback(...)`（**注意：主线程**）。
5. `UnloadAsset(asset)`：引用计数 -1；归零后从缓存移除（Godot 的 `RefCounted` 由 GC/引用计数管理，`Node` 由调用方释放）。

失败/更新/校验等回调与事件签名与上游一致。

## 3. 与上游的差异（必须在 `porting-matrix.md` 声明）

| 上游能力 | 本移植 | 说明 |
| --- | --- | --- |
| AssetBundle 打包 | `ResourceManifestBuilder` 生成清单 | Godot 无 bundle 概念 |
| 版本清单二进制（`GameFrameworkVersion.dat`） | JSON 清单 | 可读、可 diff |
| 增量更新（断点续传、文件校验） | 下载 `.pck` 并 `LoadResourcePack` | 以 pck 为单位，不做单文件增量 |
| `VerifyResources`（CRC 校验每个文件） | 以 pck 为整体校验（可选） | 单文件校验对 Godot 导入产物意义不大 |
| `LoadBinary`（原始字节资源） | 保留：从清单 `path` 直接读文件字节 | 语义一致 |
| `LoadScene` | 保留：`ResourceLoader.Load<PackedScene>` | 见 Scene 模块 |
| 对象池（AssetCapacity 等） | 保留属性并作用于内部缓存 | 不做完整对象池替换 |

## 4. 线程模型

* `ResourceLoader.LoadThreadedRequest` 只是提交请求，真正的轮询/完成必须在主线程；
* 清单解析、文件 Hash 等在 `Task.Run` 中做，结果经 `MainThreadDispatcher` 回主线程；
* 所有回调和事件只在主线程触发（与上游 Unity 行为一致）。

## 5. 验收

1. 清单工具：给定目录能生成清单；同一目录两次生成结果稳定（排序、无时间戳）。
2. 单元测试（`tests/GameFramework.Tests`，不依赖 Godot）：清单序列化/反序列化、依赖拓扑、循环依赖检测、分组统计。
3. Godot 侧：示例工程里能按名字加载一个 `PackedScene` 并实例化。
