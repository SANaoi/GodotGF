//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework.Entity;
using Godot;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 实体组辅助器基类。
    /// </summary>
    /// <remarks>
    /// 对应上游 <c>EntityGroupHelperBase : MonoBehaviour, IEntityGroupHelper</c>。
    /// 上游这个组件节点本身就是“实体组的根节点”（实例都挂到它的 <c>transform</c> 下）；
    /// Godot 侧完全沿用这套语义：本节点即组根节点，由 <see cref="EntityComponent.AddEntityGroup"/>
    /// 创建并挂到 <see cref="EntityComponent.InstanceRoot"/> 下。
    /// </remarks>
    public abstract partial class EntityGroupHelperBase : Node, IEntityGroupHelper
    {
    }
}
