//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework.Entity;
using Godot;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 默认实体辅助器。
    /// </summary>
    /// <remarks>
    /// 对应上游 <c>DefaultEntityHelper</c>，四处按 Godot 改写：
    /// <list type="bullet">
    /// <item><c>Instantiate((Object)entityAsset)</c> → <see cref="PackedScene.Instantiate"/>；</item>
    /// <item><c>gameObject.GetOrAddComponent&lt;Entity&gt;()</c> → 在实例根节点下找/建 <see cref="Entity"/> 子节点；</item>
    /// <item><c>transform.SetParent(groupHelper.transform)</c> → <see cref="Node.Reparent"/>；</item>
    /// <item><c>Destroy((Object)entityInstance)</c> → <see cref="Node.QueueFree"/>。</item>
    /// </list>
    /// </remarks>
    public partial class DefaultEntityHelper : EntityHelperBase
    {
        private ResourceComponent m_ResourceComponent = null;

        /// <summary>
        /// 缓存资源组件，保证宿主关闭时即使组件已离开 SceneTree，也能归还实体资源。
        /// </summary>
        internal void SetResourceComponent(ResourceComponent resourceComponent)
        {
            m_ResourceComponent = resourceComponent;
        }

        /// <summary>
        /// 实例化实体。
        /// </summary>
        /// <param name="entityAsset">要实例化的实体资源。</param>
        /// <returns>实例化后的实体。</returns>
        public override object InstantiateEntity(object entityAsset)
        {
            PackedScene packedScene = entityAsset as PackedScene;
            if (packedScene == null)
            {
                Log.Error("Entity asset is invalid, it must be a PackedScene (actual type '{0}').", entityAsset == null ? "null" : entityAsset.GetType().Name);
                return null;
            }

            Node entityInstance = packedScene.Instantiate();
            if (entityInstance == null)
            {
                Log.Error("Can not instantiate entity from PackedScene '{0}'.", packedScene.ResourcePath);
                return null;
            }

            return entityInstance;
        }

        /// <summary>
        /// 创建实体。
        /// </summary>
        /// <param name="entityInstance">实体实例。</param>
        /// <param name="entityGroup">实体所属的实体组。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>实体。</returns>
        public override IEntity CreateEntity(object entityInstance, IEntityGroup entityGroup, object userData)
        {
            Node instance = entityInstance as Node;
            if (instance == null)
            {
                Log.Error("Entity instance is invalid.");
                return null;
            }

            EntityGroupHelperBase entityGroupHelper = entityGroup == null ? null : entityGroup.Helper as EntityGroupHelperBase;
            if (entityGroupHelper == null)
            {
                Log.Error("Entity group helper is invalid, it must be a Node (EntityGroupHelperBase).");
                return null;
            }

            // 等价上游 transform.SetParent(((MonoBehaviour)entityGroup.Helper).transform)：
            // 实例进池时会保留上一次的位置，所以先判断是否需要重新挂到组根。
            Node parent = instance.GetParent();
            if (parent == null)
            {
                entityGroupHelper.AddChild(instance);
            }
            else if (parent != entityGroupHelper)
            {
                instance.Reparent(entityGroupHelper, true);
            }

            // 等价上游 gameObject.GetOrAddComponent<Entity>()：实例复用时会命中上一次的附着节点，
            // 从而复用同一个 EntityLogic（与上游行为一致）。
            Entity entity = instance.GetNodeOrNull<Entity>(Entity.EntityNodeName);
            if (entity == null)
            {
                entity = new Entity();
                entity.Name = Entity.EntityNodeName;
                instance.AddChild(entity);
            }

            entity.BindEntityNode(instance);
            return entity;
        }

        /// <summary>
        /// 释放实体。
        /// </summary>
        /// <param name="entityAsset">要释放的实体资源。</param>
        /// <param name="entityInstance">要释放的实体实例。</param>
        public override void ReleaseEntity(object entityAsset, object entityInstance)
        {
            ResourceComponent resourceComponent = GetResourceComponent();
            if (resourceComponent != null)
            {
                resourceComponent.UnloadAsset(entityAsset);
            }
            else
            {
                // 资源组件缺失时不阻断实体释放，只是资源引用计数无法归还（下次加载会命中缓存）。
                Log.Warning("Resource component is invalid, entity asset '{0}' is not unloaded.", entityAsset == null ? "null" : entityAsset.GetType().Name);
            }

            Node instance = entityInstance as Node;
            if (instance == null)
            {
                return;
            }

            if (instance.IsInsideTree())
            {
                instance.QueueFree();
            }
            else
            {
                // 不在树上的节点 QueueFree 不会被 SceneTree 处理，直接释放以免泄漏。
                instance.Free();
            }
        }

        /// <summary>
        /// 取得资源组件（延迟解析：组件注册顺序由场景节点顺序决定，不能假设 _Ready 时已就绪）。
        /// </summary>
        /// <returns>资源组件。</returns>
        private ResourceComponent GetResourceComponent()
        {
            if (m_ResourceComponent == null)
            {
                m_ResourceComponent = GameEntry.GetComponent<ResourceComponent>();
            }

            return m_ResourceComponent;
        }
    }
}
