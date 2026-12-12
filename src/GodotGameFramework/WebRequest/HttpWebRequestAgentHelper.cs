//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using HttpClient = System.Net.Http.HttpClient;
using HttpClientHandler = System.Net.Http.HttpClientHandler;
using HttpMethod = System.Net.Http.HttpMethod;
using HttpRequestMessage = System.Net.Http.HttpRequestMessage;
using HttpResponseMessage = System.Net.Http.HttpResponseMessage;
using System.Threading;
using System.Threading.Tasks;
using GameFramework;
using GameFramework.WebRequest;
using Godot;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 使用 BCL <see cref="HttpClient"/> 实现的 Web 请求代理辅助器。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 上游对应物是 <c>UnityGameFramework.Runtime.UnityWebRequestAgentHelper</c>（UnityWebRequest）
    /// 与 <c>WWWWebRequestAgentHelper</c>（WWW）。Godot 没有这两个类型，本移植改用
    /// <see cref="HttpClient"/>，行为对齐如下：
    /// </para>
    /// <list type="bullet">
    /// <item>GET / POST：按 <see cref="WebRequestInfo.Method"/> 决定；未指定时“有请求体即 POST，否则 GET”；</item>
    /// <item>请求头：<see cref="DefaultHeaders"/> 作为默认值，单次请求的 <see cref="WebRequestInfo.Headers"/> 覆盖之；</item>
    /// <item>POST 表单 / 字节体：<see cref="WebRequestInfo.FormFields"/> 走 <c>application/x-www-form-urlencoded</c>，
    /// 原始字节走 <see cref="WebRequestInfo.ContentType"/>（默认 <c>application/x-www-form-urlencoded</c>，与上游
    /// <c>UnityWebRequest.Post(uri, string)</c> 的语义保持一致）；</item>
    /// <item>超时：核心库 <c>WebRequestAgent</c> 按 <c>WebRequestManager.Timeout</c> 计时并在超时时回调错误，
    /// 因此这里的 <see cref="HttpClient"/> 不设自身超时（<see cref="Timeout.InfiniteTimeSpan"/>），
    /// 由 <see cref="Reset"/> 取消请求，避免两套超时互相干扰；</item>
    /// <item>进度：流式读取响应，按阈值/时间间隔上报 <see cref="WebRequestAgentHelperBase.WebRequestAgentHelperUpdate"/>。</item>
    /// </list>
    /// <para>
    /// 线程模型：<see cref="HttpClient"/> 的等待与响应读取在线程池线程上进行，
    /// 所有事件都通过 <see cref="MainThreadDispatcher"/> 排队回主线程后再触发，
    /// 因此订阅者可以安全地访问 Godot 对象。
    /// </para>
    /// </remarks>
    public sealed partial class HttpWebRequestAgentHelper : WebRequestAgentHelperBase
    {
        private const int DefaultBufferSize = 8192;
        private const long DefaultProgressReportBytes = 64L * 1024L;
        private const int DefaultProgressReportIntervalMs = 100;

        private HttpClient m_HttpClient;

        private CancellationTokenSource m_CancellationTokenSource;
        private int m_RequestSerial;
        private bool m_Disposed;

        private EventHandler<WebRequestAgentHelperCompleteEventArgs> m_WebRequestAgentHelperCompleteEventHandler;
        private EventHandler<WebRequestAgentHelperErrorEventArgs> m_WebRequestAgentHelperErrorEventHandler;

        /// <summary>
        /// 获取或设置请求缓冲大小（字节）。
        /// </summary>
        [Export]
        public int BufferSize { get; set; } = DefaultBufferSize;

        /// <summary>
        /// 获取或设置触发一次进度事件的字节增量。
        /// </summary>
        [Export]
        public long ProgressReportBytes { get; set; } = DefaultProgressReportBytes;

        /// <summary>
        /// 获取或设置触发一次进度事件的最小间隔（毫秒）。
        /// </summary>
        [Export]
        public int ProgressReportIntervalMs { get; set; } = DefaultProgressReportIntervalMs;

        /// <summary>
        /// 获取或设置默认请求头（单次请求的请求头会覆盖同名项）。
        /// </summary>
        [Export]
        public Godot.Collections.Dictionary<string, string> DefaultHeaders { get; set; }

        /// <summary>
        /// Web 请求代理辅助器完成事件。
        /// </summary>
        public override event EventHandler<WebRequestAgentHelperCompleteEventArgs> WebRequestAgentHelperComplete
        {
            add
            {
                m_WebRequestAgentHelperCompleteEventHandler += value;
            }
            remove
            {
                m_WebRequestAgentHelperCompleteEventHandler -= value;
            }
        }

        /// <summary>
        /// Web 请求代理辅助器错误事件。
        /// </summary>
        public override event EventHandler<WebRequestAgentHelperErrorEventArgs> WebRequestAgentHelperError
        {
            add
            {
                m_WebRequestAgentHelperErrorEventHandler += value;
            }
            remove
            {
                m_WebRequestAgentHelperErrorEventHandler -= value;
            }
        }

        /// <summary>
        /// 通过 Web 请求代理辅助器发送 Web 请求。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="userData">用户自定义数据（通常为 <see cref="WebRequestInfo"/>）。</param>
        public override void Request(string webRequestUri, object userData)
        {
            BeginRequest(webRequestUri, null, userData);
        }

        /// <summary>
        /// 通过 Web 请求代理辅助器发送 Web 请求。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="postData">要发送的数据流。</param>
        /// <param name="userData">用户自定义数据（通常为 <see cref="WebRequestInfo"/>）。</param>
        public override void Request(string webRequestUri, byte[] postData, object userData)
        {
            BeginRequest(webRequestUri, postData, userData);
        }

        /// <summary>
        /// 重置 Web 请求代理辅助器（取消尚未完成的请求，并让旧请求的回调失效）。
        /// </summary>
        public override void Reset()
        {
            Interlocked.Increment(ref m_RequestSerial);

            CancellationTokenSource cancellationTokenSource = m_CancellationTokenSource;
            m_CancellationTokenSource = null;
            if (cancellationTokenSource != null)
            {
                try
                {
                    cancellationTokenSource.Cancel();
                }
                catch (ObjectDisposedException)
                {
                    // 已释放，忽略。
                }
            }
        }

        /// <summary>
        /// 关闭辅助器：取消尚未完成的请求并释放 <see cref="HttpClient"/>。
        /// </summary>
        public override void Shutdown()
        {
            if (m_Disposed)
            {
                return;
            }

            m_Disposed = true;
            Reset();

            if (m_HttpClient != null)
            {
                m_HttpClient.Dispose();
                m_HttpClient = null;
            }

            m_WebRequestAgentHelperCompleteEventHandler = null;
            m_WebRequestAgentHelperErrorEventHandler = null;
        }

        /// <inheritdoc/>
        public override void _ExitTree()
        {
            Shutdown();
            base._ExitTree();
        }

        private void BeginRequest(string webRequestUri, byte[] postData, object userData)
        {
            if (m_WebRequestAgentHelperCompleteEventHandler == null || m_WebRequestAgentHelperErrorEventHandler == null)
            {
                // 与上游一致：核心库的 WebRequestAgent 在 Initialize 时订阅，没有订阅者说明装配有误。
                Log.Fatal("Web request agent helper handler is invalid.");
                return;
            }

            if (string.IsNullOrEmpty(webRequestUri))
            {
                Log.Error("Web request uri is invalid.");
                return;
            }

            // 先取消上一次请求（核心库可能在超时后直接复用同一个辅助器）。
            Reset();

            WebRequestInfo webRequestInfo = userData as WebRequestInfo;
            object realUserData = webRequestInfo != null ? webRequestInfo.UserData : userData;

            CancellationTokenSource cancellationTokenSource = new CancellationTokenSource();
            m_CancellationTokenSource = cancellationTokenSource;
            int serial = Volatile.Read(ref m_RequestSerial);

            // 注意：async 方法内部自行捕获所有异常，这里不 await，也不需要 ContinueWith。
            _ = RunAsync(serial, webRequestUri, postData, webRequestInfo, realUserData, SnapshotDefaultHeaders(), cancellationTokenSource.Token);
        }

        private async Task RunAsync(int serial, string webRequestUri, byte[] postData, WebRequestInfo webRequestInfo, object userData, Dictionary<string, string> defaultHeaders, CancellationToken cancellationToken)
        {
            try
            {
                using (HttpRequestMessage requestMessage = BuildRequestMessage(webRequestUri, postData, webRequestInfo, defaultHeaders))
                using (HttpResponseMessage responseMessage = await GetHttpClient().SendAsync(requestMessage, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false))
                {
                    if (!IsRequestAlive(serial))
                    {
                        return;
                    }

                    if (!responseMessage.IsSuccessStatusCode)
                    {
                        PostError(serial, string.Format("HTTP {0} {1}", (int)responseMessage.StatusCode, responseMessage.ReasonPhrase));
                        return;
                    }

                    long totalBytes = responseMessage.Content.Headers.ContentLength ?? -1L;
                    byte[] webResponseBytes;

                    using (Stream stream = await responseMessage.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false))
                    using (MemoryStream memoryStream = new MemoryStream())
                    {
                        int bufferSize = BufferSize > 0 ? BufferSize : DefaultBufferSize;
                        byte[] buffer = new byte[bufferSize];
                        long progressReportBytes = ProgressReportBytes > 0L ? ProgressReportBytes : DefaultProgressReportBytes;
                        int progressReportIntervalMs = ProgressReportIntervalMs > 0 ? ProgressReportIntervalMs : DefaultProgressReportIntervalMs;
                        long downloadedBytes = 0L;
                        long lastReportBytes = 0L;
                        long lastReportTicks = 0L;
                        int read;
                        while ((read = await stream.ReadAsync(buffer, 0, buffer.Length, cancellationToken).ConfigureAwait(false)) > 0)
                        {
                            memoryStream.Write(buffer, 0, read);
                            downloadedBytes += read;

                            long nowTicks = System.Environment.TickCount64;
                            if (downloadedBytes - lastReportBytes >= progressReportBytes
                                || nowTicks - lastReportTicks >= progressReportIntervalMs)
                            {
                                lastReportBytes = downloadedBytes;
                                lastReportTicks = nowTicks;
                                PostProgress(serial, webRequestUri, downloadedBytes, totalBytes, userData);
                            }
                        }

                        webResponseBytes = memoryStream.ToArray();
                    }

                    PostComplete(serial, webResponseBytes);
                }
            }
            catch (OperationCanceledException)
            {
                // 主动取消（Reset/超时）不视为错误。
            }
            catch (Exception exception)
            {
                if (IsRequestAlive(serial))
                {
                    PostError(serial, exception.Message);
                }
            }
        }

        private HttpClient GetHttpClient()
        {
            if (m_HttpClient != null)
            {
                return m_HttpClient;
            }

            HttpClientHandler httpClientHandler = new HttpClientHandler
            {
                AllowAutoRedirect = true,
                AutomaticDecompression = DecompressionMethods.All,
                UseCookies = false,
            };

            HttpClient httpClient = new HttpClient(httpClientHandler)
            {
                // 超时交给核心库 WebRequestManager.Timeout 统一处理。
                Timeout = System.Threading.Timeout.InfiniteTimeSpan,
            };
            httpClient.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "GodotGameFramework/1.0");
            m_HttpClient = httpClient;
            return m_HttpClient;
        }

        private static HttpRequestMessage BuildRequestMessage(string webRequestUri, byte[] postData, WebRequestInfo webRequestInfo, Dictionary<string, string> defaultHeaders)
        {
            byte[] body = postData;
            Dictionary<string, string> formFields = null;
            string contentType = null;
            string method = null;

            if (webRequestInfo != null)
            {
                formFields = webRequestInfo.FormFields;
                contentType = webRequestInfo.ContentType;
                if (body == null)
                {
                    body = webRequestInfo.PostBytes;
                }

                method = webRequestInfo.Method;
            }

            bool hasFormFields = formFields != null && formFields.Count > 0;
            if (string.IsNullOrEmpty(method))
            {
                method = hasFormFields || body != null ? "POST" : "GET";
            }

            HttpRequestMessage requestMessage = new HttpRequestMessage(new HttpMethod(method.ToUpperInvariant()), webRequestUri);

            if (hasFormFields)
            {
                requestMessage.Content = new FormUrlEncodedContent(formFields);
            }
            else if (body != null)
            {
                ByteArrayContent byteArrayContent = new ByteArrayContent(body);
                // 上游把 byte[] 当作表单字符串提交（application/x-www-form-urlencoded），这里保持同样的默认值。
                byteArrayContent.Headers.TryAddWithoutValidation("Content-Type", string.IsNullOrEmpty(contentType) ? "application/x-www-form-urlencoded" : contentType);
                requestMessage.Content = byteArrayContent;
            }

            if (defaultHeaders != null)
            {
                foreach (KeyValuePair<string, string> header in defaultHeaders)
                {
                    AddRequestHeader(requestMessage, header.Key, header.Value);
                }
            }

            if (webRequestInfo != null && webRequestInfo.Headers != null)
            {
                foreach (KeyValuePair<string, string> header in webRequestInfo.Headers)
                {
                    AddRequestHeader(requestMessage, header.Key, header.Value);
                }
            }

            return requestMessage;
        }

        private static void AddRequestHeader(HttpRequestMessage requestMessage, string name, string value)
        {
            if (string.IsNullOrEmpty(name))
            {
                return;
            }

            if (!requestMessage.Headers.TryAddWithoutValidation(name, value))
            {
                if (requestMessage.Content != null)
                {
                    requestMessage.Content.Headers.TryAddWithoutValidation(name, value);
                }
                else
                {
                    Log.Warning("Can not add web request header '{0}'.", name);
                }
            }
        }

        private Dictionary<string, string> SnapshotDefaultHeaders()
        {
            if (DefaultHeaders == null || DefaultHeaders.Count <= 0)
            {
                return null;
            }

            // 必须在主线程把 Godot 容器拷贝成普通字典：后台线程不允许访问 Godot 对象。
            Dictionary<string, string> headers = new Dictionary<string, string>(DefaultHeaders.Count);
            foreach (KeyValuePair<string, string> header in DefaultHeaders)
            {
                headers[header.Key] = header.Value;
            }

            return headers;
        }

        private bool IsRequestAlive(int serial)
        {
            return !m_Disposed && serial == Volatile.Read(ref m_RequestSerial);
        }

        private void PostProgress(int serial, string webRequestUri, long downloadedBytes, long totalBytes, object userData)
        {
            if (!HasWebRequestAgentHelperUpdateHandler)
            {
                return;
            }

            MainThreadDispatcher.Enqueue(() =>
            {
                if (m_Disposed || serial != Volatile.Read(ref m_RequestSerial))
                {
                    return;
                }

                RaiseWebRequestAgentHelperUpdate(webRequestUri, downloadedBytes, totalBytes, userData);
            });
        }

        private void PostComplete(int serial, byte[] webResponseBytes)
        {
            MainThreadDispatcher.Enqueue(() =>
            {
                if (m_Disposed || serial != Volatile.Read(ref m_RequestSerial))
                {
                    return;
                }

                EventHandler<WebRequestAgentHelperCompleteEventArgs> handler = m_WebRequestAgentHelperCompleteEventHandler;
                if (handler == null)
                {
                    return;
                }

                WebRequestAgentHelperCompleteEventArgs eventArgs = WebRequestAgentHelperCompleteEventArgs.Create(webResponseBytes);
                try
                {
                    handler(this, eventArgs);
                }
                finally
                {
                    ReferencePool.Release(eventArgs);
                }
            });
        }

        private void PostError(int serial, string errorMessage)
        {
            MainThreadDispatcher.Enqueue(() =>
            {
                if (m_Disposed || serial != Volatile.Read(ref m_RequestSerial))
                {
                    return;
                }

                EventHandler<WebRequestAgentHelperErrorEventArgs> handler = m_WebRequestAgentHelperErrorEventHandler;
                if (handler == null)
                {
                    return;
                }

                WebRequestAgentHelperErrorEventArgs eventArgs = WebRequestAgentHelperErrorEventArgs.Create(errorMessage);
                try
                {
                    handler(this, eventArgs);
                }
                finally
                {
                    ReferencePool.Release(eventArgs);
                }
            });
        }
    }
}
