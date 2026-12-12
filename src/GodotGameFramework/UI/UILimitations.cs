//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 界面模块的已知限制（与上游 <c>UnityGameFramework.Runtime.UIComponent</c> 的差异说明）。
    /// </summary>
    /// <remarks>
    /// 这些是 Godot 的节点/画布/对象池模型导致的、有意为之的取舍，不是“待办事项”。
    /// 调用方可以读取 <see cref="UIComponent.Limitations"/> 在运行时打印或展示。
    /// </remarks>
    public static partial class UILimitations
    {
        /// <summary>
        /// 界面组深度映射到 CanvasLayer.Layer。
        /// </summary>
        public const string GroupDepthIsCanvasLayer = "界面组深度映射为 CanvasLayer.Layer（整数层），没有 Unity Canvas 的 sortingOrder 细分；两个界面组深度相同时落在同一层，先后顺序由场景树顺序决定，建议给每个组分配唯一深度。";

        /// <summary>
        /// 组内深度映射到 ZIndex。
        /// </summary>
        public const string FormDepthIsZIndex = "界面在组内的深度映射为 CanvasItem.ZIndex（同一 CanvasLayer 内的绘制顺序）；鼠标命中顺序按子节点顺序，因此激活界面（RefocusUIForm）时会额外 MoveToFront。";

        /// <summary>
        /// 界面逻辑是子节点。
        /// </summary>
        public const string LogicMustBeChildNode = "Godot 一个节点只能挂一个脚本，因此 UIFormLogic 不能与 UIForm 挂在同一节点上：界面场景根节点挂 UIForm，其子节点（任意深度）挂 UIFormLogic，或在代码里调用 UIForm.SetLogic 指定。";

        /// <summary>
        /// 界面资源根节点必须是 Control。
        /// </summary>
        public const string FormRootMustBeControl = "界面资源（PackedScene）的根节点必须是 Control：否则打开界面失败（OpenUIFormFailure 事件 + 错误日志），因为 Godot 的 Control 布局/输入体系只对 Control 生效。";

        /// <summary>
        /// 关闭界面不立即销毁实例。
        /// </summary>
        public const string CloseUsesInstancePool = "与上游一致，关闭界面只做“隐藏 + 从界面组摘除”，实例留在界面实例对象池里复用；真正的 QueueFree 发生在对象池淘汰/关闭时。若希望“关闭即销毁”，把 UIComponent.InstanceCapacity 设为 0（Unspawn 会立刻触发释放）。";

        /// <summary>
        /// 池中实例的生命周期。
        /// </summary>
        public const string PooledInstanceLifetime = "从界面组摘除的池内实例不再属于界面组的子树，因此不会随界面组或组件的销毁自动释放；它们由界面实例对象池在淘汰（容量/过期）或管理器关闭（ObjectPoolManager.Shutdown）时释放。";

        /// <summary>
        /// 没有 UI 层（LayerMask）。
        /// </summary>
        public const string NoUnityLayer = "上游会把界面实例与界面组设为 Unity 的 \"UI\" Layer 并在关闭时逐层还原；Godot 没有等价的 LayerMask 概念，渲染顺序由 CanvasLayer.Layer 与 CanvasItem.ZIndex 决定，本移植不做图层还原。";

        /// <summary>
        /// 事件池通道未提供。
        /// </summary>
        public const string NoEventPoolChannel = "上游把界面事件包装成 UnityGameFramework.Runtime 的 EventArgs 再经 EventComponent 的事件池派发；按本轮作业要求“不重复定义 EventArgs”，本移植直接以 C# 事件转发核心库的 GameFramework.UI.*EventArgs（它们不是 GameEventArgs，无法进入事件池），因此 OpenUIFormSuccess 等事件只有 C# 事件通道。";

        /// <summary>
        /// 获取全部限制说明。
        /// </summary>
        /// <returns>限制说明数组。</returns>
        public static string[] GetAll()
        {
            return new string[]
            {
                GroupDepthIsCanvasLayer,
                FormDepthIsZIndex,
                LogicMustBeChildNode,
                FormRootMustBeControl,
                CloseUsesInstancePool,
                PooledInstanceLifetime,
                NoUnityLayer,
                NoEventPoolChannel,
            };
        }
    }
}
