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
    /// Godot.StringName 变量类。
    /// </summary>
    public sealed class VarStringName : Variable<StringName>
    {
        /// <summary>
        /// 初始化 Godot.StringName 变量类的新实例。
        /// </summary>
        public VarStringName()
        {
        }

        /// <summary>
        /// 从 Godot.StringName 到 Godot.StringName 变量类的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator VarStringName(StringName value)
        {
            VarStringName varValue = ReferencePool.Acquire<VarStringName>();
            varValue.Value = value;
            return varValue;
        }

        /// <summary>
        /// 从 Godot.StringName 变量类到 Godot.StringName 的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator StringName(VarStringName value)
        {
            return value.Value;
        }
    }
}
