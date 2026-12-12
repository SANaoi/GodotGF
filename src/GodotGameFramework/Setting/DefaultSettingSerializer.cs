//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 默认游戏配置序列化器。
    /// </summary>
    /// <remarks>
    /// 与上游一致：文件头是 3 字节 <c>"GFS"</c>，其后是版本号与 <see cref="DefaultSetting"/> 的数据。
    /// 文件头的作用是“认得出自己写的文件”，避免把别的东西当配置读进来。
    /// </remarks>
    public sealed class DefaultSettingSerializer : GameFrameworkSerializer<DefaultSetting>
    {
        private static readonly byte[] Header = new byte[] { (byte)'G', (byte)'F', (byte)'S' };

        /// <summary>
        /// 初始化默认游戏配置序列化器的新实例。
        /// </summary>
        public DefaultSettingSerializer()
        {
        }

        /// <summary>
        /// 获取默认游戏配置头标识。
        /// </summary>
        /// <returns>默认游戏配置头标识。</returns>
        protected override byte[] GetHeader()
        {
            return Header;
        }
    }
}
