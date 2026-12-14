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
    /// 声音组配置。
    /// </summary>
    /// <remarks>
    /// 等价上游 <c>SoundComponent</c> 里 <c>[SerializeField] SoundGroup[] m_SoundGroups</c> 的数组元素
    /// （上游是 <c>[Serializable]</c> 的嵌套类，Godot 的 <c>[Export]</c> 不支持普通 C# 类，改用 <see cref="Resource"/>）。
    /// 用法：在 <c>SoundComponent</c> 的 <c>SoundGroups</c> 数组里逐个添加本资源，或用 <c>.tres</c> 资产复用。
    /// </remarks>
    public partial class SoundGroupSetting : Resource
    {
        [Export]
        private string m_Name = string.Empty;

        [Export]
        private bool m_AvoidBeingReplacedBySamePriority = false;

        [Export]
        private bool m_Mute = false;

        [Export(PropertyHint.Range, "0,1,0.01")]
        private float m_Volume = 1f;

        [Export]
        private int m_AgentHelperCount = 4;

        public SoundGroupSetting()
        {
        }

        public SoundGroupSetting(string name, bool avoidBeingReplacedBySamePriority, bool mute, float volume, int agentHelperCount)
        {
            m_Name = name ?? string.Empty;
            m_AvoidBeingReplacedBySamePriority = avoidBeingReplacedBySamePriority;
            m_Mute = mute;
            m_Volume = volume;
            m_AgentHelperCount = agentHelperCount;
        }

        /// <summary>
        /// 获取声音组名称。
        /// </summary>
        public string Name
        {
            get
            {
                return m_Name;
            }
        }

        /// <summary>
        /// 获取声音组中的声音是否避免被同优先级声音替换。
        /// </summary>
        public bool AvoidBeingReplacedBySamePriority
        {
            get
            {
                return m_AvoidBeingReplacedBySamePriority;
            }
        }

        /// <summary>
        /// 获取声音组是否静音。
        /// </summary>
        public bool Mute
        {
            get
            {
                return m_Mute;
            }
        }

        /// <summary>
        /// 获取声音组音量。
        /// </summary>
        public float Volume
        {
            get
            {
                return m_Volume;
            }
        }

        /// <summary>
        /// 获取声音代理辅助器数量。
        /// </summary>
        public int AgentHelperCount
        {
            get
            {
                return m_AgentHelperCount;
            }
        }
    }
}
