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
using System;
using System.Collections.Generic;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 资源组件。
    /// </summary>
    /// <remarks>
    /// 与上游 <c>UnityGameFramework.Runtime.ResourceComponent</c> 的对应关系：
    /// <list type="bullet">
    /// <item>上游从 <c>GameFrameworkEntry.GetModule&lt;IResourceManager&gt;()</c> 拿核心库的 ResourceManager，
    /// 通过 <c>IResourceHelper</c>/<c>ILoadResourceAgentHelper</c> 注入 Unity 的 AssetBundle 能力；</item>
    /// <item>本移植的 <see cref="GodotResourceManager"/> 直接实现 <see cref="IResourceManager"/>，
    /// 用「JSON 清单 + Godot ResourceLoader」替代 AssetBundle，差异见 <see cref="ResourceLimitations"/>。</item>
    /// </list>
    /// 启动流程与上游一致：初始化（<see cref="InitResources"/>）→ 加载/卸载 →（可选）校验/更新。
    /// </remarks>
    public partial class ResourceComponent : GameFrameworkComponent
    {
        [Export]
        protected string m_ManifestFileName = "resource_manifest.json";

        [Export]
        protected ResourceMode m_ResourceMode = ResourceMode.Package;

        [Export]
        protected string m_ReadOnlyPath = string.Empty;

        [Export]
        protected string m_ReadWritePath = string.Empty;

        [Export]
        protected string m_UpdatePrefixUri = string.Empty;

        [Export]
        protected int m_UpdateRetryCount = 3;

        [Export]
        protected int m_LoadTotalAgentCount = 3;

        [Export]
        protected float m_AssetAutoReleaseInterval = 60f;

        [Export]
        protected int m_AssetCapacity = 64;

        [Export]
        protected float m_AssetExpireTime = 60f;

        [Export]
        protected int m_AssetPriority = 0;

        [Export]
        protected float m_ResourceAutoReleaseInterval = 60f;

        [Export]
        protected int m_ResourceCapacity = 16;

        [Export]
        protected float m_ResourceExpireTime = 60f;

        [Export]
        protected int m_ResourcePriority = 0;

        [Export]
        protected bool m_AutoInitResources = true;

        [Export]
        protected bool m_DevFallbackToResPath = true;

        /// <summary>
        /// 获取或设置开发模式下清单缺失时是否自动按约定路径回退直读 <c>res://</c>（Release 下不生效）。
        /// </summary>
        public bool DevFallbackToResPath
        {
            get => m_ResourceManager != null ? m_ResourceManager.DevFallbackToResPath : m_DevFallbackToResPath;
            set
            {
                m_DevFallbackToResPath = value;
                if (m_ResourceManager != null)
                {
                    m_ResourceManager.DevFallbackToResPath = value;
                }
            }
        }

        private GodotResourceManager m_ResourceManager = null;
        private EventComponent m_EventComponent = null;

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

        /// <summary>
        /// 获取资源管理器（供需要直接调用完整接口的场景使用）。
        /// </summary>
        public IResourceManager ResourceManager
        {
            get
            {
                return m_ResourceManager;
            }
        }

        /// <summary>
        /// 资源清单是否已初始化完成。
        /// </summary>
        public bool Initialized
        {
            get
            {
                return m_ResourceManager != null && m_ResourceManager.Initialized;
            }
        }

        /// <summary>
        /// 获取资源只读区路径。
        /// </summary>
        public string ReadOnlyPath
        {
            get
            {
                return m_ResourceManager.ReadOnlyPath;
            }
        }

        /// <summary>
        /// 获取资源读写区路径。
        /// </summary>
        public string ReadWritePath
        {
            get
            {
                return m_ResourceManager.ReadWritePath;
            }
        }

        /// <summary>
        /// 获取资源模式。
        /// </summary>
        public ResourceMode ResourceMode
        {
            get
            {
                return m_ResourceManager.ResourceMode;
            }
        }

        /// <summary>
        /// 获取当前变体。
        /// </summary>
        public string CurrentVariant
        {
            get
            {
                return m_ResourceManager.CurrentVariant;
            }
        }

        /// <summary>
        /// 获取适用游戏版本号。
        /// </summary>
        public string ApplicableGameVersion
        {
            get
            {
                return m_ResourceManager.ApplicableGameVersion;
            }
        }

        /// <summary>
        /// 获取内部资源版本号。
        /// </summary>
        public int InternalResourceVersion
        {
            get
            {
                return m_ResourceManager.InternalResourceVersion;
            }
        }

        /// <summary>
        /// 获取资源数量。
        /// </summary>
        public int AssetCount
        {
            get
            {
                return m_ResourceManager.AssetCount;
            }
        }

        /// <summary>
        /// 获取资源组数量。
        /// </summary>
        public int ResourceGroupCount
        {
            get
            {
                return m_ResourceManager.ResourceGroupCount;
            }
        }

        /// <summary>
        /// 获取或设置资源更新下载地址。
        /// </summary>
        public string UpdatePrefixUri
        {
            get
            {
                return m_ResourceManager.UpdatePrefixUri;
            }
            set
            {
                m_ResourceManager.UpdatePrefixUri = value;
            }
        }

        /// <summary>
        /// 获取或设置每轮询周期生成读写区资源列表的长度。
        /// </summary>
        public int GenerateReadWriteVersionListLength
        {
            get
            {
                return m_ResourceManager.GenerateReadWriteVersionListLength;
            }
            set
            {
                m_ResourceManager.GenerateReadWriteVersionListLength = value;
            }
        }

        /// <summary>
        /// 获取正在应用的资源包路径。
        /// </summary>
        public string ApplyingResourcePackPath
        {
            get
            {
                return m_ResourceManager.ApplyingResourcePackPath;
            }
        }

        /// <summary>
        /// 获取等待应用资源数量。
        /// </summary>
        public int ApplyWaitingCount
        {
            get
            {
                return m_ResourceManager.ApplyWaitingCount;
            }
        }

        /// <summary>
        /// 获取或设置资源更新重试次数。
        /// </summary>
        public int UpdateRetryCount
        {
            get
            {
                return m_ResourceManager.UpdateRetryCount;
            }
            set
            {
                m_ResourceManager.UpdateRetryCount = value;
            }
        }

        /// <summary>
        /// 获取正在更新的资源组。
        /// </summary>
        public IResourceGroup UpdatingResourceGroup
        {
            get
            {
                return m_ResourceManager.UpdatingResourceGroup;
            }
        }

        /// <summary>
        /// 获取等待更新资源数量。
        /// </summary>
        public int UpdateWaitingCount
        {
            get
            {
                return m_ResourceManager.UpdateWaitingCount;
            }
        }

        /// <summary>
        /// 获取使用时下载的等待更新资源数量。
        /// </summary>
        public int UpdateWaitingWhilePlayingCount
        {
            get
            {
                return m_ResourceManager.UpdateWaitingWhilePlayingCount;
            }
        }

        /// <summary>
        /// 获取候选更新资源数量。
        /// </summary>
        public int UpdateCandidateCount
        {
            get
            {
                return m_ResourceManager.UpdateCandidateCount;
            }
        }

        /// <summary>
        /// 获取加载资源代理总数量。
        /// </summary>
        public int LoadTotalAgentCount
        {
            get
            {
                return m_ResourceManager.LoadTotalAgentCount;
            }
        }

        /// <summary>
        /// 获取可用加载资源代理数量。
        /// </summary>
        public int LoadFreeAgentCount
        {
            get
            {
                return m_ResourceManager.LoadFreeAgentCount;
            }
        }

        /// <summary>
        /// 获取工作中加载资源代理数量。
        /// </summary>
        public int LoadWorkingAgentCount
        {
            get
            {
                return m_ResourceManager.LoadWorkingAgentCount;
            }
        }

        /// <summary>
        /// 获取等待加载资源任务数量。
        /// </summary>
        public int LoadWaitingTaskCount
        {
            get
            {
                return m_ResourceManager.LoadWaitingTaskCount;
            }
        }

        /// <summary>
        /// 获取或设置资源对象池自动释放可释放对象的间隔秒数。
        /// </summary>
        public float AssetAutoReleaseInterval
        {
            get
            {
                return m_ResourceManager.AssetAutoReleaseInterval;
            }
            set
            {
                m_ResourceManager.AssetAutoReleaseInterval = value;
            }
        }

        /// <summary>
        /// 获取或设置资源对象池的容量。
        /// </summary>
        public int AssetCapacity
        {
            get
            {
                return m_ResourceManager.AssetCapacity;
            }
            set
            {
                m_ResourceManager.AssetCapacity = value;
            }
        }

        /// <summary>
        /// 获取或设置资源对象池对象过期秒数。
        /// </summary>
        public float AssetExpireTime
        {
            get
            {
                return m_ResourceManager.AssetExpireTime;
            }
            set
            {
                m_ResourceManager.AssetExpireTime = value;
            }
        }

        /// <summary>
        /// 获取或设置资源对象池的优先级。
        /// </summary>
        public int AssetPriority
        {
            get
            {
                return m_ResourceManager.AssetPriority;
            }
            set
            {
                m_ResourceManager.AssetPriority = value;
            }
        }

        /// <summary>
        /// 获取或设置资源对象池自动释放可释放对象的间隔秒数。
        /// </summary>
        public float ResourceAutoReleaseInterval
        {
            get
            {
                return m_ResourceManager.ResourceAutoReleaseInterval;
            }
            set
            {
                m_ResourceManager.ResourceAutoReleaseInterval = value;
            }
        }

        /// <summary>
        /// 获取或设置资源对象池的容量。
        /// </summary>
        public int ResourceCapacity
        {
            get
            {
                return m_ResourceManager.ResourceCapacity;
            }
            set
            {
                m_ResourceManager.ResourceCapacity = value;
            }
        }

        /// <summary>
        /// 获取或设置资源对象池对象过期秒数。
        /// </summary>
        public float ResourceExpireTime
        {
            get
            {
                return m_ResourceManager.ResourceExpireTime;
            }
            set
            {
                m_ResourceManager.ResourceExpireTime = value;
            }
        }

        /// <summary>
        /// 获取或设置资源对象池的优先级。
        /// </summary>
        public int ResourcePriority
        {
            get
            {
                return m_ResourceManager.ResourcePriority;
            }
            set
            {
                m_ResourceManager.ResourcePriority = value;
            }
        }

        /// <summary>
        /// 资源模块的已知限制（与上游的差异）。
        /// </summary>
        public static IReadOnlyList<string> Limitations
        {
            get
            {
                return ResourceLimitations.GetAll();
            }
        }

        /// <summary>
        /// 获取游戏框架组件初始化。
        /// </summary>
        protected override void OnGameFrameworkComponentInit()
        {
            m_EventComponent = GameEntry.GetComponent<EventComponent>();

            m_ResourceManager = new GodotResourceManager();
            m_ResourceManager.DevFallbackToResPath = m_DevFallbackToResPath;
            m_ResourceManager.SetManifestFileName(m_ManifestFileName);
            m_ResourceManager.SetReadOnlyPath(string.IsNullOrEmpty(m_ReadOnlyPath) ? PathUtil.ReadOnlyPath : m_ReadOnlyPath);
            m_ResourceManager.SetReadWritePath(string.IsNullOrEmpty(m_ReadWritePath) ? PathUtil.ReadWritePath : m_ReadWritePath);
            m_ResourceManager.SetResourceMode(m_ResourceMode);

            if (!string.IsNullOrEmpty(m_UpdatePrefixUri))
            {
                m_ResourceManager.UpdatePrefixUri = m_UpdatePrefixUri;
            }

            m_ResourceManager.UpdateRetryCount = m_UpdateRetryCount;
            m_ResourceManager.SetLoadTotalAgentCount(m_LoadTotalAgentCount);

            m_ResourceManager.AssetAutoReleaseInterval = m_AssetAutoReleaseInterval;
            m_ResourceManager.AssetCapacity = m_AssetCapacity;
            m_ResourceManager.AssetExpireTime = m_AssetExpireTime;
            m_ResourceManager.AssetPriority = m_AssetPriority;

            m_ResourceManager.ResourceAutoReleaseInterval = m_ResourceAutoReleaseInterval;
            m_ResourceManager.ResourceCapacity = m_ResourceCapacity;
            m_ResourceManager.ResourceExpireTime = m_ResourceExpireTime;
            m_ResourceManager.ResourcePriority = m_ResourcePriority;

            m_ResourceManager.ResourceVerifyStart += OnResourceVerifyStart;
            m_ResourceManager.ResourceVerifySuccess += OnResourceVerifySuccess;
            m_ResourceManager.ResourceVerifyFailure += OnResourceVerifyFailure;
            m_ResourceManager.ResourceApplyStart += OnResourceApplyStart;
            m_ResourceManager.ResourceApplySuccess += OnResourceApplySuccess;
            m_ResourceManager.ResourceApplyFailure += OnResourceApplyFailure;
            m_ResourceManager.ResourceUpdateStart += OnResourceUpdateStart;
            m_ResourceManager.ResourceUpdateChanged += OnResourceUpdateChanged;
            m_ResourceManager.ResourceUpdateSuccess += OnResourceUpdateSuccess;
            m_ResourceManager.ResourceUpdateFailure += OnResourceUpdateFailure;
            m_ResourceManager.ResourceUpdateAllComplete += OnResourceUpdateAllComplete;

            // 对象池 / 文件系统 / 下载管理器按上游的做法注入（允许它们尚未创建）。
            m_ResourceManager.SetObjectPoolManager(GameFrameworkEntry.GetModule<IObjectPoolManager>());
            m_ResourceManager.SetFileSystemManager(GameFrameworkEntry.GetModule<IFileSystemManager>());
            m_ResourceManager.SetDownloadManager(GameFrameworkEntry.GetModule<IDownloadManager>());
            m_ResourceManager.SetResourceHelper(new GodotResourceHelper());
        }

        /// <inheritdoc/>
        public override void _Ready()
        {
            base._Ready();

            if (m_AutoInitResources)
            {
                InitResources(null);
            }
        }

        /// <inheritdoc/>
        public override void _Process(double delta)
        {
            if (m_ResourceManager != null && m_ResourceManager.Initialized)
            {
                m_ResourceManager.Update((float)delta, (float)delta);
            }
        }

        /// <summary>
        /// 初始化资源。
        /// </summary>
        /// <param name="initResourcesCompleteCallback">初始化资源完成时回调函数。</param>
        public void InitResources(InitResourcesCompleteCallback initResourcesCompleteCallback)
        {
            m_ResourceManager.InitResources(initResourcesCompleteCallback);
        }

        /// <summary>
        /// 增加加载资源代理辅助器。
        /// </summary>
        /// <param name="loadResourceAgentHelper">要增加的加载资源代理辅助器。</param>
        public void AddLoadResourceAgentHelper(ILoadResourceAgentHelper loadResourceAgentHelper)
        {
            m_ResourceManager.AddLoadResourceAgentHelper(loadResourceAgentHelper);
        }

        /// <summary>
        /// 设置当前变体。
        /// </summary>
        /// <param name="currentVariant">要设置的当前变体。</param>
        public void SetCurrentVariant(string currentVariant)
        {
            m_ResourceManager.SetCurrentVariant(currentVariant);
        }

        /// <summary>
        /// 设置解密资源回调函数。
        /// </summary>
        /// <param name="decryptResourceCallback">要设置的解密资源回调函数。</param>
        public void SetDecryptResourceCallback(DecryptResourceCallback decryptResourceCallback)
        {
            m_ResourceManager.SetDecryptResourceCallback(decryptResourceCallback);
        }

        /// <summary>
        /// 检查是否存在资源。
        /// </summary>
        /// <param name="assetName">要检查的资源名称。</param>
        /// <returns>是否存在资源。</returns>
        public HasAssetResult HasAsset(string assetName)
        {
            return m_ResourceManager.HasAsset(assetName);
        }

        /// <summary>
        /// 获取二进制资源的实际路径。
        /// </summary>
        /// <param name="binaryAssetName">要获取实际路径的二进制资源名称。</param>
        /// <returns>二进制资源的实际路径。</returns>
        public string GetBinaryPath(string binaryAssetName)
        {
            return m_ResourceManager.GetBinaryPath(binaryAssetName);
        }

        /// <summary>
        /// 获取二进制资源的实际路径。
        /// </summary>
        /// <param name="binaryAssetName">要获取实际路径的二进制资源名称。</param>
        /// <param name="storageInReadOnly">是否存储在只读区。</param>
        /// <param name="storageInFileSystem">是否存储在文件系统。</param>
        /// <param name="relativePath">相对路径。</param>
        /// <param name="fileName">文件名。</param>
        /// <returns>是否获取成功。</returns>
        public bool GetBinaryPath(string binaryAssetName, out bool storageInReadOnly, out bool storageInFileSystem, out string relativePath, out string fileName)
        {
            return m_ResourceManager.GetBinaryPath(binaryAssetName, out storageInReadOnly, out storageInFileSystem, out relativePath, out fileName);
        }

        /// <summary>
        /// 获取二进制资源的长度。
        /// </summary>
        /// <param name="binaryAssetName">要获取长度的二进制资源名称。</param>
        /// <returns>二进制资源的长度。</returns>
        public int GetBinaryLength(string binaryAssetName)
        {
            return m_ResourceManager.GetBinaryLength(binaryAssetName);
        }

        /// <summary>
        /// 加载资源。
        /// </summary>
        /// <param name="assetName">要加载的资源名称。</param>
        /// <param name="loadAssetCallbacks">加载资源回调函数集。</param>
        public void LoadAsset(string assetName, LoadAssetCallbacks loadAssetCallbacks)
        {
            m_ResourceManager.LoadAsset(assetName, loadAssetCallbacks);
        }

        /// <summary>
        /// 加载资源。
        /// </summary>
        /// <param name="assetName">要加载的资源名称。</param>
        /// <param name="loadAssetCallbacks">加载资源回调函数集。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void LoadAsset(string assetName, LoadAssetCallbacks loadAssetCallbacks, object userData)
        {
            m_ResourceManager.LoadAsset(assetName, loadAssetCallbacks, userData);
        }

        /// <summary>
        /// 加载资源。
        /// </summary>
        /// <param name="assetName">要加载的资源名称。</param>
        /// <param name="assetType">要加载的资源类型。</param>
        /// <param name="loadAssetCallbacks">加载资源回调函数集。</param>
        public void LoadAsset(string assetName, Type assetType, LoadAssetCallbacks loadAssetCallbacks)
        {
            m_ResourceManager.LoadAsset(assetName, assetType, loadAssetCallbacks);
        }

        /// <summary>
        /// 加载资源。
        /// </summary>
        /// <param name="assetName">要加载的资源名称。</param>
        /// <param name="assetType">要加载的资源类型。</param>
        /// <param name="loadAssetCallbacks">加载资源回调函数集。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void LoadAsset(string assetName, Type assetType, LoadAssetCallbacks loadAssetCallbacks, object userData)
        {
            m_ResourceManager.LoadAsset(assetName, assetType, loadAssetCallbacks, userData);
        }

        /// <summary>
        /// 加载资源。
        /// </summary>
        /// <param name="assetName">要加载的资源名称。</param>
        /// <param name="priority">加载资源优先级。</param>
        /// <param name="loadAssetCallbacks">加载资源回调函数集。</param>
        public void LoadAsset(string assetName, int priority, LoadAssetCallbacks loadAssetCallbacks)
        {
            m_ResourceManager.LoadAsset(assetName, priority, loadAssetCallbacks);
        }

        /// <summary>
        /// 加载资源。
        /// </summary>
        /// <param name="assetName">要加载的资源名称。</param>
        /// <param name="priority">加载资源优先级。</param>
        /// <param name="loadAssetCallbacks">加载资源回调函数集。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void LoadAsset(string assetName, int priority, LoadAssetCallbacks loadAssetCallbacks, object userData)
        {
            m_ResourceManager.LoadAsset(assetName, priority, loadAssetCallbacks, userData);
        }

        /// <summary>
        /// 加载资源。
        /// </summary>
        /// <param name="assetName">要加载的资源名称。</param>
        /// <param name="assetType">要加载的资源类型。</param>
        /// <param name="priority">加载资源优先级。</param>
        /// <param name="loadAssetCallbacks">加载资源回调函数集。</param>
        public void LoadAsset(string assetName, Type assetType, int priority, LoadAssetCallbacks loadAssetCallbacks)
        {
            m_ResourceManager.LoadAsset(assetName, assetType, priority, loadAssetCallbacks);
        }

        /// <summary>
        /// 加载资源。
        /// </summary>
        /// <param name="assetName">要加载的资源名称。</param>
        /// <param name="assetType">要加载的资源类型。</param>
        /// <param name="priority">加载资源优先级。</param>
        /// <param name="loadAssetCallbacks">加载资源回调函数集。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void LoadAsset(string assetName, Type assetType, int priority, LoadAssetCallbacks loadAssetCallbacks, object userData)
        {
            m_ResourceManager.LoadAsset(assetName, assetType, priority, loadAssetCallbacks, userData);
        }

        /// <summary>
        /// 卸载资源。
        /// </summary>
        /// <param name="asset">要卸载的资源。</param>
        public void UnloadAsset(object asset)
        {
            m_ResourceManager.UnloadAsset(asset);
        }

        /// <summary>
        /// 加载二进制资源。
        /// </summary>
        /// <param name="binaryAssetName">要加载的二进制资源名称。</param>
        /// <param name="loadBinaryCallbacks">加载二进制资源回调函数集。</param>
        public void LoadBinary(string binaryAssetName, LoadBinaryCallbacks loadBinaryCallbacks)
        {
            m_ResourceManager.LoadBinary(binaryAssetName, loadBinaryCallbacks);
        }

        /// <summary>
        /// 加载二进制资源。
        /// </summary>
        /// <param name="binaryAssetName">要加载的二进制资源名称。</param>
        /// <param name="loadBinaryCallbacks">加载二进制资源回调函数集。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void LoadBinary(string binaryAssetName, LoadBinaryCallbacks loadBinaryCallbacks, object userData)
        {
            m_ResourceManager.LoadBinary(binaryAssetName, loadBinaryCallbacks, userData);
        }

        /// <summary>
        /// 从文件系统中加载二进制资源。
        /// </summary>
        /// <param name="binaryAssetName">要加载的二进制资源名称。</param>
        /// <returns>二进制资源的数据。</returns>
        public byte[] LoadBinaryFromFileSystem(string binaryAssetName)
        {
            return m_ResourceManager.LoadBinaryFromFileSystem(binaryAssetName);
        }

        /// <summary>
        /// 从文件系统中加载二进制资源。
        /// </summary>
        /// <param name="binaryAssetName">要加载的二进制资源名称。</param>
        /// <param name="buffer">数据缓冲区。</param>
        /// <returns>写入缓冲区的字节数。</returns>
        public int LoadBinaryFromFileSystem(string binaryAssetName, byte[] buffer)
        {
            return m_ResourceManager.LoadBinaryFromFileSystem(binaryAssetName, buffer);
        }

        /// <summary>
        /// 从文件系统中加载二进制资源片段。
        /// </summary>
        /// <param name="binaryAssetName">要加载的二进制资源名称。</param>
        /// <param name="length">要加载的数据长度。</param>
        /// <returns>二进制资源的数据。</returns>
        public byte[] LoadBinarySegmentFromFileSystem(string binaryAssetName, int length)
        {
            return m_ResourceManager.LoadBinarySegmentFromFileSystem(binaryAssetName, length);
        }

        /// <summary>
        /// 从文件系统中加载二进制资源片段。
        /// </summary>
        /// <param name="binaryAssetName">要加载的二进制资源名称。</param>
        /// <param name="offset">数据偏移。</param>
        /// <param name="length">要加载的数据长度。</param>
        /// <returns>二进制资源的数据。</returns>
        public byte[] LoadBinarySegmentFromFileSystem(string binaryAssetName, int offset, int length)
        {
            return m_ResourceManager.LoadBinarySegmentFromFileSystem(binaryAssetName, offset, length);
        }

        /// <summary>
        /// 加载场景。
        /// </summary>
        /// <param name="sceneAssetName">要加载的场景资源名称。</param>
        /// <param name="loadSceneCallbacks">加载场景回调函数集。</param>
        public void LoadScene(string sceneAssetName, LoadSceneCallbacks loadSceneCallbacks)
        {
            m_ResourceManager.LoadScene(sceneAssetName, loadSceneCallbacks);
        }

        /// <summary>
        /// 加载场景。
        /// </summary>
        /// <param name="sceneAssetName">要加载的场景资源名称。</param>
        /// <param name="loadSceneCallbacks">加载场景回调函数集。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void LoadScene(string sceneAssetName, LoadSceneCallbacks loadSceneCallbacks, object userData)
        {
            m_ResourceManager.LoadScene(sceneAssetName, loadSceneCallbacks, userData);
        }

        /// <summary>
        /// 卸载场景。
        /// </summary>
        /// <param name="sceneAssetName">要卸载的场景资源名称。</param>
        /// <param name="unloadSceneCallbacks">卸载场景回调函数集。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void UnloadScene(string sceneAssetName, UnloadSceneCallbacks unloadSceneCallbacks, object userData)
        {
            m_ResourceManager.UnloadScene(sceneAssetName, unloadSceneCallbacks, userData);
        }

        /// <summary>
        /// 获取资源组。
        /// </summary>
        /// <param name="resourceGroupName">资源组名称。</param>
        /// <returns>资源组。</returns>
        public IResourceGroup GetResourceGroup(string resourceGroupName)
        {
            return m_ResourceManager.GetResourceGroup(resourceGroupName);
        }

        /// <summary>
        /// 获取默认资源组。
        /// </summary>
        /// <returns>默认资源组。</returns>
        public IResourceGroup GetResourceGroup()
        {
            return m_ResourceManager.GetResourceGroup();
        }

        /// <summary>
        /// 获取所有资源组。
        /// </summary>
        /// <returns>所有资源组。</returns>
        public IResourceGroup[] GetAllResourceGroups()
        {
            return m_ResourceManager.GetAllResourceGroups();
        }

        /// <summary>
        /// 获取资源组集合。
        /// </summary>
        /// <param name="resourceGroupNames">资源组名称集合。</param>
        /// <returns>资源组集合。</returns>
        public IResourceGroupCollection GetResourceGroupCollection(params string[] resourceGroupNames)
        {
            return m_ResourceManager.GetResourceGroupCollection(resourceGroupNames);
        }

        /// <summary>
        /// 检查资源版本。
        /// </summary>
        /// <param name="latestInternalResourceVersion">最新的内部资源版本号。</param>
        /// <returns>检查结果。</returns>
        public CheckVersionListResult CheckVersionList(int latestInternalResourceVersion)
        {
            return m_ResourceManager.CheckVersionList(latestInternalResourceVersion);
        }

        /// <summary>
        /// 检查资源。
        /// </summary>
        /// <param name="checkResourcesCompleteCallback">检查资源完成时回调函数。</param>
        public void CheckResources(CheckResourcesCompleteCallback checkResourcesCompleteCallback)
        {
            m_ResourceManager.CheckResources(checkResourcesCompleteCallback);
        }

        /// <summary>
        /// 检查资源。
        /// </summary>
        /// <param name="ignoreOtherVariant">是否忽略其它变体。</param>
        /// <param name="checkResourcesCompleteCallback">检查资源完成时回调函数。</param>
        public void CheckResources(bool ignoreOtherVariant, CheckResourcesCompleteCallback checkResourcesCompleteCallback)
        {
            m_ResourceManager.CheckResources(ignoreOtherVariant, checkResourcesCompleteCallback);
        }

        /// <summary>
        /// 校验资源。
        /// </summary>
        /// <param name="verifyResourceLengthPerFrame">每帧校验资源的长度。</param>
        /// <param name="verifyResourcesCompleteCallback">校验资源完成时回调函数。</param>
        public void VerifyResources(int verifyResourceLengthPerFrame, VerifyResourcesCompleteCallback verifyResourcesCompleteCallback)
        {
            m_ResourceManager.VerifyResources(verifyResourceLengthPerFrame, verifyResourcesCompleteCallback);
        }

        /// <summary>
        /// 校验资源包。
        /// </summary>
        /// <param name="resourcePackPath">资源包路径。</param>
        /// <returns>是否校验成功。</returns>
        public bool VerifyResourcePack(string resourcePackPath)
        {
            return m_ResourceManager.VerifyResourcePack(resourcePackPath);
        }

        /// <summary>
        /// 应用资源。
        /// </summary>
        /// <param name="resourcePackPath">资源包路径。</param>
        /// <param name="applyResourcesCompleteCallback">应用资源完成时回调函数。</param>
        public void ApplyResources(string resourcePackPath, ApplyResourcesCompleteCallback applyResourcesCompleteCallback)
        {
            m_ResourceManager.ApplyResources(resourcePackPath, applyResourcesCompleteCallback);
        }

        /// <summary>
        /// 更新资源版本列表。
        /// </summary>
        /// <param name="versionListLength">版本列表长度。</param>
        /// <param name="versionListHashCode">版本列表哈希值。</param>
        /// <param name="versionListCompressedLength">版本列表压缩长度。</param>
        /// <param name="versionListCompressedHashCode">版本列表压缩哈希值。</param>
        /// <param name="updateVersionListCallbacks">更新版本列表回调函数集。</param>
        public void UpdateVersionList(int versionListLength, int versionListHashCode, int versionListCompressedLength, int versionListCompressedHashCode, UpdateVersionListCallbacks updateVersionListCallbacks)
        {
            m_ResourceManager.UpdateVersionList(versionListLength, versionListHashCode, versionListCompressedLength, versionListCompressedHashCode, updateVersionListCallbacks);
        }

        /// <summary>
        /// 更新资源。
        /// </summary>
        /// <param name="updateResourcesCompleteCallback">更新资源完成时回调函数。</param>
        public void UpdateResources(UpdateResourcesCompleteCallback updateResourcesCompleteCallback)
        {
            m_ResourceManager.UpdateResources(updateResourcesCompleteCallback);
        }

        /// <summary>
        /// 更新资源。
        /// </summary>
        /// <param name="resourceGroupName">资源组名称。</param>
        /// <param name="updateResourcesCompleteCallback">更新资源完成时回调函数。</param>
        public void UpdateResources(string resourceGroupName, UpdateResourcesCompleteCallback updateResourcesCompleteCallback)
        {
            m_ResourceManager.UpdateResources(resourceGroupName, updateResourcesCompleteCallback);
        }

        /// <summary>
        /// 停止更新资源。
        /// </summary>
        public void StopUpdateResources()
        {
            m_ResourceManager.StopUpdateResources();
        }

        /// <summary>
        /// 获取所有加载资源任务信息。
        /// </summary>
        /// <returns>所有加载资源任务信息。</returns>
        public TaskInfo[] GetAllLoadAssetInfos()
        {
            return m_ResourceManager.GetAllLoadAssetInfos();
        }

        /// <summary>
        /// 获取所有加载资源任务信息。
        /// </summary>
        /// <param name="results">所有加载资源任务信息。</param>
        public void GetAllLoadAssetInfos(List<TaskInfo> results)
        {
            m_ResourceManager.GetAllLoadAssetInfos(results);
        }

        private void OnResourceVerifyStart(object sender, ResourceVerifyStartEventArgs e)
        {
            ResourceVerifyStart?.Invoke(this, e);
        }

        private void OnResourceVerifySuccess(object sender, ResourceVerifySuccessEventArgs e)
        {
            ResourceVerifySuccess?.Invoke(this, e);
        }

        private void OnResourceVerifyFailure(object sender, ResourceVerifyFailureEventArgs e)
        {
            ResourceVerifyFailure?.Invoke(this, e);
        }

        private void OnResourceApplyStart(object sender, ResourceApplyStartEventArgs e)
        {
            ResourceApplyStart?.Invoke(this, e);
        }

        private void OnResourceApplySuccess(object sender, ResourceApplySuccessEventArgs e)
        {
            ResourceApplySuccess?.Invoke(this, e);
        }

        private void OnResourceApplyFailure(object sender, ResourceApplyFailureEventArgs e)
        {
            ResourceApplyFailure?.Invoke(this, e);
        }

        private void OnResourceUpdateStart(object sender, ResourceUpdateStartEventArgs e)
        {
            ResourceUpdateStart?.Invoke(this, e);
        }

        private void OnResourceUpdateChanged(object sender, ResourceUpdateChangedEventArgs e)
        {
            ResourceUpdateChanged?.Invoke(this, e);
        }

        private void OnResourceUpdateSuccess(object sender, ResourceUpdateSuccessEventArgs e)
        {
            ResourceUpdateSuccess?.Invoke(this, e);
        }

        private void OnResourceUpdateFailure(object sender, ResourceUpdateFailureEventArgs e)
        {
            ResourceUpdateFailure?.Invoke(this, e);
        }

        private void OnResourceUpdateAllComplete(object sender, ResourceUpdateAllCompleteEventArgs e)
        {
            ResourceUpdateAllComplete?.Invoke(this, e);
        }
    }
}
