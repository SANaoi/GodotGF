//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.Entity;
using GameFramework.ObjectPool;
using GameFramework.Resource;
using Godot;
using System;
using System.Collections.Generic;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 实体组件。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 对应上游 <c>UnityGameFramework.Runtime.EntityComponent</c>（1146 行）。
    /// 公开成员一一对应，只把引擎类型换掉：
    /// <c>Transform</c> → <see cref="Node"/>，<c>GameObject</c> → <see cref="Node"/>，
    /// <c>UnityEvent</c> → C# 事件，<c>Awake/Start</c> → <c>OnGameFrameworkComponentInit/_Ready</c>。
    /// </para>
    /// <para>
    /// 初始化分两段（与其它已移植组件一致）：
    /// <list type="number">
    /// <item><see cref="OnGameFrameworkComponentInit"/>：取管理模块、订阅核心事件（等价上游 <c>Awake</c>）；</item>
    /// <item><see cref="_Ready"/> 里 <c>base._Ready()</c> 之后：注入资源管理器/对象池管理器、创建辅助器、建实体组
    ///       （等价上游 <c>Start</c>）。之所以不用 <c>Start</c>：Godot 的 <c>_Ready</c> 在 <c>AddChild</c> 时同步触发，
    ///       构建顺序可控，不需要 Unity 那套两段式错开。</item>
    /// </list>
    /// </para>
    /// <para>
    /// 事件走 C# 事件，<c>EventArgs</c> 直接复用核心库的
    /// <see cref="ShowEntitySuccessEventArgs"/> 等类型（不重复定义适配层副本）。
    /// 事件参数由核心库经引用池创建、分发后即回收，处理函数里不要长期持有。
    /// </para>
    /// </remarks>
    public partial class EntityComponent : GameFrameworkComponent
    {
        private const int DefaultPriority = 0;
        private const string DefaultEntityHelperTypeName = "GodotGameFramework.Runtime.DefaultEntityHelper";
        private const string DefaultEntityGroupHelperTypeName = "GodotGameFramework.Runtime.DefaultEntityGroupHelper";
        private const string DefaultInstanceRootName = "Entity Instances";

        private IEntityManager m_EntityManager = null;
        private EntityHelperBase m_EntityHelper = null;
        private Node m_InstanceRootNode = null;
        private readonly List<IEntity> m_InternalEntityResults = new List<IEntity>();

        [ExportGroup("Events")]
        [Export]
        protected bool m_EnableShowEntityUpdateEvent = false;

        [Export]
        protected bool m_EnableShowEntityDependencyAssetEvent = false;

        [ExportGroup("Helpers")]
        [Export]
        protected NodePath m_InstanceRoot = null;

        [Export]
        protected string m_EntityHelperTypeName = DefaultEntityHelperTypeName;

        [Export]
        protected EntityHelperBase m_CustomEntityHelper = null;

        [Export]
        protected string m_EntityGroupHelperTypeName = DefaultEntityGroupHelperTypeName;

        [Export]
        protected EntityGroupHelperBase m_CustomEntityGroupHelper = null;

        [ExportGroup("Entity Groups")]
        [Export]
        protected Godot.Collections.Array<EntityGroupSetting> m_EntityGroups = new Godot.Collections.Array<EntityGroupSetting>();

        /// <summary>
        /// 显示实体成功事件。
        /// </summary>
        public event EventHandler<ShowEntitySuccessEventArgs> ShowEntitySuccess;

        /// <summary>
        /// 显示实体失败事件。
        /// </summary>
        public event EventHandler<ShowEntityFailureEventArgs> ShowEntityFailure;

        /// <summary>
        /// 显示实体更新事件。
        /// </summary>
        public event EventHandler<ShowEntityUpdateEventArgs> ShowEntityUpdate;

        /// <summary>
        /// 显示实体时加载依赖资源事件。
        /// </summary>
        public event EventHandler<ShowEntityDependencyAssetEventArgs> ShowEntityDependencyAsset;

        /// <summary>
        /// 隐藏实体完成事件。
        /// </summary>
        public event EventHandler<HideEntityCompleteEventArgs> HideEntityComplete;

        /// <summary>
        /// 获取实体数量。
        /// </summary>
        public int EntityCount
        {
            get
            {
                return m_EntityManager == null ? 0 : m_EntityManager.EntityCount;
            }
        }

        /// <summary>
        /// 获取实体组数量。
        /// </summary>
        public int EntityGroupCount
        {
            get
            {
                return m_EntityManager == null ? 0 : m_EntityManager.EntityGroupCount;
            }
        }

        /// <summary>
        /// 获取实体实例的根节点（所有实体组的父节点）。
        /// </summary>
        public Node InstanceRoot
        {
            get
            {
                return GetInstanceRoot();
            }
        }

        /// <summary>
        /// 获取或设置实体辅助器类型名称。
        /// </summary>
        public string EntityHelperTypeName
        {
            get
            {
                return m_EntityHelperTypeName;
            }
            set
            {
                m_EntityHelperTypeName = value;
            }
        }

        /// <summary>
        /// 获取或设置实体组辅助器类型名称。
        /// </summary>
        public string EntityGroupHelperTypeName
        {
            get
            {
                return m_EntityGroupHelperTypeName;
            }
            set
            {
                m_EntityGroupHelperTypeName = value;
            }
        }

        /// <summary>以强类型方式设置实体辅助器（必须在第一次 <c>_Ready</c> 之前调用）。</summary>
        public void SetEntityHelper<THelper>() where THelper : EntityHelperBase
        {
            m_EntityHelperTypeName = typeof(THelper).FullName;
        }

        /// <summary>以强类型方式设置实体组辅助器（必须在第一次 <c>_Ready</c> 之前调用）。</summary>
        public void SetEntityGroupHelper<THelper>() where THelper : EntityGroupHelperBase
        {
            m_EntityGroupHelperTypeName = typeof(THelper).FullName;
        }

        /// <summary>
        /// 获取预先配置的实体组（等价上游 <c>[SerializeField] EntityGroup[]</c>）。
        /// </summary>
        /// <remarks>在第一次 <see cref="_Ready"/> 之后修改不会自动生效，请改用 <see cref="AddEntityGroup"/>。</remarks>
        public IList<EntityGroupSetting> EntityGroups
        {
            get
            {
                return m_EntityGroups;
            }
        }

        /// <summary>
        /// 获取实体模块的已知限制说明。
        /// </summary>
        public static IReadOnlyList<string> Limitations
        {
            get
            {
                return EntityLimitations.GetAll();
            }
        }

        /// <summary>
        /// 游戏框架组件初始化（等价上游 <c>Awake()</c>）。
        /// </summary>
        protected override void OnGameFrameworkComponentInit()
        {
            m_EntityManager = GameFrameworkEntry.GetModule<IEntityManager>();
            if (m_EntityManager == null)
            {
                Log.Fatal("Entity manager is invalid.");
                return;
            }

            m_EntityManager.ShowEntitySuccess += OnShowEntitySuccess;
            m_EntityManager.ShowEntityFailure += OnShowEntityFailure;

            if (m_EnableShowEntityUpdateEvent)
            {
                m_EntityManager.ShowEntityUpdate += OnShowEntityUpdate;
            }

            if (m_EnableShowEntityDependencyAssetEvent)
            {
                m_EntityManager.ShowEntityDependencyAsset += OnShowEntityDependencyAsset;
            }

            m_EntityManager.HideEntityComplete += OnHideEntityComplete;
        }

        /// <inheritdoc/>
        public override void _Ready()
        {
            base._Ready();

            // 以下等价上游 Start()。
            if (m_EntityManager == null)
            {
                return;
            }

            // 上游按 EditorResourceMode 选择 EditorResourceHelper 或 IResourceManager。
            // 本移植的资源管理器由 ResourceComponent 持有（GodotResourceManager 不是 GameFrameworkEntry 里的模块实例），
            // 所以优先取组件上的那一个，取不到才回退到核心库模块。
            ResourceComponent resourceComponent = GameEntry.GetComponent<ResourceComponent>();
            IResourceManager resourceManager = resourceComponent == null ? null : resourceComponent.ResourceManager;
            if (resourceManager == null)
            {
                resourceManager = GameFrameworkEntry.GetModule<IResourceManager>();
                Log.Warning("Resource component is invalid, fallback to the core resource manager module; entity assets may fail to load.");
            }

            m_EntityManager.SetResourceManager(resourceManager);
            m_EntityManager.SetObjectPoolManager(GameFrameworkEntry.GetModule<IObjectPoolManager>());

            m_EntityHelper = CreateHelper(m_EntityHelperTypeName, m_CustomEntityHelper);
            if (m_EntityHelper == null)
            {
                Log.Error("Can not create entity helper.");
                return;
            }

            m_EntityHelper.Name = "Entity Helper";
            if (m_EntityHelper is DefaultEntityHelper defaultEntityHelper)
            {
                defaultEntityHelper.SetResourceComponent(resourceComponent);
            }

            if (m_EntityHelper.GetParent() == null)
            {
                AddChild(m_EntityHelper);
            }

            // 关键：核心库的 EntityManager 必须拿到辅助器，否则 ShowEntity 会抛
            // "You must set entity helper first."（上游在 Start 里做同样的事）。
            m_EntityManager.SetEntityHelper(m_EntityHelper);

            m_InstanceRootNode = ResolveInstanceRoot();

            for (int i = 0; i < m_EntityGroups.Count; i++)
            {
                EntityGroupSetting entityGroup = m_EntityGroups[i];
                if (entityGroup == null)
                {
                    continue;
                }

                if (!AddEntityGroup(entityGroup.Name, entityGroup.InstanceAutoReleaseInterval, entityGroup.InstanceCapacity, entityGroup.InstanceExpireTime, entityGroup.InstancePriority))
                {
                    Log.Warning("Add entity group '{0}' failure.", entityGroup.Name);
                }
            }
        }

        /// <inheritdoc/>
        public override void _ExitTree()
        {

            if (m_EntityManager != null)
            {
                m_EntityManager.ShowEntitySuccess -= OnShowEntitySuccess;
                m_EntityManager.ShowEntityFailure -= OnShowEntityFailure;
                m_EntityManager.ShowEntityUpdate -= OnShowEntityUpdate;
                m_EntityManager.ShowEntityDependencyAsset -= OnShowEntityDependencyAsset;
                m_EntityManager.HideEntityComplete -= OnHideEntityComplete;
            }

            base._ExitTree();
        }

        /// <summary>
        /// 设置实体辅助器（等价上游在 Inspector 里指定自定义辅助器，但是运行期可换）。
        /// </summary>
        /// <param name="entityHelper">实体辅助器，传入 null 表示改回按 <see cref="EntityHelperTypeName"/> 创建。</param>
        /// <remarks>必须在第一次 <see cref="_Ready"/> 之前调用才生效（与组件初始化两段式一致）。</remarks>
        public void SetEntityHelper(EntityHelperBase entityHelper)
        {
            m_CustomEntityHelper = entityHelper;
        }

        /// <summary>
        /// 设置实体组辅助器。
        /// </summary>
        /// <param name="entityGroupHelper">实体组辅助器，传入 null 表示改回按 <see cref="EntityGroupHelperTypeName"/> 创建。</param>
        /// <remarks>对已经创建出来的实体组不生效，只影响之后 <see cref="AddEntityGroup"/> 创建的组。</remarks>
        public void SetEntityGroupHelper(EntityGroupHelperBase entityGroupHelper)
        {
            m_CustomEntityGroupHelper = entityGroupHelper;
        }

        /// <summary>
        /// 设置实体实例的根节点（等价上游在 Inspector 里指定 <c>InstanceRoot</c>）。
        /// </summary>
        /// <param name="instanceRoot">实体实例的根节点。</param>
        public void SetInstanceRoot(Node instanceRoot)
        {
            m_InstanceRootNode = instanceRoot;
        }

        /// <summary>
        /// 是否存在实体组。
        /// </summary>
        /// <param name="entityGroupName">实体组名称。</param>
        /// <returns>是否存在实体组。</returns>
        public bool HasEntityGroup(string entityGroupName)
        {
            return m_EntityManager != null && m_EntityManager.HasEntityGroup(entityGroupName);
        }

        /// <summary>
        /// 获取实体组。
        /// </summary>
        /// <param name="entityGroupName">实体组名称。</param>
        /// <returns>要获取的实体组。</returns>
        public IEntityGroup GetEntityGroup(string entityGroupName)
        {
            return m_EntityManager == null ? null : m_EntityManager.GetEntityGroup(entityGroupName);
        }

        /// <summary>
        /// 获取所有实体组。
        /// </summary>
        /// <returns>所有实体组。</returns>
        public IEntityGroup[] GetAllEntityGroups()
        {
            return m_EntityManager == null ? new IEntityGroup[0] : m_EntityManager.GetAllEntityGroups();
        }

        /// <summary>
        /// 获取所有实体组。
        /// </summary>
        /// <param name="results">所有实体组。</param>
        public void GetAllEntityGroups(List<IEntityGroup> results)
        {
            if (results == null)
            {
                Log.Error("Results is invalid.");
                return;
            }

            results.Clear();
            if (m_EntityManager != null)
            {
                m_EntityManager.GetAllEntityGroups(results);
            }
        }

        /// <summary>
        /// 增加实体组。
        /// </summary>
        /// <param name="entityGroupName">实体组名称。</param>
        /// <param name="instanceAutoReleaseInterval">实体实例对象池自动释放可释放对象的间隔秒数。</param>
        /// <param name="instanceCapacity">实体实例对象池容量。</param>
        /// <param name="instanceExpireTime">实体实例对象池对象过期秒数。</param>
        /// <param name="instancePriority">实体实例对象池的优先级。</param>
        /// <returns>是否增加实体组成功。</returns>
        public bool AddEntityGroup(string entityGroupName, float instanceAutoReleaseInterval, int instanceCapacity, float instanceExpireTime, int instancePriority)
        {
            if (m_EntityManager == null)
            {
                Log.Error("Entity manager is invalid.");
                return false;
            }

            if (m_EntityManager.HasEntityGroup(entityGroupName))
            {
                return false;
            }

            EntityGroupHelperBase entityGroupHelper = CreateHelper(m_EntityGroupHelperTypeName, m_CustomEntityGroupHelper);
            if (entityGroupHelper == null)
            {
                Log.Error("Can not create entity group helper.");
                return false;
            }

            entityGroupHelper.Name = Utility.Text.Format("Entity Group - {0}", entityGroupName);
            Node instanceRoot = GetInstanceRoot();
            if (entityGroupHelper.GetParent() == null)
            {
                instanceRoot.AddChild(entityGroupHelper);
            }
            else if (entityGroupHelper.GetParent() != instanceRoot)
            {
                entityGroupHelper.Reparent(instanceRoot);
            }

            return m_EntityManager.AddEntityGroup(entityGroupName, instanceAutoReleaseInterval, instanceCapacity, instanceExpireTime, instancePriority, entityGroupHelper);
        }

        /// <summary>
        /// 是否存在实体。
        /// </summary>
        /// <param name="entityId">实体编号。</param>
        /// <returns>是否存在实体。</returns>
        public bool HasEntity(int entityId)
        {
            return m_EntityManager != null && m_EntityManager.HasEntity(entityId);
        }

        /// <summary>
        /// 是否存在实体。
        /// </summary>
        /// <param name="entityAssetName">实体资源名称。</param>
        /// <returns>是否存在实体。</returns>
        public bool HasEntity(string entityAssetName)
        {
            return m_EntityManager != null && m_EntityManager.HasEntity(entityAssetName);
        }

        /// <summary>
        /// 获取实体。
        /// </summary>
        /// <param name="entityId">实体编号。</param>
        /// <returns>实体。</returns>
        public Entity GetEntity(int entityId)
        {
            return m_EntityManager == null ? null : m_EntityManager.GetEntity(entityId) as Entity;
        }

        /// <summary>
        /// 获取实体。
        /// </summary>
        /// <param name="entityAssetName">实体资源名称。</param>
        /// <returns>要获取的实体。</returns>
        public Entity GetEntity(string entityAssetName)
        {
            return m_EntityManager == null ? null : m_EntityManager.GetEntity(entityAssetName) as Entity;
        }

        /// <summary>
        /// 获取实体。
        /// </summary>
        /// <param name="entityAssetName">实体资源名称。</param>
        /// <returns>要获取的实体。</returns>
        public Entity[] GetEntities(string entityAssetName)
        {
            if (m_EntityManager == null)
            {
                return new Entity[0];
            }

            IEntity[] entities = m_EntityManager.GetEntities(entityAssetName);
            Entity[] entityImpls = new Entity[entities.Length];
            for (int i = 0; i < entities.Length; i++)
            {
                entityImpls[i] = entities[i] as Entity;
            }

            return entityImpls;
        }

        /// <summary>
        /// 获取实体。
        /// </summary>
        /// <param name="entityAssetName">实体资源名称。</param>
        /// <param name="results">要获取的实体。</param>
        public void GetEntities(string entityAssetName, List<Entity> results)
        {
            if (results == null)
            {
                Log.Error("Results is invalid.");
                return;
            }

            results.Clear();
            if (m_EntityManager == null)
            {
                return;
            }

            m_EntityManager.GetEntities(entityAssetName, m_InternalEntityResults);
            foreach (IEntity entity in m_InternalEntityResults)
            {
                results.Add(entity as Entity);
            }
        }

        /// <summary>
        /// 获取所有已加载的实体。
        /// </summary>
        /// <returns>所有已加载的实体。</returns>
        public Entity[] GetAllLoadedEntities()
        {
            if (m_EntityManager == null)
            {
                return new Entity[0];
            }

            IEntity[] entities = m_EntityManager.GetAllLoadedEntities();
            Entity[] entityImpls = new Entity[entities.Length];
            for (int i = 0; i < entities.Length; i++)
            {
                entityImpls[i] = entities[i] as Entity;
            }

            return entityImpls;
        }

        /// <summary>
        /// 获取所有已加载的实体。
        /// </summary>
        /// <param name="results">所有已加载的实体。</param>
        public void GetAllLoadedEntities(List<Entity> results)
        {
            if (results == null)
            {
                Log.Error("Results is invalid.");
                return;
            }

            results.Clear();
            if (m_EntityManager == null)
            {
                return;
            }

            m_EntityManager.GetAllLoadedEntities(m_InternalEntityResults);
            foreach (IEntity entity in m_InternalEntityResults)
            {
                results.Add(entity as Entity);
            }
        }

        /// <summary>
        /// 获取所有正在加载实体的编号。
        /// </summary>
        /// <returns>所有正在加载实体的编号。</returns>
        public int[] GetAllLoadingEntityIds()
        {
            return m_EntityManager == null ? new int[0] : m_EntityManager.GetAllLoadingEntityIds();
        }

        /// <summary>
        /// 获取所有正在加载实体的编号。
        /// </summary>
        /// <param name="results">所有正在加载实体的编号。</param>
        public void GetAllLoadingEntityIds(List<int> results)
        {
            if (results == null)
            {
                Log.Error("Results is invalid.");
                return;
            }

            results.Clear();
            if (m_EntityManager != null)
            {
                m_EntityManager.GetAllLoadingEntityIds(results);
            }
        }

        /// <summary>
        /// 是否正在加载实体。
        /// </summary>
        /// <param name="entityId">实体编号。</param>
        /// <returns>是否正在加载实体。</returns>
        public bool IsLoadingEntity(int entityId)
        {
            return m_EntityManager != null && m_EntityManager.IsLoadingEntity(entityId);
        }

        /// <summary>
        /// 是否是合法的实体。
        /// </summary>
        /// <param name="entity">实体。</param>
        /// <returns>实体是否合法。</returns>
        public bool IsValidEntity(Entity entity)
        {
            return m_EntityManager != null && m_EntityManager.IsValidEntity(entity);
        }

        /// <summary>
        /// 显示实体。
        /// </summary>
        /// <typeparam name="T">实体逻辑类型。</typeparam>
        /// <param name="entityId">实体编号。</param>
        /// <param name="entityAssetName">实体资源名称。</param>
        /// <param name="entityGroupName">实体组名称。</param>
        public void ShowEntity<T>(int entityId, string entityAssetName, string entityGroupName) where T : EntityLogic
        {
            ShowEntity(entityId, typeof(T), entityAssetName, entityGroupName, DefaultPriority, null);
        }

        /// <summary>
        /// 显示实体。
        /// </summary>
        /// <param name="entityId">实体编号。</param>
        /// <param name="entityLogicType">实体逻辑类型。</param>
        /// <param name="entityAssetName">实体资源名称。</param>
        /// <param name="entityGroupName">实体组名称。</param>
        public void ShowEntity(int entityId, Type entityLogicType, string entityAssetName, string entityGroupName)
        {
            ShowEntity(entityId, entityLogicType, entityAssetName, entityGroupName, DefaultPriority, null);
        }

        /// <summary>
        /// 显示实体。
        /// </summary>
        /// <typeparam name="T">实体逻辑类型。</typeparam>
        /// <param name="entityId">实体编号。</param>
        /// <param name="entityAssetName">实体资源名称。</param>
        /// <param name="entityGroupName">实体组名称。</param>
        /// <param name="priority">加载实体资源的优先级。</param>
        public void ShowEntity<T>(int entityId, string entityAssetName, string entityGroupName, int priority) where T : EntityLogic
        {
            ShowEntity(entityId, typeof(T), entityAssetName, entityGroupName, priority, null);
        }

        /// <summary>
        /// 显示实体。
        /// </summary>
        /// <param name="entityId">实体编号。</param>
        /// <param name="entityLogicType">实体逻辑类型。</param>
        /// <param name="entityAssetName">实体资源名称。</param>
        /// <param name="entityGroupName">实体组名称。</param>
        /// <param name="priority">加载实体资源的优先级。</param>
        public void ShowEntity(int entityId, Type entityLogicType, string entityAssetName, string entityGroupName, int priority)
        {
            ShowEntity(entityId, entityLogicType, entityAssetName, entityGroupName, priority, null);
        }

        /// <summary>
        /// 显示实体。
        /// </summary>
        /// <typeparam name="T">实体逻辑类型。</typeparam>
        /// <param name="entityId">实体编号。</param>
        /// <param name="entityAssetName">实体资源名称。</param>
        /// <param name="entityGroupName">实体组名称。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void ShowEntity<T>(int entityId, string entityAssetName, string entityGroupName, object userData) where T : EntityLogic
        {
            ShowEntity(entityId, typeof(T), entityAssetName, entityGroupName, DefaultPriority, userData);
        }

        /// <summary>
        /// 显示实体。
        /// </summary>
        /// <param name="entityId">实体编号。</param>
        /// <param name="entityLogicType">实体逻辑类型。</param>
        /// <param name="entityAssetName">实体资源名称。</param>
        /// <param name="entityGroupName">实体组名称。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void ShowEntity(int entityId, Type entityLogicType, string entityAssetName, string entityGroupName, object userData)
        {
            ShowEntity(entityId, entityLogicType, entityAssetName, entityGroupName, DefaultPriority, userData);
        }

        /// <summary>
        /// 显示实体。
        /// </summary>
        /// <typeparam name="T">实体逻辑类型。</typeparam>
        /// <param name="entityId">实体编号。</param>
        /// <param name="entityAssetName">实体资源名称。</param>
        /// <param name="entityGroupName">实体组名称。</param>
        /// <param name="priority">加载实体资源的优先级。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void ShowEntity<T>(int entityId, string entityAssetName, string entityGroupName, int priority, object userData) where T : EntityLogic
        {
            ShowEntity(entityId, typeof(T), entityAssetName, entityGroupName, priority, userData);
        }

        /// <summary>
        /// 显示实体。
        /// </summary>
        /// <param name="entityId">实体编号。</param>
        /// <param name="entityLogicType">实体逻辑类型。</param>
        /// <param name="entityAssetName">实体资源名称。</param>
        /// <param name="entityGroupName">实体组名称。</param>
        /// <param name="priority">加载实体资源的优先级。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void ShowEntity(int entityId, Type entityLogicType, string entityAssetName, string entityGroupName, int priority, object userData)
        {
            if (entityLogicType == null)
            {
                Log.Error("Entity type is invalid.");
                return;
            }

            if (m_EntityManager == null)
            {
                Log.Error("Entity manager is invalid.");
                return;
            }

            m_EntityManager.ShowEntity(entityId, entityAssetName, entityGroupName, priority, ShowEntityInfo.Create(entityLogicType, userData));
        }

        /// <summary>
        /// 隐藏实体。
        /// </summary>
        /// <param name="entityId">实体编号。</param>
        public void HideEntity(int entityId)
        {
            if (m_EntityManager != null)
            {
                m_EntityManager.HideEntity(entityId);
            }
        }

        /// <summary>
        /// 隐藏实体。
        /// </summary>
        /// <param name="entityId">实体编号。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void HideEntity(int entityId, object userData)
        {
            if (m_EntityManager != null)
            {
                m_EntityManager.HideEntity(entityId, userData);
            }
        }

        /// <summary>
        /// 隐藏实体。
        /// </summary>
        /// <param name="entity">实体。</param>
        public void HideEntity(Entity entity)
        {
            if (m_EntityManager != null)
            {
                m_EntityManager.HideEntity(entity);
            }
        }

        /// <summary>
        /// 隐藏实体。
        /// </summary>
        /// <param name="entity">实体。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void HideEntity(Entity entity, object userData)
        {
            if (m_EntityManager != null)
            {
                m_EntityManager.HideEntity(entity, userData);
            }
        }

        /// <summary>
        /// 隐藏所有已加载的实体。
        /// </summary>
        public void HideAllLoadedEntities()
        {
            if (m_EntityManager != null)
            {
                m_EntityManager.HideAllLoadedEntities();
            }
        }

        /// <summary>
        /// 隐藏所有已加载的实体。
        /// </summary>
        /// <param name="userData">用户自定义数据。</param>
        public void HideAllLoadedEntities(object userData)
        {
            if (m_EntityManager != null)
            {
                m_EntityManager.HideAllLoadedEntities(userData);
            }
        }

        /// <summary>
        /// 隐藏所有正在加载的实体。
        /// </summary>
        public void HideAllLoadingEntities()
        {
            if (m_EntityManager != null)
            {
                m_EntityManager.HideAllLoadingEntities();
            }
        }

        /// <summary>
        /// 获取父实体。
        /// </summary>
        /// <param name="childEntityId">要获取父实体的子实体的实体编号。</param>
        /// <returns>子实体的父实体。</returns>
        public Entity GetParentEntity(int childEntityId)
        {
            return m_EntityManager == null ? null : m_EntityManager.GetParentEntity(childEntityId) as Entity;
        }

        /// <summary>
        /// 获取父实体。
        /// </summary>
        /// <param name="childEntity">要获取父实体的子实体。</param>
        /// <returns>子实体的父实体。</returns>
        public Entity GetParentEntity(Entity childEntity)
        {
            return m_EntityManager == null ? null : m_EntityManager.GetParentEntity(childEntity) as Entity;
        }

        /// <summary>
        /// 获取子实体数量。
        /// </summary>
        /// <param name="parentEntityId">要获取子实体数量的父实体的实体编号。</param>
        /// <returns>子实体数量。</returns>
        public int GetChildEntityCount(int parentEntityId)
        {
            return m_EntityManager == null ? 0 : m_EntityManager.GetChildEntityCount(parentEntityId);
        }

        /// <summary>
        /// 获取子实体。
        /// </summary>
        /// <param name="parentEntityId">要获取子实体的父实体的实体编号。</param>
        /// <returns>子实体。</returns>
        public Entity GetChildEntity(int parentEntityId)
        {
            return m_EntityManager == null ? null : m_EntityManager.GetChildEntity(parentEntityId) as Entity;
        }

        /// <summary>
        /// 获取子实体。
        /// </summary>
        /// <param name="parentEntity">要获取子实体的父实体。</param>
        /// <returns>子实体。</returns>
        public Entity GetChildEntity(IEntity parentEntity)
        {
            return m_EntityManager == null ? null : m_EntityManager.GetChildEntity(parentEntity) as Entity;
        }

        /// <summary>
        /// 获取所有子实体。
        /// </summary>
        /// <param name="parentEntityId">要获取所有子实体的父实体的实体编号。</param>
        /// <returns>所有子实体。</returns>
        public Entity[] GetChildEntities(int parentEntityId)
        {
            return ToEntityArray(m_EntityManager == null ? null : m_EntityManager.GetChildEntities(parentEntityId));
        }

        /// <summary>
        /// 获取所有子实体。
        /// </summary>
        /// <param name="parentEntityId">要获取所有子实体的父实体的实体编号。</param>
        /// <param name="results">所有子实体。</param>
        public void GetChildEntities(int parentEntityId, List<IEntity> results)
        {
            if (results == null)
            {
                Log.Error("Results is invalid.");
                return;
            }

            results.Clear();
            if (m_EntityManager == null)
            {
                return;
            }

            m_EntityManager.GetChildEntities(parentEntityId, m_InternalEntityResults);
            foreach (IEntity entity in m_InternalEntityResults)
            {
                results.Add(entity);
            }
        }

        /// <summary>
        /// 获取所有子实体。
        /// </summary>
        /// <param name="parentEntity">要获取所有子实体的父实体。</param>
        /// <returns>所有子实体。</returns>
        public Entity[] GetChildEntities(Entity parentEntity)
        {
            return ToEntityArray(m_EntityManager == null ? null : m_EntityManager.GetChildEntities(parentEntity));
        }

        /// <summary>
        /// 获取所有子实体。
        /// </summary>
        /// <param name="parentEntity">要获取所有子实体的父实体。</param>
        /// <param name="results">所有子实体。</param>
        public void GetChildEntities(IEntity parentEntity, List<IEntity> results)
        {
            if (results == null)
            {
                Log.Error("Results is invalid.");
                return;
            }

            results.Clear();
            if (m_EntityManager == null)
            {
                return;
            }

            m_EntityManager.GetChildEntities(parentEntity, m_InternalEntityResults);
            foreach (IEntity entity in m_InternalEntityResults)
            {
                results.Add(entity);
            }
        }

        /// <summary>
        /// 附加子实体。
        /// </summary>
        /// <param name="childEntityId">要附加的子实体的实体编号。</param>
        /// <param name="parentEntityId">被附加的父实体的实体编号。</param>
        public void AttachEntity(int childEntityId, int parentEntityId)
        {
            AttachEntity(GetEntity(childEntityId), GetEntity(parentEntityId), string.Empty, null);
        }

        /// <summary>
        /// 附加子实体。
        /// </summary>
        /// <param name="childEntityId">要附加的子实体的实体编号。</param>
        /// <param name="parentEntity">被附加的父实体。</param>
        public void AttachEntity(int childEntityId, Entity parentEntity)
        {
            AttachEntity(GetEntity(childEntityId), parentEntity, string.Empty, null);
        }

        /// <summary>
        /// 附加子实体。
        /// </summary>
        /// <param name="childEntity">要附加的子实体。</param>
        /// <param name="parentEntityId">被附加的父实体的实体编号。</param>
        public void AttachEntity(Entity childEntity, int parentEntityId)
        {
            AttachEntity(childEntity, GetEntity(parentEntityId), string.Empty, null);
        }

        /// <summary>
        /// 附加子实体。
        /// </summary>
        /// <param name="childEntity">要附加的子实体。</param>
        /// <param name="parentEntity">被附加的父实体。</param>
        public void AttachEntity(Entity childEntity, Entity parentEntity)
        {
            AttachEntity(childEntity, parentEntity, string.Empty, null);
        }

        /// <summary>
        /// 附加子实体。
        /// </summary>
        /// <param name="childEntityId">要附加的子实体的实体编号。</param>
        /// <param name="parentEntityId">被附加的父实体的实体编号。</param>
        /// <param name="parentNodePath">相对于被附加父实体的挂点路径（Godot <see cref="NodePath"/> 语法）。</param>
        public void AttachEntity(int childEntityId, int parentEntityId, string parentNodePath)
        {
            AttachEntity(GetEntity(childEntityId), GetEntity(parentEntityId), parentNodePath, null);
        }

        /// <summary>
        /// 附加子实体。
        /// </summary>
        /// <param name="childEntityId">要附加的子实体的实体编号。</param>
        /// <param name="parentEntity">被附加的父实体。</param>
        /// <param name="parentNodePath">相对于被附加父实体的挂点路径（Godot <see cref="NodePath"/> 语法）。</param>
        public void AttachEntity(int childEntityId, Entity parentEntity, string parentNodePath)
        {
            AttachEntity(GetEntity(childEntityId), parentEntity, parentNodePath, null);
        }

        /// <summary>
        /// 附加子实体。
        /// </summary>
        /// <param name="childEntity">要附加的子实体。</param>
        /// <param name="parentEntityId">被附加的父实体的实体编号。</param>
        /// <param name="parentNodePath">相对于被附加父实体的挂点路径（Godot <see cref="NodePath"/> 语法）。</param>
        public void AttachEntity(Entity childEntity, int parentEntityId, string parentNodePath)
        {
            AttachEntity(childEntity, GetEntity(parentEntityId), parentNodePath, null);
        }

        /// <summary>
        /// 附加子实体。
        /// </summary>
        /// <param name="childEntity">要附加的子实体。</param>
        /// <param name="parentEntity">被附加的父实体。</param>
        /// <param name="parentNodePath">相对于被附加父实体的挂点路径（Godot <see cref="NodePath"/> 语法）。</param>
        public void AttachEntity(Entity childEntity, Entity parentEntity, string parentNodePath)
        {
            AttachEntity(childEntity, parentEntity, parentNodePath, null);
        }

        /// <summary>
        /// 附加子实体。
        /// </summary>
        /// <param name="childEntityId">要附加的子实体的实体编号。</param>
        /// <param name="parentEntityId">被附加的父实体的实体编号。</param>
        /// <param name="parentNode">相对于被附加父实体的挂点节点。</param>
        public void AttachEntity(int childEntityId, int parentEntityId, Node parentNode)
        {
            AttachEntity(GetEntity(childEntityId), GetEntity(parentEntityId), parentNode, null);
        }

        /// <summary>
        /// 附加子实体。
        /// </summary>
        /// <param name="childEntityId">要附加的子实体的实体编号。</param>
        /// <param name="parentEntity">被附加的父实体。</param>
        /// <param name="parentNode">相对于被附加父实体的挂点节点。</param>
        public void AttachEntity(int childEntityId, Entity parentEntity, Node parentNode)
        {
            AttachEntity(GetEntity(childEntityId), parentEntity, parentNode, null);
        }

        /// <summary>
        /// 附加子实体。
        /// </summary>
        /// <param name="childEntity">要附加的子实体。</param>
        /// <param name="parentEntityId">被附加的父实体的实体编号。</param>
        /// <param name="parentNode">相对于被附加父实体的挂点节点。</param>
        public void AttachEntity(Entity childEntity, int parentEntityId, Node parentNode)
        {
            AttachEntity(childEntity, GetEntity(parentEntityId), parentNode, null);
        }

        /// <summary>
        /// 附加子实体。
        /// </summary>
        /// <param name="childEntity">要附加的子实体。</param>
        /// <param name="parentEntity">被附加的父实体。</param>
        /// <param name="parentNode">相对于被附加父实体的挂点节点。</param>
        public void AttachEntity(Entity childEntity, Entity parentEntity, Node parentNode)
        {
            AttachEntity(childEntity, parentEntity, parentNode, null);
        }

        /// <summary>
        /// 附加子实体。
        /// </summary>
        /// <param name="childEntityId">要附加的子实体的实体编号。</param>
        /// <param name="parentEntityId">被附加的父实体的实体编号。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void AttachEntity(int childEntityId, int parentEntityId, object userData)
        {
            AttachEntity(GetEntity(childEntityId), GetEntity(parentEntityId), string.Empty, userData);
        }

        /// <summary>
        /// 附加子实体。
        /// </summary>
        /// <param name="childEntityId">要附加的子实体的实体编号。</param>
        /// <param name="parentEntity">被附加的父实体。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void AttachEntity(int childEntityId, Entity parentEntity, object userData)
        {
            AttachEntity(GetEntity(childEntityId), parentEntity, string.Empty, userData);
        }

        /// <summary>
        /// 附加子实体。
        /// </summary>
        /// <param name="childEntity">要附加的子实体。</param>
        /// <param name="parentEntityId">被附加的父实体的实体编号。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void AttachEntity(Entity childEntity, int parentEntityId, object userData)
        {
            AttachEntity(childEntity, GetEntity(parentEntityId), string.Empty, userData);
        }

        /// <summary>
        /// 附加子实体。
        /// </summary>
        /// <param name="childEntity">要附加的子实体。</param>
        /// <param name="parentEntity">被附加的父实体。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void AttachEntity(Entity childEntity, Entity parentEntity, object userData)
        {
            AttachEntity(childEntity, parentEntity, string.Empty, userData);
        }

        /// <summary>
        /// 附加子实体。
        /// </summary>
        /// <param name="childEntityId">要附加的子实体的实体编号。</param>
        /// <param name="parentEntityId">被附加的父实体的实体编号。</param>
        /// <param name="parentNodePath">相对于被附加父实体的挂点路径（Godot <see cref="NodePath"/> 语法）。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void AttachEntity(int childEntityId, int parentEntityId, string parentNodePath, object userData)
        {
            AttachEntity(GetEntity(childEntityId), GetEntity(parentEntityId), parentNodePath, userData);
        }

        /// <summary>
        /// 附加子实体。
        /// </summary>
        /// <param name="childEntityId">要附加的子实体的实体编号。</param>
        /// <param name="parentEntity">被附加的父实体。</param>
        /// <param name="parentNodePath">相对于被附加父实体的挂点路径（Godot <see cref="NodePath"/> 语法）。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void AttachEntity(int childEntityId, Entity parentEntity, string parentNodePath, object userData)
        {
            AttachEntity(GetEntity(childEntityId), parentEntity, parentNodePath, userData);
        }

        /// <summary>
        /// 附加子实体。
        /// </summary>
        /// <param name="childEntity">要附加的子实体。</param>
        /// <param name="parentEntityId">被附加的父实体的实体编号。</param>
        /// <param name="parentNodePath">相对于被附加父实体的挂点路径（Godot <see cref="NodePath"/> 语法）。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void AttachEntity(Entity childEntity, int parentEntityId, string parentNodePath, object userData)
        {
            AttachEntity(childEntity, GetEntity(parentEntityId), parentNodePath, userData);
        }

        /// <summary>
        /// 附加子实体。
        /// </summary>
        /// <param name="childEntity">要附加的子实体。</param>
        /// <param name="parentEntity">被附加的父实体。</param>
        /// <param name="parentNodePath">相对于被附加父实体的挂点路径（Godot <see cref="NodePath"/> 语法）。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void AttachEntity(Entity childEntity, Entity parentEntity, string parentNodePath, object userData)
        {
            if (childEntity == null)
            {
                Log.Warning("Child entity is invalid.");
                return;
            }

            if (parentEntity == null)
            {
                Log.Warning("Parent entity is invalid.");
                return;
            }

            Node parentNode = null;
            Node parentEntityNode = parentEntity.Logic == null ? parentEntity.EntityNode : parentEntity.Logic.CachedNode;
            if (string.IsNullOrEmpty(parentNodePath))
            {
                parentNode = parentEntityNode;
            }
            else
            {
                parentNode = parentEntityNode == null ? null : parentEntityNode.GetNodeOrNull<Node>(parentNodePath);
                if (parentNode == null)
                {
                    // 与上游一致：找不到挂点就退回父实体根节点，只记一条警告。
                    Log.Warning("Can not find node path '{0}' from parent entity '{1}'.", parentNodePath, parentEntity.Logic == null ? parentEntity.EntityAssetName : parentEntity.Logic.Name);
                    parentNode = parentEntityNode;
                }
            }

            AttachEntity(childEntity, parentEntity, parentNode, userData);
        }

        /// <summary>
        /// 附加子实体。
        /// </summary>
        /// <param name="childEntityId">要附加的子实体的实体编号。</param>
        /// <param name="parentEntityId">被附加的父实体的实体编号。</param>
        /// <param name="parentNode">相对于被附加父实体的挂点节点。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void AttachEntity(int childEntityId, int parentEntityId, Node parentNode, object userData)
        {
            AttachEntity(GetEntity(childEntityId), GetEntity(parentEntityId), parentNode, userData);
        }

        /// <summary>
        /// 附加子实体。
        /// </summary>
        /// <param name="childEntityId">要附加的子实体的实体编号。</param>
        /// <param name="parentEntity">被附加的父实体。</param>
        /// <param name="parentNode">相对于被附加父实体的挂点节点。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void AttachEntity(int childEntityId, Entity parentEntity, Node parentNode, object userData)
        {
            AttachEntity(GetEntity(childEntityId), parentEntity, parentNode, userData);
        }

        /// <summary>
        /// 附加子实体。
        /// </summary>
        /// <param name="childEntity">要附加的子实体。</param>
        /// <param name="parentEntityId">被附加的父实体的实体编号。</param>
        /// <param name="parentNode">相对于被附加父实体的挂点节点。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void AttachEntity(Entity childEntity, int parentEntityId, Node parentNode, object userData)
        {
            AttachEntity(childEntity, GetEntity(parentEntityId), parentNode, userData);
        }

        /// <summary>
        /// 附加子实体。
        /// </summary>
        /// <param name="childEntity">要附加的子实体。</param>
        /// <param name="parentEntity">被附加的父实体。</param>
        /// <param name="parentNode">相对于被附加父实体的挂点节点。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void AttachEntity(Entity childEntity, Entity parentEntity, Node parentNode, object userData)
        {
            if (childEntity == null)
            {
                Log.Warning("Child entity is invalid.");
                return;
            }

            if (parentEntity == null)
            {
                Log.Warning("Parent entity is invalid.");
                return;
            }

            if (m_EntityManager == null)
            {
                Log.Error("Entity manager is invalid.");
                return;
            }

            if (parentNode == null)
            {
                parentNode = parentEntity.Logic == null ? parentEntity.EntityNode : parentEntity.Logic.CachedNode;
            }

            m_EntityManager.AttachEntity(childEntity, parentEntity, AttachEntityInfo.Create(parentNode, userData));
        }

        /// <summary>
        /// 解除子实体。
        /// </summary>
        /// <param name="childEntityId">要解除的子实体的实体编号。</param>
        public void DetachEntity(int childEntityId)
        {
            if (m_EntityManager != null)
            {
                m_EntityManager.DetachEntity(childEntityId);
            }
        }

        /// <summary>
        /// 解除子实体。
        /// </summary>
        /// <param name="childEntityId">要解除的子实体的实体编号。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void DetachEntity(int childEntityId, object userData)
        {
            if (m_EntityManager != null)
            {
                m_EntityManager.DetachEntity(childEntityId, userData);
            }
        }

        /// <summary>
        /// 解除子实体。
        /// </summary>
        /// <param name="childEntity">要解除的子实体。</param>
        public void DetachEntity(Entity childEntity)
        {
            if (m_EntityManager != null)
            {
                m_EntityManager.DetachEntity(childEntity);
            }
        }

        /// <summary>
        /// 解除子实体。
        /// </summary>
        /// <param name="childEntity">要解除的子实体。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void DetachEntity(Entity childEntity, object userData)
        {
            if (m_EntityManager != null)
            {
                m_EntityManager.DetachEntity(childEntity, userData);
            }
        }

        /// <summary>
        /// 解除所有子实体。
        /// </summary>
        /// <param name="parentEntityId">被解除的父实体的实体编号。</param>
        public void DetachChildEntities(int parentEntityId)
        {
            if (m_EntityManager != null)
            {
                m_EntityManager.DetachChildEntities(parentEntityId);
            }
        }

        /// <summary>
        /// 解除所有子实体。
        /// </summary>
        /// <param name="parentEntityId">被解除的父实体的实体编号。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void DetachChildEntities(int parentEntityId, object userData)
        {
            if (m_EntityManager != null)
            {
                m_EntityManager.DetachChildEntities(parentEntityId, userData);
            }
        }

        /// <summary>
        /// 解除所有子实体。
        /// </summary>
        /// <param name="parentEntity">被解除的父实体。</param>
        public void DetachChildEntities(Entity parentEntity)
        {
            if (m_EntityManager != null)
            {
                m_EntityManager.DetachChildEntities(parentEntity);
            }
        }

        /// <summary>
        /// 解除所有子实体。
        /// </summary>
        /// <param name="parentEntity">被解除的父实体。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void DetachChildEntities(Entity parentEntity, object userData)
        {
            if (m_EntityManager != null)
            {
                m_EntityManager.DetachChildEntities(parentEntity, userData);
            }
        }

        /// <summary>
        /// 设置实体是否被加锁。
        /// </summary>
        /// <param name="entity">实体。</param>
        /// <param name="locked">实体是否被加锁。</param>
        public void SetEntityInstanceLocked(Entity entity, bool locked)
        {
            if (entity == null)
            {
                Log.Warning("Entity is invalid.");
                return;
            }

            IEntityGroup entityGroup = entity.EntityGroup;
            if (entityGroup == null)
            {
                Log.Warning("Entity group is invalid.");
                return;
            }

            // 上游传 entity.gameObject；本移植的实例对象就是实体节点（对象池里的同一个对象）。
            entityGroup.SetEntityInstanceLocked(entity.Handle, locked);
        }

        /// <summary>
        /// 设置实体的优先级。
        /// </summary>
        /// <param name="entity">实体。</param>
        /// <param name="priority">实体优先级。</param>
        public void SetInstancePriority(Entity entity, int priority)
        {
            if (entity == null)
            {
                Log.Warning("Entity is invalid.");
                return;
            }

            IEntityGroup entityGroup = entity.EntityGroup;
            if (entityGroup == null)
            {
                Log.Warning("Entity group is invalid.");
                return;
            }

            entityGroup.SetEntityInstancePriority(entity.Handle, priority);
        }

        /// <summary>
        /// 取得实体实例的根节点；未配置时创建一个（等价上游 <c>new GameObject("Entity Instances")</c>）。
        /// </summary>
        /// <returns>实体实例的根节点。</returns>
        private Node GetInstanceRoot()
        {
            if (m_InstanceRootNode != null)
            {
                return m_InstanceRootNode;
            }

            m_InstanceRootNode = ResolveInstanceRoot();
            return m_InstanceRootNode;
        }

        /// <summary>
        /// 解析实体实例的根节点。
        /// </summary>
        /// <returns>实体实例的根节点。</returns>
        private Node ResolveInstanceRoot()
        {
            if (m_InstanceRoot != null && !m_InstanceRoot.IsEmpty)
            {
                Node instanceRoot = GetNodeOrNull<Node>(m_InstanceRoot);
                if (instanceRoot != null)
                {
                    return instanceRoot;
                }

                Log.Warning("Entity instance root '{0}' is invalid, fallback to a generated one.", m_InstanceRoot);
            }

            Node generated = new Node();
            generated.Name = DefaultInstanceRootName;
            AddChild(generated);
            return generated;
        }

        /// <summary>
        /// 创建（或复用）辅助器。
        /// </summary>
        /// <typeparam name="T">辅助器类型。</typeparam>
        /// <param name="helperTypeName">辅助器类型名称。</param>
        /// <param name="customHelper">自定义辅助器实例。</param>
        /// <returns>辅助器。</returns>
        /// <remarks>
        /// 上游用 <c>Helper.CreateHelper</c>（反射 + 新建 GameObject + AddComponent）；
        /// Godot 侧的辅助器本身就是 <see cref="Node"/>，反射构造后由调用方决定挂到哪里。
        /// </remarks>
        private T CreateHelper<T>(string helperTypeName, T customHelper) where T : Node
        {
            if (customHelper != null)
            {
                return customHelper;
            }

            if (string.IsNullOrEmpty(helperTypeName))
            {
                Log.Error("Helper type name is invalid.");
                return null;
            }

            Type helperType = Utility.Assembly.GetType(helperTypeName);
            if (helperType == null)
            {
                Log.Error("Can not find helper type '{0}'.", helperTypeName);
                return null;
            }

            T helper = Activator.CreateInstance(helperType) as T;
            if (helper == null)
            {
                Log.Error("Can not create helper instance '{0}'.", helperTypeName);
                return null;
            }

            return helper;
        }

        /// <summary>
        /// 把核心库返回的实体数组转换成 <see cref="Entity"/> 数组。
        /// </summary>
        /// <param name="entities">实体数组。</param>
        /// <returns>实体数组。</returns>
        private static Entity[] ToEntityArray(IEntity[] entities)
        {
            if (entities == null)
            {
                return new Entity[0];
            }

            Entity[] entityImpls = new Entity[entities.Length];
            for (int i = 0; i < entities.Length; i++)
            {
                entityImpls[i] = entities[i] as Entity;
            }

            return entityImpls;
        }

        private void OnShowEntitySuccess(object sender, ShowEntitySuccessEventArgs e)
        {
            ShowEntityInfo showEntityInfo = e.UserData as ShowEntityInfo;
            try
            {
                EventHandler<ShowEntitySuccessEventArgs> handler = ShowEntitySuccess;
                if (handler != null)
                {
                    handler(this, e);
                }
            }
            finally
            {
                if (showEntityInfo != null)
                {
                    ReferencePool.Release(showEntityInfo);
                }
            }
        }

        private void OnShowEntityFailure(object sender, ShowEntityFailureEventArgs e)
        {
            Log.Warning("Show entity failure, entity id '{0}', asset name '{1}', entity group name '{2}', error message '{3}'.", e.EntityId, e.EntityAssetName, e.EntityGroupName, e.ErrorMessage);

            ShowEntityInfo showEntityInfo = e.UserData as ShowEntityInfo;
            try
            {
                EventHandler<ShowEntityFailureEventArgs> handler = ShowEntityFailure;
                if (handler != null)
                {
                    handler(this, e);
                }
            }
            finally
            {
                if (showEntityInfo != null)
                {
                    ReferencePool.Release(showEntityInfo);
                }
            }
        }

        private void OnShowEntityUpdate(object sender, ShowEntityUpdateEventArgs e)
        {
            EventHandler<ShowEntityUpdateEventArgs> handler = ShowEntityUpdate;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        private void OnShowEntityDependencyAsset(object sender, ShowEntityDependencyAssetEventArgs e)
        {
            EventHandler<ShowEntityDependencyAssetEventArgs> handler = ShowEntityDependencyAsset;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        private void OnHideEntityComplete(object sender, HideEntityCompleteEventArgs e)
        {
            EventHandler<HideEntityCompleteEventArgs> handler = HideEntityComplete;
            if (handler != null)
            {
                handler(this, e);
            }
        }
    }
}
