//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 场景模块的已知限制（与上游 <c>GameFramework.Scene</c> 的差异说明）。
    /// </summary>
    /// <remarks>
    /// Godot 没有 Unity 那套「多场景并存 + 活动场景 + 加载后保留旧场景」的通用 API，
    /// 本移植用「<c>PackedScene.Instantiate()</c> + 挂到场景根节点」实现多场景共存，
    /// 因此下面这些语义按 Godot 重写。可通过 <see cref="SceneComponent.Limitations"/> 在运行时打印。
    /// </remarks>
    public static class SceneLimitations
    {
        /// <summary>
        /// 场景是“实例化 + 挂节点”，不是 Unity 的场景加载。
        /// </summary>
        public const string InstantiateInsteadOfChangeScene = "场景通过 PackedScene.Instantiate() 实例化后挂到 SceneComponent.SceneRoot 下，不调用 SceneTree.ChangeSceneToPacked（那会销毁当前场景，与“多场景共存、可单独卸载”的上游语义冲突）。需要单场景切换语义时请自行调用 GetTree().ChangeSceneToPacked。";

        /// <summary>
        /// 加载分两段完成。
        /// </summary>
        public const string TwoPhaseLoad = "加载分两段：① 核心 SceneManager → 资源管理器按“场景”加载资源（框架状态机、LoadSceneUpdate/DependencyAsset 事件都在这一段）；② 组件再把已缓存的 PackedScene 取出来实例化。因此 LoadSceneSuccess 事件比资源加载完成晚至少一帧。";

        /// <summary>
        /// 资源引用计数是两个。
        /// </summary>
        public const string DoubleReferenceCount = "同一个场景资源会被引用两次：一次来自资源管理器的 LoadScene（满足 ISceneManager 契约与 SceneIsLoaded 状态），一次来自组件取 PackedScene 的 LoadAsset；UnloadScene 时两者都会归还。";

        /// <summary>
        /// 没有 Unity 的“活动场景/场景顺序”。
        /// </summary>
        public const string NoActiveScene = "Godot 没有“活动场景”概念：SetSceneOrder 只调整 SceneRoot 下场景节点的子节点顺序（影响 2D 绘制顺序与节点处理顺序），不会像上游那样调用 SceneManager.SetActiveScene 并抛出 ActiveSceneChangedEventArgs（核心库也没有该事件类型）。";

        /// <summary>
        /// 场景资源名不再强制 Assets/xxx.unity。
        /// </summary>
        public const string SceneNameConvention = "上游强制场景资源名以 'Assets/' 开头、'.unity' 结尾；Godot 侧不再做前缀校验（资源名由资源清单定义），后缀支持 .tscn/.scn/.escn/.unity，GetSceneName 会去掉目录与后缀。";

        /// <summary>
        /// HasScene 走资源清单。
        /// </summary>
        public const string HasSceneByManifest = "HasScene 与上游一致，等价于“资源清单里是否存在该资源”（ResourceManager.HasAsset != NotExist），不检查文件是否真的能加载。";

        /// <summary>
        /// 卸载场景只释放框架持有的节点与引用。
        /// </summary>
        public const string UnloadFreesOwnedNodes = "UnloadScene 只释放“本组件实例化出来的场景节点”（QueueFree）并归还资源引用；如果你把场景节点挂到了别处或手工 AddChild 过子节点，需要自行清理。";

        /// <summary>
        /// 主摄像机按视口解析。
        /// </summary>
        public const string MainCameraFromViewport = "MainCamera 对应上游 Camera.main：每次读取都通过 GetViewport().GetCamera3D() 解析（Godot 没有静态的 Camera.main），RefreshMainCamera 只是强制重新解析一次。";

        /// <summary>
        /// 获取全部限制说明。
        /// </summary>
        /// <returns>限制说明数组。</returns>
        public static string[] GetAll()
        {
            return new string[]
            {
                InstantiateInsteadOfChangeScene,
                TwoPhaseLoad,
                DoubleReferenceCount,
                NoActiveScene,
                SceneNameConvention,
                HasSceneByManifest,
                UnloadFreesOwnedNodes,
                MainCameraFromViewport,
            };
        }
    }
}
