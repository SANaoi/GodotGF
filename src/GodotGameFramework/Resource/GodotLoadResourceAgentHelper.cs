//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.FileSystem;
using GameFramework.Resource;
using Godot;
using System;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 加载资源代理辅助器（Godot 实现）。
    /// </summary>
    /// <remarks>
    /// 上游 <c>DefaultLoadResourceAgentHelper</c> 的职责是“把 AssetBundle 读成字节 → 解析成 Asset”。
    /// Godot 的等价流程只有两步：
    /// <list type="number">
    /// <item><see cref="ReadFile(string)"/>：<c>ResourceLoader.LoadThreadedRequest</c> 提交后台加载请求（不阻塞主线程）；</item>
    /// <item><see cref="Poll"/>：主线程每帧 <c>LoadThreadedGetStatus</c> 轮询进度，完成后 <c>LoadThreadedGet</c> 取回资源，
    ///       抛 <see cref="LoadResourceAgentHelperReadFileComplete"/>；代理再调用
    ///       <see cref="LoadAsset"/>，本类抛出 <see cref="LoadResourceAgentHelperLoadComplete"/>。</item>
    /// </list>
    /// 与上游的差异：
    /// <list type="bullet">
    /// <item>没有“从字节解析资源”的通用 API（<c>ParseBytes</c> 会返回明确的错误，见
    ///       <see cref="ResourceLimitations.NoAssetBundle"/>），所以字节加载路径只用于二进制资源；</item>
    /// <item>Godot 没有取消后台加载的 API：<see cref="Reset"/> 只丢弃状态，已提交的请求会自然结束。</item>
    /// </list>
    /// 一个实例同一时间只处理一个请求（与上游“一个代理一个任务”一致）。
    /// </remarks>
    public sealed partial class GodotLoadResourceAgentHelper : ILoadResourceAgentHelper, IGodotLoadResourceAgentPoller
    {
        private enum HelperState : byte
        {
            /// <summary>空闲。</summary>
            Idle = 0,

            /// <summary>已提交 LoadThreadedRequest，等待后台加载完成。</summary>
            ReadingFile,

            /// <summary>等待 Poll 读取字节。</summary>
            ReadingBytes,

            /// <summary>资源已取回，等待代理调用 LoadAsset。</summary>
            WaitLoadAsset,
        }

        private HelperState m_State = HelperState.Idle;
        private string m_Path;
        private Resource m_Resource;
        private float m_Progress;

        /// <summary>
        /// 加载资源代理辅助器异步加载资源更新事件。
        /// </summary>
        public event EventHandler<LoadResourceAgentHelperUpdateEventArgs> LoadResourceAgentHelperUpdate;

        /// <summary>
        /// 加载资源代理辅助器异步读取资源文件完成事件。
        /// </summary>
        public event EventHandler<LoadResourceAgentHelperReadFileCompleteEventArgs> LoadResourceAgentHelperReadFileComplete;

        /// <summary>
        /// 加载资源代理辅助器异步读取资源二进制流完成事件。
        /// </summary>
        public event EventHandler<LoadResourceAgentHelperReadBytesCompleteEventArgs> LoadResourceAgentHelperReadBytesComplete;

        /// <summary>
        /// 加载资源代理辅助器异步将资源二进制流转换为加载对象完成事件。
        /// </summary>
        public event EventHandler<LoadResourceAgentHelperParseBytesCompleteEventArgs> LoadResourceAgentHelperParseBytesComplete;

        /// <summary>
        /// 加载资源代理辅助器异步加载资源完成事件。
        /// </summary>
        public event EventHandler<LoadResourceAgentHelperLoadCompleteEventArgs> LoadResourceAgentHelperLoadComplete;

        /// <summary>
        /// 加载资源代理辅助器错误事件。
        /// </summary>
        public event EventHandler<LoadResourceAgentHelperErrorEventArgs> LoadResourceAgentHelperError;

        /// <summary>
        /// 获取辅助器是否正在工作。
        /// </summary>
        public bool Working
        {
            get
            {
                return m_State != HelperState.Idle;
            }
        }

        /// <summary>
        /// 通过加载资源代理辅助器开始异步读取资源文件。
        /// </summary>
        /// <param name="fullPath">要加载资源的完整路径名。</param>
        public void ReadFile(string fullPath)
        {
            if (m_State != HelperState.Idle)
            {
                RaiseError(LoadResourceStatus.AssetError, string.Format("加载资源辅助器正忙，无法同时加载 '{0}'。", fullPath));
                return;
            }

            if (string.IsNullOrEmpty(fullPath))
            {
                RaiseError(LoadResourceStatus.NotExist, "要加载的资源路径为空。");
                return;
            }

            // Godot 对导入资源（纹理、音频等）会把源文件替换成导入产物，
            // 因此“文件存在”和“资源存在”要分别判断。
            if (!GodotResourceFile.Exists(fullPath) && !ResourceLoader.Exists(fullPath))
            {
                RaiseError(LoadResourceStatus.NotExist, string.Format("资源 '{0}' 不存在。", fullPath));
                return;
            }

            Error error = ResourceLoader.LoadThreadedRequest(fullPath, string.Empty, true, ResourceLoader.CacheMode.Reuse);
            if (error != Error.Ok)
            {
                RaiseError(LoadResourceStatus.AssetError, string.Format("提交资源 '{0}' 的异步加载请求失败：{1}。", fullPath, error));
                return;
            }

            m_Path = fullPath;
            m_Resource = null;
            m_Progress = 0f;
            m_State = HelperState.ReadingFile;
            RaiseUpdate(LoadResourceProgress.ReadResource, 0f);
        }

        /// <summary>
        /// 通过加载资源代理辅助器开始异步读取资源文件。
        /// </summary>
        /// <param name="fileSystem">要加载资源的文件系统。</param>
        /// <param name="name">要加载资源的名称。</param>
        public void ReadFile(IFileSystem fileSystem, string name)
        {
            // Godot 没有文件系统（FileSystem 模块对应上游的 .dat 打包文件），无法从 IFileSystem 读资源。
            RaiseError(LoadResourceStatus.AssetError,
                "Godot 不支持从 IFileSystem 读取资源（见 ResourceLimitations.NoAssetBundle），请使用 ReadFile(string fullPath)。");
        }

        /// <summary>
        /// 通过加载资源代理辅助器开始异步读取资源二进制流。
        /// </summary>
        /// <param name="fullPath">要加载资源的完整路径名。</param>
        public void ReadBytes(string fullPath)
        {
            if (m_State != HelperState.Idle)
            {
                RaiseError(LoadResourceStatus.AssetError, string.Format("加载资源辅助器正忙，无法同时读取 '{0}'。", fullPath));
                return;
            }

            if (string.IsNullOrEmpty(fullPath))
            {
                RaiseError(LoadResourceStatus.NotExist, "要读取的资源路径为空。");
                return;
            }

            if (!GodotResourceFile.Exists(fullPath))
            {
                RaiseError(LoadResourceStatus.NotExist, string.Format("资源 '{0}' 不存在。", fullPath));
                return;
            }

            m_Path = fullPath;
            m_Progress = 0f;
            m_State = HelperState.ReadingBytes;
            RaiseUpdate(LoadResourceProgress.ReadResource, 0f);
        }

        /// <summary>
        /// 通过加载资源代理辅助器开始异步读取资源二进制流。
        /// </summary>
        /// <param name="fileSystem">要加载资源的文件系统。</param>
        /// <param name="name">要加载资源的名称。</param>
        public void ReadBytes(IFileSystem fileSystem, string name)
        {
            RaiseError(LoadResourceStatus.AssetError,
                "Godot 不支持从 IFileSystem 读取资源（见 ResourceLimitations.NoAssetBundle），请使用 ReadBytes(string fullPath)。");
        }

        /// <summary>
        /// 通过加载资源代理辅助器开始异步将资源二进制流转换为加载对象。
        /// </summary>
        /// <param name="bytes">要加载资源的二进制流。</param>
        public void ParseBytes(byte[] bytes)
        {
            // Godot 没有“从内存字节创建任意资源”的通用 API（这正是无法照搬 AssetBundle 的根本原因）。
            RaiseError(LoadResourceStatus.AssetError,
                "Godot 无法从字节流解析出通用资源对象（见 ResourceLimitations.NoAssetBundle），请把资源作为文件放在 res:// 或 user:// 下并用 ReadFile 加载。");
        }

        /// <summary>
        /// 通过加载资源代理辅助器开始异步加载资源。
        /// </summary>
        /// <param name="resource">资源。</param>
        /// <param name="assetName">要加载的资源名称。</param>
        /// <param name="assetType">要加载资源的类型。</param>
        /// <param name="isScene">要加载的资源是否是场景。</param>
        public void LoadAsset(object resource, string assetName, Type assetType, bool isScene)
        {
            if (resource == null)
            {
                RaiseError(LoadResourceStatus.AssetError, string.Format("要加载的资源 '{0}' 为空。", assetName));
                return;
            }

            if (assetType != null && !assetType.IsInstanceOfType(resource))
            {
                RaiseError(LoadResourceStatus.TypeError,
                    string.Format("资源 '{0}' 的实际类型 '{1}' 与期望类型 '{2}' 不一致。", assetName, resource.GetType().Name, assetType.Name));
                return;
            }

            if (isScene && !(resource is PackedScene))
            {
                RaiseError(LoadResourceStatus.TypeError, string.Format("资源 '{0}' 不是场景（PackedScene）。", assetName));
                return;
            }

            m_Progress = 1f;
            RaiseUpdate(isScene ? LoadResourceProgress.LoadScene : LoadResourceProgress.LoadAsset, 1f);

            m_State = HelperState.Idle;
            m_Resource = null;
            m_Path = null;

            EventHandler<LoadResourceAgentHelperLoadCompleteEventArgs> handler = LoadResourceAgentHelperLoadComplete;
            if (handler != null)
            {
                LoadResourceAgentHelperLoadCompleteEventArgs args = LoadResourceAgentHelperLoadCompleteEventArgs.Create(resource);
                try
                {
                    handler(this, args);
                }
                finally
                {
                    ReferencePool.Release(args);
                }
            }
        }

        /// <summary>
        /// 重置加载资源代理辅助器。
        /// </summary>
        public void Reset()
        {
            // Godot 没有取消 LoadThreadedRequest 的接口：这里只丢弃本地状态，
            // 已提交的后台加载会在引擎内部自行结束（结果被丢弃）。
            m_State = HelperState.Idle;
            m_Path = null;
            m_Resource = null;
            m_Progress = 0f;
        }

        /// <summary>
        /// 主线程轮询一次（由 <see cref="GodotResourceManager"/> 每帧调用）。
        /// </summary>
        public void Poll()
        {
            if (m_State == HelperState.ReadingBytes)
            {
                PollReadBytes();
                return;
            }

            if (m_State != HelperState.ReadingFile)
            {
                return;
            }

            Godot.Collections.Array progress = new Godot.Collections.Array();
            ResourceLoader.ThreadLoadStatus status = ResourceLoader.LoadThreadedGetStatus(m_Path, progress);

            switch (status)
            {
                case ResourceLoader.ThreadLoadStatus.InProgress:
                    {
                        float value = ReadProgress(progress);
                        if (value > m_Progress + 0.01f || value >= 1f)
                        {
                            m_Progress = value;
                            RaiseUpdate(LoadResourceProgress.LoadResource, value);
                        }

                        return;
                    }

                case ResourceLoader.ThreadLoadStatus.Loaded:
                    {
                        Resource resource = ResourceLoader.LoadThreadedGet(m_Path);
                        if (resource == null)
                        {
                            RaiseError(LoadResourceStatus.AssetError, string.Format("取回资源 '{0}' 失败。", m_Path));
                            return;
                        }

                        m_Resource = resource;
                        m_State = HelperState.WaitLoadAsset;
                        RaiseUpdate(LoadResourceProgress.LoadResource, 1f);

                        EventHandler<LoadResourceAgentHelperReadFileCompleteEventArgs> handler = LoadResourceAgentHelperReadFileComplete;
                        if (handler != null)
                        {
                            LoadResourceAgentHelperReadFileCompleteEventArgs args = LoadResourceAgentHelperReadFileCompleteEventArgs.Create(resource);
                            try
                            {
                                handler(this, args);
                            }
                            finally
                            {
                                ReferencePool.Release(args);
                            }
                        }

                        return;
                    }

                case ResourceLoader.ThreadLoadStatus.Failed:
                    RaiseError(LoadResourceStatus.AssetError, string.Format("加载资源 '{0}' 失败。", m_Path));
                    return;

                case ResourceLoader.ThreadLoadStatus.InvalidResource:
                    RaiseError(LoadResourceStatus.NotExist, string.Format("资源 '{0}' 无效或不存在。", m_Path));
                    return;

                default:
                    RaiseError(LoadResourceStatus.AssetError, string.Format("加载资源 '{0}' 时遇到未知状态：{1}。", m_Path, status));
                    return;
            }
        }

        private void PollReadBytes()
        {
            byte[] bytes = GodotResourceFile.ReadAllBytes(m_Path);
            if (bytes == null)
            {
                RaiseError(LoadResourceStatus.AssetError, string.Format("读取资源 '{0}' 的二进制流失败。", m_Path));
                return;
            }

            m_State = HelperState.Idle;
            m_Path = null;
            m_Progress = 1f;
            RaiseUpdate(LoadResourceProgress.ReadResource, 1f);

            EventHandler<LoadResourceAgentHelperReadBytesCompleteEventArgs> handler = LoadResourceAgentHelperReadBytesComplete;
            if (handler != null)
            {
                LoadResourceAgentHelperReadBytesCompleteEventArgs args = LoadResourceAgentHelperReadBytesCompleteEventArgs.Create(bytes);
                try
                {
                    handler(this, args);
                }
                finally
                {
                    ReferencePool.Release(args);
                }
            }
        }

        private static float ReadProgress(Godot.Collections.Array progress)
        {
            if (progress == null || progress.Count <= 0)
            {
                return 0f;
            }

            try
            {
                return (float)progress[0].AsDouble();
            }
            catch (Exception)
            {
                return 0f;
            }
        }

        private void RaiseUpdate(LoadResourceProgress type, float progress)
        {
            EventHandler<LoadResourceAgentHelperUpdateEventArgs> handler = LoadResourceAgentHelperUpdate;
            if (handler != null)
            {
                LoadResourceAgentHelperUpdateEventArgs args = LoadResourceAgentHelperUpdateEventArgs.Create(type, progress);
                try
                {
                    handler(this, args);
                }
                finally
                {
                    ReferencePool.Release(args);
                }
            }
        }

        private void RaiseError(LoadResourceStatus status, string errorMessage)
        {
            m_State = HelperState.Idle;
            m_Path = null;
            m_Resource = null;
            m_Progress = 0f;

            EventHandler<LoadResourceAgentHelperErrorEventArgs> handler = LoadResourceAgentHelperError;
            if (handler != null)
            {
                LoadResourceAgentHelperErrorEventArgs args = LoadResourceAgentHelperErrorEventArgs.Create(status, errorMessage);
                try
                {
                    handler(this, args);
                }
                finally
                {
                    ReferencePool.Release(args);
                }
            }
            else
            {
                Log.Error("加载资源代理辅助器发生错误：{0}", errorMessage);
            }
        }
    }
}
