//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using System;
using GameFramework;
using GameFramework.WebRequest;
using Godot;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// Web 请求代理辅助器基类。
    /// </summary>
    /// <remarks>
    /// 上游是 <c>MonoBehaviour</c> + <c>IWebRequestAgentHelper</c>；Godot 版换成 <see cref="Node"/>，
    /// 由 <see cref="WebRequestComponent"/> 创建并挂成子节点，随场景树销毁。
    /// 除接口要求的完成/错误事件外，本移植额外提供 <see cref="WebRequestAgentHelperUpdate"/> 进度事件。
    /// </remarks>
    public abstract partial class WebRequestAgentHelperBase : Node, IWebRequestAgentHelper
    {
        private EventHandler<WebRequestAgentHelperUpdateEventArgs> m_WebRequestAgentHelperUpdateEventHandler;

        /// <summary>
        /// Web 请求代理辅助器完成事件。
        /// </summary>
        public abstract event EventHandler<WebRequestAgentHelperCompleteEventArgs> WebRequestAgentHelperComplete;

        /// <summary>
        /// Web 请求代理辅助器错误事件。
        /// </summary>
        public abstract event EventHandler<WebRequestAgentHelperErrorEventArgs> WebRequestAgentHelperError;

        /// <summary>
        /// Web 请求代理辅助器进度事件（本移植新增，不属于核心库接口）。
        /// </summary>
        public virtual event EventHandler<WebRequestAgentHelperUpdateEventArgs> WebRequestAgentHelperUpdate
        {
            add
            {
                m_WebRequestAgentHelperUpdateEventHandler += value;
            }
            remove
            {
                m_WebRequestAgentHelperUpdateEventHandler -= value;
            }
        }

        /// <summary>
        /// 获取是否已有进度事件订阅者。
        /// </summary>
        protected bool HasWebRequestAgentHelperUpdateHandler
        {
            get
            {
                return m_WebRequestAgentHelperUpdateEventHandler != null;
            }
        }

        /// <summary>
        /// 触发进度事件。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="downloadedBytes">已下载的字节数。</param>
        /// <param name="totalBytes">响应总字节数（未知时传 -1）。</param>
        /// <param name="userData">用户自定义数据。</param>
        protected void RaiseWebRequestAgentHelperUpdate(string webRequestUri, long downloadedBytes, long totalBytes, object userData)
        {
            EventHandler<WebRequestAgentHelperUpdateEventArgs> handler = m_WebRequestAgentHelperUpdateEventHandler;
            if (handler == null)
            {
                return;
            }

            WebRequestAgentHelperUpdateEventArgs eventArgs = WebRequestAgentHelperUpdateEventArgs.Create(webRequestUri, downloadedBytes, totalBytes, userData);
            try
            {
                handler(this, eventArgs);
            }
            finally
            {
                ReferencePool.Release(eventArgs);
            }
        }

        /// <summary>
        /// 通过 Web 请求代理辅助器发送 Web 请求。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="userData">用户自定义数据。</param>
        public abstract void Request(string webRequestUri, object userData);

        /// <summary>
        /// 通过 Web 请求代理辅助器发送 Web 请求。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="postData">要发送的数据流。</param>
        /// <param name="userData">用户自定义数据。</param>
        public abstract void Request(string webRequestUri, byte[] postData, object userData);

        /// <summary>
        /// 重置 Web 请求代理辅助器。
        /// </summary>
        public abstract void Reset();

        /// <summary>
        /// 关闭辅助器并释放其持有的非 Godot 资源（网络连接等）。
        /// </summary>
        /// <remarks>
        /// 本类刻意不实现 <see cref="System.IDisposable"/>：它是 <see cref="Node"/>，
        /// <c>GodotObject.Dispose()</c> 会立即释放原生对象，对仍在场景树里的节点不安全。
        /// 需要彻底销毁节点时由 <see cref="WebRequestComponent"/> 调用 <c>QueueFree</c>。
        /// </remarks>
        public virtual void Shutdown()
        {
        }
    }
}
