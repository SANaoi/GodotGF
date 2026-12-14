//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.Event;
using System;
using System.Collections.Generic;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 事件组件。
    /// </summary>
    /// <remarks>
    /// 与上游一致：核心职责是暴露核心库的 <see cref="IEventManager"/>（订阅/取消/抛出）。
    /// 与上游的差异：上游额外提供 UnityEvent 形式的组件级事件，本移植统一用 C# 事件，
    /// 因此这里只保留事件池通道；需要组件级事件时由具体模块暴露自己的 C# 事件。
    /// </remarks>
    public partial class EventComponent : GameFrameworkComponent
    {
        private const int MaxRecentEvents = 30;

        private IEventManager m_EventManager = null;
        private readonly object m_RecentEventsLock = new object();
        private readonly Queue<string> m_RecentEvents = new Queue<string>();

        /// <summary>
        /// 获取事件处理函数的数量。
        /// </summary>
        public int EventHandlerCount
        {
            get
            {
                return m_EventManager.EventHandlerCount;
            }
        }

        /// <summary>
        /// 获取事件数量。
        /// </summary>
        public int EventCount
        {
            get
            {
                return m_EventManager.EventCount;
            }
        }

        /// <summary>
        /// 获取事件管理器。
        /// </summary>
        internal IEventManager EventManager
        {
            get
            {
                return m_EventManager;
            }
        }

        /// <summary>
        /// 获取游戏框架组件初始化。
        /// </summary>
        protected override void OnGameFrameworkComponentInit()
        {
            m_EventManager = GameFrameworkEntry.GetModule<IEventManager>();
            if (m_EventManager == null)
            {
                Log.Fatal("Event manager is invalid.");
                return;
            }
        }

        /// <summary>
        /// 获取事件处理函数的数量。
        /// </summary>
        /// <param name="id">事件类型编号。</param>
        /// <returns>事件处理函数的数量。</returns>
        public int Count(int id)
        {
            return m_EventManager.Count(id);
        }

        /// <summary>
        /// 检查是否存在事件处理函数。
        /// </summary>
        /// <param name="id">事件类型编号。</param>
        /// <param name="handler">要检查的事件处理函数。</param>
        /// <returns>是否存在事件处理函数。</returns>
        public bool Check(int id, EventHandler<GameEventArgs> handler)
        {
            return m_EventManager.Check(id, handler);
        }

        /// <summary>
        /// 订阅事件处理回调函数。
        /// </summary>
        /// <param name="id">事件类型编号。</param>
        /// <param name="handler">要订阅的事件处理回调函数。</param>
        public void Subscribe(int id, EventHandler<GameEventArgs> handler)
        {
            m_EventManager.Subscribe(id, handler);
        }

        /// <summary>
        /// 取消订阅事件处理回调函数。
        /// </summary>
        /// <param name="id">事件类型编号。</param>
        /// <param name="handler">要取消订阅的事件处理回调函数。</param>
        public void Unsubscribe(int id, EventHandler<GameEventArgs> handler)
        {
            m_EventManager.Unsubscribe(id, handler);
        }

        /// <summary>
        /// 设置默认事件处理函数。
        /// </summary>
        /// <param name="handler">要设置的默认事件处理函数。</param>
        public void SetDefaultHandler(EventHandler<GameEventArgs> handler)
        {
            m_EventManager.SetDefaultHandler(handler);
        }

        /// <summary>
        /// 获取最近派发事件的快照（供调试器窗口查看）。
        /// </summary>
        public string[] GetRecentEventsSnapshot()
        {
            lock (m_RecentEventsLock)
            {
                return m_RecentEvents.ToArray();
            }
        }

        /// <summary>
        /// 抛出事件，这个操作是线程安全的，即使不在主线程中抛出，也可保证在主线程中回调事件处理函数，但事件会在抛出后的下一帧分发。
        /// </summary>
        /// <param name="sender">事件发送者。</param>
        /// <param name="e">事件内容。</param>
        public void Fire(object sender, GameEventArgs e)
        {
            RecordEvent(sender, e, immediate: false);
            m_EventManager.Fire(sender, e);
        }

        /// <summary>
        /// 抛出事件立即模式，这个操作不是线程安全的，事件会立刻分发。
        /// </summary>
        /// <param name="sender">事件发送者。</param>
        /// <param name="e">事件内容。</param>
        public void FireNow(object sender, GameEventArgs e)
        {
            RecordEvent(sender, e, immediate: true);
            m_EventManager.FireNow(sender, e);
        }

        private void RecordEvent(object sender, GameEventArgs e, bool immediate)
        {
            string eventName = e != null ? e.GetType().Name : "null";
            string senderName = sender != null ? sender.GetType().Name : "null";
            string mode = immediate ? "FireNow" : "Fire";
            string entry = $"[{DateTime.Now:HH:mm:ss}] {mode} {eventName} (from {senderName})";

            lock (m_RecentEventsLock)
            {
                if (m_RecentEvents.Count >= MaxRecentEvents)
                {
                    m_RecentEvents.Dequeue();
                }

                m_RecentEvents.Enqueue(entry);
            }
        }
    }
}
