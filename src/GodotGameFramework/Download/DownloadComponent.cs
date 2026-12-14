//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using GameFramework;
using GameFramework.Download;
using Godot;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 下载组件。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 公开成员与上游 <c>UnityGameFramework.Runtime.DownloadComponent</c> 对齐；
    /// 上游通过 <c>EventComponent.Fire</c> 抛的事件改为组件上的 C# 事件。
    /// </para>
    /// <para>
    /// 路径：核心库 <c>DownloadManager</c> 内部用 <see cref="FileStream"/> 直接写
    /// <c>{下载路径}.download</c> 临时文件（完成后改名），因此只能用**真实文件系统路径**。
    /// 本组件在 <c>AddDownload</c> 时用 <see cref="PathUtil.ToAbsolutePath"/> 把
    /// <c>res://</c>、<c>user://</c> 解析成绝对路径，并确保目标目录存在；
    /// 传入普通绝对/相对路径时行为不变。
    /// </para>
    /// <para>
    /// 平台限制：Web 导出（WebAssembly）下浏览器不允许直接写本地文件、也无法使用
    /// <c>System.Net.Http</c>，请改用基于 Godot <c>HTTPRequest</c> + <c>FileAccess</c> 的
    /// <see cref="IDownloadAgentHelper"/> 实现（参见 <see cref="HttpDownloadAgentHelper"/> 的说明）。
    /// </para>
    /// </remarks>
    public partial class DownloadComponent : GameFrameworkComponent
    {
        private const int OneMegaBytes = 1024 * 1024;
        private const string DefaultDownloadAgentHelperTypeName = "GodotGameFramework.Runtime.HttpDownloadAgentHelper";

        private IDownloadManager m_DownloadManager = null;
        private readonly List<IDownloadAgentHelper> m_DownloadAgentHelpers = new List<IDownloadAgentHelper>();

        [Export]
        protected NodePath m_InstanceRoot = null;

        [Export]
        protected string m_DownloadAgentHelperTypeName = DefaultDownloadAgentHelperTypeName;

        [Export]
        protected int m_DownloadAgentHelperCount = 3;

        [Export]
        protected float m_Timeout = 30f;

        [Export]
        protected int m_FlushSize = OneMegaBytes;

        [Export]
        protected bool m_ResolveDownloadPath = true;

        /// <summary>
        /// 下载开始事件。
        /// </summary>
        public event EventHandler<DownloadStartEventArgs> DownloadStart;

        /// <summary>
        /// 下载更新事件。
        /// </summary>
        public event EventHandler<DownloadUpdateEventArgs> DownloadUpdate;

        /// <summary>
        /// 下载成功事件。
        /// </summary>
        public event EventHandler<DownloadSuccessEventArgs> DownloadSuccess;

        /// <summary>
        /// 下载失败事件。
        /// </summary>
        public event EventHandler<DownloadFailureEventArgs> DownloadFailure;

        /// <summary>
        /// 获取或设置下载是否被暂停。
        /// </summary>
        public bool Paused
        {
            get
            {
                return m_DownloadManager != null && m_DownloadManager.Paused;
            }
            set
            {
                if (m_DownloadManager != null)
                {
                    m_DownloadManager.Paused = value;
                }
            }
        }

        /// <summary>
        /// 获取下载代理总数量。
        /// </summary>
        public int TotalAgentCount
        {
            get
            {
                return m_DownloadManager != null ? m_DownloadManager.TotalAgentCount : 0;
            }
        }

        /// <summary>
        /// 获取可用下载代理数量。
        /// </summary>
        public int FreeAgentCount
        {
            get
            {
                return m_DownloadManager != null ? m_DownloadManager.FreeAgentCount : 0;
            }
        }

        /// <summary>
        /// 获取工作中下载代理数量。
        /// </summary>
        public int WorkingAgentCount
        {
            get
            {
                return m_DownloadManager != null ? m_DownloadManager.WorkingAgentCount : 0;
            }
        }

        /// <summary>
        /// 获取等待下载任务数量。
        /// </summary>
        public int WaitingTaskCount
        {
            get
            {
                return m_DownloadManager != null ? m_DownloadManager.WaitingTaskCount : 0;
            }
        }

        /// <summary>
        /// 获取或设置下载超时时长，以秒为单位。
        /// </summary>
        public float Timeout
        {
            get
            {
                return m_DownloadManager != null ? m_DownloadManager.Timeout : m_Timeout;
            }
            set
            {
                m_Timeout = value;
                if (m_DownloadManager != null)
                {
                    m_DownloadManager.Timeout = value;
                }
            }
        }

        /// <summary>
        /// 获取或设置将缓冲区写入磁盘的临界大小，仅当开启断点续传时有效。
        /// </summary>
        public int FlushSize
        {
            get
            {
                return m_DownloadManager != null ? m_DownloadManager.FlushSize : m_FlushSize;
            }
            set
            {
                m_FlushSize = value;
                if (m_DownloadManager != null)
                {
                    m_DownloadManager.FlushSize = value;
                }
            }
        }

        /// <summary>
        /// 获取当前下载速度。
        /// </summary>
        public float CurrentSpeed
        {
            get
            {
                return m_DownloadManager != null ? m_DownloadManager.CurrentSpeed : 0f;
            }
        }

        /// <summary>
        /// 获取本组件登记的下载代理辅助器数量。
        /// </summary>
        public int DownloadAgentHelperCount
        {
            get
            {
                return m_DownloadAgentHelpers.Count;
            }
        }

        /// <summary>
        /// 获取或设置是否把 <c>res://</c>/<c>user://</c> 下载路径解析成真实绝对路径（默认开启）。
        /// </summary>
        /// <remarks>
        /// 关闭后请自行保证传入的是核心库可用的真实文件系统路径（核心库用 <see cref="FileStream"/> 落盘）。
        /// </remarks>
        public bool ResolveDownloadPath
        {
            get
            {
                return m_ResolveDownloadPath;
            }
            set
            {
                m_ResolveDownloadPath = value;
            }
        }

        /// <summary>
        /// 游戏框架组件初始化。
        /// </summary>
        protected override void OnGameFrameworkComponentInit()
        {
            m_DownloadManager = GameFrameworkEntry.GetModule<IDownloadManager>();
            if (m_DownloadManager == null)
            {
                Log.Fatal("Download manager is invalid.");
                return;
            }

            m_DownloadManager.Timeout = m_Timeout;
            m_DownloadManager.FlushSize = m_FlushSize;
            m_DownloadManager.DownloadStart += OnDownloadStart;
            m_DownloadManager.DownloadUpdate += OnDownloadUpdate;
            m_DownloadManager.DownloadSuccess += OnDownloadSuccess;
            m_DownloadManager.DownloadFailure += OnDownloadFailure;

            CreateDownloadAgentHelpers();
        }

        /// <inheritdoc/>
        public override void _ExitTree()
        {
            if (m_DownloadManager != null)
            {
                m_DownloadManager.DownloadStart -= OnDownloadStart;
                m_DownloadManager.DownloadUpdate -= OnDownloadUpdate;
                m_DownloadManager.DownloadSuccess -= OnDownloadSuccess;
                m_DownloadManager.DownloadFailure -= OnDownloadFailure;
            }

            for (int i = m_DownloadAgentHelpers.Count - 1; i >= 0; i--)
            {
                ReleaseDownloadAgentHelper(m_DownloadAgentHelpers[i]);
            }

            m_DownloadAgentHelpers.Clear();
            base._ExitTree();
        }

        /// <summary>
        /// 增加下载代理辅助器。
        /// </summary>
        /// <param name="downloadAgentHelper">要增加的下载代理辅助器。</param>
        public void AddDownloadAgentHelper(IDownloadAgentHelper downloadAgentHelper)
        {
            if (downloadAgentHelper == null)
            {
                Log.Error("Download agent helper is invalid.");
                return;
            }

            if (m_DownloadManager == null)
            {
                Log.Fatal("Download manager is invalid.");
                return;
            }

            m_DownloadManager.AddDownloadAgentHelper(downloadAgentHelper);
            m_DownloadAgentHelpers.Add(downloadAgentHelper);
        }

        /// <summary>
        /// 移除下载代理辅助器。
        /// </summary>
        /// <param name="downloadAgentHelper">要移除的下载代理辅助器。</param>
        /// <returns>是否移除成功。</returns>
        /// <remarks>
        /// 限制：核心库 <see cref="IDownloadManager"/> 没有“移除代理”的接口，
        /// 代理槽位会保留到框架关闭；本方法只能把辅助器从组件登记表移除并释放其资源，
        /// 该辅助器上尚未完成的下载会随之中断（由核心库回调失败）。
        /// </remarks>
        public bool RemoveDownloadAgentHelper(IDownloadAgentHelper downloadAgentHelper)
        {
            if (downloadAgentHelper == null)
            {
                return false;
            }

            if (!m_DownloadAgentHelpers.Remove(downloadAgentHelper))
            {
                return false;
            }

            ReleaseDownloadAgentHelper(downloadAgentHelper);
            Log.Warning("Download agent helper removed from component, but the core download manager keeps the agent slot until shutdown.");
            return true;
        }

        /// <summary>
        /// 获取本组件登记的所有下载代理辅助器。
        /// </summary>
        /// <returns>所有下载代理辅助器。</returns>
        public IDownloadAgentHelper[] GetAllDownloadAgentHelpers()
        {
            return m_DownloadAgentHelpers.ToArray();
        }

        /// <summary>
        /// 根据下载任务的序列编号获取下载任务的信息。
        /// </summary>
        /// <param name="serialId">要获取信息的下载任务的序列编号。</param>
        /// <returns>下载任务的信息。</returns>
        public TaskInfo GetDownloadInfo(int serialId)
        {
            return m_DownloadManager.GetDownloadInfo(serialId);
        }

        /// <summary>
        /// 根据下载任务的标签获取下载任务的信息。
        /// </summary>
        /// <param name="tag">要获取信息的下载任务的标签。</param>
        /// <returns>下载任务的信息。</returns>
        public TaskInfo[] GetDownloadInfos(string tag)
        {
            return m_DownloadManager.GetDownloadInfos(tag);
        }

        /// <summary>
        /// 根据下载任务的标签获取下载任务的信息。
        /// </summary>
        /// <param name="tag">要获取信息的下载任务的标签。</param>
        /// <param name="results">下载任务的信息。</param>
        public void GetDownloadInfos(string tag, List<TaskInfo> results)
        {
            m_DownloadManager.GetDownloadInfos(tag, results);
        }

        /// <summary>
        /// 获取所有下载任务的信息。
        /// </summary>
        /// <returns>所有下载任务的信息。</returns>
        public TaskInfo[] GetAllDownloadInfos()
        {
            return m_DownloadManager.GetAllDownloadInfos();
        }

        /// <summary>
        /// 获取所有下载任务的信息。
        /// </summary>
        /// <param name="results">所有下载任务的信息。</param>
        public void GetAllDownloadInfos(List<TaskInfo> results)
        {
            m_DownloadManager.GetAllDownloadInfos(results);
        }

        /// <summary>
        /// 增加下载任务。
        /// </summary>
        /// <param name="downloadPath">下载后存放路径。</param>
        /// <param name="downloadUri">原始下载地址。</param>
        /// <returns>新增下载任务的序列编号。</returns>
        public int AddDownload(string downloadPath, string downloadUri)
        {
            return AddDownloadCore(downloadPath, downloadUri, null, 0, null);
        }

        /// <summary>
        /// 增加下载任务。
        /// </summary>
        /// <param name="downloadPath">下载后存放路径。</param>
        /// <param name="downloadUri">原始下载地址。</param>
        /// <param name="tag">下载任务的标签。</param>
        /// <returns>新增下载任务的序列编号。</returns>
        public int AddDownload(string downloadPath, string downloadUri, string tag)
        {
            return AddDownloadCore(downloadPath, downloadUri, tag, 0, null);
        }

        /// <summary>
        /// 增加下载任务。
        /// </summary>
        /// <param name="downloadPath">下载后存放路径。</param>
        /// <param name="downloadUri">原始下载地址。</param>
        /// <param name="priority">下载任务的优先级。</param>
        /// <returns>新增下载任务的序列编号。</returns>
        public int AddDownload(string downloadPath, string downloadUri, int priority)
        {
            return AddDownloadCore(downloadPath, downloadUri, null, priority, null);
        }

        /// <summary>
        /// 增加下载任务。
        /// </summary>
        /// <param name="downloadPath">下载后存放路径。</param>
        /// <param name="downloadUri">原始下载地址。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>新增下载任务的序列编号。</returns>
        public int AddDownload(string downloadPath, string downloadUri, object userData)
        {
            return AddDownloadCore(downloadPath, downloadUri, null, 0, userData);
        }

        /// <summary>
        /// 增加下载任务。
        /// </summary>
        /// <param name="downloadPath">下载后存放路径。</param>
        /// <param name="downloadUri">原始下载地址。</param>
        /// <param name="tag">下载任务的标签。</param>
        /// <param name="priority">下载任务的优先级。</param>
        /// <returns>新增下载任务的序列编号。</returns>
        public int AddDownload(string downloadPath, string downloadUri, string tag, int priority)
        {
            return AddDownloadCore(downloadPath, downloadUri, tag, priority, null);
        }

        /// <summary>
        /// 增加下载任务。
        /// </summary>
        /// <param name="downloadPath">下载后存放路径。</param>
        /// <param name="downloadUri">原始下载地址。</param>
        /// <param name="tag">下载任务的标签。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>新增下载任务的序列编号。</returns>
        public int AddDownload(string downloadPath, string downloadUri, string tag, object userData)
        {
            return AddDownloadCore(downloadPath, downloadUri, tag, 0, userData);
        }

        /// <summary>
        /// 增加下载任务。
        /// </summary>
        /// <param name="downloadPath">下载后存放路径。</param>
        /// <param name="downloadUri">原始下载地址。</param>
        /// <param name="priority">下载任务的优先级。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>新增下载任务的序列编号。</returns>
        public int AddDownload(string downloadPath, string downloadUri, int priority, object userData)
        {
            return AddDownloadCore(downloadPath, downloadUri, null, priority, userData);
        }

        /// <summary>
        /// 增加下载任务。
        /// </summary>
        /// <param name="downloadPath">下载后存放路径。</param>
        /// <param name="downloadUri">原始下载地址。</param>
        /// <param name="tag">下载任务的标签。</param>
        /// <param name="priority">下载任务的优先级。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>新增下载任务的序列编号。</returns>
        public int AddDownload(string downloadPath, string downloadUri, string tag, int priority, object userData)
        {
            return AddDownloadCore(downloadPath, downloadUri, tag, priority, userData);
        }

        /// <summary>
        /// 根据下载任务的序列编号移除下载任务。
        /// </summary>
        /// <param name="serialId">要移除下载任务的序列编号。</param>
        /// <returns>是否移除下载任务成功。</returns>
        public bool RemoveDownload(int serialId)
        {
            return m_DownloadManager.RemoveDownload(serialId);
        }

        /// <summary>
        /// 根据下载任务的标签移除下载任务。
        /// </summary>
        /// <param name="tag">要移除下载任务的标签。</param>
        /// <returns>移除下载任务的数量。</returns>
        public int RemoveDownloads(string tag)
        {
            return m_DownloadManager.RemoveDownloads(tag);
        }

        /// <summary>
        /// 移除所有下载任务。
        /// </summary>
        /// <returns>移除下载任务的数量。</returns>
        public int RemoveAllDownloads()
        {
            return m_DownloadManager.RemoveAllDownloads();
        }

        private int AddDownloadCore(string downloadPath, string downloadUri, string tag, int priority, object userData)
        {
            if (m_DownloadManager == null)
            {
                Log.Fatal("Download manager is invalid.");
                return 0;
            }

            if (string.IsNullOrEmpty(downloadPath))
            {
                throw new GameFrameworkException("Download path is invalid.");
            }

            return m_DownloadManager.AddDownload(ResolvePath(downloadPath), downloadUri, tag, priority, userData);
        }

        private string ResolvePath(string downloadPath)
        {
            if (!m_ResolveDownloadPath)
            {
                return downloadPath;
            }

            string absolutePath = PathUtil.ToAbsolutePath(downloadPath);
            string directory = System.IO.Path.GetDirectoryName(absolutePath);
            if (!string.IsNullOrEmpty(directory) && !PathUtil.EnsureDirectory(directory))
            {
                Log.Warning("Can not ensure download directory '{0}'.", directory);
            }

            return absolutePath;
        }

        private void CreateDownloadAgentHelpers()
        {
            int count = m_DownloadAgentHelperCount > 0 ? m_DownloadAgentHelperCount : 1;
            for (int i = 0; i < count; i++)
            {
                CreateDownloadAgentHelper(i);
            }
        }

        private void CreateDownloadAgentHelper(int index)
        {
            DownloadAgentHelperBase downloadAgentHelper = CreateDownloadAgentHelperInstance(m_DownloadAgentHelperTypeName);
            if (downloadAgentHelper == null)
            {
                Log.Error("Can not create download agent helper.");
                return;
            }

            downloadAgentHelper.Name = Utility.Text.Format("DownloadAgentHelper-{0}", index);
            AddDownloadAgentHelper(downloadAgentHelper);
            GetInstanceRoot().AddChild(downloadAgentHelper);
        }

        private DownloadAgentHelperBase CreateDownloadAgentHelperInstance(string typeName)
        {
            if (string.IsNullOrEmpty(typeName))
            {
                typeName = DefaultDownloadAgentHelperTypeName;
            }

            Type type = Type.GetType(typeName);
            if (type == null)
            {
                type = typeof(DownloadAgentHelperBase).Assembly.GetType(typeName);
            }

            if (type == null)
            {
                Log.Error("Can not find download agent helper type '{0}'.", typeName);
                return null;
            }

            if (!typeof(DownloadAgentHelperBase).IsAssignableFrom(type))
            {
                Log.Error("Download agent helper type '{0}' is invalid.", typeName);
                return null;
            }

            try
            {
                return (DownloadAgentHelperBase)Activator.CreateInstance(type);
            }
            catch (Exception exception)
            {
                Log.Error("Can not create download agent helper '{0}': {1}", typeName, exception);
                return null;
            }
        }

        private Node GetInstanceRoot()
        {
            if (m_InstanceRoot != null && !m_InstanceRoot.IsEmpty)
            {
                Node instanceRoot = GetNodeOrNull<Node>(m_InstanceRoot);
                if (instanceRoot != null)
                {
                    return instanceRoot;
                }

                Log.Warning("Download agent helper instance root '{0}' is invalid, fallback to the component itself.", m_InstanceRoot);
            }

            return this;
        }

        private void ReleaseDownloadAgentHelper(IDownloadAgentHelper downloadAgentHelper)
        {
            DownloadAgentHelperBase downloadAgentHelperBase = downloadAgentHelper as DownloadAgentHelperBase;
            if (downloadAgentHelperBase != null)
            {
                downloadAgentHelperBase.Shutdown();
            }

            Node node = downloadAgentHelper as Node;
            if (node != null && IsInstanceValid(node) && !node.IsQueuedForDeletion())
            {
                node.QueueFree();
            }
        }

        private void OnDownloadStart(object sender, GameFramework.Download.DownloadStartEventArgs e)
        {
            EventHandler<DownloadStartEventArgs> handler = DownloadStart;
            if (handler == null)
            {
                return;
            }

            DownloadStartEventArgs eventArgs = DownloadStartEventArgs.Create(e);
            try
            {
                handler(this, eventArgs);
            }
            finally
            {
                ReferencePool.Release(eventArgs);
            }
        }

        private void OnDownloadUpdate(object sender, GameFramework.Download.DownloadUpdateEventArgs e)
        {
            EventHandler<DownloadUpdateEventArgs> handler = DownloadUpdate;
            if (handler == null)
            {
                return;
            }

            DownloadUpdateEventArgs eventArgs = DownloadUpdateEventArgs.Create(e);
            try
            {
                handler(this, eventArgs);
            }
            finally
            {
                ReferencePool.Release(eventArgs);
            }
        }

        private void OnDownloadSuccess(object sender, GameFramework.Download.DownloadSuccessEventArgs e)
        {
            EventHandler<DownloadSuccessEventArgs> handler = DownloadSuccess;
            if (handler == null)
            {
                return;
            }

            DownloadSuccessEventArgs eventArgs = DownloadSuccessEventArgs.Create(e);
            try
            {
                handler(this, eventArgs);
            }
            finally
            {
                ReferencePool.Release(eventArgs);
            }
        }

        private void OnDownloadFailure(object sender, GameFramework.Download.DownloadFailureEventArgs e)
        {
            Log.Warning("Download failure, download serial id '{0}', download path '{1}', download uri '{2}', error message '{3}'.", e.SerialId, e.DownloadPath, e.DownloadUri, e.ErrorMessage);

            EventHandler<DownloadFailureEventArgs> handler = DownloadFailure;
            if (handler == null)
            {
                return;
            }

            DownloadFailureEventArgs eventArgs = DownloadFailureEventArgs.Create(e);
            try
            {
                handler(this, eventArgs);
            }
            finally
            {
                ReferencePool.Release(eventArgs);
            }
        }
    }
}
