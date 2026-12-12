//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.Entity;
using Godot;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 实体。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 上游 <c>Entity : MonoBehaviour</c> 是挂在实体实例（<c>GameObject</c>）上的组件。
    /// Godot 的 C# 脚本无法挂在运行时实例化出来的任意节点上，因此本移植用
    /// <b>一个名为 <c>EntityNode</c> 的普通 <see cref="Node"/> 子节点</b>来充当这个“附着点”，
    /// 由 <see cref="DefaultEntityHelper.CreateEntity"/> 在实例根节点下创建并复用
    /// （等价上游 <c>gameObject.GetOrAddComponent&lt;Entity&gt;()</c>）。
    /// </para>
    /// <para>
    /// 为什么是「<see cref="Node"/> + 子节点」而不是 <see cref="Node3D"/>/<see cref="Node2D"/> 两个基类：
    /// </para>
    /// <list type="number">
    /// <item>C# 单继承：<c>Entity</c> 要同时作为 2D/3D 实体的公共类型暴露给 <see cref="EntityComponent"/>，
    ///       就不能既是 <see cref="Node3D"/> 又是 <see cref="Node2D"/>；</item>
    /// <item><c>PackedScene.Instantiate()</c> 返回的就是 <see cref="Node"/>，2D/3D 的差别在**实例根节点**上，
    ///       不在这个附着节点上；</item>
    /// <item>Godot 的变换与可见性查找会跳过非 2D/3D 节点（<c>Node3D</c>/<c>CanvasItem</c> 向上找最近的同类祖先），
    ///       所以普通 <see cref="Node"/> 在树里对 2D/3D 都是“透明”的，不会破坏布局；</item>
    /// <item>可见性/变换按运行时类型（<see cref="Node3D"/> / <see cref="CanvasItem"/>）适配即可，避免两套重复代码。</item>
    /// </list>
    /// <para>
    /// 「实体节点」= <see cref="EntityNode"/>（实例根节点，同时也是对象池里的实例对象，即 <see cref="Handle"/>）。
    /// </para>
    /// </remarks>
    public sealed partial class Entity : Node, IEntity
    {
        /// <summary>
        /// 实体附着节点的默认节点名（等价上游“在实例上挂 Entity 组件”的定位依据）。
        /// </summary>
        public const string EntityNodeName = "EntityNode";

        [Flags]
        private enum HookFlags
        {
            None = 0,
            Process = 1,
            PhysicsProcess = 2,
        }

        private static readonly Dictionary<Type, HookFlags> s_HookFlagsCache = new Dictionary<Type, HookFlags>();

        private int m_Id = 0;
        private string m_EntityAssetName = null;
        private IEntityGroup m_EntityGroup = null;
        private EntityLogic m_EntityLogic = null;
        private Node m_EntityNode = null;
        private bool m_Visible = false;
        private HookFlags m_HookFlags = HookFlags.None;

        /// <summary>
        /// 获取实体编号。
        /// </summary>
        public int Id
        {
            get
            {
                return m_Id;
            }
        }

        /// <summary>
        /// 获取实体资源名称。
        /// </summary>
        public string EntityAssetName
        {
            get
            {
                return m_EntityAssetName;
            }
        }

        /// <summary>
        /// 获取实体实例（等价上游 <c>gameObject</c>：Godot 侧是实例化出来的场景实例根节点）。
        /// </summary>
        /// <remarks>该对象同时是对象池里的实例对象，用于加锁/优先级设置，不要替换。</remarks>
        public object Handle
        {
            get
            {
                return m_EntityNode;
            }
        }

        /// <summary>
        /// 获取实体所属的实体组。
        /// </summary>
        public IEntityGroup EntityGroup
        {
            get
            {
                return m_EntityGroup;
            }
        }

        /// <summary>
        /// 获取实体逻辑。
        /// </summary>
        public EntityLogic Logic
        {
            get
            {
                return m_EntityLogic;
            }
        }

        /// <summary>
        /// 获取实体节点（实例化出来的场景实例根节点）。
        /// </summary>
        public Node EntityNode
        {
            get
            {
                return m_EntityNode;
            }
        }

        /// <summary>
        /// 获取实体当前是否可见。
        /// </summary>
        public bool Visible
        {
            get
            {
                return m_Visible;
            }
        }

        /// <summary>
        /// 绑定实体节点（由 <see cref="DefaultEntityHelper.CreateEntity"/> 调用）。
        /// </summary>
        /// <param name="entityNode">实体节点（实例根节点）。</param>
        internal void BindEntityNode(Node entityNode)
        {
            m_EntityNode = entityNode;
        }

        /// <summary>
        /// 实体初始化。
        /// </summary>
        /// <param name="entityId">实体编号。</param>
        /// <param name="entityAssetName">实体资源名称。</param>
        /// <param name="entityGroup">实体所属的实体组。</param>
        /// <param name="isNewInstance">是否是新实例。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void OnInit(int entityId, string entityAssetName, IEntityGroup entityGroup, bool isNewInstance, object userData)
        {
            m_Id = entityId;
            m_EntityAssetName = entityAssetName;
            if (isNewInstance)
            {
                m_EntityGroup = entityGroup;
            }
            else if (m_EntityGroup != entityGroup)
            {
                Log.Error("Entity group is inconsistent for non-new-instance entity.");
                return;
            }

            ShowEntityInfo showEntityInfo = userData as ShowEntityInfo;
            if (showEntityInfo == null)
            {
                Log.Error("Show entity info is invalid.");
                return;
            }

            Type entityLogicType = showEntityInfo.EntityLogicType;
            if (entityLogicType == null)
            {
                Log.Error("Entity logic type is invalid.");
                return;
            }

            if (!typeof(EntityLogic).IsAssignableFrom(entityLogicType) || entityLogicType.IsAbstract)
            {
                Log.Error("Entity logic type '{0}' must be a non-abstract subclass of EntityLogic.", entityLogicType.FullName);
                return;
            }

            if (m_EntityLogic != null)
            {
                if (m_EntityLogic.GetType() == entityLogicType)
                {
                    // 复用：等价上游 m_EntityLogic.enabled = true（不重复调用 OnInit）。
                    m_EntityLogic.Enabled = true;
                    m_HookFlags = GetHookFlags(entityLogicType);
                    RefreshProcessHooksFromLogic();
                    return;
                }

                // 上游用 Destroy(m_EntityLogic)；普通类直接丢弃引用，由 GC 回收。
                m_EntityLogic = null;
            }

            EntityLogic entityLogic = Activator.CreateInstance(entityLogicType) as EntityLogic;
            if (entityLogic == null)
            {
                Log.Error("Entity '{0}' can not create entity logic '{1}'.", entityAssetName, entityLogicType.FullName);
                return;
            }

            entityLogic.Bind(this, m_EntityNode);
            m_EntityLogic = entityLogic;
            m_HookFlags = GetHookFlags(entityLogicType);

            try
            {
                m_EntityLogic.OnInit(showEntityInfo.UserData);
            }
            catch (Exception exception)
            {
                Log.Error("Entity '[{0}]{1}' OnInit with exception '{2}'.", m_Id, m_EntityAssetName, exception);
            }

            // 上游 AddComponent 出来的组件 enabled 默认为 true。
            m_EntityLogic.Enabled = true;
            RefreshProcessHooksFromLogic();
        }

        /// <summary>
        /// 实体回收。
        /// </summary>
        public void OnRecycle()
        {
            if (m_EntityLogic != null)
            {
                try
                {
                    m_EntityLogic.OnRecycle();
                }
                catch (Exception exception)
                {
                    Log.Error("Entity '[{0}]{1}' OnRecycle with exception '{2}'.", m_Id, m_EntityAssetName, exception);
                }

                m_EntityLogic.Enabled = false;
            }

            m_Id = 0;
            RefreshProcessHooksFromLogic();
        }

        /// <summary>
        /// 实体显示。
        /// </summary>
        /// <param name="userData">用户自定义数据。</param>
        public void OnShow(object userData)
        {
            ShowEntityInfo showEntityInfo = userData as ShowEntityInfo;
            if (m_EntityLogic == null)
            {
                Log.Error("Entity '[{0}]{1}' entity logic is invalid.", m_Id, m_EntityAssetName);
                return;
            }

            try
            {
                m_EntityLogic.OnShow(showEntityInfo == null ? null : showEntityInfo.UserData);
            }
            catch (Exception exception)
            {
                Log.Error("Entity '[{0}]{1}' OnShow with exception '{2}'.", m_Id, m_EntityAssetName, exception);
            }
        }

        /// <summary>
        /// 实体隐藏。
        /// </summary>
        /// <param name="isShutdown">是否是关闭实体管理器时触发。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void OnHide(bool isShutdown, object userData)
        {
            if (m_EntityLogic != null)
            {
                try
                {
                    m_EntityLogic.OnHide(isShutdown, userData);
                }
                catch (Exception exception)
                {
                    Log.Error("Entity '[{0}]{1}' OnHide with exception '{2}'.", m_Id, m_EntityAssetName, exception);
                }
            }

            SetEntityVisible(false);
        }

        /// <summary>
        /// 实体附加子实体。
        /// </summary>
        /// <param name="childEntity">附加的子实体。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void OnAttached(IEntity childEntity, object userData)
        {
            AttachEntityInfo attachEntityInfo = userData as AttachEntityInfo;
            if (attachEntityInfo == null)
            {
                Log.Error("Attach entity info is invalid.");
                return;
            }

            if (m_EntityLogic == null)
            {
                Log.Error("Entity '[{0}]{1}' entity logic is invalid.", m_Id, m_EntityAssetName);
                return;
            }

            Entity child = childEntity as Entity;
            try
            {
                m_EntityLogic.OnAttached(child == null ? null : child.Logic, attachEntityInfo.ParentNode, attachEntityInfo.UserData);
            }
            catch (Exception exception)
            {
                Log.Error("Entity '[{0}]{1}' OnAttached with exception '{2}'.", m_Id, m_EntityAssetName, exception);
            }
        }

        /// <summary>
        /// 实体解除子实体。
        /// </summary>
        /// <param name="childEntity">解除的子实体。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void OnDetached(IEntity childEntity, object userData)
        {
            if (m_EntityLogic == null)
            {
                Log.Error("Entity '[{0}]{1}' entity logic is invalid.", m_Id, m_EntityAssetName);
                return;
            }

            Entity child = childEntity as Entity;
            try
            {
                m_EntityLogic.OnDetached(child == null ? null : child.Logic, userData);
            }
            catch (Exception exception)
            {
                Log.Error("Entity '[{0}]{1}' OnDetached with exception '{2}'.", m_Id, m_EntityAssetName, exception);
            }
        }

        /// <summary>
        /// 实体附加到父实体。
        /// </summary>
        /// <param name="parentEntity">被附加的父实体。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void OnAttachTo(IEntity parentEntity, object userData)
        {
            AttachEntityInfo attachEntityInfo = userData as AttachEntityInfo;
            if (attachEntityInfo == null)
            {
                Log.Error("Attach entity info is invalid.");
                return;
            }

            Entity parent = parentEntity as Entity;

            try
            {
                if (m_EntityLogic == null)
                {
                    Log.Error("Entity '[{0}]{1}' entity logic is invalid.", m_Id, m_EntityAssetName);
                }
                else
                {
                    m_EntityLogic.OnAttachTo(parent == null ? null : parent.Logic, attachEntityInfo.ParentNode, attachEntityInfo.UserData);
                }
            }
            catch (Exception exception)
            {
                Log.Error("Entity '[{0}]{1}' OnAttachTo with exception '{2}'.", m_Id, m_EntityAssetName, exception);
            }
            finally
            {
                // 与上游一致：挂点信息在子实体这一侧释放（父实体的 OnAttached 只读不释放）。
                ReferencePool.Release(attachEntityInfo);
            }
        }

        /// <summary>
        /// 实体从父实体上解除。
        /// </summary>
        /// <param name="parentEntity">被解除的父实体。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void OnDetachFrom(IEntity parentEntity, object userData)
        {
            if (m_EntityLogic == null)
            {
                Log.Error("Entity '[{0}]{1}' entity logic is invalid.", m_Id, m_EntityAssetName);
                return;
            }

            Entity parent = parentEntity as Entity;
            try
            {
                m_EntityLogic.OnDetachFrom(parent == null ? null : parent.Logic, userData);
            }
            catch (Exception exception)
            {
                Log.Error("Entity '[{0}]{1}' OnDetachFrom with exception '{2}'.", m_Id, m_EntityAssetName, exception);
            }
        }

        /// <summary>
        /// 实体轮询。
        /// </summary>
        /// <param name="elapseSeconds">逻辑流逝时间，以秒为单位。</param>
        /// <param name="realElapseSeconds">真实流逝时间，以秒为单位。</param>
        public void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            if (m_EntityLogic == null || !m_EntityLogic.Enabled)
            {
                return;
            }

            try
            {
                m_EntityLogic.OnUpdate(elapseSeconds, realElapseSeconds);
            }
            catch (Exception exception)
            {
                Log.Error("Entity '[{0}]{1}' OnUpdate with exception '{2}'.", m_Id, m_EntityAssetName, exception);
            }
        }

        /// <summary>
        /// 设置实体（实例根节点）是否可见。
        /// </summary>
        /// <param name="visible">是否可见。</param>
        /// <remarks>
        /// 上游用 <c>gameObject.SetActive</c>：隐藏时该对象及其子对象都不可见。
        /// Godot 侧把可见性施加在 <see cref="Node3D.Visible"/> / <see cref="CanvasItem.Visible"/> 上，
        /// 二者都会向下传播，因此挂在实例内部挂点上的子实体会随之隐藏。
        /// 若实例根节点既不是 2D 也不是 3D（纯逻辑节点），则退化为一层层找到最靠上的 2D/3D 子孙节点再设置。
        /// </remarks>
        public void SetEntityVisible(bool visible)
        {
            m_Visible = visible;
            ApplyVisible(m_EntityNode, visible);
            RefreshProcessHooksFromLogic();
        }

        /// <summary>
        /// 根据逻辑是否启用、实体是否可见，刷新 Godot 帧回调的开关。
        /// </summary>
        internal void RefreshProcessHooksFromLogic()
        {
            bool active = m_Visible && m_EntityLogic != null && m_EntityLogic.Enabled;
            SetProcess(active && (m_HookFlags & HookFlags.Process) != 0);
            SetPhysicsProcess(active && (m_HookFlags & HookFlags.PhysicsProcess) != 0);
        }

        /// <inheritdoc/>
        public override void _Process(double delta)
        {
            if (m_EntityLogic == null || !m_EntityLogic.Enabled)
            {
                return;
            }

            try
            {
                m_EntityLogic.OnProcess(delta);
            }
            catch (Exception exception)
            {
                Log.Error("Entity '[{0}]{1}' OnProcess with exception '{2}'.", m_Id, m_EntityAssetName, exception);
            }
        }

        /// <inheritdoc/>
        public override void _PhysicsProcess(double delta)
        {
            if (m_EntityLogic == null || !m_EntityLogic.Enabled)
            {
                return;
            }

            try
            {
                m_EntityLogic.OnPhysicsProcess(delta);
            }
            catch (Exception exception)
            {
                Log.Error("Entity '[{0}]{1}' OnPhysicsProcess with exception '{2}'.", m_Id, m_EntityAssetName, exception);
            }
        }

        /// <summary>
        /// 递归设置节点的可见性：遇到 2D/3D 节点就设置并停止（它们的可见性会向下传播）。
        /// </summary>
        /// <param name="node">节点。</param>
        /// <param name="visible">是否可见。</param>
        private static void ApplyVisible(Node node, bool visible)
        {
            if (node == null)
            {
                return;
            }

            if (node is Node3D node3D)
            {
                node3D.Visible = visible;
                return;
            }

            if (node is CanvasItem canvasItem)
            {
                canvasItem.Visible = visible;
                return;
            }

            foreach (Node child in node.GetChildren())
            {
                ApplyVisible(child, visible);
            }
        }

        /// <summary>
        /// 取得逻辑类型需要哪些 Godot 帧回调（重写了才启用，避免每个实体都白跑一次回调）。
        /// </summary>
        /// <param name="entityLogicType">实体逻辑类型。</param>
        /// <returns>需要的帧回调标记。</returns>
        private static HookFlags GetHookFlags(Type entityLogicType)
        {
            lock (s_HookFlagsCache)
            {
                HookFlags hookFlags;
                if (s_HookFlagsCache.TryGetValue(entityLogicType, out hookFlags))
                {
                    return hookFlags;
                }

                hookFlags = HookFlags.None;
                if (IsOverridden(entityLogicType, nameof(EntityLogic.OnProcess)))
                {
                    hookFlags |= HookFlags.Process;
                }

                if (IsOverridden(entityLogicType, nameof(EntityLogic.OnPhysicsProcess)))
                {
                    hookFlags |= HookFlags.PhysicsProcess;
                }

                s_HookFlagsCache.Add(entityLogicType, hookFlags);
                return hookFlags;
            }
        }

        /// <summary>
        /// 判断逻辑类型是否重写了指定方法。
        /// </summary>
        /// <param name="entityLogicType">实体逻辑类型。</param>
        /// <param name="methodName">方法名。</param>
        /// <returns>是否重写。</returns>
        private static bool IsOverridden(Type entityLogicType, string methodName)
        {
            // 必须用 DeclaredOnly 逐层向上找：GetMethod 默认会同时匹配基类与派生类的同名方法，
            // 在派生类重写 OnProcess/OnPhysicsProcess 时抛 AmbiguousMatchException（实测会让 ShowEntity 失败）。
            for (Type type = entityLogicType; type != null && type != typeof(EntityLogic); type = type.BaseType)
            {
                MethodInfo methodInfo = type.GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (methodInfo != null)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
