//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/Entity/EntityLogic/EntityLogicBase.cs
//------------------------------------------------------------

using System;
using GameFramework;
using GameFramework.Event;
using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>游戏实体逻辑基类：统一处理 EntityData 绑定/归还、位姿初始化、暂停标记与 EventSubscriber 生命周期。</summary>
    public abstract class EntityLogicBase : EntityLogic, IPause
    {
        private EntityData m_EntityData;
        private EventSubscriber m_EventSubscriber;

        protected bool IsPaused { get; private set; }

        public int Id => Entity != null ? Entity.Id : 0;

        public EntityData Data => m_EntityData;

        protected override void OnShow(object userData)
        {
            base.OnShow(userData);

            m_EntityData = userData as EntityData;
            if (m_EntityData == null)
            {
                Log.Error("Entity '{0}' received invalid EntityData (expected subclass of EntityData).", GetType().Name);
                return;
            }

            Name = Utility.Text.Format("[Entity {0}]", Id);

            if (EntityNode is Node3D node3D)
            {
                if (node3D.IsInsideTree())
                {
                    node3D.GlobalPosition = m_EntityData.Position;
                    node3D.Quaternion = m_EntityData.Rotation;
                }
                else
                {
                    node3D.Position = m_EntityData.Position;
                    node3D.Quaternion = m_EntityData.Rotation;
                }

                node3D.Scale = Vector3.One;
            }
        }

        protected override void OnHide(bool isShutdown, object userData)
        {
            UnsubscribeAll();
            if (m_EventSubscriber != null)
            {
                ReferencePool.Release(m_EventSubscriber);
                m_EventSubscriber = null;
            }

            if (m_EntityData != null)
            {
                ReferencePool.Release(m_EntityData);
                m_EntityData = null;
            }

            IsPaused = false;
            base.OnHide(isShutdown, userData);
        }

        protected void Subscribe(int id, EventHandler<GameEventArgs> handler)
        {
            if (m_EventSubscriber == null)
            {
                m_EventSubscriber = EventSubscriber.Create(this);
            }

            m_EventSubscriber.Subscribe(id, handler);
        }

        protected void Unsubscribe(int id, EventHandler<GameEventArgs> handler)
        {
            m_EventSubscriber?.Unsubscribe(id, handler);
        }

        protected void UnsubscribeAll()
        {
            m_EventSubscriber?.UnsubscribeAll();
        }

        public virtual void Pause()
        {
            IsPaused = true;
        }

        public virtual void Resume()
        {
            IsPaused = false;
        }
    }
}
