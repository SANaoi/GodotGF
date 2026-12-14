//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.Download;
using GameFramework.FileSystem;
using GameFramework.ObjectPool;
using GameFramework.Resource;
using Godot;
using GodotGameFramework.Manifest;
using System;
using System.Collections.Generic;
using System.Text;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 资源管理器（Godot 实现）。
    /// </summary>
    /// <remarks>
    /// 这是 <see cref="IResourceManager"/> 的 Godot 版本，设计说明见 <c>docs/resource-design.md</c>。
    /// <para>与上游 <c>ResourceManager</c> 的对应关系：</para>
    /// <list type="table">
    /// <listheader><term>上游</term><description>本移植</description></listheader>
    /// <item><term>版本资源列表 + AssetBundle</term><description>JSON 资源清单 + Godot <c>ResourceLoader</c>（路径 → 资源）</description></item>
    /// <item><term>资源对象池 / 资源池</term><description>两级缓存：<c>AssetEntry</c>（按资源名）与 <c>ResourceInfo</c>（按路径），LRU + 过期 + 容量</description></item>
    /// <item><term>加载资源代理（LoadResourceAgent）</term><description><see cref="ResourceAgent"/> 包装 <see cref="ILoadResourceAgentHelper"/>，数量由 <see cref="LoadTotalAgentCount"/> 限制并发</description></item>
    /// <item><term>资源更新/校验/应用</term><description>以 <c>.pck</c> 为单位（见 <see cref="GodotResourceManager"/> 的 Update 部分与 <see cref="ResourceLimitations"/>）</description></item>
    /// </list>
    /// <para>线程模型：所有加载请求、轮询、回调都在主线程（由 <see cref="ResourceComponent"/> 的 <c>_Process</c> 驱动）；
    /// 跨线程的完成事件（清单解析、文件读取、pck 下载）统一经 <see cref="MainThreadDispatcher"/> 回到主线程。</para>
    /// <para>已知限制见 <see cref="Limitations"/>（也可在运行时打印）。</para>
    /// </remarks>
    public sealed partial class GodotResourceManager : IResourceManager
    {
        /// <summary>默认资源加载优先级。</summary>
        private const int DefaultPriority = 0;

        /// <summary>默认清单文件名。</summary>
        private const string DefaultManifestFileName = "resource_manifest.json";

        /// <summary>默认加载资源代理数量。</summary>
        private const int DefaultLoadTotalAgentCount = 3;

        /// <summary>默认下载缓存目录（相对读写区）。</summary>
        private const string ResourcePackDirectoryName = "ResourcePacks";

        private readonly PackageVersionListSerializer m_PackageVersionListSerializer = new PackageVersionListSerializer();
        private readonly UpdatableVersionListSerializer m_UpdatableVersionListSerializer = new UpdatableVersionListSerializer();
        private readonly ReadOnlyVersionListSerializer m_ReadOnlyVersionListSerializer = new ReadOnlyVersionListSerializer();
        private readonly ReadWriteVersionListSerializer m_ReadWriteVersionListSerializer = new ReadWriteVersionListSerializer();
        private readonly ResourcePackVersionListSerializer m_ResourcePackVersionListSerializer = new ResourcePackVersionListSerializer();

        // 配置。
        private string m_ReadOnlyPath;
        private string m_ReadWritePath;
        private ResourceMode m_ResourceMode = ResourceMode.Package;
        private string m_CurrentVariant = string.Empty;
        private string m_ManifestFileName = DefaultManifestFileName;
        private string m_UpdatePrefixUri;
        private int m_GenerateReadWriteVersionListLength = 1024 * 1024;
        private int m_UpdateRetryCount = 3;
        private float m_AssetAutoReleaseInterval = 60f;
        private int m_AssetCapacity = 64;
        private float m_AssetExpireTime = 60f;
        private int m_AssetPriority = 0;
        private float m_ResourceAutoReleaseInterval = 60f;
        private int m_ResourceCapacity = 16;
        private float m_ResourceExpireTime = 60f;
        private int m_ResourcePriority = 0;

        // 外部管理器（接口兼容用，见 ResourceLimitations.ManagersStoredOnly）。
        private IObjectPoolManager m_ObjectPoolManager;
        private IFileSystemManager m_FileSystemManager;
        private IDownloadManager m_DownloadManager;
        private DecryptResourceCallback m_DecryptResourceCallback;
        private IResourceHelper m_ResourceHelper;

        // 清单与初始化状态。
        private ResourceManifest m_Manifest;
        private bool m_Initialized;
        private bool m_Initializing;
        private InitResourcesCompleteCallback m_InitResourcesCompleteCallback;

        // 两级缓存。
        private readonly Dictionary<string, AssetEntry> m_AssetEntries = new Dictionary<string, AssetEntry>(StringComparer.Ordinal);
        private readonly Dictionary<string, ManifestAsset> m_DevFallbackAssets = new Dictionary<string, ManifestAsset>(StringComparer.Ordinal);
        private bool m_DevFallbackToResPath = true;

        /// <summary>
        /// 获取或设置开发模式下（<see cref="OS.IsDebugBuild"/>）清单查不到资源时，是否按约定路径自动回退直读 <c>res://</c>。
        /// Release 构建下始终严格校验清单，不受此开关影响。
        /// </summary>
        public bool DevFallbackToResPath
        {
            get => m_DevFallbackToResPath;
            set => m_DevFallbackToResPath = value;
        }
        private readonly Dictionary<string, ResourceInfo> m_ResourceInfos = new Dictionary<string, ResourceInfo>(StringComparer.Ordinal);

        // 加载调度。
        private readonly Dictionary<string, LoadRequest> m_LoadRequests = new Dictionary<string, LoadRequest>(StringComparer.Ordinal);
        private readonly List<LoadRequest> m_WaitingRequests = new List<LoadRequest>();
        private readonly HashSet<string> m_CreatingRequests = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<Action> m_DeferredCompletions = new List<Action>();
        private readonly List<ResourceAgent> m_Agents = new List<ResourceAgent>();
        private int m_Serial;

        // 资源组。
        private readonly Dictionary<string, ResourceGroup> m_ResourceGroups = new Dictionary<string, ResourceGroup>(StringComparer.Ordinal);
        private ResourceGroup m_DefaultResourceGroup;

        // 自动释放计时。
        private float m_AssetAutoReleaseTimer;
        private float m_ResourceAutoReleaseTimer;
        private float m_ElapseSeconds;
        private float m_RealElapseSeconds;

        /// <summary>
        /// 初始化资源管理器的新实例。
        /// </summary>
        public GodotResourceManager()
        {
            m_ReadOnlyPath = PathUtil.ReadOnlyPath;
            m_ReadWritePath = PathUtil.ReadWritePath;
            m_ResourceHelper = new GodotResourceHelper();
            m_DefaultResourceGroup = new ResourceGroup(this, string.Empty, null);
            m_ResourceGroups.Add(string.Empty, m_DefaultResourceGroup);

            for (int i = 0; i < DefaultLoadTotalAgentCount; i++)
            {
                AddLoadResourceAgentHelper(new GodotLoadResourceAgentHelper());
            }
        }

        #region 只读属性

        /// <summary>
        /// 获取资源只读区路径。
        /// </summary>
        public string ReadOnlyPath
        {
            get
            {
                return m_ReadOnlyPath;
            }
        }

        /// <summary>
        /// 获取资源读写区路径。
        /// </summary>
        public string ReadWritePath
        {
            get
            {
                return m_ReadWritePath;
            }
        }

        /// <summary>
        /// 获取资源模式。
        /// </summary>
        public ResourceMode ResourceMode
        {
            get
            {
                return m_ResourceMode;
            }
        }

        /// <summary>
        /// 获取当前变体。
        /// </summary>
        public string CurrentVariant
        {
            get
            {
                if (!string.IsNullOrEmpty(m_CurrentVariant))
                {
                    return m_CurrentVariant;
                }

                return m_Manifest == null ? string.Empty : (m_Manifest.CurrentVariant ?? string.Empty);
            }
        }

        /// <summary>
        /// 获取单机模式版本资源列表序列化器。
        /// </summary>
        public PackageVersionListSerializer PackageVersionListSerializer
        {
            get
            {
                return m_PackageVersionListSerializer;
            }
        }

        /// <summary>
        /// 获取可更新模式版本资源列表序列化器。
        /// </summary>
        public UpdatableVersionListSerializer UpdatableVersionListSerializer
        {
            get
            {
                return m_UpdatableVersionListSerializer;
            }
        }

        /// <summary>
        /// 获取本地只读区版本资源列表序列化器。
        /// </summary>
        public ReadOnlyVersionListSerializer ReadOnlyVersionListSerializer
        {
            get
            {
                return m_ReadOnlyVersionListSerializer;
            }
        }

        /// <summary>
        /// 获取本地读写区版本资源列表序列化器。
        /// </summary>
        public ReadWriteVersionListSerializer ReadWriteVersionListSerializer
        {
            get
            {
                return m_ReadWriteVersionListSerializer;
            }
        }

        /// <summary>
        /// 获取资源包版本资源列表序列化器。
        /// </summary>
        public ResourcePackVersionListSerializer ResourcePackVersionListSerializer
        {
            get
            {
                return m_ResourcePackVersionListSerializer;
            }
        }

        /// <summary>
        /// 获取当前资源适用的游戏版本号。
        /// </summary>
        public string ApplicableGameVersion
        {
            get
            {
                return m_Manifest == null ? string.Empty : (m_Manifest.ApplicableGameVersion ?? string.Empty);
            }
        }

        /// <summary>
        /// 获取当前内部资源版本号。
        /// </summary>
        public int InternalResourceVersion
        {
            get
            {
                return m_Manifest == null ? 0 : m_Manifest.InternalResourceVersion;
            }
        }

        /// <summary>
        /// 获取资源数量。
        /// </summary>
        public int AssetCount
        {
            get
            {
                return m_Manifest == null ? 0 : m_Manifest.AssetCount;
            }
        }

        /// <summary>
        /// 获取资源数量。
        /// </summary>
        /// <remarks>
        /// Godot 的一个文件就是一个资源，没有“一个 bundle 里多个资源”的概念，
        /// 因此这里的资源数量与 <see cref="AssetCount"/> 相同。
        /// </remarks>
        public int ResourceCount
        {
            get
            {
                return AssetCount;
            }
        }

        /// <summary>
        /// 获取资源组数量。
        /// </summary>
        public int ResourceGroupCount
        {
            get
            {
                return m_ResourceGroups.Count;
            }
        }

        /// <summary>
        /// 获取或设置资源更新下载地址。
        /// </summary>
        public string UpdatePrefixUri
        {
            get
            {
                return m_UpdatePrefixUri;
            }
            set
            {
                m_UpdatePrefixUri = value;
            }
        }

        /// <summary>
        /// 获取或设置每更新多少字节的资源，重新生成一次版本资源列表。
        /// </summary>
        /// <remarks>本移植不重建二进制版本资源列表，该值只做保存（见 <see cref="ResourceLimitations.GenerateVersionListUnused"/>）。</remarks>
        public int GenerateReadWriteVersionListLength
        {
            get
            {
                return m_GenerateReadWriteVersionListLength;
            }
            set
            {
                m_GenerateReadWriteVersionListLength = value;
            }
        }

        /// <summary>
        /// 获取正在应用的资源包路径。
        /// </summary>
        public string ApplyingResourcePackPath
        {
            get
            {
                return m_ApplyingResourcePackPath;
            }
        }

        /// <summary>
        /// 获取等待应用资源数量。
        /// </summary>
        public int ApplyWaitingCount
        {
            get
            {
                return m_ApplyWaiting.Count + (m_Applying ? 1 : 0);
            }
        }

        /// <summary>
        /// 获取或设置资源更新重试次数。
        /// </summary>
        public int UpdateRetryCount
        {
            get
            {
                return m_UpdateRetryCount;
            }
            set
            {
                m_UpdateRetryCount = Math.Max(0, value);
            }
        }

        /// <summary>
        /// 获取正在更新的资源组。
        /// </summary>
        public IResourceGroup UpdatingResourceGroup
        {
            get
            {
                return m_UpdatingResourceGroup;
            }
        }

        /// <summary>
        /// 获取等待更新资源数量。
        /// </summary>
        public int UpdateWaitingCount
        {
            get
            {
                return m_UpdateOperation == null ? 0 : 1;
            }
        }

        /// <summary>
        /// 获取使用时下载的等待更新资源数量。
        /// </summary>
        /// <remarks>本移植没有“使用时下载”队列，恒为 0（见 <see cref="ResourceLimitations.NoWhilePlayingUpdate"/>）。</remarks>
        public int UpdateWaitingWhilePlayingCount
        {
            get
            {
                return 0;
            }
        }

        /// <summary>
        /// 获取候选更新资源数量。
        /// </summary>
        public int UpdateCandidateCount
        {
            get
            {
                return m_UpdateOperation == null ? 0 : 1;
            }
        }

        /// <summary>
        /// 获取加载资源代理总数量。
        /// </summary>
        public int LoadTotalAgentCount
        {
            get
            {
                return m_Agents.Count;
            }
        }

        /// <summary>
        /// 获取可用加载资源代理数量。
        /// </summary>
        public int LoadFreeAgentCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < m_Agents.Count; i++)
                {
                    if (!m_Agents[i].Busy)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>
        /// 获取工作中加载资源代理数量。
        /// </summary>
        public int LoadWorkingAgentCount
        {
            get
            {
                return m_Agents.Count - LoadFreeAgentCount;
            }
        }

        /// <summary>
        /// 获取等待加载资源任务数量。
        /// </summary>
        public int LoadWaitingTaskCount
        {
            get
            {
                return m_WaitingRequests.Count;
            }
        }

        /// <summary>
        /// 获取或设置资源对象池自动释放可释放对象的间隔秒数。
        /// </summary>
        public float AssetAutoReleaseInterval
        {
            get
            {
                return m_AssetAutoReleaseInterval;
            }
            set
            {
                m_AssetAutoReleaseInterval = Math.Max(0f, value);
            }
        }

        /// <summary>
        /// 获取或设置资源对象池的容量。
        /// </summary>
        /// <remarks>容量限制的是“引用计数归零后仍留在缓存里”的资源数量；小于等于 0 表示不限制。</remarks>
        public int AssetCapacity
        {
            get
            {
                return m_AssetCapacity;
            }
            set
            {
                m_AssetCapacity = value;
                AutoReleaseAssets(false);
            }
        }

        /// <summary>
        /// 获取或设置资源对象池对象过期秒数。
        /// </summary>
        public float AssetExpireTime
        {
            get
            {
                return m_AssetExpireTime;
            }
            set
            {
                m_AssetExpireTime = Math.Max(0f, value);
            }
        }

        /// <summary>
        /// 获取或设置资源对象池的优先级。
        /// </summary>
        /// <remarks>自动释放时优先级低的资源先被释放（同优先级按最久未使用释放）。</remarks>
        public int AssetPriority
        {
            get
            {
                return m_AssetPriority;
            }
            set
            {
                m_AssetPriority = value;
            }
        }

        /// <summary>
        /// 获取或设置资源对象池自动释放可释放对象的间隔秒数。
        /// </summary>
        public float ResourceAutoReleaseInterval
        {
            get
            {
                return m_ResourceAutoReleaseInterval;
            }
            set
            {
                m_ResourceAutoReleaseInterval = Math.Max(0f, value);
            }
        }

        /// <summary>
        /// 获取或设置资源对象池的容量。
        /// </summary>
        public int ResourceCapacity
        {
            get
            {
                return m_ResourceCapacity;
            }
            set
            {
                m_ResourceCapacity = value;
                AutoReleaseResources(false);
            }
        }

        /// <summary>
        /// 获取或设置资源对象池对象过期秒数。
        /// </summary>
        public float ResourceExpireTime
        {
            get
            {
                return m_ResourceExpireTime;
            }
            set
            {
                m_ResourceExpireTime = Math.Max(0f, value);
            }
        }

        /// <summary>
        /// 获取或设置资源对象池的优先级。
        /// </summary>
        public int ResourcePriority
        {
            get
            {
                return m_ResourcePriority;
            }
            set
            {
                m_ResourcePriority = value;
            }
        }

        /// <summary>
        /// 获取当前资源清单（未初始化时为 null）。
        /// </summary>
        public ResourceManifest Manifest
        {
            get
            {
                return m_Manifest;
            }
        }

        /// <summary>
        /// 获取资源模块的已知限制说明。
        /// </summary>
        public string[] Limitations
        {
            get
            {
                return ResourceLimitations.GetAll();
            }
        }

        /// <summary>
        /// 获取资源清单是否已经初始化完成。
        /// </summary>
        public bool Initialized
        {
            get
            {
                return m_Initialized;
            }
        }

        #endregion

        #region 事件

        /// <summary>资源校验开始事件。</summary>
        public event EventHandler<ResourceVerifyStartEventArgs> ResourceVerifyStart;

        /// <summary>资源校验成功事件。</summary>
        public event EventHandler<ResourceVerifySuccessEventArgs> ResourceVerifySuccess;

        /// <summary>资源校验失败事件。</summary>
        public event EventHandler<ResourceVerifyFailureEventArgs> ResourceVerifyFailure;

        /// <summary>资源应用开始事件。</summary>
        public event EventHandler<ResourceApplyStartEventArgs> ResourceApplyStart;

        /// <summary>资源应用成功事件。</summary>
        public event EventHandler<ResourceApplySuccessEventArgs> ResourceApplySuccess;

        /// <summary>资源应用失败事件。</summary>
        public event EventHandler<ResourceApplyFailureEventArgs> ResourceApplyFailure;

        /// <summary>资源更新开始事件。</summary>
        public event EventHandler<ResourceUpdateStartEventArgs> ResourceUpdateStart;

        /// <summary>资源更新改变事件。</summary>
        public event EventHandler<ResourceUpdateChangedEventArgs> ResourceUpdateChanged;

        /// <summary>资源更新成功事件。</summary>
        public event EventHandler<ResourceUpdateSuccessEventArgs> ResourceUpdateSuccess;

        /// <summary>资源更新失败事件。</summary>
        public event EventHandler<ResourceUpdateFailureEventArgs> ResourceUpdateFailure;

        /// <summary>资源更新全部完成事件。</summary>
        public event EventHandler<ResourceUpdateAllCompleteEventArgs> ResourceUpdateAllComplete;

        #endregion

        #region 设置

        /// <summary>
        /// 设置资源只读区路径。
        /// </summary>
        /// <param name="readOnlyPath">资源只读区路径。</param>
        public void SetReadOnlyPath(string readOnlyPath)
        {
            if (string.IsNullOrEmpty(readOnlyPath))
            {
                throw new GameFrameworkException("Read-only path is invalid.");
            }

            if (m_Initialized)
            {
                throw new GameFrameworkException("Resource manager is already initialized, can not change read-only path.");
            }

            m_ReadOnlyPath = readOnlyPath;
        }

        /// <summary>
        /// 设置资源读写区路径。
        /// </summary>
        /// <param name="readWritePath">资源读写区路径。</param>
        public void SetReadWritePath(string readWritePath)
        {
            if (string.IsNullOrEmpty(readWritePath))
            {
                throw new GameFrameworkException("Read-write path is invalid.");
            }

            if (m_Initialized)
            {
                throw new GameFrameworkException("Resource manager is already initialized, can not change read-write path.");
            }

            m_ReadWritePath = readWritePath;
        }

        /// <summary>
        /// 设置资源模式。
        /// </summary>
        /// <param name="resourceMode">资源模式。</param>
        public void SetResourceMode(ResourceMode resourceMode)
        {
            if (m_Initialized)
            {
                throw new GameFrameworkException("Resource manager is already initialized, can not change resource mode.");
            }

            m_ResourceMode = resourceMode;
        }

        /// <summary>
        /// 设置当前变体。
        /// </summary>
        /// <param name="currentVariant">当前变体。</param>
        public void SetCurrentVariant(string currentVariant)
        {
            if (m_Initialized)
            {
                throw new GameFrameworkException("Resource manager is already initialized, can not change current variant.");
            }

            m_CurrentVariant = currentVariant ?? string.Empty;
        }

        /// <summary>
        /// 设置对象池管理器。
        /// </summary>
        /// <param name="objectPoolManager">对象池管理器。</param>
        public void SetObjectPoolManager(IObjectPoolManager objectPoolManager)
        {
            // Godot 侧用内部两级缓存代替对象池（见 ResourceLimitations.ManagersStoredOnly）。
            m_ObjectPoolManager = objectPoolManager;
        }

        /// <summary>
        /// 设置文件系统管理器。
        /// </summary>
        /// <param name="fileSystemManager">文件系统管理器。</param>
        public void SetFileSystemManager(IFileSystemManager fileSystemManager)
        {
            m_FileSystemManager = fileSystemManager;
        }

        /// <summary>
        /// 设置下载管理器。
        /// </summary>
        /// <param name="downloadManager">下载管理器。</param>
        public void SetDownloadManager(IDownloadManager downloadManager)
        {
            m_DownloadManager = downloadManager;
        }

        /// <summary>
        /// 设置解密资源回调函数。
        /// </summary>
        /// <param name="decryptResourceCallback">要设置的解密资源回调函数。</param>
        public void SetDecryptResourceCallback(DecryptResourceCallback decryptResourceCallback)
        {
            // pck 的解密由 Godot 引擎处理，这里只保存回调以满足接口契约。
            m_DecryptResourceCallback = decryptResourceCallback;
        }

        /// <summary>
        /// 设置资源辅助器。
        /// </summary>
        /// <param name="resourceHelper">资源辅助器。</param>
        public void SetResourceHelper(IResourceHelper resourceHelper)
        {
            m_ResourceHelper = resourceHelper ?? new GodotResourceHelper();
        }

        /// <summary>
        /// 设置资源清单文件名（相对只读区/读写区）。
        /// </summary>
        /// <param name="manifestFileName">清单文件名。</param>
        public void SetManifestFileName(string manifestFileName)
        {
            if (string.IsNullOrEmpty(manifestFileName))
            {
                throw new GameFrameworkException("Manifest file name is invalid.");
            }

            if (m_Initialized)
            {
                throw new GameFrameworkException("Resource manager is already initialized, can not change manifest file name.");
            }

            m_ManifestFileName = manifestFileName;
        }

        /// <summary>
        /// 设置加载资源代理总数量（并发加载上限）。
        /// </summary>
        /// <param name="loadTotalAgentCount">加载资源代理总数量。</param>
        public void SetLoadTotalAgentCount(int loadTotalAgentCount)
        {
            if (loadTotalAgentCount < 0)
            {
                throw new GameFrameworkException("Load total agent count is invalid.");
            }

            if (loadTotalAgentCount < m_Agents.Count)
            {
                if (LoadWorkingAgentCount > 0)
                {
                    Log.Warning("还有加载任务正在执行，暂时不能减少加载资源代理数量。");
                    return;
                }

                while (m_Agents.Count > loadTotalAgentCount)
                {
                    int index = m_Agents.Count - 1;
                    RemoveAgent(m_Agents[index]);
                    m_Agents.RemoveAt(index);
                }
            }

            while (m_Agents.Count < loadTotalAgentCount)
            {
                AddLoadResourceAgentHelper(new GodotLoadResourceAgentHelper());
            }
        }

        /// <summary>
        /// 增加加载资源代理辅助器。
        /// </summary>
        /// <param name="loadResourceAgentHelper">要增加的加载资源代理辅助器。</param>
        public void AddLoadResourceAgentHelper(ILoadResourceAgentHelper loadResourceAgentHelper)
        {
            if (loadResourceAgentHelper == null)
            {
                throw new GameFrameworkException("Load resource agent helper is invalid.");
            }

            ResourceAgent agent = new ResourceAgent(loadResourceAgentHelper);
            loadResourceAgentHelper.LoadResourceAgentHelperUpdate += OnAgentHelperUpdate;
            loadResourceAgentHelper.LoadResourceAgentHelperReadFileComplete += OnAgentHelperReadFileComplete;
            loadResourceAgentHelper.LoadResourceAgentHelperLoadComplete += OnAgentHelperLoadComplete;
            loadResourceAgentHelper.LoadResourceAgentHelperError += OnAgentHelperError;
            m_Agents.Add(agent);
        }

        #endregion

        #region 初始化与轮询

        /// <summary>
        /// 使用单机模式并初始化资源。
        /// </summary>
        /// <param name="initResourcesCompleteCallback">使用单机模式并初始化资源完成时的回调函数。</param>
        /// <remarks>
        /// 流程：定位清单（只读区/读写区）→ 读取 JSON → 后台校验（重名、依赖存在性、循环依赖）→
        /// 主线程建立资源组 → 回调 <paramref name="initResourcesCompleteCallback"/>。
        /// 与上游一致，回调只会被调用一次；区别是**失败时也会回调**（上游失败只打日志），
        /// 这样调用方不会因为清单缺失而永远卡在初始化状态。
        /// </remarks>
        public void InitResources(InitResourcesCompleteCallback initResourcesCompleteCallback)
        {
            if (m_Initializing)
            {
                Log.Warning("资源清单正在初始化，重复调用被忽略。");
                return;
            }

            if (m_Initialized)
            {
                Log.Warning("资源清单已经初始化，重复调用被忽略。");
                InvokeInitResourcesCompleteCallback(initResourcesCompleteCallback);
                return;
            }

            m_Initializing = true;
            m_InitResourcesCompleteCallback = initResourcesCompleteCallback;

            string manifestPath = ResolveManifestPath();
            byte[] bytes = GodotResourceFile.ReadAllBytes(manifestPath);
            if (bytes == null)
            {
                Log.Error("资源清单 '{0}' 不存在或无法读取。", manifestPath);
                FinishInitResources(null, string.Format("资源清单 '{0}' 不存在或无法读取。", manifestPath));
                return;
            }

            string json = Encoding.UTF8.GetString(bytes);
            System.Threading.Tasks.Task.Run(() =>
            {
                ResourceManifest manifest = null;
                ManifestValidationResult validation = null;
                string errorMessage = null;
                try
                {
                    manifest = ManifestSerializer.Deserialize(json);
                    validation = manifest.Validate();
                }
                catch (Exception exception)
                {
                    errorMessage = exception.Message;
                }

                MainThreadDispatcher.Enqueue(() =>
                {
                    if (manifest == null || validation == null || !validation.IsValid)
                    {
                        string message = errorMessage ?? (validation == null ? "资源清单解析失败。" : validation.ErrorMessage);
                        Log.Error("资源清单 '{0}' 校验失败：{1}", manifestPath, message);
                        FinishInitResources(null, message);
                        return;
                    }

                    for (int i = 0; i < validation.Warnings.Count; i++)
                    {
                        Log.Warning("资源清单警告：{0}", validation.Warnings[i]);
                    }

                    FinishInitResources(manifest, null);
                });
            });
        }

        /// <summary>
        /// 每帧更新（由 <see cref="ResourceComponent"/> 的 <c>_Process</c> 驱动，主线程）。
        /// </summary>
        /// <param name="elapseSeconds">逻辑流逝时间。</param>
        /// <param name="realElapseSeconds">真实流逝时间。</param>
        public void Update(float elapseSeconds, float realElapseSeconds)
        {
            // 后台线程（清单解析、文件读取、pck 下载）的完成事件统一在这里回到主线程执行。
            MainThreadDispatcher.Pump();

            m_ElapseSeconds += elapseSeconds;
            m_RealElapseSeconds += realElapseSeconds;

            UpdateAutoRelease(realElapseSeconds);
            UpdateLoadRequests();
            UpdateVerifyOperation();
            UpdateApplyOperations();
        }

        /// <summary>
        /// 立即释放所有未被引用的资源。
        /// </summary>
        /// <param name="performGCCollect">是否强制 GC 回收。</param>
        public void UnloadUnusedAssets(bool performGCCollect)
        {
            List<AssetEntry> entries = new List<AssetEntry>(m_AssetEntries.Values);
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].RefCount <= 0)
                {
                    ReleaseAssetEntry(entries[i]);
                }
            }

            List<ResourceInfo> resourceInfos = new List<ResourceInfo>(m_ResourceInfos.Values);
            for (int i = 0; i < resourceInfos.Count; i++)
            {
                if (resourceInfos[i].RefCount <= 0)
                {
                    ReleaseResourceInfo(resourceInfos[i]);
                }
            }

            if (performGCCollect)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }
        }

        #endregion

        #region 资源组

        /// <summary>
        /// 检查资源组是否存在。
        /// </summary>
        /// <param name="resourceGroupName">要检查资源组的名称。</param>
        /// <returns>资源组是否存在。</returns>
        public bool HasResourceGroup(string resourceGroupName)
        {
            return m_ResourceGroups.ContainsKey(resourceGroupName ?? string.Empty);
        }

        /// <summary>
        /// 获取默认资源组。
        /// </summary>
        /// <returns>默认资源组。</returns>
        public IResourceGroup GetResourceGroup()
        {
            return GetResourceGroup(string.Empty);
        }

        /// <summary>
        /// 获取资源组。
        /// </summary>
        /// <param name="resourceGroupName">要获取的资源组名称。</param>
        /// <returns>要获取的资源组。</returns>
        public IResourceGroup GetResourceGroup(string resourceGroupName)
        {
            ResourceGroup resourceGroup;
            if (m_ResourceGroups.TryGetValue(resourceGroupName ?? string.Empty, out resourceGroup))
            {
                return resourceGroup;
            }

            return null;
        }

        /// <summary>
        /// 获取所有资源组。
        /// </summary>
        /// <returns>所有资源组。</returns>
        public IResourceGroup[] GetAllResourceGroups()
        {
            IResourceGroup[] results = new IResourceGroup[m_ResourceGroups.Count];
            int index = 0;
            foreach (KeyValuePair<string, ResourceGroup> pair in m_ResourceGroups)
            {
                results[index++] = pair.Value;
            }

            return results;
        }

        /// <summary>
        /// 获取所有资源组。
        /// </summary>
        /// <param name="results">所有资源组。</param>
        public void GetAllResourceGroups(List<IResourceGroup> results)
        {
            if (results == null)
            {
                throw new GameFrameworkException("Results is invalid.");
            }

            results.Clear();
            foreach (KeyValuePair<string, ResourceGroup> pair in m_ResourceGroups)
            {
                results.Add(pair.Value);
            }
        }

        /// <summary>
        /// 获取资源组集合。
        /// </summary>
        /// <param name="resourceGroupNames">要获取的资源组名称的集合。</param>
        /// <returns>要获取的资源组集合。</returns>
        public IResourceGroupCollection GetResourceGroupCollection(params string[] resourceGroupNames)
        {
            if (resourceGroupNames == null)
            {
                throw new GameFrameworkException("Resource group names is invalid.");
            }

            return GetResourceGroupCollection(new List<string>(resourceGroupNames));
        }

        /// <summary>
        /// 获取资源组集合。
        /// </summary>
        /// <param name="resourceGroupNames">要获取的资源组名称的集合。</param>
        /// <returns>要获取的资源组集合。</returns>
        public IResourceGroupCollection GetResourceGroupCollection(List<string> resourceGroupNames)
        {
            if (resourceGroupNames == null)
            {
                throw new GameFrameworkException("Resource group names is invalid.");
            }

            List<IResourceGroup> resourceGroups = new List<IResourceGroup>(resourceGroupNames.Count);
            for (int i = 0; i < resourceGroupNames.Count; i++)
            {
                IResourceGroup resourceGroup = GetResourceGroup(resourceGroupNames[i]);
                if (resourceGroup == null)
                {
                    throw new GameFrameworkException(string.Format("Can not find resource group '{0}'.", resourceGroupNames[i]));
                }

                resourceGroups.Add(resourceGroup);
            }

            return new ResourceGroupCollection(resourceGroups);
        }

        #endregion

        #region 内部：清单与资源组构建

        /// <summary>
        /// 直接设置资源清单（用于自定义清单来源，例如加密清单、编辑器内测试）。
        /// </summary>
        /// <param name="manifest">资源清单。</param>
        public void SetManifest(ResourceManifest manifest)
        {
            if (manifest == null)
            {
                throw new GameFrameworkException("Manifest is invalid.");
            }

            FinishInitResources(manifest, null);
        }

        private string ResolveManifestPath()
        {
            string readWriteManifestPath = GodotResourceFile.Combine(m_ReadWritePath, m_ManifestFileName);
            string readOnlyManifestPath = GodotResourceFile.Combine(m_ReadOnlyPath, m_ManifestFileName);

            // 可更新模式优先读写区（热更新下来的清单），单机模式只读只读区。
            if (m_ResourceMode != ResourceMode.Package && GodotResourceFile.Exists(readWriteManifestPath))
            {
                return readWriteManifestPath;
            }

            if (GodotResourceFile.Exists(readOnlyManifestPath))
            {
                return readOnlyManifestPath;
            }

            return readWriteManifestPath;
        }

        private void FinishInitResources(ResourceManifest manifest, string errorMessage)
        {
            m_Initializing = false;

            if (manifest != null)
            {
                m_Manifest = manifest;
                BuildResourceGroups();
                m_Initialized = true;
                Log.Info("资源清单初始化完成：{0} 个资源，{1} 个资源组，内部资源版本 {2}。",
                    manifest.AssetCount, m_ResourceGroups.Count, manifest.InternalResourceVersion);
            }
            else
            {
                m_Initialized = false;
                Log.Error("资源清单初始化失败：{0}", errorMessage);
            }

            InitResourcesCompleteCallback callback = m_InitResourcesCompleteCallback;
            m_InitResourcesCompleteCallback = null;
            InvokeInitResourcesCompleteCallback(callback);
        }

        private void InvokeInitResourcesCompleteCallback(InitResourcesCompleteCallback callback)
        {
            if (callback == null)
            {
                return;
            }

            try
            {
                callback();
            }
            catch (Exception exception)
            {
                Log.Error("初始化资源完成回调抛出异常：{0}", exception);
            }
        }

        private void BuildResourceGroups()
        {
            m_ResourceGroups.Clear();

            Dictionary<string, List<string>> groupAssets = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            if (m_Manifest != null)
            {
                for (int i = 0; i < m_Manifest.Groups.Count; i++)
                {
                    ManifestGroup group = m_Manifest.Groups[i];
                    if (group == null || string.IsNullOrEmpty(group.Name))
                    {
                        continue;
                    }

                    List<string> assets;
                    if (!groupAssets.TryGetValue(group.Name, out assets))
                    {
                        assets = new List<string>();
                        groupAssets.Add(group.Name, assets);
                    }

                    for (int j = 0; j < group.Assets.Count; j++)
                    {
                        if (!string.IsNullOrEmpty(group.Assets[j]) && !assets.Contains(group.Assets[j]))
                        {
                            assets.Add(group.Assets[j]);
                        }
                    }
                }

                // 资源自己声明的分组，即使清单里没有定义也要生效（容错）。
                for (int i = 0; i < m_Manifest.Assets.Count; i++)
                {
                    ManifestAsset asset = m_Manifest.Assets[i];
                    if (asset == null || string.IsNullOrEmpty(asset.Name))
                    {
                        continue;
                    }

                    for (int j = 0; j < asset.Groups.Count; j++)
                    {
                        string groupName = asset.Groups[j];
                        if (string.IsNullOrEmpty(groupName))
                        {
                            continue;
                        }

                        List<string> assets;
                        if (!groupAssets.TryGetValue(groupName, out assets))
                        {
                            assets = new List<string>();
                            groupAssets.Add(groupName, assets);
                        }

                        if (!assets.Contains(asset.Name))
                        {
                            assets.Add(asset.Name);
                        }
                    }
                }
            }

            foreach (KeyValuePair<string, List<string>> pair in groupAssets)
            {
                m_ResourceGroups[pair.Key] = new ResourceGroup(this, pair.Key, pair.Value);
            }

            // 默认资源组：上游语义是“所有资源的集合”，用于 UpdateResources() 的默认目标。
            List<string> allAssetNames = new List<string>();
            if (m_Manifest != null)
            {
                allAssetNames.AddRange(m_Manifest.GetAssetNames());
            }

            m_DefaultResourceGroup = new ResourceGroup(this, string.Empty, allAssetNames);
            m_ResourceGroups[string.Empty] = m_DefaultResourceGroup;
        }

        #endregion

        #region 内部：缓存、自动释放、代理

        /// <summary>
        /// 判断资源是否已经载入（供资源组统计使用）。
        /// </summary>
        /// <param name="assetName">资源名称。</param>
        /// <returns>是否已经载入。</returns>
        internal bool IsAssetLoaded(string assetName)
        {
            AssetEntry entry;
            return !string.IsNullOrEmpty(assetName)
                && m_AssetEntries.TryGetValue(assetName, out entry)
                && entry.Loaded;
        }

        /// <summary>
        /// 获取资源在清单中记录的大小（供资源组统计使用）。
        /// </summary>
        /// <param name="assetName">资源名称。</param>
        /// <returns>资源大小。</returns>
        internal long GetAssetLength(string assetName)
        {
            AssetEntry entry;
            if (!string.IsNullOrEmpty(assetName) && m_AssetEntries.TryGetValue(assetName, out entry) && entry.Info != null)
            {
                return entry.Info.Length;
            }

            ManifestAsset asset = m_Manifest == null ? null : m_Manifest.GetAsset(assetName);
            return asset == null ? 0L : asset.Length;
        }

        private static double NowSeconds()
        {
            return Time.GetTicksMsec() / 1000.0;
        }

        private ManifestAsset ResolveAssetInfo(string assetName, bool isBinary = false)
        {
            if (string.IsNullOrEmpty(assetName) || m_Manifest == null)
            {
                return null;
            }

            ManifestAsset info = m_Manifest.GetAsset(assetName);
            if (info != null)
            {
                return info;
            }

            if (!m_DevFallbackToResPath || !OS.IsDebugBuild())
            {
                return null;
            }

            if (m_DevFallbackAssets.TryGetValue(assetName, out ManifestAsset cached))
            {
                return cached;
            }

            string candidatePath = FindDevFallbackPath(assetName, isBinary);
            if (string.IsNullOrEmpty(candidatePath))
            {
                return null;
            }

            string typeName = isBinary
                ? ManifestAsset.BinaryTypeName
                : (candidatePath.EndsWith(".tscn", StringComparison.OrdinalIgnoreCase) ? "PackedScene" : "Resource");
            ManifestAsset fallback = new ManifestAsset(assetName, candidatePath, typeName, 0L);
            m_DevFallbackAssets[assetName] = fallback;
            Log.Info("[DevFallback] 清单中未登记 '{0}'，开发模式已按路径直读：{1}", assetName, candidatePath);
            return fallback;
        }

        private static string FindDevFallbackPath(string assetName, bool isBinary)
        {
            string[] candidates = PathUtil.IsGodotPath(assetName)
                ? new[] { assetName }
                : isBinary
                    ? new[]
                    {
                        "res://Assets/" + assetName,
                        "res://" + assetName,
                    }
                    : new[]
                    {
                        "res://Assets/" + assetName + ".tscn",
                        "res://Assets/" + assetName + ".tres",
                        "res://Assets/" + assetName,
                        "res://" + assetName + ".tscn",
                        "res://" + assetName,
                    };

            for (int i = 0; i < candidates.Length; i++)
            {
                string path = candidates[i];
                if (isBinary)
                {
                    if (GodotResourceFile.Exists(path))
                    {
                        return path;
                    }
                }
                else if (GodotResourceFile.Exists(path) || ResourceLoader.Exists(path))
                {
                    return path;
                }
            }

            return null;
        }

        private AssetEntry GetOrCreateAssetEntry(ManifestAsset info)
        {
            AssetEntry entry;
            if (!m_AssetEntries.TryGetValue(info.Name, out entry))
            {
                entry = new AssetEntry();
                entry.Name = info.Name;
                entry.LastUseTime = (float)NowSeconds();
                m_AssetEntries.Add(info.Name, entry);
            }

            entry.Info = info;
            entry.Path = ResolveAssetPath(info.Path);
            return entry;
        }

        private string ResolveAssetPath(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return string.Empty;
            }

            if (PathUtil.IsGodotPath(path))
            {
                return path;
            }

            return GodotResourceFile.Combine(m_ReadOnlyPath, path);
        }

        private ResourceInfo GetOrCreateResourceInfo(string path, string typeName)
        {
            ResourceInfo resourceInfo;
            if (!m_ResourceInfos.TryGetValue(path, out resourceInfo))
            {
                resourceInfo = new ResourceInfo();
                resourceInfo.Path = path;
                resourceInfo.LastUseTime = (float)NowSeconds();
                m_ResourceInfos.Add(path, resourceInfo);
            }

            resourceInfo.TypeName = typeName;
            return resourceInfo;
        }

        private AssetEntry FindAssetEntryByObject(object asset)
        {
            if (asset == null)
            {
                return null;
            }

            foreach (KeyValuePair<string, AssetEntry> pair in m_AssetEntries)
            {
                AssetEntry entry = pair.Value;
                if (entry.ResourceInfo != null && ReferenceEquals(entry.ResourceInfo.Resource, asset))
                {
                    return entry;
                }
            }

            return null;
        }

        private void ReleaseAssetEntry(AssetEntry entry)
        {
            if (entry == null || entry.RefCount > 0)
            {
                return;
            }

            for (int i = 0; i < entry.DependencyNames.Count; i++)
            {
                AssetEntry dependencyEntry;
                if (m_AssetEntries.TryGetValue(entry.DependencyNames[i], out dependencyEntry))
                {
                    dependencyEntry.RefCount--;
                    dependencyEntry.LastUseTime = (float)NowSeconds();
                }
            }

            entry.DependencyNames.Clear();

            if (entry.ResourceInfo != null)
            {
                entry.ResourceInfo.RefCount--;
                entry.ResourceInfo.LastUseTime = (float)NowSeconds();
                entry.ResourceInfo = null;
            }

            m_AssetEntries.Remove(entry.Name);
        }

        private void ReleaseResourceInfo(ResourceInfo resourceInfo)
        {
            if (resourceInfo == null || resourceInfo.RefCount > 0)
            {
                return;
            }

            resourceInfo.Resource = null;
            m_ResourceInfos.Remove(resourceInfo.Path);
        }

        private void UpdateAutoRelease(float realElapseSeconds)
        {
            m_AssetAutoReleaseTimer += realElapseSeconds;
            if (m_AssetAutoReleaseTimer >= m_AssetAutoReleaseInterval)
            {
                m_AssetAutoReleaseTimer = 0f;
                AutoReleaseAssets(true);
            }

            m_ResourceAutoReleaseTimer += realElapseSeconds;
            if (m_ResourceAutoReleaseTimer >= m_ResourceAutoReleaseInterval)
            {
                m_ResourceAutoReleaseTimer = 0f;
                AutoReleaseResources(true);
            }
        }

        private void AutoReleaseAssets(bool allowExpire)
        {
            float now = (float)NowSeconds();
            List<AssetEntry> pooled = new List<AssetEntry>();
            foreach (KeyValuePair<string, AssetEntry> pair in m_AssetEntries)
            {
                AssetEntry entry = pair.Value;
                if (entry.RefCount > 0 || entry.Pending)
                {
                    continue;
                }

                if (allowExpire && m_AssetExpireTime > 0f && now - entry.LastUseTime >= m_AssetExpireTime)
                {
                    ReleaseAssetEntry(entry);
                    continue;
                }

                pooled.Add(entry);
            }

            if (m_AssetCapacity <= 0 || pooled.Count <= m_AssetCapacity)
            {
                return;
            }

            // 容量超限：优先级低的先释放，同优先级按最久未使用释放。
            pooled.Sort(CompareAssetEntryForRelease);
            int releaseCount = pooled.Count - m_AssetCapacity;
            for (int i = 0; i < releaseCount && i < pooled.Count; i++)
            {
                ReleaseAssetEntry(pooled[i]);
            }
        }

        private void AutoReleaseResources(bool allowExpire)
        {
            float now = (float)NowSeconds();
            List<ResourceInfo> pooled = new List<ResourceInfo>();
            foreach (KeyValuePair<string, ResourceInfo> pair in m_ResourceInfos)
            {
                ResourceInfo resourceInfo = pair.Value;
                if (resourceInfo.RefCount > 0)
                {
                    continue;
                }

                if (allowExpire && m_ResourceExpireTime > 0f && now - resourceInfo.LastUseTime >= m_ResourceExpireTime)
                {
                    ReleaseResourceInfo(resourceInfo);
                    continue;
                }

                pooled.Add(resourceInfo);
            }

            if (m_ResourceCapacity <= 0 || pooled.Count <= m_ResourceCapacity)
            {
                return;
            }

            pooled.Sort(CompareResourceInfoForRelease);
            int releaseCount = pooled.Count - m_ResourceCapacity;
            for (int i = 0; i < releaseCount && i < pooled.Count; i++)
            {
                ReleaseResourceInfo(pooled[i]);
            }
        }

        private static int CompareAssetEntryForRelease(AssetEntry left, AssetEntry right)
        {
            int result = left.Priority.CompareTo(right.Priority);
            if (result != 0)
            {
                return result;
            }

            return left.LastUseTime.CompareTo(right.LastUseTime);
        }

        private static int CompareResourceInfoForRelease(ResourceInfo left, ResourceInfo right)
        {
            int result = left.Priority.CompareTo(right.Priority);
            if (result != 0)
            {
                return result;
            }

            return left.LastUseTime.CompareTo(right.LastUseTime);
        }

        private ResourceAgent GetFreeAgent()
        {
            for (int i = 0; i < m_Agents.Count; i++)
            {
                if (!m_Agents[i].Busy)
                {
                    return m_Agents[i];
                }
            }

            return null;
        }

        private void RemoveAgent(ResourceAgent agent)
        {
            if (agent == null)
            {
                return;
            }

            agent.Helper.LoadResourceAgentHelperUpdate -= OnAgentHelperUpdate;
            agent.Helper.LoadResourceAgentHelperReadFileComplete -= OnAgentHelperReadFileComplete;
            agent.Helper.LoadResourceAgentHelperLoadComplete -= OnAgentHelperLoadComplete;
            agent.Helper.LoadResourceAgentHelperError -= OnAgentHelperError;
            agent.Helper.Reset();
        }

        private ResourceAgent FindAgentByHelper(object helper)
        {
            for (int i = 0; i < m_Agents.Count; i++)
            {
                if (ReferenceEquals(m_Agents[i].Helper, helper))
                {
                    return m_Agents[i];
                }
            }

            return null;
        }

        #endregion

        #region 内部：事件抛出（参数为引用池对象，仅在回调期间有效）

        private void RaiseVerifyStart(int count, long totalLength)
        {
            EventHandler<ResourceVerifyStartEventArgs> handler = ResourceVerifyStart;
            if (handler == null)
            {
                return;
            }

            ResourceVerifyStartEventArgs args = ResourceVerifyStartEventArgs.Create(count, totalLength);
            try
            {
                handler(this, args);
            }
            catch (Exception exception)
            {
                Log.Error("资源校验开始事件处理异常：{0}", exception);
            }
            finally
            {
                ReferencePool.Release(args);
            }
        }

        private void RaiseVerifySuccess(string name, int length)
        {
            EventHandler<ResourceVerifySuccessEventArgs> handler = ResourceVerifySuccess;
            if (handler == null)
            {
                return;
            }

            ResourceVerifySuccessEventArgs args = ResourceVerifySuccessEventArgs.Create(name, length);
            try
            {
                handler(this, args);
            }
            catch (Exception exception)
            {
                Log.Error("资源校验成功事件处理异常：{0}", exception);
            }
            finally
            {
                ReferencePool.Release(args);
            }
        }

        private void RaiseVerifyFailure(string name)
        {
            EventHandler<ResourceVerifyFailureEventArgs> handler = ResourceVerifyFailure;
            if (handler == null)
            {
                return;
            }

            ResourceVerifyFailureEventArgs args = ResourceVerifyFailureEventArgs.Create(name);
            try
            {
                handler(this, args);
            }
            catch (Exception exception)
            {
                Log.Error("资源校验失败事件处理异常：{0}", exception);
            }
            finally
            {
                ReferencePool.Release(args);
            }
        }

        private void RaiseApplyStart(string resourcePackPath, int count, long totalLength)
        {
            EventHandler<ResourceApplyStartEventArgs> handler = ResourceApplyStart;
            if (handler == null)
            {
                return;
            }

            ResourceApplyStartEventArgs args = ResourceApplyStartEventArgs.Create(resourcePackPath, count, totalLength);
            try
            {
                handler(this, args);
            }
            catch (Exception exception)
            {
                Log.Error("资源应用开始事件处理异常：{0}", exception);
            }
            finally
            {
                ReferencePool.Release(args);
            }
        }

        private void RaiseApplySuccess(string name, string applyPath, string resourcePackPath, int length, int compressedLength)
        {
            EventHandler<ResourceApplySuccessEventArgs> handler = ResourceApplySuccess;
            if (handler == null)
            {
                return;
            }

            ResourceApplySuccessEventArgs args = ResourceApplySuccessEventArgs.Create(name, applyPath, resourcePackPath, length, compressedLength);
            try
            {
                handler(this, args);
            }
            catch (Exception exception)
            {
                Log.Error("资源应用成功事件处理异常：{0}", exception);
            }
            finally
            {
                ReferencePool.Release(args);
            }
        }

        private void RaiseApplyFailure(string name, string resourcePackPath, string errorMessage)
        {
            EventHandler<ResourceApplyFailureEventArgs> handler = ResourceApplyFailure;
            if (handler == null)
            {
                return;
            }

            ResourceApplyFailureEventArgs args = ResourceApplyFailureEventArgs.Create(name, resourcePackPath, errorMessage);
            try
            {
                handler(this, args);
            }
            catch (Exception exception)
            {
                Log.Error("资源应用失败事件处理异常：{0}", exception);
            }
            finally
            {
                ReferencePool.Release(args);
            }
        }

        private void RaiseUpdateStart(string name, string downloadPath, string downloadUri, int currentLength, int compressedLength, int retryCount)
        {
            EventHandler<ResourceUpdateStartEventArgs> handler = ResourceUpdateStart;
            if (handler == null)
            {
                return;
            }

            ResourceUpdateStartEventArgs args = ResourceUpdateStartEventArgs.Create(name, downloadPath, downloadUri, currentLength, compressedLength, retryCount);
            try
            {
                handler(this, args);
            }
            catch (Exception exception)
            {
                Log.Error("资源更新开始事件处理异常：{0}", exception);
            }
            finally
            {
                ReferencePool.Release(args);
            }
        }

        private void RaiseUpdateChanged(string name, string downloadPath, string downloadUri, int currentLength, int compressedLength)
        {
            EventHandler<ResourceUpdateChangedEventArgs> handler = ResourceUpdateChanged;
            if (handler == null)
            {
                return;
            }

            ResourceUpdateChangedEventArgs args = ResourceUpdateChangedEventArgs.Create(name, downloadPath, downloadUri, currentLength, compressedLength);
            try
            {
                handler(this, args);
            }
            catch (Exception exception)
            {
                Log.Error("资源更新改变事件处理异常：{0}", exception);
            }
            finally
            {
                ReferencePool.Release(args);
            }
        }

        private void RaiseUpdateSuccess(string name, string downloadPath, string downloadUri, int length, int compressedLength)
        {
            EventHandler<ResourceUpdateSuccessEventArgs> handler = ResourceUpdateSuccess;
            if (handler == null)
            {
                return;
            }

            ResourceUpdateSuccessEventArgs args = ResourceUpdateSuccessEventArgs.Create(name, downloadPath, downloadUri, length, compressedLength);
            try
            {
                handler(this, args);
            }
            catch (Exception exception)
            {
                Log.Error("资源更新成功事件处理异常：{0}", exception);
            }
            finally
            {
                ReferencePool.Release(args);
            }
        }

        private void RaiseUpdateFailure(string name, string downloadUri, int retryCount, int totalRetryCount, string errorMessage)
        {
            EventHandler<ResourceUpdateFailureEventArgs> handler = ResourceUpdateFailure;
            if (handler == null)
            {
                return;
            }

            ResourceUpdateFailureEventArgs args = ResourceUpdateFailureEventArgs.Create(name, downloadUri, retryCount, totalRetryCount, errorMessage);
            try
            {
                handler(this, args);
            }
            catch (Exception exception)
            {
                Log.Error("资源更新失败事件处理异常：{0}", exception);
            }
            finally
            {
                ReferencePool.Release(args);
            }
        }

        private void RaiseUpdateAllComplete()
        {
            EventHandler<ResourceUpdateAllCompleteEventArgs> handler = ResourceUpdateAllComplete;
            if (handler == null)
            {
                return;
            }

            ResourceUpdateAllCompleteEventArgs args = ResourceUpdateAllCompleteEventArgs.Create();
            try
            {
                handler(this, args);
            }
            catch (Exception exception)
            {
                Log.Error("资源更新全部完成事件处理异常：{0}", exception);
            }
            finally
            {
                ReferencePool.Release(args);
            }
        }

        #endregion

        #region 内部类型

        /// <summary>
        /// 资源缓存项（按资源名索引）。
        /// </summary>
        private sealed class AssetEntry
        {
            public string Name;
            public ManifestAsset Info;
            public string Path;
            public ResourceInfo ResourceInfo;
            public int RefCount;
            public float LastUseTime;
            public int Priority;
            public bool Pending;
            public bool Failed;
            public readonly List<string> DependencyNames = new List<string>();

            public object Asset
            {
                get
                {
                    return ResourceInfo == null ? null : ResourceInfo.Resource;
                }
            }

            public bool Loaded
            {
                get
                {
                    return ResourceInfo != null && ResourceInfo.Resource != null;
                }
            }
        }

        /// <summary>
        /// 资源句柄缓存项（按路径索引，对应上游的“资源对象池”）。
        /// </summary>
        private sealed class ResourceInfo
        {
            public string Path;
            public string TypeName;
            public Resource Resource;
            public int RefCount;
            public float LastUseTime;
            public int Priority;
        }

        /// <summary>
        /// 一次加载请求（同一资源的并发请求共享它）。
        /// </summary>
        private sealed class LoadRequest
        {
            public int SerialId;
            public string AssetName;
            public ManifestAsset Info;
            public string Path;
            public TaskStatus Status;
            public float StartTime;
            public int Priority;
            public int PendingDependencyCount;
            public int TotalDependencyCount;
            public int LoadedDependencyCount;
            public bool Failed;
            public LoadResourceStatus FailStatus;
            public string FailMessage;
            public ResourceAgent Agent;
            public readonly List<LoadTask> Waiters = new List<LoadTask>();
            public readonly List<string> DirectDependencies = new List<string>();
            public readonly List<LoadRequest> Dependents = new List<LoadRequest>();
        }

        /// <summary>
        /// 一次资源加载的调用方（回调 + 用户数据）。
        /// </summary>
        private sealed class LoadTask
        {
            public string AssetName;
            public Type AssetType;
            public object UserData;
            public LoadAssetCallbacks AssetCallbacks;
            public LoadSceneCallbacks SceneCallbacks;
            public int Priority;
            public bool IsScene;
            public float StartTime;
        }

        /// <summary>
        /// 加载资源代理（一个辅助器 = 一个并发槽位）。
        /// </summary>
        private sealed class ResourceAgent
        {
            public ResourceAgent(ILoadResourceAgentHelper helper)
            {
                Helper = helper;
            }

            public ILoadResourceAgentHelper Helper
            {
                get;
            }

            public LoadRequest Request;

            public bool Busy
            {
                get
                {
                    return Request != null;
                }
            }
        }

        #endregion
    }
}
