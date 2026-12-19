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
    /// 界面组辅助器基类。
    /// </summary>
    /// <remarks>
    /// 一个界面组 = 一个 <see cref="CanvasLayer"/>（负责“画在哪一层”）+ 一个铺满视口的
    /// <see cref="Root"/> 根节点（负责“界面实例挂在哪”）。上游用 GameObject 的 Transform 层级 +
    /// Canvas 的 sortingOrder；Godot 没有 sortingOrder，改用 <c>CanvasLayer.Layer</c>。
    /// <para>
    /// 界面实例都由 <see cref="DefaultUIFormHelper"/> 挂到 <see cref="Root"/> 下，
    /// 因此自定义的界面辅助器必须把实例挂到同一个根节点，否则关闭时无法正确摘除。
    /// </para>
    /// </remarks>
    public abstract partial class UIGroupHelperBase : CanvasLayer, IUIGroupHelper
    {
        private Control m_Root = null;

        /// <summary>
        /// 获取界面组根节点（铺满视口、不拦截鼠标事件）。
        /// </summary>
        public Control Root
        {
            get
            {
                return EnsureRoot();
            }
        }

        /// <inheritdoc/>
        public override void _Ready()
        {
            base._Ready();
            EnsureRoot();
        }

        /// <summary>
        /// 设置界面组深度。
        /// </summary>
        /// <param name="depth">界面组深度。</param>
        public abstract void SetDepth(int depth);

        /// <summary>
        /// 创建（或复用）界面组根节点。
        /// </summary>
        /// <returns>界面组根节点。</returns>
        protected Control EnsureRoot()
        {
            if (m_Root != null && GodotObject.IsInstanceValid(m_Root))
            {
                return m_Root;
            }

            m_Root = new Control();
            m_Root.Name = "UI Group Root";
            // 界面组根节点只是容器：自身不参与命中测试，避免吞掉下层的鼠标事件。
            m_Root.MouseFilter = Control.MouseFilterEnum.Ignore;
            AddChild(m_Root);
            m_Root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            return m_Root;
        }
    }
}
