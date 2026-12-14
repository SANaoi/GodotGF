//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.ObjectPool;
using GameFramework.Resource;
using GameFramework.UI;
using Godot;
using System;
using System.Collections.Generic;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 界面组件。
    /// </summary>
    /// <remarks>
    /// 与上游 <c>UnityGameFramework.Runtime.UIComponent</c> 的公开成员一一对应
    /// （<see cref="UIGroupCount"/>、<see cref="OpenUIForm(string, string)"/> 的 8 个重载、
    /// <see cref="CloseUIForm(int)"/>、<see cref="RefocusUIForm(UIForm)"/>、
    /// <see cref="SetUIFormInstanceLocked"/> 等），差异如下：
    /// <list type="bullet">
    /// <item>界面组 = <c>CanvasLayer</c> + 铺满视口的 <c>Control</c> 根节点；
    /// 界面组深度映射到 <c>CanvasLayer.Layer</c>，组内深度映射到 <c>CanvasItem.ZIndex</c>；</item>
    /// <item>上游的界面实例对象池会“回收但不销毁”实例，本移植保持一致：
    /// 关闭界面只隐藏并摘除，真正销毁发生在对象池淘汰时（`QueueFree`）；</item>
    /// <item>事件沿用核心库的 <c>GameFramework.UI.*EventArgs</c>（不重复定义），
    /// 参数对象由框架在回调返回后归还对象池，订阅者只能在回调内读取；</item>
    /// <item>上游 <c>Start()</c> 里读 <c>BaseComponent.EditorResourceMode</c> 决定资源管理器来源；
    /// 本移植没有编辑器资源模式，统一走 <see cref="ResourceComponent.ResourceManager"/>。</item>
    /// </list>
    /// </remarks>
    public partial class UIComponent : GameFrameworkComponent
    {
        private const int DefaultPriority = 0;

        private IUIManager m_UIManager = null;
        private UIFormHelperBase m_UIFormHelper = null;
        private Node m_InstanceRoot = null;
        private Type m_UIGroupHelperFallbackType = null;

        private readonly List<IUIForm> m_InternalUIFormResults = new List<IUIForm>();

        [ExportGroup("Events")]
        [Export]
        protected bool m_EnableOpenUIFormSuccessEvent = true;

        [Export]
        protected bool m_EnableOpenUIFormFailureEvent = true;

        [Export]
        protected bool m_EnableOpenUIFormUpdateEvent = false;

        [Export]
        protected bool m_EnableOpenUIFormDependencyAssetEvent = false;

        [Export]
        protected bool m_EnableCloseUIFormCompleteEvent = true;

        [ExportGroup("UI Form Pool")]
        [Export]
        protected float m_InstanceAutoReleaseInterval = 60f;

        [Export]
        protected int m_InstanceCapacity = 16;

        [Export]
        protected float m_InstanceExpireTime = 60f;

        [Export]
        protected int m_InstancePriority = 0;

        [ExportGroup("Helpers")]
        [Export]
        protected string m_UIFormHelperTypeName = "GodotGameFramework.Runtime.DefaultUIFormHelper";

        [Export]
        protected UIFormHelperBase m_CustomUIFormHelper = null;

        [Export]
        protected string m_UIGroupHelperTypeName = "GodotGameFramework.Runtime.DefaultUIGroupHelper";

        [Export]
        protected UIGroupHelperBase m_CustomUIGroupHelper = null;

        [ExportGroup("UI Groups")]
        [Export]
        protected Godot.Collections.Array<UIGroupSetting> m_UIGroups = new Godot.Collections.Array<UIGroupSetting>();

        /// <summary>以强类型方式设置界面辅助器（必须在第一次 <c>_Ready</c> 之前调用）。</summary>
        public void SetUIFormHelper<THelper>() where THelper : UIFormHelperBase
        {
            m_UIFormHelperTypeName = typeof(THelper).FullName;
        }

        /// <summary>以强类型方式设置界面组辅助器（必须在第一次 <c>_Ready</c> 之前调用）。</summary>
        public void SetUIGroupHelper<THelper>() where THelper : UIGroupHelperBase
        {
            m_UIGroupHelperTypeName = typeof(THelper).FullName;
        }

        /// <summary>
        /// 打开界面成功事件（Godot 惯用出口）。
        /// </summary>
        public event EventHandler<OpenUIFormSuccessEventArgs> OpenUIFormSuccess;

        /// <summary>
        /// 打开界面失败事件（Godot 惯用出口）。
        /// </summary>
        public event EventHandler<OpenUIFormFailureEventArgs> OpenUIFormFailure;

        /// <summary>
        /// 打开界面更新事件（Godot 惯用出口）。
        /// </summary>
        public event EventHandler<OpenUIFormUpdateEventArgs> OpenUIFormUpdate;

        /// <summary>
        /// 打开界面时加载依赖资源事件（Godot 惯用出口）。
        /// </summary>
        public event EventHandler<OpenUIFormDependencyAssetEventArgs> OpenUIFormDependencyAsset;

        /// <summary>
        /// 关闭界面完成事件（Godot 惯用出口）。
        /// </summary>
        public event EventHandler<CloseUIFormCompleteEventArgs> CloseUIFormComplete;

        /// <summary>
        /// 获取界面组数量。
        /// </summary>
        public int UIGroupCount
        {
            get
            {
                return m_UIManager != null ? m_UIManager.UIGroupCount : 0;
            }
        }

        /// <summary>
        /// 获取或设置界面实例对象池自动释放可释放对象的间隔秒数。
        /// </summary>
        public float InstanceAutoReleaseInterval
        {
            get
            {
                return m_UIManager != null ? m_UIManager.InstanceAutoReleaseInterval : m_InstanceAutoReleaseInterval;
            }
            set
            {
                m_InstanceAutoReleaseInterval = value;
                if (m_UIManager != null)
                {
                    m_UIManager.InstanceAutoReleaseInterval = value;
                }
            }
        }

        /// <summary>
        /// 获取或设置界面实例对象池的容量。
        /// </summary>
        public int InstanceCapacity
        {
            get
            {
                return m_UIManager != null ? m_UIManager.InstanceCapacity : m_InstanceCapacity;
            }
            set
            {
                m_InstanceCapacity = value;
                if (m_UIManager != null)
                {
                    m_UIManager.InstanceCapacity = value;
                }
            }
        }

        /// <summary>
        /// 获取或设置界面实例对象池对象过期秒数。
        /// </summary>
        public float InstanceExpireTime
        {
            get
            {
                return m_UIManager != null ? m_UIManager.InstanceExpireTime : m_InstanceExpireTime;
            }
            set
            {
                m_InstanceExpireTime = value;
                if (m_UIManager != null)
                {
                    m_UIManager.InstanceExpireTime = value;
                }
            }
        }

        /// <summary>
        /// 获取或设置界面实例对象池的优先级。
        /// </summary>
        public int InstancePriority
        {
            get
            {
                return m_UIManager != null ? m_UIManager.InstancePriority : m_InstancePriority;
            }
            set
            {
                m_InstancePriority = value;
                if (m_UIManager != null)
                {
                    m_UIManager.InstancePriority = value;
                }
            }
        }

        /// <summary>
        /// 获取当前使用的界面辅助器。
        /// </summary>
        public UIFormHelperBase UIFormHelper
        {
            get
            {
                return m_UIFormHelper;
            }
        }

        /// <summary>
        /// 界面模块的已知限制（与上游的差异，运行时可打印）。
        /// </summary>
        public static IReadOnlyList<string> Limitations
        {
            get
            {
                return UILimitations.GetAll();
            }
        }

        /// <summary>
        /// 游戏框架组件初始化（等价上游 <c>Awake()</c>）。
        /// </summary>
        protected override void OnGameFrameworkComponentInit()
        {
            m_UIManager = GameFrameworkEntry.GetModule<IUIManager>();
            if (m_UIManager == null)
            {
                Log.Fatal("UI manager is invalid.");
                return;
            }

            if (m_EnableOpenUIFormSuccessEvent)
            {
                m_UIManager.OpenUIFormSuccess += OnOpenUIFormSuccess;
            }

            m_UIManager.OpenUIFormFailure += OnOpenUIFormFailure;

            if (m_EnableOpenUIFormUpdateEvent)
            {
                m_UIManager.OpenUIFormUpdate += OnOpenUIFormUpdate;
            }

            if (m_EnableOpenUIFormDependencyAssetEvent)
            {
                m_UIManager.OpenUIFormDependencyAsset += OnOpenUIFormDependencyAsset;
            }

            if (m_EnableCloseUIFormCompleteEvent)
            {
                m_UIManager.CloseUIFormComplete += OnCloseUIFormComplete;
            }
        }

        /// <inheritdoc/>
        public override void _Ready()
        {
            base._Ready();

            // 以下等价上游 Start()。
            if (m_UIManager == null)
            {
                return;
            }

            IResourceManager resourceManager = GetResourceManager();
            if (resourceManager != null)
            {
                m_UIManager.SetResourceManager(resourceManager);
            }
            else
            {
                Log.Error("Resource manager is invalid, UI forms can not be loaded from assets.");
            }

            IObjectPoolManager objectPoolManager = GameFrameworkEntry.GetModule<IObjectPoolManager>();
            if (objectPoolManager == null)
            {
                Log.Fatal("Object pool manager is invalid.");
                return;
            }

            m_UIManager.SetObjectPoolManager(objectPoolManager);
            m_UIManager.InstanceAutoReleaseInterval = m_InstanceAutoReleaseInterval;
            m_UIManager.InstanceCapacity = m_InstanceCapacity;
            m_UIManager.InstanceExpireTime = m_InstanceExpireTime;
            m_UIManager.InstancePriority = m_InstancePriority;

            m_UIFormHelper = CreateHelper(m_UIFormHelperTypeName, m_CustomUIFormHelper, "UI Form Helper", this,
                m_CustomUIFormHelper != null ? m_CustomUIFormHelper.GetType() : null);
            if (m_UIFormHelper == null)
            {
                Log.Error("Can not create UI form helper.");
                return;
            }

            if (m_UIFormHelper is DefaultUIFormHelper defaultUIFormHelper)
            {
                defaultUIFormHelper.SetResourceComponent(GameEntry.GetComponent<ResourceComponent>());
            }

            m_UIManager.SetUIFormHelper(m_UIFormHelper);

            m_InstanceRoot = new Node();
            m_InstanceRoot.Name = "UI Form Instances";
            AddChild(m_InstanceRoot);

            foreach (UIGroupSetting uiGroup in m_UIGroups)
            {
                if (uiGroup == null)
                {
                    continue;
                }

                if (string.IsNullOrEmpty(uiGroup.Name))
                {
                    Log.Warning("UI group name is invalid, skip it.");
                    continue;
                }

                if (!AddUIGroup(uiGroup.Name, uiGroup.Depth))
                {
                    Log.Warning("Add UI group '{0}' failure.", uiGroup.Name);
                }
            }
        }

        /// <inheritdoc/>
        public override void _ExitTree()
        {
            if (m_UIManager != null)
            {
                m_UIManager.OpenUIFormSuccess -= OnOpenUIFormSuccess;
                m_UIManager.OpenUIFormFailure -= OnOpenUIFormFailure;
                m_UIManager.OpenUIFormUpdate -= OnOpenUIFormUpdate;
                m_UIManager.OpenUIFormDependencyAsset -= OnOpenUIFormDependencyAsset;
                m_UIManager.CloseUIFormComplete -= OnCloseUIFormComplete;
            }


            base._ExitTree();
        }

        /// <summary>
        /// 设置界面辅助器（Godot 追加的运行时入口）。
        /// </summary>
        /// <param name="uiFormHelper">界面辅助器；为空表示无效。</param>
        public void SetUIFormHelper(UIFormHelperBase uiFormHelper)
        {
            if (uiFormHelper == null)
            {
                Log.Warning("UI form helper is invalid.");
                return;
            }

            m_CustomUIFormHelper = uiFormHelper;
        }

        /// <summary>
        /// 设置界面组辅助器（Godot 追加的运行时入口）。
        /// </summary>
        /// <param name="uiGroupHelper">界面组辅助器；为空表示无效。</param>
        /// <remarks>之后新建的界面组会使用它（第一个组直接复用该实例，其余组按它的类型新建）。</remarks>
        public void SetUIGroupHelper(UIGroupHelperBase uiGroupHelper)
        {
            if (uiGroupHelper == null)
            {
                Log.Warning("UI group helper is invalid.");
                return;
            }

            m_CustomUIGroupHelper = uiGroupHelper;
        }

        /// <summary>
        /// 是否存在界面组。
        /// </summary>
        /// <param name="uiGroupName">界面组名称。</param>
        /// <returns>是否存在界面组。</returns>
        public bool HasUIGroup(string uiGroupName)
        {
            if (m_UIManager == null)
            {
                Log.Error("UI manager is invalid.");
                return false;
            }

            return m_UIManager.HasUIGroup(uiGroupName);
        }

        /// <summary>
        /// 获取界面组。
        /// </summary>
        /// <param name="uiGroupName">界面组名称。</param>
        /// <returns>要获取的界面组。</returns>
        public IUIGroup GetUIGroup(string uiGroupName)
        {
            if (m_UIManager == null)
            {
                Log.Error("UI manager is invalid.");
                return null;
            }

            return m_UIManager.GetUIGroup(uiGroupName);
        }

        /// <summary>
        /// 获取所有界面组。
        /// </summary>
        /// <returns>所有界面组。</returns>
        public IUIGroup[] GetAllUIGroups()
        {
            if (m_UIManager == null)
            {
                Log.Error("UI manager is invalid.");
                return new IUIGroup[0];
            }

            return m_UIManager.GetAllUIGroups();
        }

        /// <summary>
        /// 获取所有界面组。
        /// </summary>
        /// <param name="results">所有界面组。</param>
        public void GetAllUIGroups(List<IUIGroup> results)
        {
            if (m_UIManager == null)
            {
                Log.Error("UI manager is invalid.");
                return;
            }

            m_UIManager.GetAllUIGroups(results);
        }

        /// <summary>
        /// 增加界面组。
        /// </summary>
        /// <param name="uiGroupName">界面组名称。</param>
        /// <returns>是否增加界面组成功。</returns>
        public bool AddUIGroup(string uiGroupName)
        {
            return AddUIGroup(uiGroupName, 0);
        }

        /// <summary>
        /// 增加界面组。
        /// </summary>
        /// <param name="uiGroupName">界面组名称。</param>
        /// <param name="depth">界面组深度。</param>
        /// <returns>是否增加界面组成功。</returns>
        public bool AddUIGroup(string uiGroupName, int depth)
        {
            if (m_UIManager == null)
            {
                Log.Error("UI manager is invalid.");
                return false;
            }

            if (m_InstanceRoot == null)
            {
                Log.Error("UI instance root is invalid, maybe the component is not ready yet.");
                return false;
            }

            if (string.IsNullOrEmpty(uiGroupName))
            {
                Log.Warning("UI group name is invalid.");
                return false;
            }

            if (m_UIManager.HasUIGroup(uiGroupName))
            {
                return false;
            }

            UIGroupHelperBase uiGroupHelper = CreateHelper(m_UIGroupHelperTypeName, m_CustomUIGroupHelper,
                Utility.Text.Format("UI Group - {0}", uiGroupName), m_InstanceRoot,
                m_CustomUIGroupHelper != null ? m_CustomUIGroupHelper.GetType() : m_UIGroupHelperFallbackType);
            if (uiGroupHelper == null)
            {
                Log.Error("Can not create UI group helper.");
                return false;
            }

            if (ReferenceEquals(uiGroupHelper, m_CustomUIGroupHelper))
            {
                m_UIGroupHelperFallbackType = uiGroupHelper.GetType();
                m_CustomUIGroupHelper = null;
            }

            uiGroupHelper.SetDepth(depth);

            return m_UIManager.AddUIGroup(uiGroupName, depth, uiGroupHelper);
        }

        /// <summary>
        /// 是否存在界面。
        /// </summary>
        /// <param name="serialId">界面序列编号。</param>
        /// <returns>是否存在界面。</returns>
        public bool HasUIForm(int serialId)
        {
            if (m_UIManager == null)
            {
                Log.Error("UI manager is invalid.");
                return false;
            }

            return m_UIManager.HasUIForm(serialId);
        }

        /// <summary>
        /// 是否存在界面。
        /// </summary>
        /// <param name="uiFormAssetName">界面资源名称。</param>
        /// <returns>是否存在界面。</returns>
        public bool HasUIForm(string uiFormAssetName)
        {
            if (m_UIManager == null)
            {
                Log.Error("UI manager is invalid.");
                return false;
            }

            return m_UIManager.HasUIForm(uiFormAssetName);
        }

        /// <summary>
        /// 获取界面。
        /// </summary>
        /// <param name="serialId">界面序列编号。</param>
        /// <returns>要获取的界面。</returns>
        public UIForm GetUIForm(int serialId)
        {
            if (m_UIManager == null)
            {
                Log.Error("UI manager is invalid.");
                return null;
            }

            return (UIForm)m_UIManager.GetUIForm(serialId);
        }

        /// <summary>
        /// 获取界面。
        /// </summary>
        /// <param name="uiFormAssetName">界面资源名称。</param>
        /// <returns>要获取的界面。</returns>
        public UIForm GetUIForm(string uiFormAssetName)
        {
            if (m_UIManager == null)
            {
                Log.Error("UI manager is invalid.");
                return null;
            }

            return (UIForm)m_UIManager.GetUIForm(uiFormAssetName);
        }

        /// <summary>
        /// 获取界面。
        /// </summary>
        /// <param name="uiFormAssetName">界面资源名称。</param>
        /// <returns>要获取的界面。</returns>
        public UIForm[] GetUIForms(string uiFormAssetName)
        {
            if (m_UIManager == null)
            {
                Log.Error("UI manager is invalid.");
                return new UIForm[0];
            }

            IUIForm[] uiForms = m_UIManager.GetUIForms(uiFormAssetName);
            UIForm[] uiFormImpls = new UIForm[uiForms.Length];
            for (int i = 0; i < uiForms.Length; i++)
            {
                uiFormImpls[i] = (UIForm)uiForms[i];
            }

            return uiFormImpls;
        }

        /// <summary>
        /// 获取界面。
        /// </summary>
        /// <param name="uiFormAssetName">界面资源名称。</param>
        /// <param name="results">要获取的界面。</param>
        public void GetUIForms(string uiFormAssetName, List<UIForm> results)
        {
            if (m_UIManager == null)
            {
                Log.Error("UI manager is invalid.");
                return;
            }

            if (results == null)
            {
                Log.Error("Results is invalid.");
                return;
            }

            results.Clear();
            m_UIManager.GetUIForms(uiFormAssetName, m_InternalUIFormResults);
            foreach (IUIForm uiForm in m_InternalUIFormResults)
            {
                results.Add((UIForm)uiForm);
            }
        }

        /// <summary>
        /// 获取所有已加载的界面。
        /// </summary>
        /// <returns>所有已加载的界面。</returns>
        public UIForm[] GetAllLoadedUIForms()
        {
            if (m_UIManager == null)
            {
                Log.Error("UI manager is invalid.");
                return new UIForm[0];
            }

            IUIForm[] uiForms = m_UIManager.GetAllLoadedUIForms();
            UIForm[] uiFormImpls = new UIForm[uiForms.Length];
            for (int i = 0; i < uiForms.Length; i++)
            {
                uiFormImpls[i] = (UIForm)uiForms[i];
            }

            return uiFormImpls;
        }

        /// <summary>
        /// 获取所有已加载的界面。
        /// </summary>
        /// <param name="results">所有已加载的界面。</param>
        public void GetAllLoadedUIForms(List<UIForm> results)
        {
            if (m_UIManager == null)
            {
                Log.Error("UI manager is invalid.");
                return;
            }

            if (results == null)
            {
                Log.Error("Results is invalid.");
                return;
            }

            results.Clear();
            m_UIManager.GetAllLoadedUIForms(m_InternalUIFormResults);
            foreach (IUIForm uiForm in m_InternalUIFormResults)
            {
                results.Add((UIForm)uiForm);
            }
        }

        /// <summary>
        /// 获取所有正在加载界面的序列编号。
        /// </summary>
        /// <returns>所有正在加载界面的序列编号。</returns>
        public int[] GetAllLoadingUIFormSerialIds()
        {
            if (m_UIManager == null)
            {
                Log.Error("UI manager is invalid.");
                return new int[0];
            }

            return m_UIManager.GetAllLoadingUIFormSerialIds();
        }

        /// <summary>
        /// 获取所有正在加载界面的序列编号。
        /// </summary>
        /// <param name="results">所有正在加载界面的序列编号。</param>
        public void GetAllLoadingUIFormSerialIds(List<int> results)
        {
            if (m_UIManager == null)
            {
                Log.Error("UI manager is invalid.");
                return;
            }

            m_UIManager.GetAllLoadingUIFormSerialIds(results);
        }

        /// <summary>
        /// 是否正在加载界面。
        /// </summary>
        /// <param name="serialId">界面序列编号。</param>
        /// <returns>是否正在加载界面。</returns>
        public bool IsLoadingUIForm(int serialId)
        {
            if (m_UIManager == null)
            {
                Log.Error("UI manager is invalid.");
                return false;
            }

            return m_UIManager.IsLoadingUIForm(serialId);
        }

        /// <summary>
        /// 是否正在加载界面。
        /// </summary>
        /// <param name="uiFormAssetName">界面资源名称。</param>
        /// <returns>是否正在加载界面。</returns>
        public bool IsLoadingUIForm(string uiFormAssetName)
        {
            if (m_UIManager == null)
            {
                Log.Error("UI manager is invalid.");
                return false;
            }

            return m_UIManager.IsLoadingUIForm(uiFormAssetName);
        }

        /// <summary>
        /// 是否是合法的界面。
        /// </summary>
        /// <param name="uiForm">界面。</param>
        /// <returns>界面是否合法。</returns>
        public bool IsValidUIForm(UIForm uiForm)
        {
            if (m_UIManager == null)
            {
                Log.Error("UI manager is invalid.");
                return false;
            }

            return m_UIManager.IsValidUIForm(uiForm);
        }

        /// <summary>
        /// 打开界面。
        /// </summary>
        /// <param name="uiFormAssetName">界面资源名称。</param>
        /// <param name="uiGroupName">界面组名称。</param>
        /// <returns>界面的序列编号。</returns>
        public int OpenUIForm(string uiFormAssetName, string uiGroupName)
        {
            return OpenUIForm(uiFormAssetName, uiGroupName, DefaultPriority, false, null);
        }

        /// <summary>
        /// 打开界面。
        /// </summary>
        /// <param name="uiFormAssetName">界面资源名称。</param>
        /// <param name="uiGroupName">界面组名称。</param>
        /// <param name="priority">加载界面资源的优先级。</param>
        /// <returns>界面的序列编号。</returns>
        public int OpenUIForm(string uiFormAssetName, string uiGroupName, int priority)
        {
            return OpenUIForm(uiFormAssetName, uiGroupName, priority, false, null);
        }

        /// <summary>
        /// 打开界面。
        /// </summary>
        /// <param name="uiFormAssetName">界面资源名称。</param>
        /// <param name="uiGroupName">界面组名称。</param>
        /// <param name="pauseCoveredUIForm">是否暂停被覆盖的界面。</param>
        /// <returns>界面的序列编号。</returns>
        public int OpenUIForm(string uiFormAssetName, string uiGroupName, bool pauseCoveredUIForm)
        {
            return OpenUIForm(uiFormAssetName, uiGroupName, DefaultPriority, pauseCoveredUIForm, null);
        }

        /// <summary>
        /// 打开界面。
        /// </summary>
        /// <param name="uiFormAssetName">界面资源名称。</param>
        /// <param name="uiGroupName">界面组名称。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>界面的序列编号。</returns>
        public int OpenUIForm(string uiFormAssetName, string uiGroupName, object userData)
        {
            return OpenUIForm(uiFormAssetName, uiGroupName, DefaultPriority, false, userData);
        }

        /// <summary>
        /// 打开界面。
        /// </summary>
        /// <param name="uiFormAssetName">界面资源名称。</param>
        /// <param name="uiGroupName">界面组名称。</param>
        /// <param name="priority">加载界面资源的优先级。</param>
        /// <param name="pauseCoveredUIForm">是否暂停被覆盖的界面。</param>
        /// <returns>界面的序列编号。</returns>
        public int OpenUIForm(string uiFormAssetName, string uiGroupName, int priority, bool pauseCoveredUIForm)
        {
            return OpenUIForm(uiFormAssetName, uiGroupName, priority, pauseCoveredUIForm, null);
        }

        /// <summary>
        /// 打开界面。
        /// </summary>
        /// <param name="uiFormAssetName">界面资源名称。</param>
        /// <param name="uiGroupName">界面组名称。</param>
        /// <param name="priority">加载界面资源的优先级。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>界面的序列编号。</returns>
        public int OpenUIForm(string uiFormAssetName, string uiGroupName, int priority, object userData)
        {
            return OpenUIForm(uiFormAssetName, uiGroupName, priority, false, userData);
        }

        /// <summary>
        /// 打开界面。
        /// </summary>
        /// <param name="uiFormAssetName">界面资源名称。</param>
        /// <param name="uiGroupName">界面组名称。</param>
        /// <param name="pauseCoveredUIForm">是否暂停被覆盖的界面。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>界面的序列编号。</returns>
        public int OpenUIForm(string uiFormAssetName, string uiGroupName, bool pauseCoveredUIForm, object userData)
        {
            return OpenUIForm(uiFormAssetName, uiGroupName, DefaultPriority, pauseCoveredUIForm, userData);
        }

        /// <summary>
        /// 打开界面。
        /// </summary>
        /// <param name="uiFormAssetName">界面资源名称。</param>
        /// <param name="uiGroupName">界面组名称。</param>
        /// <param name="priority">加载界面资源的优先级。</param>
        /// <param name="pauseCoveredUIForm">是否暂停被覆盖的界面。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>界面的序列编号。</returns>
        public int OpenUIForm(string uiFormAssetName, string uiGroupName, int priority, bool pauseCoveredUIForm, object userData)
        {
            if (m_UIManager == null)
            {
                Log.Error("UI manager is invalid.");
                return 0;
            }

            return m_UIManager.OpenUIForm(uiFormAssetName, uiGroupName, priority, pauseCoveredUIForm, userData);
        }

        /// <summary>
        /// 关闭界面。
        /// </summary>
        /// <param name="serialId">要关闭界面的序列编号。</param>
        public void CloseUIForm(int serialId)
        {
            CloseUIForm(serialId, null);
        }

        /// <summary>
        /// 关闭界面。
        /// </summary>
        /// <param name="serialId">要关闭界面的序列编号。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void CloseUIForm(int serialId, object userData)
        {
            if (m_UIManager == null)
            {
                Log.Error("UI manager is invalid.");
                return;
            }

            m_UIManager.CloseUIForm(serialId, userData);
        }

        /// <summary>
        /// 关闭界面。
        /// </summary>
        /// <param name="uiForm">要关闭的界面。</param>
        public void CloseUIForm(UIForm uiForm)
        {
            CloseUIForm(uiForm, null);
        }

        /// <summary>
        /// 关闭界面。
        /// </summary>
        /// <param name="uiForm">要关闭的界面。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void CloseUIForm(UIForm uiForm, object userData)
        {
            if (m_UIManager == null)
            {
                Log.Error("UI manager is invalid.");
                return;
            }

            if (uiForm == null)
            {
                Log.Warning("UI form is invalid.");
                return;
            }

            m_UIManager.CloseUIForm(uiForm, userData);
        }

        /// <summary>
        /// 关闭所有已加载的界面。
        /// </summary>
        public void CloseAllLoadedUIForms()
        {
            CloseAllLoadedUIForms(null);
        }

        /// <summary>
        /// 关闭所有已加载的界面。
        /// </summary>
        /// <param name="userData">用户自定义数据。</param>
        public void CloseAllLoadedUIForms(object userData)
        {
            if (m_UIManager == null)
            {
                Log.Error("UI manager is invalid.");
                return;
            }

            m_UIManager.CloseAllLoadedUIForms(userData);
        }

        /// <summary>
        /// 关闭所有正在加载的界面。
        /// </summary>
        public void CloseAllLoadingUIForms()
        {
            if (m_UIManager == null)
            {
                Log.Error("UI manager is invalid.");
                return;
            }

            m_UIManager.CloseAllLoadingUIForms();
        }

        /// <summary>
        /// 激活界面。
        /// </summary>
        /// <param name="uiForm">要激活的界面。</param>
        public void RefocusUIForm(UIForm uiForm)
        {
            RefocusUIForm(uiForm, null);
        }

        /// <summary>
        /// 激活界面。
        /// </summary>
        /// <param name="uiForm">要激活的界面。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void RefocusUIForm(UIForm uiForm, object userData)
        {
            if (m_UIManager == null)
            {
                Log.Error("UI manager is invalid.");
                return;
            }

            if (uiForm == null)
            {
                Log.Warning("UI form is invalid.");
                return;
            }

            m_UIManager.RefocusUIForm(uiForm, userData);
        }

        /// <summary>
        /// 设置界面是否被加锁。
        /// </summary>
        /// <param name="uiForm">要设置是否被加锁的界面。</param>
        /// <param name="locked">界面是否被加锁。</param>
        public void SetUIFormInstanceLocked(UIForm uiForm, bool locked)
        {
            if (uiForm == null)
            {
                Log.Warning("UI form is invalid.");
                return;
            }

            if (m_UIManager == null)
            {
                Log.Error("UI manager is invalid.");
                return;
            }

            m_UIManager.SetUIFormInstanceLocked(uiForm.Handle, locked);
        }

        /// <summary>
        /// 设置界面的优先级。
        /// </summary>
        /// <param name="uiForm">要设置优先级的界面。</param>
        /// <param name="priority">界面优先级。</param>
        public void SetUIFormInstancePriority(UIForm uiForm, int priority)
        {
            if (uiForm == null)
            {
                Log.Warning("UI form is invalid.");
                return;
            }

            if (m_UIManager == null)
            {
                Log.Error("UI manager is invalid.");
                return;
            }

            m_UIManager.SetUIFormInstancePriority(uiForm.Handle, priority);
        }

        private IResourceManager GetResourceManager()
        {
            // 同 SoundComponent：本移植的资源管理器实例挂在 ResourceComponent 上。
            ResourceComponent resourceComponent = GameEntry.GetComponent<ResourceComponent>();
            if (resourceComponent != null && resourceComponent.ResourceManager != null)
            {
                return resourceComponent.ResourceManager;
            }

            IResourceManager resourceManager = GameFrameworkEntry.GetModule<IResourceManager>();
            if (resourceManager != null)
            {
                Log.Warning("Resource component is not found, fallback to core resource manager, UI form assets may not be loadable.");
            }

            return resourceManager;
        }

        private Type ResolveHelperType(string helperTypeName, Type fallbackType)
        {
            if (!string.IsNullOrEmpty(helperTypeName))
            {
                Type helperType = Utility.Assembly.GetType(helperTypeName);
                if (helperType != null)
                {
                    return helperType;
                }

                Log.Warning("Can not find helper type '{0}', fallback to '{1}'.", helperTypeName, fallbackType != null ? fallbackType.FullName : "null");
            }

            return fallbackType;
        }

        private T CreateHelper<T>(string helperTypeName, T customHelper, string helperName, Node parent, Type fallbackType) where T : Node
        {
            T helper = customHelper;
            if (helper == null)
            {
                Type helperType = ResolveHelperType(helperTypeName, fallbackType);
                if (helperType == null)
                {
                    Log.Error("Can not find helper type '{0}'.", helperTypeName);
                    return null;
                }

                helper = Activator.CreateInstance(helperType) as T;
                if (helper == null)
                {
                    Log.Error("Can not create helper instance '{0}'.", helperType.FullName);
                    return null;
                }
            }

            helper.Name = helperName;
            if (helper.GetParent() == null)
            {
                if (parent == null)
                {
                    Log.Error("Parent of helper '{0}' is invalid.", helperName);
                    return null;
                }

                parent.AddChild(helper);
            }

            return helper;
        }

        private void OnOpenUIFormSuccess(object sender, OpenUIFormSuccessEventArgs e)
        {
            OpenUIFormSuccess?.Invoke(this, e);
        }

        private void OnOpenUIFormFailure(object sender, OpenUIFormFailureEventArgs e)
        {
            Log.Warning("Open UI form failure, asset name '{0}', UI group name '{1}', pause covered UI form '{2}', error message '{3}'.",
                e.UIFormAssetName, e.UIGroupName, e.PauseCoveredUIForm, e.ErrorMessage);

            if (m_EnableOpenUIFormFailureEvent)
            {
                OpenUIFormFailure?.Invoke(this, e);
            }
        }

        private void OnOpenUIFormUpdate(object sender, OpenUIFormUpdateEventArgs e)
        {
            OpenUIFormUpdate?.Invoke(this, e);
        }

        private void OnOpenUIFormDependencyAsset(object sender, OpenUIFormDependencyAssetEventArgs e)
        {
            OpenUIFormDependencyAsset?.Invoke(this, e);
        }

        private void OnCloseUIFormComplete(object sender, CloseUIFormCompleteEventArgs e)
        {
            CloseUIFormComplete?.Invoke(this, e);
        }
    }
}
