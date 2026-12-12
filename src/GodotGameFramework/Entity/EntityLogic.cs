//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using Godot;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 实体逻辑基类。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 上游是 <c>MonoBehaviour</c>（挂在实体实例的 GameObject 上）。
    /// 本移植把它改成 <b>不继承 <see cref="Node"/> 的普通类</b>，理由：
    /// </para>
    /// <list type="number">
    /// <item>Godot 的 C# 脚本无法在运行时挂到任意节点上（<c>AddComponent</c> 没有对应物），
    ///       要“附着”就必须再加一个子节点，反而多一层树；</item>
    /// <item>框架核心库本来就会每帧调用 <see cref="IEntity.OnUpdate"/> → <see cref="OnUpdate"/>，
    ///       逻辑不需要依赖 Godot 的 <c>_Process</c> 才有“每帧”能力；</item>
    /// <item>普通类可以被用户自由继承、单测里直接 new，不受 Godot 生命周期约束。</item>
    /// </list>
    /// <para>
    /// 「逻辑宿主」是 <see cref="EntityNode"/>（<c>PackedScene.Instantiate()</c> 出来的场景实例根节点），
    /// 「实体节点」是 <see cref="Entity"/>（作为实例根节点子节点存在的框架节点）。
    /// 若需要 Godot 帧回调，重写 <see cref="OnProcess"/> / <see cref="OnPhysicsProcess"/>
    /// 即可（<see cref="Entity"/> 会让该节点只在“可见且逻辑启用”时参与帧回调）。
    /// </para>
    /// </remarks>
    public abstract class EntityLogic
    {
        private bool m_Available = false;
        private bool m_Visible = false;
        private bool m_Enabled = false;
        private Entity m_Entity = null;
        private Node m_EntityNode = null;
        private Node m_OriginalParent = null;

        /// <summary>
        /// 获取实体。
        /// </summary>
        public Entity Entity
        {
            get
            {
                return m_Entity;
            }
        }

        /// <summary>
        /// 获取实体节点，即实体实例的根节点（等价上游 <c>EntityLogic.transform</c> 所在的 GameObject）。
        /// </summary>
        public Node EntityNode
        {
            get
            {
                return m_EntityNode;
            }
        }

        /// <summary>
        /// 获取已缓存的实体节点（等价上游 <c>CachedTransform</c>，Godot 侧直接暴露节点本身）。
        /// </summary>
        public Node CachedNode
        {
            get
            {
                return m_EntityNode;
            }
        }

        /// <summary>
        /// 获取或设置实体名称（即实体节点的节点名，等价上游 <c>gameObject.name</c>）。
        /// </summary>
        public string Name
        {
            get
            {
                return m_EntityNode == null ? string.Empty : m_EntityNode.Name.ToString();
            }
            set
            {
                if (m_EntityNode == null)
                {
                    Log.Warning("Entity node is invalid, can not set name '{0}'.", value);
                    return;
                }

                m_EntityNode.Name = value;
            }
        }

        /// <summary>
        /// 获取实体是否可用（已显示且未隐藏）。
        /// </summary>
        public bool Available
        {
            get
            {
                return m_Available;
            }
        }

        /// <summary>
        /// 获取或设置实体是否可见。
        /// </summary>
        public bool Visible
        {
            get
            {
                return m_Available && m_Visible;
            }
            set
            {
                if (!m_Available)
                {
                    Log.Warning("Entity '{0}' is not available.", Name);
                    return;
                }

                if (m_Visible == value)
                {
                    return;
                }

                m_Visible = value;
                InternalSetVisible(value);
            }
        }

        /// <summary>
        /// 获取或设置实体逻辑是否启用（等价上游 <c>MonoBehaviour.enabled</c>）。
        /// </summary>
        /// <remarks>禁用后框架不再向 <see cref="OnUpdate"/> / <see cref="OnProcess"/> / <see cref="OnPhysicsProcess"/> 转发。</remarks>
        public bool Enabled
        {
            get
            {
                return m_Enabled;
            }
            internal set
            {
                if (m_Enabled == value)
                {
                    return;
                }

                m_Enabled = value;
                if (m_Entity != null)
                {
                    m_Entity.RefreshProcessHooksFromLogic();
                }
            }
        }

        /// <summary>
        /// 绑定实体与实体节点（由 <see cref="Entity"/> 在初始化前调用）。
        /// </summary>
        /// <param name="entity">实体。</param>
        /// <param name="entityNode">实体节点（实例根节点）。</param>
        internal void Bind(Entity entity, Node entityNode)
        {
            m_Entity = entity;
            m_EntityNode = entityNode;
        }

        /// <summary>
        /// 实体初始化。
        /// </summary>
        /// <param name="userData">用户自定义数据。</param>
        protected internal virtual void OnInit(object userData)
        {
            if (m_EntityNode != null)
            {
                m_OriginalParent = m_EntityNode.GetParent();
            }
        }

        /// <summary>
        /// 实体回收。
        /// </summary>
        protected internal virtual void OnRecycle()
        {
        }

        /// <summary>
        /// 实体显示。
        /// </summary>
        /// <param name="userData">用户自定义数据。</param>
        protected internal virtual void OnShow(object userData)
        {
            m_Available = true;
            Visible = true;
        }

        /// <summary>
        /// 实体隐藏。
        /// </summary>
        /// <param name="isShutdown">是否是关闭实体管理器时触发。</param>
        /// <param name="userData">用户自定义数据。</param>
        protected internal virtual void OnHide(bool isShutdown, object userData)
        {
            // 上游这里还有 gameObject.SetLayerRecursively(m_OriginalLayer)：Godot 的「层」
            // 是渲染/物理的位掩码（Node3D 的 Layers、CollisionObject3D 的 CollisionLayer），
            // 没有挂在 Node 上的统一 layer 属性，故本移植不还原该行为（见 EntityLimitations.NoLayerRestore）。
            Visible = false;
            m_Available = false;
        }

        /// <summary>
        /// 实体附加子实体。
        /// </summary>
        /// <param name="childEntity">附加的子实体逻辑。</param>
        /// <param name="parentNode">被附加父实体的挂点节点。</param>
        /// <param name="userData">用户自定义数据。</param>
        protected internal virtual void OnAttached(EntityLogic childEntity, Node parentNode, object userData)
        {
        }

        /// <summary>
        /// 实体解除子实体。
        /// </summary>
        /// <param name="childEntity">解除的子实体逻辑。</param>
        /// <param name="userData">用户自定义数据。</param>
        protected internal virtual void OnDetached(EntityLogic childEntity, object userData)
        {
        }

        /// <summary>
        /// 实体附加到父实体。
        /// </summary>
        /// <param name="parentEntity">被附加的父实体逻辑。</param>
        /// <param name="parentNode">被附加父实体的挂点节点。</param>
        /// <param name="userData">用户自定义数据。</param>
        protected internal virtual void OnAttachTo(EntityLogic parentEntity, Node parentNode, object userData)
        {
            InternalAttachTo(parentNode);
        }

        /// <summary>
        /// 实体从父实体上解除。
        /// </summary>
        /// <param name="parentEntity">被解除的父实体逻辑。</param>
        /// <param name="userData">用户自定义数据。</param>
        protected internal virtual void OnDetachFrom(EntityLogic parentEntity, object userData)
        {
            InternalAttachTo(m_OriginalParent);
        }

        /// <summary>
        /// 实体轮询（由框架核心库每帧调用，等价上游 <c>MonoBehaviour.Update</c>）。
        /// </summary>
        /// <param name="elapseSeconds">逻辑流逝时间，以秒为单位。</param>
        /// <param name="realElapseSeconds">真实流逝时间，以秒为单位。</param>
        protected internal virtual void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
        }

        /// <summary>
        /// 实体逻辑帧回调（Godot 的 <c>_Process</c>，由 <see cref="Entity"/> 转发）。
        /// </summary>
        /// <param name="delta">逻辑流逝时间，以秒为单位（受 <c>Engine.TimeScale</c> 影响）。</param>
        /// <remarks>本回调是 Godot 侧新增能力（上游没有）：只有重写了它的逻辑类型才会被启用。</remarks>
        protected internal virtual void OnProcess(double delta)
        {
        }

        /// <summary>
        /// 实体物理帧回调（Godot 的 <c>_PhysicsProcess</c>，由 <see cref="Entity"/> 转发）。
        /// </summary>
        /// <param name="delta">物理帧流逝时间，以秒为单位。</param>
        /// <remarks>本回调是 Godot 侧新增能力（上游没有对应物）：只有重写了它的逻辑类型才会被启用。</remarks>
        protected internal virtual void OnPhysicsProcess(double delta)
        {
        }

        /// <summary>
        /// 设置实体的可见性。
        /// </summary>
        /// <param name="visible">实体的可见性。</param>
        /// <remarks>
        /// 上游是 <c>gameObject.SetActive(visible)</c>；本移植把可见性施加在实体实例根节点上
        /// （<see cref="Node3D.Visible"/> / <see cref="CanvasItem.Visible"/>），
        /// 因此挂在实例内部挂点上的子实体也会一起被隐藏——与上游行为一致。
        /// </remarks>
        protected virtual void InternalSetVisible(bool visible)
        {
            if (m_Entity != null)
            {
                m_Entity.SetEntityVisible(visible);
            }
        }

        /// <summary>
        /// 把实体节点移动到指定父节点下。
        /// </summary>
        /// <param name="parentNode">新的父节点，为 null 时不做任何事。</param>
        private void InternalAttachTo(Node parentNode)
        {
            if (m_EntityNode == null)
            {
                Log.Warning("Entity node is invalid, can not attach.");
                return;
            }

            if (parentNode == null)
            {
                // 原始父节点已被释放（例如它所在的场景被卸载）时，Godot 无法把节点挂回“空”，
                // 此时保持现状并记录日志，由调用方决定再挂到哪里。
                Log.Warning("Parent node is invalid, entity '{0}' keeps its current parent.", Name);
                return;
            }

            if (m_EntityNode.GetParent() == parentNode)
            {
                return;
            }

            // keepGlobalTransform: true 等价上游 transform.SetParent(parent) 的默认行为（保留世界位置）。
            m_EntityNode.Reparent(parentNode, true);
        }
    }
}
