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
    /// 实体辅助器基类。
    /// </summary>
    /// <remarks>
    /// 对应上游 <c>EntityHelperBase : MonoBehaviour, IEntityHelper</c>。
    /// 它负责三件与引擎强相关的事：
    /// <list type="number">
    /// <item>把「实体资源」（本移植是 <see cref="PackedScene"/>）实例化成节点；</item>
    /// <item>把实例挂到实体组的根节点下，并在实例上找到/创建 <see cref="Entity"/> 附着节点；</item>
    /// <item>释放实体资源与实例节点。</item>
    /// </list>
    /// 之所以继承 <see cref="Node"/>：上游辅助器是场景里的一个组件（便于在编辑器里配置与查看），
    /// Godot 侧同样把它挂成组件下的子节点，<c>GetNode</c> 路径与远程场景树里都能直接看到。
    /// <para>
    /// <b>线程约定：</b>这些方法只会在 Godot 主线程被调用——实体资源的加载回调由资源管理器在
    /// <c>Update</c>（主线程）里派发，文件读取等可能的线程操作已经由
    /// <see cref="GodotResourceHelper"/> 经 <see cref="MainThreadDispatcher"/> 回到主线程。
    /// 自定义辅助器必须保持这个约定：不要在其它线程里创建/挂载节点。
    /// </para>
    /// </remarks>
    public abstract partial class EntityHelperBase : Node, IEntityHelper
    {
        /// <summary>
        /// 实例化实体。
        /// </summary>
        /// <param name="entityAsset">要实例化的实体资源（本移植是 <see cref="PackedScene"/>）。</param>
        /// <returns>实例化后的实体（<see cref="Node"/>）。</returns>
        public abstract object InstantiateEntity(object entityAsset);

        /// <summary>
        /// 创建实体。
        /// </summary>
        /// <param name="entityInstance">实体实例（<see cref="InstantiateEntity"/> 的返回值）。</param>
        /// <param name="entityGroup">实体所属的实体组。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>实体。</returns>
        public abstract IEntity CreateEntity(object entityInstance, IEntityGroup entityGroup, object userData);

        /// <summary>
        /// 释放实体。
        /// </summary>
        /// <param name="entityAsset">要释放的实体资源。</param>
        /// <param name="entityInstance">要释放的实体实例。</param>
        public abstract void ReleaseEntity(object entityAsset, object entityInstance);
    }
}
