//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 声音代理使用的 Godot 音频节点类型。
    /// </summary>
    /// <remarks>
    /// 上游 Unity 只有一个 <c>AudioSource</c>，靠 <c>spatialBlend</c> 在“2D 与 3D”之间连续过渡；
    /// Godot 没有这种单一节点，而是三种互不兼容的节点：
    /// <list type="bullet">
    /// <item><see cref="TwoD"/> → <c>AudioStreamPlayer2D</c>（按位置平移与距离衰减）；</item>
    /// <item><see cref="ThreeD"/> → <c>AudioStreamPlayer3D</c>（真正的 3D 定位）；</item>
    /// <item><see cref="NonPositional"/> → <c>AudioStreamPlayer</c>（无位置，等价 Unity 里
    /// <c>spatialBlend = 0</c> 的“2D 音源”，界面音效应当用它）。</item>
    /// </list>
    /// 因此“用哪种节点”必须在创建声音代理时确定，见 <see cref="SoundComponent.SpatialMode"/>。
    /// <see cref="Auto"/> 是给“完全照搬 Unity 语义”的场景准备的：每次播放前按
    /// <c>PlaySoundParams.SpatialBlend</c>（&gt; 0.5 视为 3D）切换节点。
    /// </remarks>
    public enum SoundSpatialMode
    {
        /// <summary>
        /// 2D 定位音频，使用 <c>AudioStreamPlayer2D</c>（默认值，与上游“2D 音源”对应）。
        /// </summary>
        TwoD = 0,

        /// <summary>
        /// 3D 定位音频，使用 <c>AudioStreamPlayer3D</c>。
        /// </summary>
        ThreeD = 1,

        /// <summary>
        /// 非定位音频，使用 <c>AudioStreamPlayer</c>（Godot 追加；界面音效、背景音乐推荐）。
        /// </summary>
        NonPositional = 2,

        /// <summary>
        /// 每次播放前按 <c>SpatialBlend</c> 自动在 2D 与 3D 之间选择（Godot 追加）。
        /// </summary>
        Auto = 3,
    }
}
