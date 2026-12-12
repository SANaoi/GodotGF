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
    /// Godot.Texture2D 变量类。
    /// </summary>
    public sealed class VarTexture2D : Variable<Texture2D>
    {
        /// <summary>
        /// 初始化 Godot.Texture2D 变量类的新实例。
        /// </summary>
        public VarTexture2D()
        {
        }

        /// <summary>
        /// 从 Godot.Texture2D 到 Godot.Texture2D 变量类的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator VarTexture2D(Texture2D value)
        {
            VarTexture2D varValue = ReferencePool.Acquire<VarTexture2D>();
            varValue.Value = value;
            return varValue;
        }

        /// <summary>
        /// 从 Godot.Texture2D 变量类到 Godot.Texture2D 的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator Texture2D(VarTexture2D value)
        {
            return value.Value;
        }
    }
}
