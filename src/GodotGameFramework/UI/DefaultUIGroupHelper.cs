//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 默认界面组辅助器。
    /// </summary>
    /// <remarks>
    /// 与上游 <c>UnityGameFramework.Runtime.DefaultUIGroupHelper</c> 的差别：上游的 <c>SetDepth</c> 是空实现
    /// （Unity 里界面组深度只通过 <c>UIForm.OnDepthChanged</c> 影响具体界面），
    /// 这里必须真正落地——把深度写到 <c>CanvasLayer.Layer</c>，否则所有界面组会画在同一层。
    /// </remarks>
    public partial class DefaultUIGroupHelper : UIGroupHelperBase
    {
        /// <summary>
        /// 设置界面组深度（映射为 <c>CanvasLayer.Layer</c>）。
        /// </summary>
        /// <param name="depth">界面组深度。</param>
        public override void SetDepth(int depth)
        {
            Layer = depth;
        }
    }
}
