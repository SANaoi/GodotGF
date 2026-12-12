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
    /// Godot.Node 变量类。
    /// </summary>
    public sealed class VarNode : Variable<Node>
    {
        /// <summary>
        /// 初始化 Godot.Node 变量类的新实例。
        /// </summary>
        public VarNode()
        {
        }

        /// <summary>
        /// 从 Godot.Node 到 Godot.Node 变量类的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator VarNode(Node value)
        {
            VarNode varValue = ReferencePool.Acquire<VarNode>();
            varValue.Value = value;
            return varValue;
        }

        /// <summary>
        /// 从 Godot.Node 变量类到 Godot.Node 的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator Node(VarNode value)
        {
            return value.Value;
        }
    }
}
