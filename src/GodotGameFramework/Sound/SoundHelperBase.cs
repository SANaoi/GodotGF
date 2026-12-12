//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework.Sound;
using Godot;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 声音辅助器基类。
    /// </summary>
    /// <remarks>
    /// 上游是 <c>MonoBehaviour</c>；这里继承 <see cref="Node"/> 并<b>不</b>注册进 <see cref="GameEntry"/>
    /// （辅助器不是框架组件）。职责与上游一致：在声音资源真正不再被任何声音代理使用时，
    /// 由框架回调 <see cref="ReleaseSoundAsset"/> 把资源的引用计数还回去。
    /// </remarks>
    public abstract partial class SoundHelperBase : Node, ISoundHelper
    {
        /// <summary>
        /// 释放声音资源。
        /// </summary>
        /// <param name="soundAsset">要释放的声音资源。</param>
        public abstract void ReleaseSoundAsset(object soundAsset);
    }
}
