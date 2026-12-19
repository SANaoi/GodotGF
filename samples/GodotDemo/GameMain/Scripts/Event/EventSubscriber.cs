//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/Extension/EventSubscriber.cs
//------------------------------------------------------------

using System;
using GameFramework;
using GameFramework.Event;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>事件订阅器：统一记录订阅并在关闭/隐藏时一键退订，防止事件泄漏。</summary>
    public sealed class EventSubscriber : IReference
    {
        private readonly GameFrameworkMultiDictionary<int, EventHandler<GameEventArgs>> m_EventHandlers =
            new GameFrameworkMultiDictionary<int, EventHandler<GameEventArgs>>();

        public object Owner { get; private set; }

        public static EventSubscriber Create(object owner)
        {
            EventSubscriber subscriber = ReferencePool.Acquire<EventSubscriber>();
            subscriber.Owner = owner;
            return subscriber;
        }

        public void Subscribe(int id, EventHandler<GameEventArgs> handler)
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler), "Event handler is invalid.");
            }

            if (GameEntry.Event == null)
            {
                return;
            }

            m_EventHandlers.Add(id, handler);
            GameEntry.Event.Subscribe(id, handler);
        }

        public void Unsubscribe(int id, EventHandler<GameEventArgs> handler)
        {
            if (handler == null)
            {
                return;
            }

            if (m_EventHandlers.Remove(id, handler))
            {
                GameEntry.Event?.Unsubscribe(id, handler);
            }
        }

        public void UnsubscribeAll()
        {
            if (GameEntry.Event != null)
            {
                foreach (var pair in m_EventHandlers)
                {
                    foreach (EventHandler<GameEventArgs> handler in pair.Value)
                    {
                        GameEntry.Event.Unsubscribe(pair.Key, handler);
                    }
                }
            }

            m_EventHandlers.Clear();
        }

        public void Clear()
        {
            UnsubscribeAll();
            Owner = null;
        }
    }
}
