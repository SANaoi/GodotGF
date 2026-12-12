//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using System;
using Godot;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 对象基类（对象池中被池化的对象）。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 上游（Unity）的 <c>UnityGameFramework.Runtime.ObjectBase</c> 是 <c>MonoBehaviour</c>，
    /// 生命周期由 <c>ObjectPoolComponent</c> 每帧驱动（<c>OnInit / OnSpawn / OnUnspawn / OnUpdate / OnDestroy</c>）。
    /// Godot 版改为继承 <see cref="Node"/>：<c>OnUpdate</c> 直接落在 <see cref="_Process"/>、
    /// <c>OnDestroy</c> 落在 <see cref="_ExitTree"/>，不再需要组件集中驱动。
    /// </para>
    /// <para>
    /// 与核心库 <see cref="GameFramework.ObjectPool.ObjectBase"/> 的关系：
    /// 核心库的 <c>ObjectBase</c> 是“池内条目”（持有 <c>Target</c>、加锁、优先级、过期时间），
    /// 本类是“被池化的节点”。两者通过 <see cref="ObjectPoolObject"/> 桥接：
    /// <c>ObjectPoolComponent.RegisterObject</c> 会为节点创建一个 <see cref="ObjectPoolObject"/> 包装，
    /// 再注册进核心对象池；核心对象池回调 <c>OnSpawn/OnUnspawn/Release</c> 时转发给本类。
    /// </para>
    /// <para>
    /// 命名提醒：本类型与核心库 <c>GameFramework.ObjectPool.ObjectBase</c> 同名，
    /// 在 <c>GodotGameFramework.Runtime</c> 命名空间内使用核心类型时请写全名
    /// （或 <c>using CoreObjectBase = GameFramework.ObjectPool.ObjectBase;</c>）。
    /// </para>
    /// </remarks>
    public abstract partial class ObjectBase : Node
    {
        private int m_SpawnCount;
        private bool m_Destroyed;
        private object m_UserData;
        private ObjectPoolObject m_ObjectPoolObject;

        /// <summary>
        /// 获取对象被获取的次数（即当前引用计数）。
        /// </summary>
        public int SpawnCount
        {
            get
            {
                return m_SpawnCount;
            }
        }

        /// <summary>
        /// 获取对象是否处于被获取状态。
        /// </summary>
        public bool IsSpawned
        {
            get
            {
                return m_SpawnCount > 0;
            }
        }

        /// <summary>
        /// 获取对象名称（即 Godot 的 <see cref="Node.Name"/>）。
        /// </summary>
        /// <remarks>
        /// 上游 <c>ObjectBase.Name</c> 是独立字段；Godot 的 <see cref="Node"/> 已经带有
        /// <see cref="Node.Name"/>，故直接复用，避免隐藏基类成员造成语义混乱。
        /// </remarks>
        public string ObjectName
        {
            get
            {
                return Name.ToString();
            }
        }

        /// <summary>
        /// 获取用户自定义数据（由 <see cref="Init"/> 传入）。
        /// </summary>
        public object UserData
        {
            get
            {
                return m_UserData;
            }
        }

        /// <summary>
        /// 获取该节点在核心对象池中的包装对象（未注册进对象池时为 <c>null</c>）。
        /// </summary>
        public ObjectPoolObject ObjectPoolObject
        {
            get
            {
                return m_ObjectPoolObject;
            }
        }

        /// <summary>
        /// 初始化对象（等价上游 <c>ObjectBase.OnInit</c> 的入口）。
        /// </summary>
        /// <param name="userData">用户自定义数据。</param>
        public void Init(object userData)
        {
            m_UserData = userData;
            OnInit(userData);
            SetProcess(m_SpawnCount > 0);
        }

        /// <summary>
        /// 获取对象时的回调。
        /// </summary>
        public virtual void OnSpawn()
        {
        }

        /// <summary>
        /// 回收对象时的回调。
        /// </summary>
        public virtual void OnUnspawn()
        {
        }

        /// <summary>
        /// 对象初始化时的回调。
        /// </summary>
        /// <param name="userData">用户自定义数据。</param>
        public virtual void OnInit(object userData)
        {
        }

        /// <summary>
        /// 对象轮询时的回调（仅在 <see cref="SpawnCount"/> 大于 0 时调用）。
        /// </summary>
        /// <param name="elapseSeconds">逻辑流逝时间，以秒为单位。</param>
        /// <param name="realElapseSeconds">真实流逝时间，以秒为单位。</param>
        public virtual void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
        }

        /// <summary>
        /// 对象销毁时的回调。
        /// </summary>
        public virtual void OnDestroy()
        {
        }

        /// <summary>
        /// 回收对象：已注册进对象池则归还对象池，否则直接从场景树中释放。
        /// </summary>
        /// <remarks>
        /// 对应上游 <c>ObjectBase.Release()</c>。归还对象池时，下次 <c>Spawn</c> 会复用同一节点，
        /// 因此不要在这里做 <c>QueueFree</c> 之外的资源释放（放到 <see cref="OnDestroy"/>）。
        /// </remarks>
        public void Release()
        {
            if (m_ObjectPoolObject != null && m_ObjectPoolObject.Pool != null)
            {
                m_ObjectPoolObject.Pool.Unspawn(m_ObjectPoolObject);
                return;
            }

            QueueFree();
        }

        /// <inheritdoc/>
        public override void _Ready()
        {
            base._Ready();
            // 未处于获取状态时不参与每帧轮询，省掉一次虚调用。
            SetProcess(m_SpawnCount > 0);
        }

        /// <inheritdoc/>
        public override void _Process(double delta)
        {
            if (m_SpawnCount <= 0)
            {
                return;
            }

            // Godot 只给一个 delta；核心库区分逻辑时间/真实时间，这里两者取同一个值，
            // 需要时间缩放的场景可在 OnUpdate 里自行乘 TimeScale。
            OnUpdate((float)delta, (float)delta);
        }

        /// <inheritdoc/>
        public override void _ExitTree()
        {
            if (!m_Destroyed)
            {
                m_Destroyed = true;
                OnDestroy();
            }

            base._ExitTree();
        }

        /// <summary>
        /// 关联核心对象池包装对象（由 <see cref="ObjectPoolObject.Create"/> 调用）。
        /// </summary>
        /// <param name="objectPoolObject">对象池包装对象。</param>
        internal void AttachObjectPoolObject(ObjectPoolObject objectPoolObject)
        {
            m_ObjectPoolObject = objectPoolObject;
        }

        /// <summary>
        /// 通知对象已被获取（由 <see cref="ObjectPoolObject"/> 转发核心对象池回调）。
        /// </summary>
        internal void NotifySpawn()
        {
            m_SpawnCount++;
            SetProcess(true);
            OnSpawn();
        }

        /// <summary>
        /// 通知对象已被回收。
        /// </summary>
        internal void NotifyUnspawn()
        {
            if (m_SpawnCount > 0)
            {
                m_SpawnCount--;
            }

            OnUnspawn();

            if (m_SpawnCount <= 0)
            {
                SetProcess(false);
            }
        }

        /// <summary>
        /// 通知对象被对象池真正释放（销毁）。
        /// </summary>
        /// <param name="isShutdown">是否是关闭对象池时触发。</param>
        internal void NotifyDestroy(bool isShutdown)
        {
            if (!m_Destroyed)
            {
                m_Destroyed = true;
                OnDestroy();
            }

            m_ObjectPoolObject = null;
            m_SpawnCount = 0;
            QueueFree();
        }
    }
}
