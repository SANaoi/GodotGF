//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using System;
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
using GameFramework.Download;
using Godot;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 使用 BCL <see cref="HttpClient"/> 实现的下载代理辅助器（支持 HTTP Range 断点续传）。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 上游对应物是 <c>UnityGameFramework.Runtime.UnityWebRequestDownloadAgentHelper</c>。
    /// 本移植用 <see cref="HttpClient"/> + <c>Range</c> 请求头实现等价行为：
    /// </para>
    /// <list type="bullet">
    /// <item>首次下载：不带 Range，直接请求全文件；</item>
    /// <item>断点续传：核心库发现 <c>文件.download</c> 临时文件已存在时，会用已下载长度调用
    /// <c>Download(uri, fromPosition, userData)</c>，这里翻译成 <c>Range: bytes={from}-</c>；</item>
    /// <item>数据流：以 8KB 为单位读取响应流，逐块上报
    /// <c>DownloadAgentHelperUpdateBytes</c>（核心库负责写入临时文件）与
    /// <c>DownloadAgentHelperUpdateLength</c>（核心库据此统计速度/进度）；</item>
    /// <item>完成：上报本次响应实际收到的字节数（<c>DownloadAgentHelperCompleteEventArgs.Length</c>），
    /// 核心库校验 <c>起始长度 + 本次长度 == 已存盘长度</c> 后改名，完成下载；</item>
    /// <item>失败：HTTP 416 表示“断点已越过文件末尾”，需要删除临时文件重下
    /// （<c>DeleteDownloading = true</c>），与上游一致；
    /// 服务器忽略 Range 而返回 200 时同样视为续传失败并删除临时文件——否则会把整个文件
    /// 追加到半截文件后面，产生一个“长度对得上但内容损坏”的文件（本移植相对上游的加固点）。</item>
    /// </list>
    /// <para>
    /// 线程模型：网络读取在线程池线程，所有事件都经 <see cref="MainThreadDispatcher"/> 回主线程，
    /// 再由核心库写入 <c>FileStream</c>。为避免主线程卡顿时内存失控，未处理的数据块数量有上限
    /// （<see cref="MaxPendingChunks"/>），超过后后台读取会等待。
    /// </para>
    /// <para>
    /// 平台限制：**Web 导出（WebAssembly）不支持本辅助器**。浏览器沙箱里没有可用的 socket 与
    /// 本地文件系统，<c>System.Net.Http</c> 无法工作，且无法用 <c>FileStream</c> 落盘。
    /// 这种平台必须改用基于 Godot <c>HTTPRequest</c> 节点 + <c>FileAccess</c> 的辅助器
    /// （核心库允许替换 <see cref="IDownloadAgentHelper"/> 实现），本移植暂未提供。
    /// </para>
    /// </remarks>
    public sealed partial class HttpDownloadAgentHelper : DownloadAgentHelperBase
    {
        private const int DefaultBufferSize = 8192;
        private const int DefaultMaxPendingChunks = 256;

        private HttpClient m_HttpClient;

        private CancellationTokenSource m_CancellationTokenSource;
        private int m_DownloadSerial;
        private bool m_Disposed;

        private EventHandler<DownloadAgentHelperUpdateBytesEventArgs> m_DownloadAgentHelperUpdateBytesEventHandler;
        private EventHandler<DownloadAgentHelperUpdateLengthEventArgs> m_DownloadAgentHelperUpdateLengthEventHandler;
        private EventHandler<DownloadAgentHelperCompleteEventArgs> m_DownloadAgentHelperCompleteEventHandler;
        private EventHandler<DownloadAgentHelperErrorEventArgs> m_DownloadAgentHelperErrorEventHandler;

        /// <summary>
        /// 获取或设置读取缓冲大小（字节）。
        /// </summary>
        [Export]
        public int BufferSize { get; set; } = DefaultBufferSize;

        /// <summary>
        /// 获取或设置主线程尚未处理的数据块数量上限（背压阈值）。
        /// </summary>
        [Export]
        public int MaxPendingChunks { get; set; } = DefaultMaxPendingChunks;

        /// <summary>
        /// 下载代理辅助器更新数据流事件。
        /// </summary>
        public override event EventHandler<DownloadAgentHelperUpdateBytesEventArgs> DownloadAgentHelperUpdateBytes
        {
            add
            {
                m_DownloadAgentHelperUpdateBytesEventHandler += value;
            }
            remove
            {
                m_DownloadAgentHelperUpdateBytesEventHandler -= value;
            }
        }

        /// <summary>
        /// 下载代理辅助器更新数据大小事件。
        /// </summary>
        public override event EventHandler<DownloadAgentHelperUpdateLengthEventArgs> DownloadAgentHelperUpdateLength
        {
            add
            {
                m_DownloadAgentHelperUpdateLengthEventHandler += value;
            }
            remove
            {
                m_DownloadAgentHelperUpdateLengthEventHandler -= value;
            }
        }

        /// <summary>
        /// 下载代理辅助器完成事件。
        /// </summary>
        public override event EventHandler<DownloadAgentHelperCompleteEventArgs> DownloadAgentHelperComplete
        {
            add
            {
                m_DownloadAgentHelperCompleteEventHandler += value;
            }
            remove
            {
                m_DownloadAgentHelperCompleteEventHandler -= value;
            }
        }

        /// <summary>
        /// 下载代理辅助器错误事件。
        /// </summary>
        public override event EventHandler<DownloadAgentHelperErrorEventArgs> DownloadAgentHelperError
        {
            add
            {
                m_DownloadAgentHelperErrorEventHandler += value;
            }
            remove
            {
                m_DownloadAgentHelperErrorEventHandler -= value;
            }
        }

        /// <summary>
        /// 通过下载代理辅助器下载指定地址的数据。
        /// </summary>
        /// <param name="downloadUri">下载地址。</param>
        /// <param name="userData">用户自定义数据。</param>
        public override void Download(string downloadUri, object userData)
        {
            BeginDownload(downloadUri, 0L, -1L, userData);
        }

        /// <summary>
        /// 通过下载代理辅助器下载指定地址的数据（断点续传）。
        /// </summary>
        /// <param name="downloadUri">下载地址。</param>
        /// <param name="fromPosition">下载数据起始位置。</param>
        /// <param name="userData">用户自定义数据。</param>
        public override void Download(string downloadUri, long fromPosition, object userData)
        {
            BeginDownload(downloadUri, fromPosition, -1L, userData);
        }

        /// <summary>
        /// 通过下载代理辅助器下载指定地址的数据（限定区间）。
        /// </summary>
        /// <param name="downloadUri">下载地址。</param>
        /// <param name="fromPosition">下载数据起始位置。</param>
        /// <param name="toPosition">下载数据结束位置。</param>
        /// <param name="userData">用户自定义数据。</param>
        public override void Download(string downloadUri, long fromPosition, long toPosition, object userData)
        {
            BeginDownload(downloadUri, fromPosition, toPosition, userData);
        }

        /// <summary>
        /// 重置下载代理辅助器（取消尚未完成的下载，并让旧下载的回调失效）。
        /// </summary>
        public override void Reset()
        {
            Interlocked.Increment(ref m_DownloadSerial);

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
        /// 关闭辅助器：取消尚未完成的下载并释放 <see cref="HttpClient"/>。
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

            m_DownloadAgentHelperUpdateBytesEventHandler = null;
            m_DownloadAgentHelperUpdateLengthEventHandler = null;
            m_DownloadAgentHelperCompleteEventHandler = null;
            m_DownloadAgentHelperErrorEventHandler = null;
        }

        /// <inheritdoc/>
        public override void _ExitTree()
        {
            Shutdown();
            base._ExitTree();
        }

        private void BeginDownload(string downloadUri, long fromPosition, long toPosition, object userData)
        {
            if (string.IsNullOrEmpty(downloadUri))
            {
                Log.Error("Download uri is invalid.");
                return;
            }

            if (fromPosition < 0L)
            {
                fromPosition = 0L;
            }

            // 先取消上一次下载（核心库失败/超时后会直接复用同一个辅助器）。
            Reset();

            CancellationTokenSource cancellationTokenSource = new CancellationTokenSource();
            m_CancellationTokenSource = cancellationTokenSource;
            int serial = Volatile.Read(ref m_DownloadSerial);

            _ = RunAsync(serial, downloadUri, fromPosition, toPosition, cancellationTokenSource.Token);
        }

        private async Task RunAsync(int serial, string downloadUri, long fromPosition, long toPosition, CancellationToken cancellationToken)
        {
            try
            {
                using (HttpRequestMessage requestMessage = BuildRequestMessage(downloadUri, fromPosition, toPosition))
                using (HttpResponseMessage responseMessage = await GetHttpClient().SendAsync(requestMessage, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false))
                {
                    if (!IsDownloadAlive(serial))
                    {
                        return;
                    }

                    if (responseMessage.StatusCode == (HttpStatusCode)RangeNotSatisfiableErrorCode)
                    {
                        // 断点已经越过文件末尾：临时文件失效，必须删除后重下。
                        PostError(serial, true, string.Format("HTTP {0} {1}", RangeNotSatisfiableErrorCode, responseMessage.ReasonPhrase));
                        return;
                    }

                    if (!responseMessage.IsSuccessStatusCode)
                    {
                        PostError(serial, false, string.Format("HTTP {0} {1}", (int)responseMessage.StatusCode, responseMessage.ReasonPhrase));
                        return;
                    }

                    if (fromPosition > 0L && responseMessage.StatusCode == HttpStatusCode.OK)
                    {
                        // 服务器忽略了 Range，回了 200 + 整个文件。继续追加会得到损坏文件，直接失败并重下。
                        PostError(serial, true, "Server ignored the Range header, restart the download.");
                        return;
                    }

                    SemaphoreSlim pendingChunks = new SemaphoreSlim(MaxPendingChunks > 0 ? MaxPendingChunks : DefaultMaxPendingChunks);
                    long downloadedBytes = 0L;

                    using (Stream stream = await responseMessage.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false))
                    {
                        int bufferSize = BufferSize > 0 ? BufferSize : DefaultBufferSize;
                        byte[] buffer = new byte[bufferSize];
                        int read;
                        while ((read = await stream.ReadAsync(buffer, 0, buffer.Length, cancellationToken).ConfigureAwait(false)) > 0)
                        {
                            if (!IsDownloadAlive(serial))
                            {
                                return;
                            }

                            // 复制一份：HttpClient 的缓冲会被复用，跨线程交给主线程前必须固定下来。
                            byte[] bytes = new byte[read];
                            Buffer.BlockCopy(buffer, 0, bytes, 0, read);
                            int length = read;

                            // 背压：主线程来不及处理时，先在这里等，避免堆积无限内存。
                            await pendingChunks.WaitAsync(cancellationToken).ConfigureAwait(false);
                            MainThreadDispatcher.Enqueue(() =>
                            {
                                try
                                {
                                    if (m_Disposed || serial != Volatile.Read(ref m_DownloadSerial))
                                    {
                                        return;
                                    }

                                    RaiseUpdateBytes(bytes, length);
                                    if (m_Disposed || serial != Volatile.Read(ref m_DownloadSerial))
                                    {
                                        return;
                                    }

                                    RaiseUpdateLength(length);
                                }
                                finally
                                {
                                    pendingChunks.Release();
                                }
                            });

                            downloadedBytes += read;
                        }
                    }

                    PostComplete(serial, downloadedBytes);
                }
            }
            catch (OperationCanceledException)
            {
                // 主动取消（Reset/超时）不视为错误。
            }
            catch (Exception exception)
            {
                if (IsDownloadAlive(serial))
                {
                    PostError(serial, false, exception.Message);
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
                AutomaticDecompression = DecompressionMethods.None,
                UseCookies = false,
            };

            HttpClient httpClient = new HttpClient(httpClientHandler)
            {
                // 超时由核心库 DownloadManager 按“多久没有收到数据”判定，这里不设自身超时，
                // 否则大文件/慢速网络会被 HttpClient 提前掐断。
                Timeout = System.Threading.Timeout.InfiniteTimeSpan,
            };
            httpClient.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "GodotGameFramework/1.0");
            m_HttpClient = httpClient;
            return m_HttpClient;
        }

        private static HttpRequestMessage BuildRequestMessage(string downloadUri, long fromPosition, long toPosition)
        {
            HttpRequestMessage requestMessage = new HttpRequestMessage(HttpMethod.Get, downloadUri);
            if (fromPosition > 0L)
            {
                string range = toPosition >= fromPosition
                    ? string.Format("bytes={0}-{1}", fromPosition, toPosition)
                    : string.Format("bytes={0}-", fromPosition);
                requestMessage.Headers.TryAddWithoutValidation("Range", range);
            }

            return requestMessage;
        }

        private bool IsDownloadAlive(int serial)
        {
            return !m_Disposed && serial == Volatile.Read(ref m_DownloadSerial);
        }

        private void RaiseUpdateBytes(byte[] bytes, int length)
        {
            EventHandler<DownloadAgentHelperUpdateBytesEventArgs> handler = m_DownloadAgentHelperUpdateBytesEventHandler;
            if (handler == null)
            {
                return;
            }

            DownloadAgentHelperUpdateBytesEventArgs eventArgs = DownloadAgentHelperUpdateBytesEventArgs.Create(bytes, 0, length);
            try
            {
                handler(this, eventArgs);
            }
            finally
            {
                ReferencePool.Release(eventArgs);
            }
        }

        private void RaiseUpdateLength(int deltaLength)
        {
            EventHandler<DownloadAgentHelperUpdateLengthEventArgs> handler = m_DownloadAgentHelperUpdateLengthEventHandler;
            if (handler == null)
            {
                return;
            }

            DownloadAgentHelperUpdateLengthEventArgs eventArgs = DownloadAgentHelperUpdateLengthEventArgs.Create(deltaLength);
            try
            {
                handler(this, eventArgs);
            }
            finally
            {
                ReferencePool.Release(eventArgs);
            }
        }

        private void PostComplete(int serial, long length)
        {
            MainThreadDispatcher.Enqueue(() =>
            {
                if (m_Disposed || serial != Volatile.Read(ref m_DownloadSerial))
                {
                    return;
                }

                EventHandler<DownloadAgentHelperCompleteEventArgs> handler = m_DownloadAgentHelperCompleteEventHandler;
                if (handler == null)
                {
                    return;
                }

                DownloadAgentHelperCompleteEventArgs eventArgs = DownloadAgentHelperCompleteEventArgs.Create(length);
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

        private void PostError(int serial, bool deleteDownloading, string errorMessage)
        {
            MainThreadDispatcher.Enqueue(() =>
            {
                if (m_Disposed || serial != Volatile.Read(ref m_DownloadSerial))
                {
                    return;
                }

                EventHandler<DownloadAgentHelperErrorEventArgs> handler = m_DownloadAgentHelperErrorEventHandler;
                if (handler == null)
                {
                    return;
                }

                DownloadAgentHelperErrorEventArgs eventArgs = DownloadAgentHelperErrorEventArgs.Create(deleteDownloading, errorMessage);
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
