//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework.UI;
using Godot;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 界面辅助器基类。
    /// </summary>
    /// <remarks>
    /// 上游是 <c>MonoBehaviour</c>，负责“实例化界面预制体 / 把实例挂到界面组 / 释放实例”。
    /// 本移植的职责完全相同，但三个方法的入参/返回值都是 Godot 对象：
    /// <list type="bullet">
    /// <item><see cref="InstantiateUIForm"/>：<c>object</c> 实际是 <see cref="PackedScene"/>，
    /// 返回实例化后的根 <see cref="Control"/>；</item>
    /// <item><see cref="CreateUIForm"/>：返回 <see cref="UIForm"/>（可能就地复用实例，也可能补一层包装节点）；</item>
    /// <item><see cref="ReleaseUIForm"/>：<c>QueueFree</c> 实例并归还 <see cref="PackedScene"/> 的引用计数。</item>
    /// </list>
    /// 注意：对象池会复用界面实例，所以**关闭界面时不要销毁实例**——
    /// 真正的销毁发生在对象池淘汰实例并回调 <see cref="ReleaseUIForm"/> 时。
    /// </remarks>
    public abstract partial class UIFormHelperBase : Node, IUIFormHelper
    {
        /// <summary>
        /// 实例化界面。
        /// </summary>
        /// <param name="uiFormAsset">要实例化的界面资源（<c>PackedScene</c>）。</param>
        /// <returns>实例化后的界面（根 <c>Control</c>）。</returns>
        public abstract object InstantiateUIForm(object uiFormAsset);

        /// <summary>
        /// 创建界面。
        /// </summary>
        /// <param name="uiFormInstance">界面实例。</param>
        /// <param name="uiGroup">界面所属的界面组。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>界面。</returns>
        public abstract IUIForm CreateUIForm(object uiFormInstance, IUIGroup uiGroup, object userData);

        /// <summary>
        /// 释放界面。
        /// </summary>
        /// <param name="uiFormAsset">要释放的界面资源。</param>
        /// <param name="uiFormInstance">要释放的界面实例。</param>
        public abstract void ReleaseUIForm(object uiFormAsset, object uiFormInstance);
    }
}
