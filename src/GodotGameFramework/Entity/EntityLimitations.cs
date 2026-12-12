//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 实体模块的已知限制（与上游 <c>GameFramework.Entity</c> 的差异说明）。
    /// </summary>
    /// <remarks>
    /// 与 <see cref="ResourceLimitations"/> 同一套做法：这些是 Godot 与 Unity 的对象模型差异导致的、
    /// 有意为之的取舍，不是待办事项。可通过 <see cref="EntityComponent.Limitations"/> 在运行时打印或展示。
    /// </remarks>
    public static class EntityLimitations
    {
        /// <summary>
        /// 实体资源是 PackedScene，而不是 Unity 的 prefab。
        /// </summary>
        public const string AssetIsPackedScene = "实体资源必须是 PackedScene（.tscn/.scn）：加载后调用 PackedScene.Instantiate() 得到实例；其他资源类型会在 DefaultEntityHelper 里报错并走失败回调。";

        /// <summary>
        /// 实体逻辑是不继承 Node 的普通类。
        /// </summary>
        public const string LogicIsPlainClass = "EntityLogic 不继承 Node：无法用 GetNode/GetParent 之类的节点 API，请改用 EntityLogic.EntityNode；每帧逻辑由框架 OnUpdate 驱动，Godot 的 _Process/_PhysicsProcess 通过 Entity 转发到 OnProcess/OnPhysicsProcess（只有重写了才会启用）。";

        /// <summary>
        /// 实体附着节点是实例下的一个普通 Node。
        /// </summary>
        public const string EntityIsChildNode = "Entity 是实例根节点下名为 EntityNode 的普通 Node（等价上游挂在实例 GameObject 上的 Entity 组件）；它会出现在场景树里，遍历子节点时请忽略它。";

        /// <summary>
        /// 没有 Unity 的 layer（层）概念。
        /// </summary>
        public const string NoLayerRestore = "上游 OnHide 会用 SetLayerRecursively 还原 GameObject.layer；Godot 的层是渲染位（Node3D.Layers）与物理位（CollisionObject3D.CollisionLayer/Mask），没有挂在 Node 上的统一 layer，故本移植不还原该行为。";

        /// <summary>
        /// 挂点（attach）用节点而不是 Transform。
        /// </summary>
        public const string AttachByNode = "挂点是 Node（上游是 Transform）：字符串挂点路径用 Node.GetNodeOrNull 解析（NodePath 语法），找不到时回退到父实体实例根节点，与上游 Find 失败后的回退一致。";

        /// <summary>
        /// 可见性按 2D/3D 类型适配。
        /// </summary>
        public const string VisibilityByType = "Visible 施加在实例根节点的 Node3D.Visible / CanvasItem.Visible 上（两者都会向下传播）；若实例根节点既非 2D 也非 3D，则逐层找到最靠上的 2D/3D 子孙节点再设置（此时会覆盖这些子节点各自的可见性状态）。";

        /// <summary>
        /// 实体组配置不能在 Inspector 里配数组。
        /// </summary>
        public const string GroupSettingsInCode = "上游用 [SerializeField] EntityGroup[] 在 Inspector 里配实体组；Godot 的 [Export] 不支持普通类数组，故改为代码填充 EntityComponent.EntityGroups 或直接调用 AddEntityGroup。";

        /// <summary>
        /// 实体实例对象池的对象是节点，不是 GameObject。
        /// </summary>
        public const string InstanceIsNode = "实体实例（IEntity.Handle / 对象池对象）是 Instantiate() 出来的 Node；SetEntityInstanceLocked / SetInstancePriority 传入的也是同一个 Node。";

        /// <summary>
        /// 获取全部限制说明。
        /// </summary>
        /// <returns>限制说明数组。</returns>
        public static string[] GetAll()
        {
            return new string[]
            {
                AssetIsPackedScene,
                LogicIsPlainClass,
                EntityIsChildNode,
                NoLayerRestore,
                AttachByNode,
                VisibilityByType,
                GroupSettingsInCode,
                InstanceIsNode,
            };
        }
    }
}
