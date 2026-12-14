//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using Godot;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 实体组配置项。
    /// </summary>
    /// <remarks>
    /// 对应上游 <c>EntityComponent+EntityGroup</c>（一个 <c>[Serializable]</c> 的配置类，在 Inspector 里配数组）。
    /// 与 <see cref="UIGroupSetting"/>、<see cref="SoundGroupSetting"/> 保持一致，继承 <see cref="Resource"/> 以支持在 Godot Inspector 中直接编辑和复用。
    /// </remarks>
    public partial class EntityGroupSetting : Resource
    {
        private string m_Name = "Default";
        private float m_InstanceAutoReleaseInterval = 60f;
        private int m_InstanceCapacity = 16;
        private float m_InstanceExpireTime = 60f;
        private int m_InstancePriority = 0;

        /// <summary>
        /// 初始化实体组配置项的新实例（Godot 序列化所需无参构造）。
        /// </summary>
        public EntityGroupSetting()
        {
        }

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
            m_Name = name ?? string.Empty;
            m_InstanceAutoReleaseInterval = instanceAutoReleaseInterval;
            m_InstanceCapacity = instanceCapacity;
            m_InstanceExpireTime = instanceExpireTime;
            m_InstancePriority = instancePriority;
        }

        /// <summary>
        /// 获取或设置实体组名称。
        /// </summary>
        [Export]
        public string Name
        {
            get => m_Name;
            set => m_Name = value ?? string.Empty;
        }

        /// <summary>
        /// 获取或设置实体实例对象池自动释放可释放对象的间隔秒数。
        /// </summary>
        [Export]
        public float InstanceAutoReleaseInterval
        {
            get => m_InstanceAutoReleaseInterval;
            set => m_InstanceAutoReleaseInterval = value;
        }

        /// <summary>
        /// 获取或设置实体实例对象池容量。
        /// </summary>
        [Export]
        public int InstanceCapacity
        {
            get => m_InstanceCapacity;
            set => m_InstanceCapacity = value;
        }

        /// <summary>
        /// 获取或设置实体实例对象池对象过期秒数。
        /// </summary>
        [Export]
        public float InstanceExpireTime
        {
            get => m_InstanceExpireTime;
            set => m_InstanceExpireTime = value;
        }

        /// <summary>
        /// 获取或设置实体实例对象池的优先级。
        /// </summary>
        [Export]
        public int InstancePriority
        {
            get => m_InstancePriority;
            set => m_InstancePriority = value;
        }
    }
}
