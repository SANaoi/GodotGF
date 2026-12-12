//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using Godot;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 默认版本号辅助器。
    /// </summary>
    /// <remarks>
    /// 上游取 <c>Application.version</c>（Unity Player Settings 里的版本号）。
    /// Godot 的对应项是项目设置 <c>application/config/version</c>；
    /// 内部版本号使用自定义设置 <c>gameframework/internal_game_version</c>（缺省 0），
    /// 这样不依赖导出时的时间戳，方便做资源热更新版本比对。
    /// </remarks>
    public class DefaultVersionHelper : Version.IVersionHelper
    {
        /// <summary>
        /// 获取游戏版本号。
        /// </summary>
        public string GameVersion
        {
            get
            {
                Variant version = ProjectSettings.GetSetting("application/config/version", "0.0.0");
                return version.AsString();
            }
        }

        /// <summary>
        /// 获取内部游戏版本号。
        /// </summary>
        public int InternalGameVersion
        {
            get
            {
                Variant version = ProjectSettings.GetSetting("gameframework/internal_game_version", 0);
                return version.AsInt32();
            }
        }
    }
}
