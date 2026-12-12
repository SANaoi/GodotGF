//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// Web 请求代理辅助器进度事件参数。
    /// </summary>
    /// <remarks>
    /// 本类是**本移植新增**的扩展：上游 <c>IWebRequestAgentHelper</c> 只有完成/错误两个事件，
    /// 因为 UnityWebRequest 只能在主线程轮询 <c>downloadProgress</c>；
    /// Godot 版用 <c>HttpClient</c> 流式读取响应，可以顺带上报下载进度，故补充此事件。
    /// 事件本身不属于核心库契约，不参与 <c>WebRequestManager</c> 的调度，只供 UI（进度条等）订阅。
    /// </remarks>
    public sealed partial class WebRequestAgentHelperUpdateEventArgs : GameFrameworkEventArgs
    {
        /// <summary>
        /// 初始化 Web 请求代理辅助器进度事件参数的新实例。
        /// </summary>
        public WebRequestAgentHelperUpdateEventArgs()
        {
            WebRequestUri = null;
            DownloadedBytes = 0L;
            TotalBytes = -1L;
            Progress = -1f;
            UserData = null;
        }

        /// <summary>
        /// 获取 Web 请求地址。
        /// </summary>
        public string WebRequestUri
        {
            get;
            private set;
        }

        /// <summary>
        /// 获取已下载的字节数。
        /// </summary>
        public long DownloadedBytes
        {
            get;
            private set;
        }

        /// <summary>
        /// 获取响应总字节数；服务器未提供 Content-Length 时为 -1。
        /// </summary>
        public long TotalBytes
        {
            get;
            private set;
        }

        /// <summary>
        /// 获取进度（0~1）；总长度未知时为 -1。
        /// </summary>
        public float Progress
        {
            get;
            private set;
        }

        /// <summary>
        /// 获取用户自定义数据（已从内部包装中解出）。
        /// </summary>
        public object UserData
        {
            get;
            private set;
        }

        /// <summary>
        /// 创建 Web 请求代理辅助器进度事件参数。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="downloadedBytes">已下载的字节数。</param>
        /// <param name="totalBytes">响应总字节数（未知时传 -1）。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>创建的进度事件参数。</returns>
        public static WebRequestAgentHelperUpdateEventArgs Create(string webRequestUri, long downloadedBytes, long totalBytes, object userData)
        {
            WebRequestAgentHelperUpdateEventArgs eventArgs = ReferencePool.Acquire<WebRequestAgentHelperUpdateEventArgs>();
            eventArgs.WebRequestUri = webRequestUri;
            eventArgs.DownloadedBytes = downloadedBytes;
            eventArgs.TotalBytes = totalBytes;
            eventArgs.Progress = totalBytes > 0L ? (float)((double)downloadedBytes / totalBytes) : -1f;
            eventArgs.UserData = userData;
            return eventArgs;
        }

        /// <summary>
        /// 清理 Web 请求代理辅助器进度事件参数。
        /// </summary>
        public override void Clear()
        {
            WebRequestUri = null;
            DownloadedBytes = 0L;
            TotalBytes = -1L;
            Progress = -1f;
            UserData = null;
        }
    }
}
