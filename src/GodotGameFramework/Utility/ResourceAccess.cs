//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.Resource;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 资源管理器获取入口。
    /// </summary>
    /// <remarks>
    /// 上游用 <c>GameFrameworkEntry.GetModule&lt;IResourceManager&gt;()</c> 拿核心库的资源管理器；
    /// 本移植的资源能力在 <see cref="GodotResourceManager"/> 里（由 <see cref="ResourceComponent"/> 创建）。
    ///
    /// 这里统一了取法，避免各模块各拿各的：
    /// 1. 优先返回场景里真实可用的 <see cref="ResourceComponent.ResourceManager"/>；
    /// 2. 没有资源组件时退回核心库模块（保证「只挂数据模块」的单元/工具场景也能跑）。
    ///
    /// 背景：核心库的 <c>ResourceManager</c> 依赖 AssetBundle 版本清单，在 Godot 里没有数据源，
    /// 直接用它会导致 <c>ReadData(assetName)</c> 永远失败。
    /// </remarks>
    public static class ResourceAccess
    {
        /// <summary>
        /// 获取当前可用的资源管理器（可能为 null）。
        /// </summary>
        /// <returns>资源管理器。</returns>
        public static IResourceManager GetResourceManager()
        {
            ResourceComponent resourceComponent = GameEntry.GetComponent<ResourceComponent>();
            if (resourceComponent != null && resourceComponent.ResourceManager != null)
            {
                return resourceComponent.ResourceManager;
            }

            return GameFrameworkEntry.GetModule<IResourceManager>();
        }
    }
}
