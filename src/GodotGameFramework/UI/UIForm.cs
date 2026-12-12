//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework.UI;
using Godot;
using System;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 界面。
    /// </summary>
    /// <remarks>
    /// 等价上游 <c>UnityGameFramework.Runtime.UIForm</c>（<c>MonoBehaviour</c>），这里以 Godot 的 <see cref="Control"/>
    /// 为基类，充当界面资源的**根节点**：把框架回调原样转发给 <see cref="UIFormLogic"/>，
    /// 并把界面组内的深度翻译成 <c>CanvasItem.ZIndex</c>（同层内的绘制顺序）。
    /// <para>
    /// 两种挂载方式都支持：
    /// <list type="number">
    /// <item>推荐：界面场景根节点就挂 <see cref="UIForm"/> 脚本（等价上游预制体挂 UIForm 组件）；</item>
    /// <item>兼容：场景根节点是普通 <see cref="Control"/> 时，辅助器会自动补一层 <see cref="UIForm"/> 包装节点，
    /// 原实例作为包装节点的子节点，布局不受影响。</item>
    /// </list>
    /// </para>
    /// <para>
    /// 与上游的生命周期差异：Godot 的节点在离树后仍可复用，因此关闭界面时**不销毁实例**，
    /// 只做“隐藏 + 从界面组摘除”，真正的 <c>QueueFree</c> 发生在对象池淘汰实例时
    /// （见 <see cref="DefaultUIFormHelper.ReleaseUIForm"/>）。
    /// </para>
    /// </remarks>
    public partial class UIForm : Control, IUIForm
    {
        private int m_SerialId = 0;
        private string m_UIFormAssetName = null;
        private IUIGroup m_UIGroup = null;
        private int m_DepthInUIGroup = 0;
        private bool m_PauseCoveredUIForm = true;
        private UIFormLogic m_UIFormLogic = null;
        private object m_Handle = null;

        /// <summary>
        /// 获取界面序列编号。
        /// </summary>
        public int SerialId
        {
            get
            {
                return m_SerialId;
            }
        }

        /// <summary>
        /// 获取界面资源名称。
        /// </summary>
        public string UIFormAssetName
        {
            get
            {
                return m_UIFormAssetName;
            }
        }

        /// <summary>
        /// 获取界面实例（对象池的键：可能是本节点，也可能是本节点包装的场景实例）。
        /// </summary>
        public object Handle
        {
            get
            {
                return m_Handle != null ? m_Handle : this;
            }
        }

        /// <summary>
        /// 获取界面所属的界面组。
        /// </summary>
        public IUIGroup UIGroup
        {
            get
            {
                return m_UIGroup;
            }
        }

        /// <summary>
        /// 获取界面深度（界面组内）。
        /// </summary>
        public int DepthInUIGroup
        {
            get
            {
                return m_DepthInUIGroup;
            }
        }

        /// <summary>
        /// 获取是否暂停被覆盖的界面。
        /// </summary>
        public bool PauseCoveredUIForm
        {
            get
            {
                return m_PauseCoveredUIForm;
            }
        }

        /// <summary>
        /// 获取界面逻辑。
        /// </summary>
        public UIFormLogic Logic
        {
            get
            {
                return m_UIFormLogic;
            }
        }

        /// <inheritdoc/>
        public override void _Ready()
        {
            base._Ready();
            EnsureLogic();
        }

        /// <summary>
        /// 设置界面逻辑（Godot 追加：为纯代码创建的界面指定逻辑）。
        /// </summary>
        /// <param name="uiFormLogic">界面逻辑。</param>
        public void SetLogic(UIFormLogic uiFormLogic)
        {
            if (uiFormLogic == null)
            {
                Log.Warning("UI form logic is invalid.");
                return;
            }

            m_UIFormLogic = uiFormLogic;
            uiFormLogic.AttachUIForm(this);
        }

        /// <summary>
        /// 初始化界面。
        /// </summary>
        /// <param name="serialId">界面序列编号。</param>
        /// <param name="uiFormAssetName">界面资源名称。</param>
        /// <param name="uiGroup">界面所处的界面组。</param>
        /// <param name="pauseCoveredUIForm">是否暂停被覆盖的界面。</param>
        /// <param name="isNewInstance">是否是新实例。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void OnInit(int serialId, string uiFormAssetName, IUIGroup uiGroup, bool pauseCoveredUIForm, bool isNewInstance, object userData)
        {
            m_SerialId = serialId;
            m_UIFormAssetName = uiFormAssetName;
            m_UIGroup = uiGroup;
            m_DepthInUIGroup = 0;
            m_PauseCoveredUIForm = pauseCoveredUIForm;

            UIFormLogic uiFormLogic = EnsureLogic();
            if (uiFormLogic == null)
            {
                Log.Error("UI form '{0}' can not get UI form logic.", uiFormAssetName);
                return;
            }

            uiFormLogic.AttachUIForm(this);

            if (!isNewInstance)
            {
                return;
            }

            try
            {
                uiFormLogic.OnInit(userData);
            }
            catch (Exception exception)
            {
                Log.Error("UI form '[{0}]{1}' OnInit with exception '{2}'.", m_SerialId, m_UIFormAssetName, exception);
            }
        }

        /// <summary>
        /// 界面回收。
        /// </summary>
        public void OnRecycle()
        {
            try
            {
                UIFormLogic uiFormLogic = GetLogic();
                if (uiFormLogic != null)
                {
                    uiFormLogic.OnRecycle();
                }
            }
            catch (Exception exception)
            {
                Log.Error("UI form '[{0}]{1}' OnRecycle with exception '{2}'.", m_SerialId, m_UIFormAssetName, exception);
            }

            m_SerialId = 0;
            m_DepthInUIGroup = 0;
            m_PauseCoveredUIForm = true;
            ZIndex = 0;

            // 实例会被对象池收回，这里只摘除并隐藏，不能销毁。
            Node parent = GetParent();
            if (parent != null)
            {
                parent.RemoveChild(this);
            }

            Visible = false;
        }

        /// <summary>
        /// 界面打开。
        /// </summary>
        /// <param name="userData">用户自定义数据。</param>
        public void OnOpen(object userData)
        {
            UIFormLogic uiFormLogic = GetLogic();
            if (uiFormLogic == null)
            {
                return;
            }

            try
            {
                uiFormLogic.OnOpen(userData);
            }
            catch (Exception exception)
            {
                Log.Error("UI form '[{0}]{1}' OnOpen with exception '{2}'.", m_SerialId, m_UIFormAssetName, exception);
            }
        }

        /// <summary>
        /// 界面关闭。
        /// </summary>
        /// <param name="isShutdown">是否是关闭界面管理器时触发。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void OnClose(bool isShutdown, object userData)
        {
            UIFormLogic uiFormLogic = GetLogic();
            if (uiFormLogic == null)
            {
                return;
            }

            try
            {
                uiFormLogic.OnClose(isShutdown, userData);
            }
            catch (Exception exception)
            {
                Log.Error("UI form '[{0}]{1}' OnClose with exception '{2}'.", m_SerialId, m_UIFormAssetName, exception);
            }
        }

        /// <summary>
        /// 界面暂停。
        /// </summary>
        public void OnPause()
        {
            UIFormLogic uiFormLogic = GetLogic();
            if (uiFormLogic == null)
            {
                return;
            }

            try
            {
                uiFormLogic.OnPause();
            }
            catch (Exception exception)
            {
                Log.Error("UI form '[{0}]{1}' OnPause with exception '{2}'.", m_SerialId, m_UIFormAssetName, exception);
            }
        }

        /// <summary>
        /// 界面暂停恢复。
        /// </summary>
        public void OnResume()
        {
            UIFormLogic uiFormLogic = GetLogic();
            if (uiFormLogic == null)
            {
                return;
            }

            try
            {
                uiFormLogic.OnResume();
            }
            catch (Exception exception)
            {
                Log.Error("UI form '[{0}]{1}' OnResume with exception '{2}'.", m_SerialId, m_UIFormAssetName, exception);
            }
        }

        /// <summary>
        /// 界面遮挡。
        /// </summary>
        public void OnCover()
        {
            UIFormLogic uiFormLogic = GetLogic();
            if (uiFormLogic == null)
            {
                return;
            }

            try
            {
                uiFormLogic.OnCover();
            }
            catch (Exception exception)
            {
                Log.Error("UI form '[{0}]{1}' OnCover with exception '{2}'.", m_SerialId, m_UIFormAssetName, exception);
            }
        }

        /// <summary>
        /// 界面遮挡恢复。
        /// </summary>
        public void OnReveal()
        {
            UIFormLogic uiFormLogic = GetLogic();
            if (uiFormLogic == null)
            {
                return;
            }

            try
            {
                uiFormLogic.OnReveal();
            }
            catch (Exception exception)
            {
                Log.Error("UI form '[{0}]{1}' OnReveal with exception '{2}'.", m_SerialId, m_UIFormAssetName, exception);
            }
        }

        /// <summary>
        /// 界面激活。
        /// </summary>
        /// <param name="userData">用户自定义数据。</param>
        public void OnRefocus(object userData)
        {
            // 激活的界面要顶到最前：Godot 的鼠标命中顺序按子节点顺序，因此除了 ZIndex 还要调整兄弟顺序。
            if (IsInsideTree() && GetParent() != null)
            {
                MoveToFront();
            }

            UIFormLogic uiFormLogic = GetLogic();
            if (uiFormLogic == null)
            {
                return;
            }

            try
            {
                uiFormLogic.OnRefocus(userData);
            }
            catch (Exception exception)
            {
                Log.Error("UI form '[{0}]{1}' OnRefocus with exception '{2}'.", m_SerialId, m_UIFormAssetName, exception);
            }
        }

        /// <summary>
        /// 界面轮询。
        /// </summary>
        /// <param name="elapseSeconds">逻辑流逝时间，以秒为单位。</param>
        /// <param name="realElapseSeconds">真实流逝时间，以秒为单位。</param>
        public void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            UIFormLogic uiFormLogic = GetLogic();
            if (uiFormLogic == null)
            {
                return;
            }

            try
            {
                uiFormLogic.OnUpdate(elapseSeconds, realElapseSeconds);
            }
            catch (Exception exception)
            {
                Log.Error("UI form '[{0}]{1}' OnUpdate with exception '{2}'.", m_SerialId, m_UIFormAssetName, exception);
            }
        }

        /// <summary>
        /// 界面深度改变。
        /// </summary>
        /// <param name="uiGroupDepth">界面组深度。</param>
        /// <param name="depthInUIGroup">界面在界面组中的深度。</param>
        public void OnDepthChanged(int uiGroupDepth, int depthInUIGroup)
        {
            m_DepthInUIGroup = depthInUIGroup;
            // 界面组内的深度映射为 CanvasItem.ZIndex（同一 CanvasLayer 内的绘制顺序）。
            ZIndex = depthInUIGroup;

            try
            {
                UIFormLogic uiFormLogic = GetLogic();
                if (uiFormLogic != null)
                {
                    uiFormLogic.OnDepthChanged(uiGroupDepth, depthInUIGroup);
                }
            }
            catch (Exception exception)
            {
                Log.Error("UI form '[{0}]{1}' OnDepthChanged with exception '{2}'.", m_SerialId, m_UIFormAssetName, exception);
            }
        }

        /// <summary>
        /// 设置界面实例（对象池键）。
        /// </summary>
        /// <param name="handle">界面实例。</param>
        internal void SetHandle(object handle)
        {
            m_Handle = handle;
        }

        /// <summary>
        /// 查找并缓存界面逻辑（子节点里第一个 <see cref="UIFormLogic"/>）。
        /// </summary>
        /// <returns>界面逻辑；找不到返回 null。</returns>
        private UIFormLogic EnsureLogic()
        {
            if (m_UIFormLogic != null && GodotObject.IsInstanceValid(m_UIFormLogic))
            {
                return m_UIFormLogic;
            }

            m_UIFormLogic = FindLogic(this);
            return m_UIFormLogic;
        }

        /// <summary>
        /// 获取仍然有效的界面逻辑（避免对已释放的节点回调）。
        /// </summary>
        /// <returns>界面逻辑；无效时返回 null。</returns>
        private UIFormLogic GetLogic()
        {
            EnsureLogic();
            return m_UIFormLogic;
        }

        private static UIFormLogic FindLogic(Node node)
        {
            if (node == null)
            {
                return null;
            }

            foreach (Node child in node.GetChildren())
            {
                if (!GodotObject.IsInstanceValid(child))
                {
                    continue;
                }

                if (child is UIFormLogic uiFormLogic)
                {
                    return uiFormLogic;
                }

                UIFormLogic nested = FindLogic(child);
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }
    }
}
