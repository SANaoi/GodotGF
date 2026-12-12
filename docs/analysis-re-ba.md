# RE_BA 项目分析：它到底"扩展"了什么

> 分析对象：`SANaoi/RE_BA`（Unity 项目，单 commit `f4d417a`，README 与 Docs 基本为空）。
> 方法：与官方 `EllanJiang/UnityGameFramework` 做逐文件哈希对比 + `Assets/GameMain` 逐脚本归类。

## 1. 结论先行

RE_BA **没有修改 GameFramework 核心库**（核心库以 `GameFramework.dll` 形式引入，
`Assets/GameFramework/Libraries/GameFramework.dll`），**也几乎没改 Unity 适配层**：

| 对比对象 | 文件数 | 内容不同的文件 |
| --- | ---: | --- |
| `Assets/GameFramework/Scripts` vs 官方 `UnityGameFramework/Scripts` | 288 vs 288 | **7 个** |

7 个差异文件全部是 **Unity 新版本 API 弃用修正**，与框架功能无关：

| 文件 | 改动 |
| --- | --- |
| `Editor/Misc/ScriptingDefineSymbols.cs` | `PlayerSettings.Get/SetScriptingDefineSymbolsForGroup` → `NamedBuildTarget` 版本 |
| `Editor/ResourceBuilder/ResourceBuilderController.cs` | 同上类别的编辑器 API 迁移 |
| `Runtime/Debugger/DebuggerComponent.cs` | 静态 `TextEditor` 改为 `Start()` 里创建（Unity 2023+ 限制） |
| `Runtime/Debugger/DebuggerComponent.QualityInformationWindow.cs` | 质量等级 API 迁移 |
| `Runtime/Debugger/DebuggerComponent.ScreenInformationWindow.cs` | 分辨率 API 迁移 |
| `Runtime/Sound/SoundComponent.cs` | `FindObjectsOfType` → `FindObjectsByType(FindObjectsSortMode.None)` |
| `Runtime/WebRequest/UnityWebRequestAgentHelper.cs` | `UnityWebRequest.Post(string,string)` → `PostWwwForm` |

所以：**RE_BA 的"进一步扩展"发生在游戏层（`Assets/GameMain`），不是框架层。**
它本质是一份「用 GameFramework 做出来的完整玩法样板」：把框架的每个模块都真正用起来，
并补上了框架本身不提供的游戏侧基础设施。

## 2. GameMain 规模与构成

126 个 C# 文件、9,726 行。按职责分类：

| 类别 | 行数 | 代表文件 | 作用 |
| --- | ---: | --- | --- |
| Entity 数据/逻辑 | 1,654 | `EntityDataPlayer`、`PlayerLogic`(459)、`ProjectileLogic`、`CameraLogic`、`ItemLogic`、`ParticleLogic` | 实体模块的完整用法：数据与逻辑分离、跟随/挂点、发射器 |
| UI | 1,231 | `BagForm`(261)、`ItemCellForm`、`UGuiForm`(248)、`UGuiGroupHelper`、`UIExtension`、`UIWindowController` | 背包、物品格、UI 组辅助、窗口栈 |
| DataTable | 847 | `DRItem/DRPlayer/DRCamera/DRProjectile/DRScene/DRUIForm`、`DataTableExtension` | 生成的表行类 + 二进制读写扩展 |
| Plugins | 622 | `PlayerInputAction` | Unity InputSystem 生成的输入封装 |
| Procedures | 539 | `ProcedureLaunch/Preload/ChangeScene/Menu/Level` | 6 个流程，标准启动管线 |
| FSM | 513 | `PlayerIdle/Move/Run/Dash/Aim/Normal/Shoot` 状态 | 玩家状态机（移动 + 射击两套并行状态组） |
| Editor | 2,345 | `DataTableGenerator` + 30 个 `DataTableProcessor`、`EnumGenerator` | 数据表 → 代码 → 二进制 的一体化工具链 |
| Level | 274 | `LevelControl`、`PlayerInventory` | 关卡控制、暂停、背包数据 |
| Event | 223 | `PickupItemEventArgs`、`ShowEntityInLevelEventArgs`、`LanguageChangedEventArgs` | 游戏侧事件参数 |
| Localization | 161 | `LanguageSwitcher`、`XmlLocalizationHelper` | 三语切换 + XML 字典 |
| 其它 | ~700 | `GameEntry.Builtin/Custom`、`AssetUtility`、`TypeUtility`、`SoundExtension`、`EntityExtension` | 入口扩展、资源路径工具 |

## 3. RE_BA 真正"补上"的框架缺口

这些是核心库/适配层**没有提供、但实际项目必然需要**的东西，也是整合价值所在：

1. **数据表工具链**：`DataTableGenerator`（Excel → `DRxxx.cs` + `.bytes`）+ `DataTableProcessor`
   （每种列类型一个处理器：Bool/Int/String/Vector3/Color/Quaternion/Rect/DateTime/数组…）
   + `DataTableEnumGenerator`。核心库只有运行时解析，没有生成器。
