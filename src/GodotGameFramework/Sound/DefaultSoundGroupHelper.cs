//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 默认声音组辅助器。
    /// </summary>
    /// <remarks>
    /// 与上游 <c>UnityGameFramework.Runtime.DefaultSoundGroupHelper</c> 一样不额外做事：
    /// 声音组的分组语义（静音、音量、优先级替换）都由核心库的 <c>SoundGroup</c> 负责，
    /// 辅助器在这里只提供“总线名 + 层级父节点”两项引擎侧能力。
    /// </remarks>
    public partial class DefaultSoundGroupHelper : SoundGroupHelperBase
    {
    }
}
