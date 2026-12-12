//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework.Sound;
using Godot;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 声音组辅助器基类。
    /// </summary>
    /// <remarks>
    /// 上游的 <c>AudioMixerGroup</c> 是 Unity 混音器里的分组；Godot 的对应物是 **音频总线（Audio Bus）**，
    /// 因此这里用 <see cref="Bus"/>（总线名）替代：
    /// 该声音组下所有声音代理的播放节点都会把 <c>Bus</c> 设成这个值，
    /// 于是可以在 <c>AudioServer</c> / 音频总线面板上对整个组做统一处理（混响、压缩、整体音量）。
    /// <para>
    /// 本节点同时充当“声音实例的父节点”（等价上游声音组辅助器所在 GameObject 的 Transform 层级）。
    /// </para>
    /// </remarks>
    public abstract partial class SoundGroupHelperBase : Node, ISoundGroupHelper
    {
        /// <summary>
        /// 默认音频总线名。
        /// </summary>
        public const string DefaultBus = "Master";

        [Export]
        private string m_Bus = DefaultBus;

        /// <summary>
        /// 获取或设置声音组辅助器所在的音频总线（等价上游 <c>AudioMixerGroup</c>）。
        /// </summary>
        /// <remarks>
        /// 空字符串会被归一成 <see cref="DefaultBus"/>；总线不存在时播放节点仍会退回到默认总线。
        /// </remarks>
        public virtual string Bus
        {
            get
            {
                return m_Bus;
            }
            set
            {
                m_Bus = string.IsNullOrEmpty(value) ? DefaultBus : value;
            }
        }
    }
}
