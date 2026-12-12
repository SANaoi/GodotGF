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
    /// Godot.Node2D 变量类。
    /// </summary>
    public sealed class VarNode2D : Variable<Node2D>
    {
        /// <summary>
        /// 初始化 Godot.Node2D 变量类的新实例。
        /// </summary>
        public VarNode2D()
        {
        }

        /// <summary>
        /// 从 Godot.Node2D 到 Godot.Node2D 变量类的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator VarNode2D(Node2D value)
        {
            VarNode2D varValue = ReferencePool.Acquire<VarNode2D>();
            varValue.Value = value;
            return varValue;
        }

        /// <summary>
        /// 从 Godot.Node2D 变量类到 Godot.Node2D 的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator Node2D(VarNode2D value)
        {
            return value.Value;
        }
    }
}
