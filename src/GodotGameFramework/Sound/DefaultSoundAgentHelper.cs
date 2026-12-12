//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 默认声音代理辅助器。
    /// </summary>
    /// <remarks>
    /// 上游的类型名是 <c>UnityGameFramework.Runtime.DefaultSoundAgentHelper</c>；
    /// 本移植把 Godot 实现命名为 <see cref="GodotSoundAgentHelper"/>（见作业书），
    /// 这里保留一个同名别名，便于按上游配置字符串迁移（
    /// <c>SoundComponent.SoundAgentHelperTypeName = "GodotGameFramework.Runtime.DefaultSoundAgentHelper"</c>）。
    /// </remarks>
    public partial class DefaultSoundAgentHelper : GodotSoundAgentHelper
    {
    }
}
