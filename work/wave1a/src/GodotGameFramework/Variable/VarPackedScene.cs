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
    /// Godot.PackedScene 变量类。
    /// </summary>
    public sealed class VarPackedScene : Variable<PackedScene>
    {
        /// <summary>
        /// 初始化 Godot.PackedScene 变量类的新实例。
        /// </summary>
        public VarPackedScene()
        {
        }

        /// <summary>
        /// 从 Godot.PackedScene 到 Godot.PackedScene 变量类的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator VarPackedScene(PackedScene value)
        {
            VarPackedScene varValue = ReferencePool.Acquire<VarPackedScene>();
            varValue.Value = value;
            return varValue;
        }

        /// <summary>
        /// 从 Godot.PackedScene 变量类到 Godot.PackedScene 的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator PackedScene(VarPackedScene value)
        {
            return value.Value;
        }
    }
}
