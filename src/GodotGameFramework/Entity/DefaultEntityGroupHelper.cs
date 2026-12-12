//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 默认实体组辅助器。
    /// </summary>
    /// <remarks>与上游一致：组辅助器不承载逻辑，只充当“实体组根节点”。需要按组做额外处理时继承它即可。</remarks>
    public partial class DefaultEntityGroupHelper : EntityGroupHelperBase
    {
    }
}
