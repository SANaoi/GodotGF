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
    /// Godot.Control 变量类。
    /// </summary>
    public sealed class VarControl : Variable<Control>
    {
        /// <summary>
        /// 初始化 Godot.Control 变量类的新实例。
        /// </summary>
        public VarControl()
        {
        }

        /// <summary>
        /// 从 Godot.Control 到 Godot.Control 变量类的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator VarControl(Control value)
        {
            VarControl varValue = ReferencePool.Acquire<VarControl>();
            varValue.Value = value;
            return varValue;
        }

        /// <summary>
        /// 从 Godot.Control 变量类到 Godot.Control 的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator Control(VarControl value)
        {
            return value.Value;
        }
    }
}
