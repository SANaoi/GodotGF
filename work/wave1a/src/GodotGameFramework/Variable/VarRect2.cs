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
    /// Godot.Rect2 变量类。
    /// </summary>
    public sealed class VarRect2 : Variable<Rect2>
    {
        /// <summary>
        /// 初始化 Godot.Rect2 变量类的新实例。
        /// </summary>
        public VarRect2()
        {
        }

        /// <summary>
        /// 从 Godot.Rect2 到 Godot.Rect2 变量类的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator VarRect2(Rect2 value)
        {
            VarRect2 varValue = ReferencePool.Acquire<VarRect2>();
            varValue.Value = value;
            return varValue;
        }

        /// <summary>
        /// 从 Godot.Rect2 变量类到 Godot.Rect2 的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator Rect2(VarRect2 value)
        {
            return value.Value;
        }
    }
}
