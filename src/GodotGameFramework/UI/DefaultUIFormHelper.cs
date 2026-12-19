//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.UI;
using Godot;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 默认界面辅助器。
    /// </summary>
    /// <remarks>
    /// 与上游 <c>UnityGameFramework.Runtime.DefaultUIFormHelper</c> 对应：
    /// <c>Instantiate</c> → <see cref="PackedScene.Instantiate"/>，<c>SetParent</c> → 挂到界面组根节点，
    /// <c>Destroy</c> → <c>QueueFree</c>。
    /// <para>
    /// 与上游的两点差异：
    /// <list type="bullet">
    /// <item>上游用 <c>GetOrAddComponent&lt;UIForm&gt;()</c> 给实例补组件；Godot 不能给已有节点追加脚本，
    /// 所以根节点没挂 <see cref="UIForm"/> 时会补一层 <see cref="UIForm"/> 包装节点（并在复用时不重复包装）；</item>
    /// <item>资源组件惰性解析（原因同 <see cref="DefaultSoundHelper"/>）。</item>
    /// </list>
    /// </para>
    /// <para>
    /// 失败语义：对象池要求“界面实例”非空，因此资源无法实例化时这里返回一个带标记的空 <see cref="Control"/>，
    /// 到 <see cref="CreateUIForm"/> 再识别标记并返回 null——这样框架能正常抛出并走**打开界面失败事件**，
    /// 而不是在对象池内部抛异常、让调用方永远等不到回调。
    /// </para>
    /// </remarks>
    public partial class DefaultUIFormHelper : UIFormHelperBase
    {
        private const string InvalidInstanceMetaName = "godot_game_framework_invalid_ui_form_instance";

        private ResourceComponent m_ResourceComponent = null;

        /// <summary>
        /// 缓存资源组件，保证宿主关闭时仍可归还界面资源。
        /// </summary>
        internal void SetResourceComponent(ResourceComponent resourceComponent)
        {
            m_ResourceComponent = resourceComponent;
        }

        /// <summary>
        /// 实例化界面。
        /// </summary>
        /// <param name="uiFormAsset">要实例化的界面资源（<c>PackedScene</c>）。</param>
        /// <returns>实例化后的界面（根 <c>Control</c>）；失败时返回带错误标记的占位节点。</returns>
        public override object InstantiateUIForm(object uiFormAsset)
        {
            if (!(uiFormAsset is PackedScene packedScene))
            {
                Log.Error("UI form asset requires a PackedScene, but got '{0}'.", uiFormAsset == null ? "null" : uiFormAsset.GetType().Name);
                return CreateInvalidInstance();
            }

            Node instance = packedScene.Instantiate();
            if (instance == null)
            {
                Log.Error("Can not instantiate UI form asset.");
                return CreateInvalidInstance();
            }

            if (!(instance is Control))
            {
                Log.Error("Root node of UI form asset '{0}' must be a Control, but got '{1}'.", instance.Name, instance.GetType().Name);
                instance.QueueFree();
                return CreateInvalidInstance();
            }

            return instance;
        }

        /// <summary>
        /// 创建界面（把实例挂到界面组根节点下）。
        /// </summary>
        /// <param name="uiFormInstance">界面实例。</param>
        /// <param name="uiGroup">界面所属的界面组。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>界面；失败返回 null（框架会走打开界面失败事件）。</returns>
        public override IUIForm CreateUIForm(object uiFormInstance, IUIGroup uiGroup, object userData)
        {
            Control instance = uiFormInstance as Control;
            if (instance == null || !GodotObject.IsInstanceValid(instance))
            {
                Log.Error("UI form instance is invalid.");
                return null;
            }

            if (instance.HasMeta(InvalidInstanceMetaName))
            {
                Log.Error("UI form instance is invalid, opening UI form will be failure.");
                instance.QueueFree();
                return null;
            }

            UIGroupHelperBase uiGroupHelper = uiGroup != null ? uiGroup.Helper as UIGroupHelperBase : null;
            if (uiGroupHelper == null)
            {
                Log.Error("UI group helper is invalid, it must derive from UIGroupHelperBase.");
                return null;
            }

            UIForm uiForm = instance as UIForm;
            if (uiForm == null)
            {
                // 复用的实例可能已经带有包装节点，避免重复包装。
                uiForm = instance.GetParent() as UIForm;
                if (uiForm == null)
                {
                    uiForm = new UIForm();
                    uiForm.Name = Utility.Text.Format("{0} (UIForm)", instance.Name);
                    uiForm.MouseFilter = Control.MouseFilterEnum.Ignore;
                    uiForm.AddChild(instance);
                }
            }

            Node parent = uiForm.GetParent();
            if (parent != null && parent != uiGroupHelper.Root)
            {
                parent.RemoveChild(uiForm);
            }

            if (uiForm.GetParent() == null)
            {
                uiGroupHelper.Root.AddChild(uiForm);
            }

            // 挂入父节点后再设满屏锚点与偏移，确保父级尺寸正确传递到子界面（如 CenterContainer）。
            uiForm.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

            uiForm.SetHandle(instance);
            return uiForm;
        }

        /// <summary>
        /// 释放界面（对象池淘汰实例或打开失败时调用）。
        /// </summary>
        /// <param name="uiFormAsset">要释放的界面资源。</param>
        /// <param name="uiFormInstance">要释放的界面实例。</param>
        public override void ReleaseUIForm(object uiFormAsset, object uiFormInstance)
        {
            Control instance = uiFormInstance as Control;
            if (instance != null && GodotObject.IsInstanceValid(instance))
            {
                Node top = instance;
                if (!(instance is UIForm) && instance.GetParent() is UIForm wrapper)
                {
                    top = wrapper;
                }

                Node topParent = top.GetParent();
                if (topParent != null)
                {
                    topParent.RemoveChild(top);
                }

                top.QueueFree();
            }

            if (uiFormAsset == null)
            {
                return;
            }

            if (uiFormAsset is GodotObject godotObject && !GodotObject.IsInstanceValid(godotObject))
            {
                Log.Warning("UI form asset has been freed by Godot, ignore releasing it.");
                return;
            }

            ResourceComponent resourceComponent = GetResourceComponent();
            if (resourceComponent == null)
            {
                Log.Error("Can not release UI form asset '{0}' because resource component is invalid.", uiFormAsset.GetType().Name);
                return;
            }

            resourceComponent.UnloadAsset(uiFormAsset);
        }

        private ResourceComponent GetResourceComponent()
        {
            if (m_ResourceComponent == null)
            {
                m_ResourceComponent = GameEntry.GetComponent<ResourceComponent>();
            }

            return m_ResourceComponent;
        }

        private static Control CreateInvalidInstance()
        {
            Control placeholder = new Control();
            placeholder.Name = "Invalid UI Form Instance";
            placeholder.SetMeta(InvalidInstanceMetaName, true);
            return placeholder;
        }
    }
}
