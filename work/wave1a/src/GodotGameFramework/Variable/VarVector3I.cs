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
    /// Godot.Vector3I 变量类。
    /// </summary>
    public sealed class VarVector3I : Variable<Vector3I>
    {
        /// <summary>
        /// 初始化 Godot.Vector3I 变量类的新实例。
        /// </summary>
        public VarVector3I()
        {
        }

        /// <summary>
        /// 从 Godot.Vector3I 到 Godot.Vector3I 变量类的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator VarVector3I(Vector3I value)
        {
            VarVector3I varValue = ReferencePool.Acquire<VarVector3I>();
            varValue.Value = value;
            return varValue;
        }

        /// <summary>
        /// 从 Godot.Vector3I 变量类到 Godot.Vector3I 的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator Vector3I(VarVector3I value)
        {
            return value.Value;
        }
    }
}
