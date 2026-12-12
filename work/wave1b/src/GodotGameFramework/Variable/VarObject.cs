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
    /// Godot.GodotObject 变量类。
    /// </summary>
    public sealed class VarObject : Variable<GodotObject>
    {
        /// <summary>
        /// 初始化 Godot.GodotObject 变量类的新实例。
        /// </summary>
        public VarObject()
        {
        }

        /// <summary>
        /// 从 Godot.GodotObject 到 Godot.GodotObject 变量类的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator VarObject(GodotObject value)
        {
            VarObject varValue = ReferencePool.Acquire<VarObject>();
            varValue.Value = value;
            return varValue;
        }

        /// <summary>
        /// 从 Godot.GodotObject 变量类到 Godot.GodotObject 的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator GodotObject(VarObject value)
        {
            return value.Value;
        }
    }
}
