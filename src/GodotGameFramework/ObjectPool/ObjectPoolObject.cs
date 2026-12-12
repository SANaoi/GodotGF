//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using System;
using GameFramework;
using GameFramework.ObjectPool;
using Godot;
using CoreObjectBase = GameFramework.ObjectPool.ObjectBase;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 核心对象池条目（把 Godot 节点包装成 <see cref="GameFramework.ObjectPool.ObjectBase"/>）。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 核心库的 <c>IObjectPoolManager</c> 只接受 <see cref="GameFramework.ObjectPool.ObjectBase"/> 派生类型，
    /// 而 Godot 的被池化对象是 <see cref="Node"/>，两者不能同时继承（C# 单继承）。
    /// 本类就是桥：<c>Target</c> 指向节点，核心回调转发到节点的生命周期方法。
    /// </para>
    /// <para>
    /// 支持两种节点：
    /// </para>
    /// <list type="bullet">
    /// <item>普通 <see cref="Node"/>（Sprite2D、Node3D、PackedScene 实例等）：直接池化，只有核心库的
    /// 获取/回收/释放行为；</item>
    /// <item><see cref="ObjectBase"/> 派生节点：额外获得 <c>OnInit/OnSpawn/OnUnspawn/OnUpdate/OnDestroy</c>
    /// 生命周期回调与 <c>SpawnCount</c>。</item>
    /// </list>
    /// <para>
    /// 典型用法：
    /// <code>
    /// IObjectPool&lt;ObjectPoolObject&gt; pool = objectPoolComponent.CreateNodeObjectPool("bullet", true);
    /// objectPoolComponent.RegisterNode(pool, packedScene.Instantiate(), false);
    /// Node bullet = objectPoolComponent.SpawnNode(pool);
    /// </code>
    /// </para>
    /// </remarks>
    public sealed partial class ObjectPoolObject : CoreObjectBase
    {
        private Node m_Node;
        private ObjectBase m_Object;
        private IObjectPool<ObjectPoolObject> m_Pool;

        /// <summary>
        /// 获取被包装的 Godot 节点。
        /// </summary>
        public Node Node
        {
            get
            {
                return m_Node;
            }
        }

        /// <summary>
        /// 获取被包装的节点（若该节点是 <see cref="ObjectBase"/>）；否则为 <c>null</c>。
        /// </summary>
        public ObjectBase Object
        {
            get
            {
                return m_Object;
            }
        }

        /// <summary>
        /// 获取该条目所属的对象池（用于 <see cref="ObjectBase.Release"/> 归还）。
        /// </summary>
        public IObjectPool<ObjectPoolObject> Pool
        {
            get
            {
                return m_Pool;
            }
        }

        /// <summary>
        /// 创建对象池条目。
        /// </summary>
        /// <param name="objectPool">条目所属的对象池（可为 <c>null</c>，此时 <see cref="ObjectBase.Release"/> 直接销毁节点）。</param>
        /// <param name="node">被包装的节点。</param>
        /// <param name="spawned">是否立即视为已获取。</param>
        /// <returns>创建的对象池条目。</returns>
        /// <exception cref="GameFrameworkException">节点无效时抛出。</exception>
        public static ObjectPoolObject Create(IObjectPool<ObjectPoolObject> objectPool, Node node, bool spawned)
        {
            if (node == null)
            {
                throw new GameFrameworkException("Node is invalid.");
            }

            ObjectPoolObject objectPoolObject = ReferencePool.Acquire<ObjectPoolObject>();
            objectPoolObject.m_Pool = objectPool;
            objectPoolObject.m_Node = node;
            objectPoolObject.m_Object = node as ObjectBase;
            // 名称交给核心对象池做按名获取；锁定/优先级用默认值，之后可通过核心 API 调整。
            objectPoolObject.Initialize(node.Name.ToString(), node);
            if (objectPoolObject.m_Object != null)
            {
                objectPoolObject.m_Object.AttachObjectPoolObject(objectPoolObject);
            }

            // 注意：spawned 由调用方通过 IObjectPool.Register(obj, spawned) 传入，
            // 核心库在那里会调用 OnSpawn()，本方法不重复触发（否则 SpawnCount 会翻倍）。
            return objectPoolObject;
        }

        /// <summary>
        /// 清理对象池条目。
        /// </summary>
        public override void Clear()
        {
            m_Node = null;
            m_Object = null;
            m_Pool = null;
            base.Clear();
        }

        /// <summary>
        /// 获取对象时的事件（转发给节点的生命周期回调）。
        /// </summary>
        protected internal override void OnSpawn()
        {
            base.OnSpawn();

            if (m_Object != null)
            {
                m_Object.NotifySpawn();
            }
        }

        /// <summary>
        /// 回收对象时的事件（转发给节点的生命周期回调）。
        /// </summary>
        protected internal override void OnUnspawn()
        {
            base.OnUnspawn();

            if (m_Object != null)
            {
                m_Object.NotifyUnspawn();
            }
        }

        /// <summary>
        /// 释放对象（核心对象池在对象过期/超容量/关闭时调用）。
        /// </summary>
        /// <param name="isShutdown">是否是关闭对象池时触发。</param>
        protected internal override void Release(bool isShutdown)
        {
            if (m_Object != null)
            {
                m_Object.NotifyDestroy(isShutdown);
                m_Object = null;
            }
            else if (m_Node != null && GodotObject.IsInstanceValid(m_Node))
            {
                m_Node.QueueFree();
            }

            m_Node = null;
        }
    }
}
