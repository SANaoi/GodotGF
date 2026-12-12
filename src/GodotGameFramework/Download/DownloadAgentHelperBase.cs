//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using System;
using GameFramework.Download;
using Godot;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 下载代理辅助器基类。
    /// </summary>
    /// <remarks>
    /// 上游是 <c>MonoBehaviour</c> + <c>IDownloadAgentHelper</c>；Godot 版换成 <see cref="Node"/>，
    /// 由 <see cref="DownloadComponent"/> 创建并挂成子节点。
    /// 注意：真正的落盘由核心库 <c>DownloadManager.DownloadAgent</c> 负责（它自己打开
    /// <c>文件.download</c> 临时流、按 <c>FlushSize</c> 刷盘、完成后改名），
    /// 所以辅助器只需要上报 <see cref="IDownloadAgentHelper.DownloadAgentHelperUpdateBytes"/> 等事件，
    /// **不要**自行写文件，否则核心库的“已存盘长度 != 当前长度”校验会失败。
    /// </remarks>
    public abstract partial class DownloadAgentHelperBase : Node, IDownloadAgentHelper
    {
        /// <summary>
        /// 范围不适用错误码。
        /// </summary>
        protected const int RangeNotSatisfiableErrorCode = 416;

        /// <summary>
        /// 下载代理辅助器更新数据流事件。
        /// </summary>
        public abstract event EventHandler<DownloadAgentHelperUpdateBytesEventArgs> DownloadAgentHelperUpdateBytes;

        /// <summary>
        /// 下载代理辅助器更新数据大小事件。
        /// </summary>
        public abstract event EventHandler<DownloadAgentHelperUpdateLengthEventArgs> DownloadAgentHelperUpdateLength;

        /// <summary>
        /// 下载代理辅助器完成事件。
        /// </summary>
        public abstract event EventHandler<DownloadAgentHelperCompleteEventArgs> DownloadAgentHelperComplete;

        /// <summary>
        /// 下载代理辅助器错误事件。
        /// </summary>
        public abstract event EventHandler<DownloadAgentHelperErrorEventArgs> DownloadAgentHelperError;

        /// <summary>
        /// 通过下载代理辅助器下载指定地址的数据。
        /// </summary>
        /// <param name="downloadUri">下载地址。</param>
        /// <param name="userData">用户自定义数据。</param>
        public abstract void Download(string downloadUri, object userData);

        /// <summary>
        /// 通过下载代理辅助器下载指定地址的数据。
        /// </summary>
        /// <param name="downloadUri">下载地址。</param>
        /// <param name="fromPosition">下载数据起始位置。</param>
        /// <param name="userData">用户自定义数据。</param>
        public abstract void Download(string downloadUri, long fromPosition, object userData);

        /// <summary>
        /// 通过下载代理辅助器下载指定地址的数据。
        /// </summary>
        /// <param name="downloadUri">下载地址。</param>
        /// <param name="fromPosition">下载数据起始位置。</param>
        /// <param name="toPosition">下载数据结束位置。</param>
        /// <param name="userData">用户自定义数据。</param>
        public abstract void Download(string downloadUri, long fromPosition, long toPosition, object userData);

        /// <summary>
        /// 重置下载代理辅助器。
        /// </summary>
        public abstract void Reset();

        /// <summary>
        /// 关闭辅助器并释放其持有的非 Godot 资源（网络连接等）。
        /// </summary>
        /// <remarks>
        /// 本类刻意不实现 <see cref="System.IDisposable"/>：它是 <see cref="Node"/>，
        /// <c>GodotObject.Dispose()</c> 会立即释放原生对象，对仍在场景树里的节点不安全。
        /// 需要彻底销毁节点时由 <see cref="DownloadComponent"/> 调用 <c>QueueFree</c>。
        /// </remarks>
        public virtual void Shutdown()
        {
        }
    }
}
