//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 需要每帧驱动的加载资源代理辅助器。
    /// </summary>
    /// <remarks>
    /// <see cref="GameFramework.Resource.ILoadResourceAgentHelper"/> 是引擎无关的契约，
    /// 里面没有“每帧轮询”这样的概念（Unity 用协程/MonoBehaviour.Update 自行驱动）。
    /// Godot 用 <c>ResourceLoader.LoadThreadedGetStatus</c> 轮询后台加载进度，
    /// 因此实现该接口的辅助器（<see cref="GodotLoadResourceAgentHelper"/>）额外提供 <see cref="Poll"/>，
    /// 由 <see cref="GodotResourceManager"/> 在主线程每帧调用。
    /// 自定义辅助器如果不实现本接口，就由它自己决定何时抛事件。
    /// </remarks>
    public partial interface IGodotLoadResourceAgentPoller
    {
        /// <summary>
        /// 主线程轮询一次（驱动异步加载进度）。
        /// </summary>
        void Poll();
    }
}
