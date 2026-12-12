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
    /// Godot.Node3D 变量类。
    /// </summary>
    public sealed class VarNode3D : Variable<Node3D>
    {
        /// <summary>
        /// 初始化 Godot.Node3D 变量类的新实例。
        /// </summary>
        public VarNode3D()
        {
        }

        /// <summary>
        /// 从 Godot.Node3D 到 Godot.Node3D 变量类的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator VarNode3D(Node3D value)
        {
            VarNode3D varValue = ReferencePool.Acquire<VarNode3D>();
            varValue.Value = value;
            return varValue;
        }

        /// <summary>
        /// 从 Godot.Node3D 变量类到 Godot.Node3D 的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator Node3D(VarNode3D value)
        {
            return value.Value;
        }
    }
}
