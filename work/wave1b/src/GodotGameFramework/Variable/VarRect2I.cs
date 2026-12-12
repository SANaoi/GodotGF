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
    /// Godot.Rect2I 变量类。
    /// </summary>
    public sealed class VarRect2I : Variable<Rect2I>
    {
        /// <summary>
        /// 初始化 Godot.Rect2I 变量类的新实例。
        /// </summary>
        public VarRect2I()
        {
        }

        /// <summary>
        /// 从 Godot.Rect2I 到 Godot.Rect2I 变量类的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator VarRect2I(Rect2I value)
        {
            VarRect2I varValue = ReferencePool.Acquire<VarRect2I>();
            varValue.Value = value;
            return varValue;
        }

        /// <summary>
        /// 从 Godot.Rect2I 变量类到 Godot.Rect2I 的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator Rect2I(VarRect2I value)
        {
            return value.Value;
        }
    }
}
