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
    /// Godot.Variant 变量类。
    /// </summary>
    public sealed class VarVariant : Variable<Variant>
    {
        /// <summary>
        /// 初始化 Godot.Variant 变量类的新实例。
        /// </summary>
        public VarVariant()
        {
        }

        /// <summary>
        /// 从 Godot.Variant 到 Godot.Variant 变量类的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator VarVariant(Variant value)
        {
            VarVariant varValue = ReferencePool.Acquire<VarVariant>();
            varValue.Value = value;
            return varValue;
        }

        /// <summary>
        /// 从 Godot.Variant 变量类到 Godot.Variant 的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator Variant(VarVariant value)
        {
            return value.Value;
        }
    }
}
