//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework.Debugger;
using Godot;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 调试器窗口基类。
    /// </summary>
    /// <remarks>
    /// 上游的调试器窗口用 Unity IMGUI（<c>GUILayout</c>）在 <see cref="OnDraw"/> 里即时绘制；
    /// Godot 没有等价的即时模式 GUI，所以改成「每个窗口持有一棵 Control 子树，
    /// <see cref="OnDraw"/> 只负责刷新内容」。
    /// 组件在切换窗口时会把选中窗口的 <see cref="Root"/> 挂到内容区。
    /// </remarks>
    public abstract class DebuggerWindowBase : IDebuggerWindow
    {
        private Control m_Root;

        /// <summary>
        /// 窗口的根节点（首次访问时创建）。
        /// </summary>
        public Control Root
        {
            get
            {
                if (m_Root == null)
                {
                    m_Root = CreateRoot();
                }

                return m_Root;
            }
        }

        /// <inheritdoc/>
        public virtual void Initialize(params object[] args)
        {
            OnInitialize(args);
        }

        /// <inheritdoc/>
        public virtual void Shutdown()
        {
            OnShutdown();

            // 切走后处于离树状态的窗口根节点不会随 CanvasLayer 自动销毁，需要显式释放避免退出时泄漏。
            if (m_Root != null && GodotObject.IsInstanceValid(m_Root) && m_Root.GetParent() == null)
            {
                m_Root.Free();
            }

            m_Root = null;
        }

        /// <inheritdoc/>
        public virtual void OnEnter()
        {
        }

        /// <inheritdoc/>
        public virtual void OnLeave()
        {
        }

        /// <inheritdoc/>
        public virtual void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
        }

        /// <inheritdoc/>
        public virtual void OnDraw()
        {
            OnRefresh();
        }

        /// <summary>
        /// 初始化回调。
        /// </summary>
        protected virtual void OnInitialize(params object[] args)
        {
        }

        /// <summary>
        /// 关闭回调。
        /// </summary>
        protected virtual void OnShutdown()
        {
        }

        /// <summary>
        /// 创建窗口内容。
        /// </summary>
        protected abstract Control OnCreateContent();

        /// <summary>
        /// 刷新窗口内容（每帧在窗口可见时调用）。
        /// </summary>
        protected virtual void OnRefresh()
        {
        }

        private Control CreateRoot()
        {
            MarginContainer root = new MarginContainer();
            root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            root.AddThemeConstantOverride("margin_left", 8);
            root.AddThemeConstantOverride("margin_right", 8);
            root.AddThemeConstantOverride("margin_top", 6);
            root.AddThemeConstantOverride("margin_bottom", 6);

            Control content = OnCreateContent();
            if (content != null)
            {
                content.SetAnchorsPreset(Control.LayoutPreset.FullRect);
                root.AddChild(content);
            }

            return root;
        }
    }
}
