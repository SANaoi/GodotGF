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
    /// Godot.Vector2I 变量类。
    /// </summary>
    public sealed class VarVector2I : Variable<Vector2I>
    {
        /// <summary>
        /// 初始化 Godot.Vector2I 变量类的新实例。
        /// </summary>
        public VarVector2I()
        {
        }

        /// <summary>
        /// 从 Godot.Vector2I 到 Godot.Vector2I 变量类的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator VarVector2I(Vector2I value)
        {
            VarVector2I varValue = ReferencePool.Acquire<VarVector2I>();
            varValue.Value = value;
            return varValue;
        }

        /// <summary>
        /// 从 Godot.Vector2I 变量类到 Godot.Vector2I 的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator Vector2I(VarVector2I value)
        {
            return value.Value;
        }
    }
}
