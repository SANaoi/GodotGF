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
    /// Godot.AudioStream 变量类。
    /// </summary>
    public sealed class VarAudioStream : Variable<AudioStream>
    {
        /// <summary>
        /// 初始化 Godot.AudioStream 变量类的新实例。
        /// </summary>
        public VarAudioStream()
        {
        }

        /// <summary>
        /// 从 Godot.AudioStream 到 Godot.AudioStream 变量类的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator VarAudioStream(AudioStream value)
        {
            VarAudioStream varValue = ReferencePool.Acquire<VarAudioStream>();
            varValue.Value = value;
            return varValue;
        }

        /// <summary>
        /// 从 Godot.AudioStream 变量类到 Godot.AudioStream 的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator AudioStream(VarAudioStream value)
        {
            return value.Value;
        }
    }
}
