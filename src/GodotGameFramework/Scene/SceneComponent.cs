//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.Resource;
using GameFramework.Scene;
using Godot;
using System;
using System.Collections.Generic;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 场景组件。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 对应上游 <c>UnityGameFramework.Runtime.SceneComponent</c>（477 行）。
    /// </para>
    /// <para>
    /// <b>与上游最大的差异：场景怎么“打开”。</b>
    /// 上游委托给 Unity 的 <c>SceneManager.LoadScene</c>（引擎级的场景装载、激活、按 build index 排序）。
    /// Godot 没有“把场景装进运行时并保留旧场景”的通用 API：<c>SceneTree.ChangeSceneToPacked</c>
    /// 会销毁当前场景，与框架要求的多场景共存/单独卸载冲突。本移植因此采用：
    /// </para>
    /// <list type="number">
    /// <item><b>加载</b>：仍走核心 <see cref="ISceneManager"/> → 资源管理器按“场景”加载资源
    ///       （框架的 loading/loaded 状态机、LoadSceneUpdate、LoadSceneDependencyAsset 事件都在这一段）；</item>
    /// <item><b>实例化</b>：拿到已缓存的 <see cref="PackedScene"/> 后 <c>Instantiate()</c>，
    ///       挂到 <see cref="SceneRoot"/> 节点下——这就是 Godot 版的“场景生效”；</item>
    /// <item><b>卸载</b>：核心 <see cref="ISceneManager.UnloadScene"/> 归还资源引用，
    ///       组件再 <c>QueueFree</c> 掉自己实例化出来的节点。</item>
    /// </list>
    /// <para>
    /// 因此本组件的 <c>LoadSceneSuccess</c> 在“节点已挂进场景树”之后才触发（比资源加载完成晚至少一帧），
    /// 这样调用方拿到事件时场景内容已经可用——与上游语义对齐。
    /// 事件参数直接复用核心库的 <see cref="LoadSceneSuccessEventArgs"/> 等类型。
    /// </para>
    /// </remarks>
    public partial class SceneComponent : GameFrameworkComponent
    {
        private const int DefaultPriority = 0;
        private const string DefaultSceneRootName = "Scene Root";

        private static readonly string[] s_SceneAssetSuffixes = new string[] { ".tscn", ".scn", ".escn", ".unity" };

        private ISceneManager m_SceneManager = null;
        private ResourceComponent m_ResourceComponent = null;
        private int m_MainThreadId;
        private Node m_SceneRootNode = null;
        private Camera3D m_MainCamera = null;
        private readonly Dictionary<string, SceneInstance> m_SceneInstances = new Dictionary<string, SceneInstance>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, int> m_SceneOrder = new SortedDictionary<string, int>(StringComparer.Ordinal);
        private readonly HashSet<string> m_AbortingSceneLoads = new HashSet<string>(StringComparer.Ordinal);

        [Export]
        protected bool m_EnableLoadSceneUpdateEvent = true;

        [Export]
        protected bool m_EnableLoadSceneDependencyAssetEvent = true;

        [Export]
        protected NodePath m_SceneRoot = null;

        /// <summary>
        /// 加载场景成功事件。
        /// </summary>
        public event EventHandler<LoadSceneSuccessEventArgs> LoadSceneSuccess;

        /// <summary>
        /// 加载场景失败事件。
        /// </summary>
        public event EventHandler<LoadSceneFailureEventArgs> LoadSceneFailure;

        /// <summary>
        /// 加载场景更新事件。
        /// </summary>
        public event EventHandler<LoadSceneUpdateEventArgs> LoadSceneUpdate;

        /// <summary>
        /// 加载场景时加载依赖资源事件。
        /// </summary>
        public event EventHandler<LoadSceneDependencyAssetEventArgs> LoadSceneDependencyAsset;

        /// <summary>
        /// 卸载场景成功事件。
        /// </summary>
        public event EventHandler<UnloadSceneSuccessEventArgs> UnloadSceneSuccess;

        /// <summary>
        /// 卸载场景失败事件。
        /// </summary>
        public event EventHandler<UnloadSceneFailureEventArgs> UnloadSceneFailure;

        /// <summary>
        /// 获取已加载场景的数量（本移植新增：上游需要遍历 <see cref="GetLoadedSceneAssetNames"/> 才知道数量）。
        /// </summary>
        public int SceneCount
        {
            get
            {
                return m_SceneInstances.Count;
            }
        }

        /// <summary>
        /// 获取场景实例的根节点（所有已加载场景都挂在这个节点下）。
        /// </summary>
        public Node SceneRoot
        {
            get
            {
                return GetSceneRoot();
            }
        }

        /// <summary>
        /// 获取当前场景主摄像机（等价上游 <c>Camera.main</c>）。
        /// </summary>
        /// <remarks>Godot 没有静态主摄像机概念，这里每次读取都通过视口解析；视口没有摄像机时返回 null。</remarks>
        public Camera3D MainCamera
        {
            get
            {
                RefreshMainCamera();
                return m_MainCamera;
            }
        }

        /// <summary>
        /// 获取场景模块的已知限制说明。
        /// </summary>
        public static IReadOnlyList<string> Limitations
        {
            get
            {
                return SceneLimitations.GetAll();
            }
        }

        /// <summary>
        /// 游戏框架组件初始化（等价上游 <c>Awake()</c>）。
        /// </summary>
        protected override void OnGameFrameworkComponentInit()
        {
            m_SceneManager = GameFrameworkEntry.GetModule<ISceneManager>();
            if (m_SceneManager == null)
            {
                Log.Fatal("Scene manager is invalid.");
                return;
            }

            m_SceneManager.LoadSceneSuccess += OnLoadSceneSuccess;
            m_SceneManager.LoadSceneFailure += OnLoadSceneFailure;

            if (m_EnableLoadSceneUpdateEvent)
            {
                m_SceneManager.LoadSceneUpdate += OnLoadSceneUpdate;
            }

            if (m_EnableLoadSceneDependencyAssetEvent)
            {
                m_SceneManager.LoadSceneDependencyAsset += OnLoadSceneDependencyAsset;
            }

            m_SceneManager.UnloadSceneSuccess += OnUnloadSceneSuccess;
            m_SceneManager.UnloadSceneFailure += OnUnloadSceneFailure;
        }

        /// <inheritdoc/>
        public override void _Ready()
        {
            // Godot 的 OS 主线程 ID 与 .NET ManagedThreadId 属于不同编号空间，不能直接比较。
            m_MainThreadId = System.Environment.CurrentManagedThreadId;
            base._Ready();

            // 以下等价上游 Start()。
            if (m_SceneManager == null)
            {
                return;
            }

            // 与 EntityComponent 一致：资源管理器由 ResourceComponent 持有，优先取它。
            IResourceManager resourceManager = null;
            ResourceComponent resourceComponent = GetResourceComponent();
            if (resourceComponent != null)
            {
                resourceManager = resourceComponent.ResourceManager;
            }

            if (resourceManager == null)
            {
                resourceManager = GameFrameworkEntry.GetModule<IResourceManager>();
                Log.Warning("Resource component is invalid, fallback to the core resource manager module; scenes may fail to load.");
            }

            m_SceneManager.SetResourceManager(resourceManager);

            m_SceneRootNode = ResolveSceneRoot();
        }

        /// <inheritdoc/>
        public override void _ExitTree()
        {
            if (m_SceneManager != null)
            {
                m_SceneManager.LoadSceneSuccess -= OnLoadSceneSuccess;
                m_SceneManager.LoadSceneFailure -= OnLoadSceneFailure;
                m_SceneManager.LoadSceneUpdate -= OnLoadSceneUpdate;
                m_SceneManager.LoadSceneDependencyAsset -= OnLoadSceneDependencyAsset;
                m_SceneManager.UnloadSceneSuccess -= OnUnloadSceneSuccess;
                m_SceneManager.UnloadSceneFailure -= OnUnloadSceneFailure;
            }

            base._ExitTree();
        }

        /// <summary>
        /// 设置场景实例的根节点。
        /// </summary>
        /// <param name="sceneRoot">场景实例的根节点。</param>
        public void SetSceneRoot(Node sceneRoot)
        {
            m_SceneRootNode = sceneRoot;
        }

        /// <summary>
        /// 获取场景名称（去掉目录与场景资源后缀）。
        /// </summary>
        /// <param name="sceneAssetName">场景资源名称。</param>
        /// <returns>场景名称。</returns>
        public static string GetSceneName(string sceneAssetName)
        {
            if (string.IsNullOrEmpty(sceneAssetName))
            {
                Log.Error("Scene asset name is invalid.");
                return null;
            }

            int sceneNamePosition = sceneAssetName.LastIndexOf('/');
            string sceneName = sceneNamePosition < 0 ? sceneAssetName : sceneAssetName.Substring(sceneNamePosition + 1);
            for (int i = 0; i < s_SceneAssetSuffixes.Length; i++)
            {
                string suffix = s_SceneAssetSuffixes[i];
                if (sceneName.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                {
                    sceneName = sceneName.Substring(0, sceneName.Length - suffix.Length);
                    break;
                }
            }

            if (string.IsNullOrEmpty(sceneName))
            {
                Log.Error("Scene asset name '{0}' is invalid.", sceneAssetName);
                return null;
            }

            return sceneName;
        }

        /// <summary>
        /// 获取场景是否已加载。
        /// </summary>
        /// <param name="sceneAssetName">场景资源名称。</param>
        /// <returns>场景是否已加载。</returns>
        public bool SceneIsLoaded(string sceneAssetName)
        {
            return m_SceneManager != null && m_SceneManager.SceneIsLoaded(sceneAssetName);
        }

        /// <summary>
        /// 获取已加载场景的资源名称。
        /// </summary>
        /// <returns>已加载场景的资源名称。</returns>
        public string[] GetLoadedSceneAssetNames()
        {
            return m_SceneManager == null ? new string[0] : m_SceneManager.GetLoadedSceneAssetNames();
        }

        /// <summary>
        /// 获取已加载场景的资源名称。
        /// </summary>
        /// <param name="results">已加载场景的资源名称。</param>
        public void GetLoadedSceneAssetNames(List<string> results)
        {
            if (results == null)
            {
                Log.Error("Results is invalid.");
                return;
            }

            results.Clear();
            if (m_SceneManager != null)
            {
                m_SceneManager.GetLoadedSceneAssetNames(results);
            }
        }

        /// <summary>
        /// 获取场景是否正在加载。
        /// </summary>
        /// <param name="sceneAssetName">场景资源名称。</param>
        /// <returns>场景是否正在加载。</returns>
        public bool SceneIsLoading(string sceneAssetName)
        {
            return m_SceneManager != null && m_SceneManager.SceneIsLoading(sceneAssetName);
        }

        /// <summary>
        /// 获取正在加载场景的资源名称。
        /// </summary>
        /// <returns>正在加载场景的资源名称。</returns>
        public string[] GetLoadingSceneAssetNames()
        {
            return m_SceneManager == null ? new string[0] : m_SceneManager.GetLoadingSceneAssetNames();
        }

        /// <summary>
        /// 获取正在加载场景的资源名称。
        /// </summary>
        /// <param name="results">正在加载场景的资源名称。</param>
        public void GetLoadingSceneAssetNames(List<string> results)
        {
            if (results == null)
            {
                Log.Error("Results is invalid.");
                return;
            }

            results.Clear();
            if (m_SceneManager != null)
            {
                m_SceneManager.GetLoadingSceneAssetNames(results);
            }
        }

        /// <summary>
        /// 获取场景是否正在卸载。
        /// </summary>
        /// <param name="sceneAssetName">场景资源名称。</param>
        /// <returns>场景是否正在卸载。</returns>
        public bool SceneIsUnloading(string sceneAssetName)
        {
            return m_SceneManager != null && m_SceneManager.SceneIsUnloading(sceneAssetName);
        }

        /// <summary>
        /// 获取正在卸载场景的资源名称。
        /// </summary>
        /// <returns>正在卸载场景的资源名称。</returns>
        public string[] GetUnloadingSceneAssetNames()
        {
            return m_SceneManager == null ? new string[0] : m_SceneManager.GetUnloadingSceneAssetNames();
        }

        /// <summary>
        /// 获取正在卸载场景的资源名称。
        /// </summary>
        /// <param name="results">正在卸载场景的资源名称。</param>
        public void GetUnloadingSceneAssetNames(List<string> results)
        {
            if (results == null)
            {
                Log.Error("Results is invalid.");
                return;
            }

            results.Clear();
            if (m_SceneManager != null)
            {
                m_SceneManager.GetUnloadingSceneAssetNames(results);
            }
        }

        /// <summary>
        /// 检查场景资源是否存在。
        /// </summary>
        /// <param name="sceneAssetName">要检查场景资源的名称。</param>
        /// <returns>场景资源是否存在。</returns>
        public bool HasScene(string sceneAssetName)
        {
            if (string.IsNullOrEmpty(sceneAssetName))
            {
                Log.Error("Scene asset name is invalid.");
                return false;
            }

            // 上游这里还校验 'Assets/' 前缀与 '.unity' 后缀；Godot 的资源名由资源清单定义，
            // 不做前缀校验（见 SceneLimitations.SceneNameConvention）。
            return m_SceneManager != null && m_SceneManager.HasScene(sceneAssetName);
        }

        /// <summary>
        /// 加载场景。
        /// </summary>
        /// <param name="sceneAssetName">场景资源名称。</param>
        public void LoadScene(string sceneAssetName)
        {
            LoadScene(sceneAssetName, DefaultPriority, null);
        }

        /// <summary>
        /// 加载场景。
        /// </summary>
        /// <param name="sceneAssetName">场景资源名称。</param>
        /// <param name="priority">加载场景资源的优先级。</param>
        public void LoadScene(string sceneAssetName, int priority)
        {
            LoadScene(sceneAssetName, priority, null);
        }

        /// <summary>
        /// 加载场景。
        /// </summary>
        /// <param name="sceneAssetName">场景资源名称。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void LoadScene(string sceneAssetName, object userData)
        {
            LoadScene(sceneAssetName, DefaultPriority, userData);
        }

        /// <summary>
        /// 加载场景。
        /// </summary>
        /// <param name="sceneAssetName">场景资源名称。</param>
        /// <param name="priority">加载场景资源的优先级。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void LoadScene(string sceneAssetName, int priority, object userData)
        {
            if (string.IsNullOrEmpty(sceneAssetName))
            {
                Log.Error("Scene asset name is invalid.");
                return;
            }

            if (m_SceneManager == null)
            {
                Log.Error("Scene manager is invalid.");
                return;
            }

            m_SceneManager.LoadScene(sceneAssetName, priority, userData);
        }

        /// <summary>
        /// 卸载场景。
        /// </summary>
        /// <param name="sceneAssetName">场景资源名称。</param>
        public void UnloadScene(string sceneAssetName)
        {
            UnloadScene(sceneAssetName, null);
        }

        /// <summary>
        /// 卸载场景。
        /// </summary>
        /// <param name="sceneAssetName">场景资源名称。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void UnloadScene(string sceneAssetName, object userData)
        {
            if (string.IsNullOrEmpty(sceneAssetName))
            {
                Log.Error("Scene asset name is invalid.");
                return;
            }

            if (m_SceneManager == null)
            {
                Log.Error("Scene manager is invalid.");
                return;
            }

            m_SceneManager.UnloadScene(sceneAssetName, userData);
        }

        /// <summary>
        /// 设置场景顺序。
        /// </summary>
        /// <param name="sceneAssetName">场景资源名称。</param>
        /// <param name="sceneOrder">要设置的场景顺序。</param>
        /// <remarks>Godot 没有“活动场景”，这里的顺序只影响 <see cref="SceneRoot"/> 下场景节点的子节点顺序。</remarks>
        public void SetSceneOrder(string sceneAssetName, int sceneOrder)
        {
            if (string.IsNullOrEmpty(sceneAssetName))
            {
                Log.Error("Scene asset name is invalid.");
                return;
            }

            if (m_SceneManager == null)
            {
                Log.Error("Scene manager is invalid.");
                return;
            }

            if (m_SceneManager.SceneIsLoading(sceneAssetName))
            {
                m_SceneOrder[sceneAssetName] = sceneOrder;
                return;
            }

            if (m_SceneManager.SceneIsLoaded(sceneAssetName))
            {
                m_SceneOrder[sceneAssetName] = sceneOrder;
                ApplySceneOrder();
                return;
            }

            Log.Error("Scene '{0}' is not loaded or loading.", sceneAssetName);
        }

        /// <summary>
        /// 刷新当前场景主摄像机。
        /// </summary>
        public void RefreshMainCamera()
        {
            Viewport viewport = GetViewport();
            m_MainCamera = viewport == null ? null : viewport.GetCamera3D();
        }

        /// <summary>
        /// 取得场景实例的根节点；未配置时创建一个。
        /// </summary>
        /// <returns>场景实例的根节点。</returns>
        private Node GetSceneRoot()
        {
            if (m_SceneRootNode != null)
            {
                return m_SceneRootNode;
            }

            m_SceneRootNode = ResolveSceneRoot();
            return m_SceneRootNode;
        }

        /// <summary>
        /// 解析场景实例的根节点。
        /// </summary>
        /// <returns>场景实例的根节点。</returns>
        private Node ResolveSceneRoot()
        {
            if (m_SceneRoot != null && !m_SceneRoot.IsEmpty)
            {
                Node sceneRoot = GetNodeOrNull<Node>(m_SceneRoot);
                if (sceneRoot != null)
                {
                    return sceneRoot;
                }

                Log.Warning("Scene root '{0}' is invalid, fallback to a generated one.", m_SceneRoot);
            }

            Node generated = new Node();
            generated.Name = DefaultSceneRootName;
            AddChild(generated);
            return generated;
        }

        /// <summary>
        /// 取得资源组件（延迟解析：组件注册顺序由场景节点顺序决定）。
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

        /// <summary>
        /// 判断当前是否在 Godot 主线程。
        /// </summary>
        /// <returns>是否在主线程。</returns>
        private bool IsMainThread()
        {
            return m_MainThreadId != 0 && m_MainThreadId == System.Environment.CurrentManagedThreadId;
        }

        /// <summary>
        /// 按 <see cref="m_SceneOrder"/> 重排场景节点的顺序。
        /// </summary>
        private void ApplySceneOrder()
        {
            Node sceneRoot = m_SceneRootNode;
            if (sceneRoot == null || m_SceneInstances.Count <= 0)
            {
                return;
            }

            List<string> orderedSceneNames = new List<string>(m_SceneOrder.Count);
            foreach (KeyValuePair<string, int> sceneOrder in m_SceneOrder)
            {
                orderedSceneNames.Add(sceneOrder.Key);
            }

            orderedSceneNames.Sort((left, right) =>
            {
                int leftOrder;
                int rightOrder;
                m_SceneOrder.TryGetValue(left, out leftOrder);
                m_SceneOrder.TryGetValue(right, out rightOrder);
                return leftOrder.CompareTo(rightOrder);
            });

            int index = 0;
            for (int i = 0; i < orderedSceneNames.Count; i++)
            {
                SceneInstance sceneInstance;
                if (!m_SceneInstances.TryGetValue(orderedSceneNames[i], out sceneInstance) || sceneInstance.Node == null)
                {
                    continue;
                }

                if (sceneInstance.Node.GetParent() != sceneRoot)
                {
                    continue;
                }

                sceneRoot.MoveChild(sceneInstance.Node, index);
                index++;
            }
        }

        /// <summary>
        /// 释放一个已加载场景的节点与资源引用。
        /// </summary>
        /// <param name="sceneAssetName">场景资源名称。</param>
        private void ReleaseSceneInstance(string sceneAssetName)
        {
            SceneInstance sceneInstance;
            if (!m_SceneInstances.TryGetValue(sceneAssetName, out sceneInstance))
            {
                return;
            }

            m_SceneInstances.Remove(sceneAssetName);

            ResourceComponent resourceComponent = GetResourceComponent();
            if (resourceComponent != null && sceneInstance.PackedScene != null)
            {
                // 归还组件这一侧持有的引用（核心 SceneManager 那一侧的引用由 UnloadScene 归还）。
                resourceComponent.UnloadAsset(sceneInstance.PackedScene);
            }

            Node node = sceneInstance.Node;
            if (node == null)
            {
                return;
            }

            if (node.IsInsideTree())
            {
                node.QueueFree();
            }
            else
            {
                // 不在树上的节点 QueueFree 不会被 SceneTree 处理，直接释放以免泄漏。
                node.Free();
            }
        }

        private void OnLoadSceneSuccess(object sender, LoadSceneSuccessEventArgs e)
        {
            // 第一段完成：资源管理器已按“场景”加载好资源。EventArgs 由核心库引用池管理，
            // 分发返回后即回收，所以先复制标量值再进入第二段。
            string sceneAssetName = e.SceneAssetName;
            SceneLoadContext context = new SceneLoadContext(sceneAssetName, e.Duration, e.UserData);

            ResourceComponent resourceComponent = GetResourceComponent();
            if (resourceComponent == null)
            {
                Log.Error("Resource component is invalid, can not instantiate scene '{0}'.", sceneAssetName);
                AbortSceneLoad(sceneAssetName, null, "Resource component is invalid.");
                RaiseLoadSceneFailure(sceneAssetName, "Resource component is invalid.", context.UserData);
                return;
            }

            // 资源已在缓存里，这次 LoadAsset 命中缓存后会在下一帧回调（资源管理器保证“一定异步”）。
            resourceComponent.LoadAsset(sceneAssetName, typeof(PackedScene), new LoadAssetCallbacks(OnLoadSceneAssetSuccess, OnLoadSceneAssetFailure), context);
        }

        private void OnLoadSceneAssetSuccess(string sceneAssetName, object sceneAsset, float duration, object userData)
        {
            if (!IsMainThread())
            {
                // Godot 的 Node/Resource 只能在主线程创建与访问。资源层的回调本身已在主线程派发
                // （GodotResourceHelper 用 MainThreadDispatcher 回到主线程），这里再兜一层：
                // 万一调用方换成了线程池派发的资源管理器，把“实例化 + 挂节点”整体交回主线程。
                // 参数都是标量或资源引用（不含被引用池回收的 EventArgs），可以安全跨越这一次排队。
                MainThreadDispatcher.Enqueue(() => OnLoadSceneAssetSuccess(sceneAssetName, sceneAsset, duration, userData));
                return;
            }

            SceneLoadContext context = userData as SceneLoadContext;
            if (context == null)
            {
                Log.Error("Scene load context is invalid, scene asset name '{0}'.", sceneAssetName);
                return;
            }

            PackedScene packedScene = sceneAsset as PackedScene;
            if (packedScene == null)
            {
                string errorMessage = Utility.Text.Format("Scene asset '{0}' is not a PackedScene (actual type '{1}').", sceneAssetName, sceneAsset == null ? "null" : sceneAsset.GetType().Name);
                Log.Error(errorMessage);
                AbortSceneLoad(sceneAssetName, sceneAsset, errorMessage);
                RaiseLoadSceneFailure(sceneAssetName, errorMessage, context.UserData);
                return;
            }

            Node sceneNode = null;
            try
            {
                sceneNode = packedScene.Instantiate();
            }
            catch (Exception exception)
            {
                string errorMessage = Utility.Text.Format("Instantiate scene '{0}' with exception '{1}'.", sceneAssetName, exception);
                Log.Error(errorMessage);
                AbortSceneLoad(sceneAssetName, sceneAsset, errorMessage);
                RaiseLoadSceneFailure(sceneAssetName, errorMessage, context.UserData);
                return;
            }

            if (sceneNode == null)
            {
                string errorMessage = Utility.Text.Format("Can not instantiate scene '{0}'.", sceneAssetName);
                Log.Error(errorMessage);
                AbortSceneLoad(sceneAssetName, sceneAsset, errorMessage);
                RaiseLoadSceneFailure(sceneAssetName, errorMessage, context.UserData);
                return;
            }

            if (m_SceneInstances.ContainsKey(sceneAssetName))
            {
                // 理论上核心场景管理器不允许重复加载同一场景；这里做一次防御，
                // 避免历史记录残留导致旧节点泄漏（旧实例与它的那份资源引用一起释放）。
                Log.Warning("Scene '{0}' is already instantiated, release the previous instance.", sceneAssetName);
                ReleaseSceneInstance(sceneAssetName);
            }

            Node sceneRoot = GetSceneRoot();
            sceneRoot.AddChild(sceneNode);
            m_SceneInstances[sceneAssetName] = new SceneInstance(sceneAssetName, packedScene, sceneNode);

            if (!m_SceneOrder.ContainsKey(sceneAssetName))
            {
                m_SceneOrder.Add(sceneAssetName, 0);
            }

            ApplySceneOrder();
            RefreshMainCamera();

            RaiseLoadSceneSuccess(sceneAssetName, context.Duration + duration, context.UserData);
        }

        private void OnLoadSceneAssetFailure(string sceneAssetName, LoadResourceStatus status, string errorMessage, object userData)
        {
            SceneLoadContext context = userData as SceneLoadContext;
            string appendErrorMessage = Utility.Text.Format("Load scene asset failure, scene asset name '{0}', status '{1}', error message '{2}'.", sceneAssetName, status, errorMessage);
            Log.Error(appendErrorMessage);
            AbortSceneLoad(sceneAssetName, null, appendErrorMessage);
            RaiseLoadSceneFailure(sceneAssetName, appendErrorMessage, context == null ? null : context.UserData);
        }

        private void OnLoadSceneFailure(object sender, LoadSceneFailureEventArgs e)
        {
            Log.Warning("Load scene failure, scene asset name '{0}', error message '{1}'.", e.SceneAssetName, e.ErrorMessage);
            RaiseLoadSceneFailure(e.SceneAssetName, e.ErrorMessage, e.UserData);
        }

        private void OnLoadSceneUpdate(object sender, LoadSceneUpdateEventArgs e)
        {
            RaiseLoadSceneUpdate(e.SceneAssetName, e.Progress, e.UserData);
        }

        private void OnLoadSceneDependencyAsset(object sender, LoadSceneDependencyAssetEventArgs e)
        {
            RaiseLoadSceneDependencyAsset(e.SceneAssetName, e.DependencyAssetName, e.LoadedCount, e.TotalCount, e.UserData);
        }

        private void OnUnloadSceneSuccess(object sender, UnloadSceneSuccessEventArgs e)
        {
            // e 由核心库的引用池管理，分发返回后即回收；跨线程排队前先把需要的标量复制出来。
            string sceneAssetName = e.SceneAssetName;
            object userData = e.UserData;

            if (!IsMainThread())
            {
                // 卸载同样要动节点（QueueFree）与资源引用，必须回主线程执行。
                MainThreadDispatcher.Enqueue(() => ProcessUnloadSceneSuccess(sceneAssetName, userData));
                return;
            }

            ProcessUnloadSceneSuccess(sceneAssetName, userData);
        }

        private void ProcessUnloadSceneSuccess(string sceneAssetName, object userData)
        {
            if (m_AbortingSceneLoads.Remove(sceneAssetName))
            {
                // 这是“取 PackedScene 失败”后的内部回滚，不对外发事件。
                return;
            }

            ReleaseSceneInstance(sceneAssetName);
            m_SceneOrder.Remove(sceneAssetName);
            ApplySceneOrder();
            RefreshMainCamera();

            RaiseUnloadSceneSuccess(sceneAssetName, userData);
        }

        private void OnUnloadSceneFailure(object sender, UnloadSceneFailureEventArgs e)
        {
            Log.Warning("Unload scene failure, scene asset name '{0}'.", e.SceneAssetName);
            RaiseUnloadSceneFailure(e.SceneAssetName, e.UserData);
        }

        /// <summary>
        /// 回滚一个“资源侧已加载、但实例化失败”的场景，保持 <see cref="SceneIsLoaded"/> 与实际一致。
        /// </summary>
        /// <param name="sceneAssetName">场景资源名称。</param>
        /// <param name="sceneAsset">第二段取得的场景资源（可为 null），其引用会被归还。</param>
        /// <param name="errorMessage">失败原因。</param>
        private void AbortSceneLoad(string sceneAssetName, object sceneAsset, string errorMessage)
        {
            Log.Warning("Abort loading scene '{0}', rollback the loaded scene asset. Reason: {1}", sceneAssetName, errorMessage);

            // 归还第二段 LoadAsset 拿到的引用；第一段的引用由下面的回滚 UnloadScene 归还。
            ResourceComponent resourceComponent = GetResourceComponent();
            if (resourceComponent != null && sceneAsset != null)
            {
                resourceComponent.UnloadAsset(sceneAsset);
            }

            if (m_SceneManager == null || !m_SceneManager.SceneIsLoaded(sceneAssetName))
            {
                return;
            }

            m_AbortingSceneLoads.Add(sceneAssetName);
            try
            {
                m_SceneManager.UnloadScene(sceneAssetName);
            }
            catch (GameFrameworkException exception)
            {
                m_AbortingSceneLoads.Remove(sceneAssetName);
                Log.Error("Rollback scene '{0}' failure, error message '{1}'.", sceneAssetName, exception.Message);
            }
        }

        private void RaiseLoadSceneSuccess(string sceneAssetName, float duration, object userData)
        {
            LoadSceneSuccessEventArgs eventArgs = LoadSceneSuccessEventArgs.Create(sceneAssetName, duration, userData);
            try
            {
                EventHandler<LoadSceneSuccessEventArgs> handler = LoadSceneSuccess;
                if (handler != null)
                {
                    handler(this, eventArgs);
                }
            }
            finally
            {
                ReferencePool.Release(eventArgs);
            }
        }

        private void RaiseLoadSceneFailure(string sceneAssetName, string errorMessage, object userData)
        {
            LoadSceneFailureEventArgs eventArgs = LoadSceneFailureEventArgs.Create(sceneAssetName, errorMessage, userData);
            try
            {
                EventHandler<LoadSceneFailureEventArgs> handler = LoadSceneFailure;
                if (handler != null)
                {
                    handler(this, eventArgs);
                }
            }
            finally
            {
                ReferencePool.Release(eventArgs);
            }
        }

        private void RaiseLoadSceneUpdate(string sceneAssetName, float progress, object userData)
        {
            LoadSceneUpdateEventArgs eventArgs = LoadSceneUpdateEventArgs.Create(sceneAssetName, progress, userData);
            try
            {
                EventHandler<LoadSceneUpdateEventArgs> handler = LoadSceneUpdate;
                if (handler != null)
                {
                    handler(this, eventArgs);
                }
            }
            finally
            {
                ReferencePool.Release(eventArgs);
            }
        }

        private void RaiseLoadSceneDependencyAsset(string sceneAssetName, string dependencyAssetName, int loadedCount, int totalCount, object userData)
        {
            LoadSceneDependencyAssetEventArgs eventArgs = LoadSceneDependencyAssetEventArgs.Create(sceneAssetName, dependencyAssetName, loadedCount, totalCount, userData);
            try
            {
                EventHandler<LoadSceneDependencyAssetEventArgs> handler = LoadSceneDependencyAsset;
                if (handler != null)
                {
                    handler(this, eventArgs);
                }
            }
            finally
            {
                ReferencePool.Release(eventArgs);
            }
        }

        private void RaiseUnloadSceneSuccess(string sceneAssetName, object userData)
        {
            UnloadSceneSuccessEventArgs eventArgs = UnloadSceneSuccessEventArgs.Create(sceneAssetName, userData);
            try
            {
                EventHandler<UnloadSceneSuccessEventArgs> handler = UnloadSceneSuccess;
                if (handler != null)
                {
                    handler(this, eventArgs);
                }
            }
            finally
            {
                ReferencePool.Release(eventArgs);
            }
        }

        private void RaiseUnloadSceneFailure(string sceneAssetName, object userData)
        {
            UnloadSceneFailureEventArgs eventArgs = UnloadSceneFailureEventArgs.Create(sceneAssetName, userData);
            try
            {
                EventHandler<UnloadSceneFailureEventArgs> handler = UnloadSceneFailure;
                if (handler != null)
                {
                    handler(this, eventArgs);
                }
            }
            finally
            {
                ReferencePool.Release(eventArgs);
            }
        }
    }
}