2. **UI 框架层**：`UGuiForm`（在 `UIFormLogic` 上加 CanvasGroup/射线遮挡/打开动画）、
   `UGuiGroupHelper`（UI 组深度控制）、`UIExtension`（`OpenUIForm` 的便捷重载）、`UIWindowController`（窗口栈）。
3. **实体层胶水**：`EntityLogicBase`（实体逻辑基类，带 `OnShow/OnHide/OnUpdate`）、
   `EntityExtension`（`ShowEntity` 的强类型重载）、`AttackerData`/`EnitityTargetable`（攻击/受击）。
4. **资源路径约定**：`AssetUtility`（`GetEntityAsset`、`GetUIFormAsset`、`GetSoundAsset`…），
   把「资源名 → 路径」的规则集中到一处。
5. **输入抽象**：`PlayerInputAction`（InputSystem 生成）+ `InputProviderControl`，把输入与玩家逻辑解耦。
6. **本地化落地**：`LanguageSwitcher` + 三语字典 + `LanguageChangedEventArgs`。
7. **背包/拾取**：`PlayerInventory`（`InventoryItemStack` 列表）+ `BagForm`/`ItemCellForm`（格子 UI）
   + `PickupItemEventArgs`（拾取事件）。
8. **流程模板**：`ProcedureLaunch → Splash → Preload → ChangeScene → Menu → Level` 的标准启动链，
   以及 `Constant.ProcedureRunningData`（流程间传参）。

## 4. 已知缺陷（移植时修掉，不要照抄）

1. **数据表行长度格式不一致**（重要）：
   - 运行时 `DefaultDataTableHelper` 用 `Read7BitEncodedInt32()` 读行长度；
   - `DataTableGenerator.GenerateDataFile` 用 `binaryWriter.Write(bytes.Length)`（4 字节 Int32）；
   - 生成的 `DRItem` 又按 7bit 读 `Id`。
   三者互相矛盾。本移植的 `DataTableBinary` 用 `Auto` 探测同时兼容两种行长度，
   并在 `docs/porting-matrix.md` 记录了这个上游缺陷。
2. `PlayerInventory` 把 `IDataTable<DRItem>` 的查询写进属性 getter（`NameKey`），
   每帧/每次 UI 刷新都会查表；移植时改为缓存或事件驱动。
3. `UGuiForm` 直接依赖 UGUI（`CanvasGroup`/`GraphicRaycaster`），Godot 版要换成 `Control` + `CanvasLayer`。
4. `ItemCellForm` 里有被注释掉的代码（`// m_Icon.color = ...`），说明背包 UI 曾是半成品状态。
5. `Docs/代办.md` 只有 3 行待办（可拾取 item UI、拾取判定 bug、入场动画），说明项目处于早期。

## 5. 可整合性判断

| RE_BA 内容 | 能否整合进 Godot 移植 | 方式 |
| --- | --- | --- |
| DataTable 生成器（Editor） | ✅ 可以，且价值高 | 改写成独立 .NET 工具（不依赖 UnityEditor），读 CSV/JSON → 生成 `DRxxx.cs` + `.bytes` |
| `DRxxx` 行类 + `DataTableExtension` | ✅ 直接可用 | 二进制格式与 Godot 无关，已在本移植 `DataTable` 模块提供读写扩展 |
| `UGuiForm`/`UIExtension`/`UIWindowController` | ⚠️ 需重写 | UGUI → Godot `Control`/`CanvasLayer`；`UIFormLogic` 的骨架可保留 |
| 玩家 FSM + 实体逻辑 | ✅ 逻辑层可直接搬 | 只把 `Transform`/`Rigidbody` 换成 `Node3D`/`CharacterBody3D` |
| Procedures 启动链 | ✅ 直接搬 | `ProcedureBase` API 与引擎无关 |
| 背包/拾取 | ✅ 直接搬 | 纯数据 + 事件；UI 部分按 Godot 重写 |
| InputSystem 封装 | ❌ 不适用 | Godot 用 `InputMap`/`Input`，重写输入层 |
| 三语本地化 | ✅ 直接搬 | 字典文本格式与引擎无关 |
| `AssetUtility` 路径约定 | ✅ 直接搬 | 改成 Godot 的 `res://` 路径规则 |
| 7 个适配层 API 修正 | ➖ 无关 | Godot 侧没有这些 Unity API |

**总体结论**：RE_BA 值得整合的是**游戏层基础设施与玩法样例**（数据表工具链、UI 框架层、实体胶水、
流程模板、背包/拾取、本地化），这些恰好补上「框架能跑起来」到「能做出游戏」之间的空白。
本移植把它们作为 `samples/GodotDemo` 的 `GameMain` 层逐步还原（见 `docs/porting-matrix.md` 的
「RE_BA 整合」一节）。
