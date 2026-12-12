//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 实体组配置项。
    /// </summary>
    /// <remarks>
    /// 对应上游 <c>EntityComponent+EntityGroup</c>（一个 <c>[Serializable]</c> 的配置类，在 Inspector 里配数组）。
    /// Godot 的 <c>[Export]</c> 无法直接导出普通 C# 类的数组（只支持 Variant 兼容类型 / <c>Resource</c>），
    /// 因此这里保留为普通类，由代码填充：
    /// <code>
    /// entityComponent.EntityGroups.Add(new EntityGroupSetting("Monster", 60f, 16, 60f, 0));
    /// </code>
    /// 若需要编辑器可视化配置，可自行把它改成 <c>Resource</c> 子类并加 <c>[GlobalClass]</c>。
    /// </remarks>
    public sealed class EntityGroupSetting
    {
        private readonly string m_Name;
        private readonly float m_InstanceAutoReleaseInterval;
        private readonly int m_InstanceCapacity;
        private readonly float m_InstanceExpireTime;
        private readonly int m_InstancePriority;

        /// <summary>
        /// 初始化实体组配置项的新实例。
        /// </summary>
        /// <param name="name">实体组名称。</param>
        /// <param name="instanceAutoReleaseInterval">实体实例对象池自动释放可释放对象的间隔秒数。</param>
        /// <param name="instanceCapacity">实体实例对象池容量。</param>
        /// <param name="instanceExpireTime">实体实例对象池对象过期秒数。</param>
        /// <param name="instancePriority">实体实例对象池的优先级。</param>
        public EntityGroupSetting(string name, float instanceAutoReleaseInterval, int instanceCapacity, float instanceExpireTime, int instancePriority)
        {
            m_Name = name;
            m_InstanceAutoReleaseInterval = instanceAutoReleaseInterval;
            m_InstanceCapacity = instanceCapacity;
            m_InstanceExpireTime = instanceExpireTime;
            m_InstancePriority = instancePriority;
        }

        /// <summary>
        /// 获取实体组名称。
        /// </summary>
        public string Name
        {
            get
            {
                return m_Name;
            }
        }

        /// <summary>
        /// 获取实体实例对象池自动释放可释放对象的间隔秒数。
        /// </summary>
        public float InstanceAutoReleaseInterval
        {
            get
            {
                return m_InstanceAutoReleaseInterval;
            }
        }

        /// <summary>
        /// 获取实体实例对象池容量。
        /// </summary>
        public int InstanceCapacity
        {
            get
            {
                return m_InstanceCapacity;
            }
        }

        /// <summary>
        /// 获取实体实例对象池对象过期秒数。
        /// </summary>
        public float InstanceExpireTime
        {
            get
            {
                return m_InstanceExpireTime;
            }
        }

        /// <summary>
        /// 获取实体实例对象池的优先级。
        /// </summary>
        public int InstancePriority
        {
            get
            {
                return m_InstancePriority;
            }
        }
    }
}
