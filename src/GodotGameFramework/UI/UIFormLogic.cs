//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using Godot;
using System;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 界面逻辑基类。
    /// </summary>
    /// <remarks>
    /// 上游的 <c>UIFormLogic</c> 与 <c>UIForm</c> 是同一个 GameObject 上的两个 MonoBehaviour；
    /// Godot 一个节点只能挂一个脚本，因此本移植把逻辑放进**子节点**：
    /// 界面场景的根节点挂 <see cref="UIForm"/>，其下任意深度的第一个 <see cref="UIFormLogic"/> 子节点即界面逻辑
    /// （也可以在代码里用 <see cref="UIForm.SetLogic"/> 指定）。
    /// <para>
    /// 生命周期回调名与上游完全一致：<c>OnInit/OnRecycle/OnOpen/OnClose/OnPause/OnResume/OnCover/OnReveal/OnRefocus/OnUpdate/OnDepthChanged</c>。
    /// 它们是 <c>protected internal virtual</c>，因此**游戏程序集里的派生类要用 <c>protected override</c>**。
    /// </para>
    /// <para>
    /// 与上游的属性差异：上游 <c>Name</c> 是 GameObject 名字，Godot 的 <see cref="Godot.Node.Name"/> 是
    /// <c>StringName</c>，为避免隐藏基类成员，这里改名为 <see cref="UIFormName"/>；
    /// 上游的 <c>CachedTransform</c> 换成 <see cref="CachedControl"/>（界面根节点的 <see cref="Control"/>）。
    /// </para>
    /// </remarks>
    public abstract partial class UIFormLogic : Node
    {
        private bool m_Available = false;
        private bool m_Visible = false;
        private UIForm m_UIForm = null;

        /// <summary>
        /// 获取界面。
        /// </summary>
        public UIForm UIForm
        {
            get
            {
                return m_UIForm;
            }
        }

        /// <summary>
        /// 获取或设置界面名称（等价上游 <c>Name</c>）。
        /// </summary>
        public string UIFormName
        {
            get
            {
                return m_UIForm != null ? m_UIForm.Name.ToString() : Name.ToString();
            }
            set
            {
                if (m_UIForm == null || string.IsNullOrEmpty(value))
                {
                    return;
                }

                m_UIForm.Name = value;
            }
        }

        /// <summary>
        /// 获取界面是否可用。
        /// </summary>
        public bool Available
        {
            get
            {
                return m_Available;
            }
        }

        /// <summary>
        /// 获取或设置界面是否可见。
        /// </summary>
        public bool Visible
        {
            get
            {
                return m_Available && m_Visible;
            }
            set
            {
                if (!m_Available)
                {
                    Log.Warning("UI form '{0}' is not available.", UIFormName);
                    return;
                }

                if (m_Visible == value)
                {
                    return;
                }

                m_Visible = value;
                InternalSetVisible(value);
            }
        }

        /// <summary>
        /// 获取已缓存的界面根节点（等价上游 <c>CachedTransform</c>）。
        /// </summary>
        public Control CachedControl
        {
            get
            {
                return m_UIForm;
            }
        }

        /// <summary>
        /// 界面初始化。
        /// </summary>
        /// <param name="userData">用户自定义数据。</param>
        protected internal virtual void OnInit(object userData)
        {
        }

        /// <summary>
        /// 界面回收。
        /// </summary>
        protected internal virtual void OnRecycle()
        {
        }

        /// <summary>
        /// 界面打开。
        /// </summary>
        /// <param name="userData">用户自定义数据。</param>
        protected internal virtual void OnOpen(object userData)
        {
            m_Available = true;
            Visible = true;
        }

        /// <summary>
        /// 界面关闭。
        /// </summary>
        /// <param name="isShutdown">是否是关闭界面管理器时触发。</param>
        /// <param name="userData">用户自定义数据。</param>
        protected internal virtual void OnClose(bool isShutdown, object userData)
        {
            Visible = false;
            m_Available = false;
        }

        /// <summary>
        /// 界面暂停。
        /// </summary>
        protected internal virtual void OnPause()
        {
            Visible = false;
        }

        /// <summary>
        /// 界面暂停恢复。
        /// </summary>
        protected internal virtual void OnResume()
        {
            Visible = true;
        }

        /// <summary>
        /// 界面遮挡。
        /// </summary>
        protected internal virtual void OnCover()
        {
        }

        /// <summary>
        /// 界面遮挡恢复。
        /// </summary>
        protected internal virtual void OnReveal()
        {
        }

        /// <summary>
        /// 界面激活。
        /// </summary>
        /// <param name="userData">用户自定义数据。</param>
        protected internal virtual void OnRefocus(object userData)
        {
        }

        /// <summary>
        /// 界面轮询。
        /// </summary>
        /// <param name="elapseSeconds">逻辑流逝时间，以秒为单位。</param>
        /// <param name="realElapseSeconds">真实流逝时间，以秒为单位。</param>
        protected internal virtual void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
        }

        /// <summary>
        /// 界面深度改变。
        /// </summary>
        /// <param name="uiGroupDepth">界面组深度。</param>
        /// <param name="depthInUIGroup">界面在界面组中的深度。</param>
        protected internal virtual void OnDepthChanged(int uiGroupDepth, int depthInUIGroup)
        {
        }

        /// <summary>
        /// 设置界面的可见性（Godot 里就是 <c>Control.Visible</c>；上游是 <c>SetActive</c> + 逐层 Layer 还原）。
        /// </summary>
        /// <param name="visible">界面的可见性。</param>
        protected virtual void InternalSetVisible(bool visible)
        {
            if (m_UIForm != null)
            {
                m_UIForm.Visible = visible;
            }
        }

        /// <summary>
        /// 绑定界面（由 <see cref="UIForm"/> 在初始化时调用）。
        /// </summary>
        /// <param name="uiForm">界面。</param>
        internal void AttachUIForm(UIForm uiForm)
        {
            m_UIForm = uiForm;
        }
    }
}
