//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.Event;
using GameFramework.Network;
using System;
using System.Collections.Generic;
using System.Threading;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 网络组件。
    /// </summary>
    /// <remarks>
    /// 上游该组件是纯门面：真正的 TCP 收发在核心库 <c>NetworkManager</c> 里（基于 <c>System.Net.Sockets</c>），
    /// 适配层只负责把管理器的内部事件转成“适配层事件”抛给业务。
    /// Godot 版不需要改用 <c>StreamPeerTCP</c>：.NET 的 Socket 在 Godot/Mono 与 .NET 主机上都可用，
    /// 换成引擎内建实现反而会丢掉核心库的分包、心跳、重连等逻辑。
    /// <para>
    /// 事件有两个出口，二者都保留：
    /// <list type="bullet">
    /// <item><b>全局事件组件</b>（<see cref="EventComponent"/>）：与上游行为完全一致，
    /// 业务仍可 <c>GameEntry.GetComponent&lt;EventComponent&gt;().Subscribe(NetworkConnectedEventArgs.EventId, ...)</c>；</item>
    /// <item><b>C# 事件</b>（<see cref="NetworkConnected"/> 等）：Godot 版新增的直连方式，
    /// 少一层事件池转发，适合只在网络组件上订阅的模块。</item>
    /// </list>
    /// </para>
    /// <para>
    /// 线程注意：核心库在 socket 工作线程上抛事件，而 Godot 的 Node/Resource 只能在主线程访问，
    /// 所以 C# 事件在非主线程触发时会经 <see cref="MainThreadDispatcher"/> 切回主线程再回调；
    /// 转发给事件组件的那一路本就是线程安全队列，保持原样。
    /// </para>
    /// </remarks>
    public sealed partial class NetworkComponent : GameFrameworkComponent
    {
        private INetworkManager m_NetworkManager = null;
        private EventComponent m_EventComponent = null;
        private int m_MainThreadId = -1;
        private bool m_EventComponentMissingLogged = false;

        /// <summary>
        /// 网络连接成功事件（主线程回调）。
        /// </summary>
        public event EventHandler<NetworkConnectedEventArgs> NetworkConnected;

        /// <summary>
        /// 网络连接关闭事件（主线程回调）。
        /// </summary>
        public event EventHandler<NetworkClosedEventArgs> NetworkClosed;

        /// <summary>
        /// 网络心跳包丢失事件（主线程回调）。
        /// </summary>
        public event EventHandler<NetworkMissHeartBeatEventArgs> NetworkMissHeartBeat;

        /// <summary>
        /// 网络错误事件（主线程回调）。
        /// </summary>
        public event EventHandler<NetworkErrorEventArgs> NetworkError;

        /// <summary>
        /// 用户自定义网络错误事件（主线程回调）。
        /// </summary>
        public event EventHandler<NetworkCustomErrorEventArgs> NetworkCustomError;

        /// <summary>
        /// 获取网络频道数量。
        /// </summary>
        public int NetworkChannelCount
        {
            get
            {
                return m_NetworkManager.NetworkChannelCount;
            }
        }

        /// <summary>
        /// 获取网络管理器（供同程序集内的其它组件复用）。
        /// </summary>
        internal INetworkManager NetworkManager
        {
            get
            {
                return m_NetworkManager;
            }
        }

        /// <summary>
        /// 组件初始化（等价上游 <c>Awake</c>）。
        /// </summary>
        /// <remarks>
        /// 这里就把管理器事件挂上，而不是等 <c>Start</c>：Godot 的 _Ready 是子先父后，
        /// 组件可能在被加入场景的当帧就收到连接回调，晚挂会丢事件。
        /// </remarks>
        protected override void OnGameFrameworkComponentInit()
        {
            m_MainThreadId = Thread.CurrentThread.ManagedThreadId;

            m_NetworkManager = GameFrameworkEntry.GetModule<INetworkManager>();
            if (m_NetworkManager == null)
            {
                Log.Fatal("Network manager is invalid.");
                return;
            }

            m_NetworkManager.NetworkConnected += OnNetworkConnected;
            m_NetworkManager.NetworkClosed += OnNetworkClosed;
            m_NetworkManager.NetworkMissHeartBeat += OnNetworkMissHeartBeat;
            m_NetworkManager.NetworkError += OnNetworkError;
            m_NetworkManager.NetworkCustomError += OnNetworkCustomError;

            // 组件注册顺序不保证事件组件已就绪；取不到就在真正抛事件时惰性重试。
            m_EventComponent = GameEntry.GetComponent<EventComponent>();
        }

        /// <inheritdoc/>
        public override void _ExitTree()
        {
            // 网络管理器是跨场景的模块，组件销毁时必须摘掉委托，否则旧组件会被一直引用。
            if (m_NetworkManager != null)
            {
                m_NetworkManager.NetworkConnected -= OnNetworkConnected;
                m_NetworkManager.NetworkClosed -= OnNetworkClosed;
                m_NetworkManager.NetworkMissHeartBeat -= OnNetworkMissHeartBeat;
                m_NetworkManager.NetworkError -= OnNetworkError;
                m_NetworkManager.NetworkCustomError -= OnNetworkCustomError;
            }

            base._ExitTree();
        }

        /// <summary>
        /// 检查是否存在网络频道。
        /// </summary>
        /// <param name="name">网络频道名称。</param>
        /// <returns>是否存在网络频道。</returns>
        public bool HasNetworkChannel(string name)
        {
            return m_NetworkManager.HasNetworkChannel(name);
        }

        /// <summary>
        /// 获取网络频道。
        /// </summary>
        /// <param name="name">网络频道名称。</param>
        /// <returns>要获取的网络频道。</returns>
        public INetworkChannel GetNetworkChannel(string name)
        {
            return m_NetworkManager.GetNetworkChannel(name);
        }

        /// <summary>
        /// 获取所有网络频道。
        /// </summary>
        /// <returns>所有网络频道。</returns>
        public INetworkChannel[] GetAllNetworkChannels()
        {
            return m_NetworkManager.GetAllNetworkChannels();
        }

        /// <summary>
        /// 获取所有网络频道。
        /// </summary>
        /// <param name="results">所有网络频道。</param>
        public void GetAllNetworkChannels(List<INetworkChannel> results)
        {
            m_NetworkManager.GetAllNetworkChannels(results);
        }

        /// <summary>
        /// 创建网络频道。
        /// </summary>
        /// <param name="name">网络频道名称。</param>
        /// <param name="serviceType">网络服务类型。</param>
        /// <param name="networkChannelHelper">网络频道辅助器。</param>
        /// <returns>要创建的网络频道。</returns>
        public INetworkChannel CreateNetworkChannel(string name, ServiceType serviceType, INetworkChannelHelper networkChannelHelper)
        {
            return m_NetworkManager.CreateNetworkChannel(name, serviceType, networkChannelHelper);
        }

        /// <summary>
        /// 销毁网络频道。
        /// </summary>
        /// <param name="name">网络频道名称。</param>
        /// <returns>是否销毁网络频道成功。</returns>
        public bool DestroyNetworkChannel(string name)
        {
            return m_NetworkManager.DestroyNetworkChannel(name);
        }

        private void OnNetworkConnected(object sender, GameFramework.Network.NetworkConnectedEventArgs e)
        {
            RelayToEventComponent(NetworkConnectedEventArgs.Create(e));

            NetworkConnectedEventArgs args = NetworkConnectedEventArgs.Create(e);
            Dispatch(args, InvokeNetworkConnected);
        }

        private void OnNetworkClosed(object sender, GameFramework.Network.NetworkClosedEventArgs e)
        {
            RelayToEventComponent(NetworkClosedEventArgs.Create(e));

            NetworkClosedEventArgs args = NetworkClosedEventArgs.Create(e);
            Dispatch(args, InvokeNetworkClosed);
        }

        private void OnNetworkMissHeartBeat(object sender, GameFramework.Network.NetworkMissHeartBeatEventArgs e)
        {
            RelayToEventComponent(NetworkMissHeartBeatEventArgs.Create(e));

            NetworkMissHeartBeatEventArgs args = NetworkMissHeartBeatEventArgs.Create(e);
            Dispatch(args, InvokeNetworkMissHeartBeat);
        }

        private void OnNetworkError(object sender, GameFramework.Network.NetworkErrorEventArgs e)
        {
            RelayToEventComponent(NetworkErrorEventArgs.Create(e));

            NetworkErrorEventArgs args = NetworkErrorEventArgs.Create(e);
            Dispatch(args, InvokeNetworkError);
        }

        private void OnNetworkCustomError(object sender, GameFramework.Network.NetworkCustomErrorEventArgs e)
        {
            RelayToEventComponent(NetworkCustomErrorEventArgs.Create(e));

            NetworkCustomErrorEventArgs args = NetworkCustomErrorEventArgs.Create(e);
            Dispatch(args, InvokeNetworkCustomError);
        }

        private void InvokeNetworkConnected(NetworkConnectedEventArgs e)
        {
            NetworkConnected?.Invoke(this, e);
        }

        private void InvokeNetworkClosed(NetworkClosedEventArgs e)
        {
            NetworkClosed?.Invoke(this, e);
        }

        private void InvokeNetworkMissHeartBeat(NetworkMissHeartBeatEventArgs e)
        {
            NetworkMissHeartBeat?.Invoke(this, e);
        }

        private void InvokeNetworkError(NetworkErrorEventArgs e)
        {
            NetworkError?.Invoke(this, e);
        }

        private void InvokeNetworkCustomError(NetworkCustomErrorEventArgs e)
        {
            NetworkCustomError?.Invoke(this, e);
        }

        /// <summary>
        /// 把适配层事件转发给全局事件组件（等价上游的 <c>m_EventComponent.Fire</c>）。
        /// </summary>
        /// <param name="e">要抛出的事件（所有权移交给事件池）。</param>
        private void RelayToEventComponent(GameEventArgs e)
        {
            if (m_EventComponent == null)
            {
                m_EventComponent = GameEntry.GetComponent<EventComponent>();
            }

            if (m_EventComponent == null)
            {
                if (!m_EventComponentMissingLogged)
                {
                    m_EventComponentMissingLogged = true;
                    // 上游此处用 Fatal（会抛异常）；在网络线程上抛异常会打断收包循环，这里降级为只报一次错误。
                    Log.Error("Event component is invalid, network events will not be dispatched to event component.");
                }

                ReferencePool.Release(e);
                return;
            }

            // EventComponent.Fire 内部是线程安全队列，可以在网络线程调用，事件会在主线程分发。
            m_EventComponent.Fire(this, e);
        }

        /// <summary>
        /// 在主线程回调 C# 事件，并保证事件参数最终归还引用池。
        /// </summary>
        /// <typeparam name="T">事件参数类型。</typeparam>
        /// <param name="e">事件参数。</param>
        /// <param name="handler">回调。</param>
        private void Dispatch<T>(T e, Action<T> handler) where T : GameEventArgs
        {
            if (Thread.CurrentThread.ManagedThreadId == m_MainThreadId)
            {
                try
                {
                    handler(e);
                }
                finally
                {
                    ReferencePool.Release(e);
                }

                return;
            }

            MainThreadDispatcher.Enqueue(() =>
            {
                try
                {
                    handler(e);
                }
                finally
                {
                    ReferencePool.Release(e);
                }
            });
        }
    }
}
