//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 声音模块的已知限制（与上游 <c>UnityGameFramework.Runtime.SoundComponent</c> 的差异说明）。
    /// </summary>
    /// <remarks>
    /// 这些是 Godot 音频模型（节点类型、音频总线、无 AudioMixer 资产）导致的、有意为之的取舍，
    /// 不是“待办事项”。调用方可以读取 <see cref="SoundComponent.Limitations"/> 在运行时打印或展示。
    /// </remarks>
    public static partial class SoundLimitations
    {
        /// <summary>
        /// 没有 AudioMixer 资产。
        /// </summary>
        public const string NoAudioMixer = "Godot 没有 Unity 的 AudioMixer 资产：上游的 AudioMixer/AudioMixerGroup 换成音频总线（Audio Bus），由 SoundGroupHelperBase.Bus 指定，组内的静音/音量仍由核心库的 ISoundGroup 负责。";

        /// <summary>
        /// 优先级只保存数值。
        /// </summary>
        public const string PriorityStoredOnly = "Godot 的播放节点没有“优先级”概念：ISoundAgentHelper.Priority 只保存数值，用于框架内部“同组内按优先级替换声音代理”的判定，不影响引擎混音。";

        /// <summary>
        /// 声相只保存数值。
        /// </summary>
        public const string PanStereoStoredOnly = "Godot 的 AudioStreamPlayer/2D/3D 没有单节点声相属性：ISoundAgentHelper.PanStereo 只保存数值；2D 模式下声像由节点位置（相对监听器）决定，3D 模式由空间位置决定。";

        /// <summary>
        /// 多普勒只有开/关。
        /// </summary>
        public const string DopplerLevelIsToggle = "AudioStreamPlayer3D 的 DopplerTracking 只有 Disabled/IdleStep/PhysicsStep 三档：DopplerLevel &lt;= 0 视为关闭，&gt; 0 视为开启（IdleStep），没有连续的等级量。";

        /// <summary>
        /// 循环标记在音频资源上。
        /// </summary>
        public const string LoopWritesSharedStream = "Godot 的循环开关在音频资源上（AudioStreamWav.LoopMode / AudioStreamOggVorbis.Loop / AudioStreamMP3.Loop），没有播放节点级别的开关：设置 Loop 会改写**共享的** AudioStream，多个代理对同一资源要求不同循环设置时请准备资源副本；没有循环标记的流类型退化为每次 Finished 重播。";

        /// <summary>
        /// 最大距离只在 3D 模式生效。
        /// </summary>
        public const string MaxDistanceIs3DOnly = "MaxDistance 只映射到 AudioStreamPlayer3D.MaxDistance；2D 模式把 Attenuation 设为 0（等价上游 2D 音源不随距离衰减），因此 MaxDistance 在 2D 模式不影响听感。";

        /// <summary>
        /// 节点类型在创建时确定。
        /// </summary>
        public const string SpatialModeIsNodeKind = "Godot 的 2D（AudioStreamPlayer2D）、3D（AudioStreamPlayer3D）、非定位（AudioStreamPlayer）是互不相同的节点：节点类型在创建声音代理时按 SoundComponent.SpatialMode 决定；SpatialMode=Auto 时会在每次播放前按 SpatialBlend 切换节点，运行期切换会中断当前播放。";

        /// <summary>
        /// 监听器不由组件代管。
        /// </summary>
        public const string AudioListenerNotManaged = "上游 SoundComponent 会自行维护 AudioListener 并在场景切换后刷新；Godot 的监听器由 Camera3D（默认）或 AudioListener3D 提供，本组件不再代管。";

        /// <summary>
        /// 淡入淡出只作用于临时音量倍数。
        /// </summary>
        public const string FadeUsesVolumeScale = "上游的淡入淡出直接改写 AudioSource.volume（因此淡出过程中读取 volume 会得到中间值）；本移植用“临时音量倍数”实现，Volume 属性始终返回语义值，淡出期间引擎侧音量为 Volume × 倍数。";

        /// <summary>
        /// 绑定节点需要 2D/3D 坐标。
        /// </summary>
        public const string BindingNodeNeedsPosition = "上游绑定的是 Entity（由实体模块的 EntityLogic 提供坐标）；本适配层尚无 Entity 模块，改为绑定任意 Node，但只有 Node2D/Node3D 能提供坐标，其它节点会解绑并告警。";

        /// <summary>
        /// 获取全部限制说明。
        /// </summary>
        /// <returns>限制说明数组。</returns>
        public static string[] GetAll()
        {
            return new string[]
            {
                NoAudioMixer,
                PriorityStoredOnly,
                PanStereoStoredOnly,
                DopplerLevelIsToggle,
                LoopWritesSharedStream,
                MaxDistanceIs3DOnly,
                SpatialModeIsNodeKind,
                AudioListenerNotManaged,
                FadeUsesVolumeScale,
                BindingNodeNeedsPosition,
            };
        }
    }
}
