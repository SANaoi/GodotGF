//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using Godot;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 已加载场景的运行时记录：资源（<see cref="PackedScene"/>）+ 实例节点。
    /// </summary>
    /// <remarks>
    /// 上游把「场景」交给 Unity 的 <c>SceneManager</c>，框架不持有场景对象；
    /// Godot 侧是「<c>PackedScene</c> + 自己 <c>Instantiate()</c> 出来的节点」，
    /// 所以框架必须同时持有两者：卸载时既要释放节点，也要归还资源引用计数。
    /// </remarks>
    internal sealed class SceneInstance
    {
        private readonly string m_SceneAssetName;
        private readonly PackedScene m_PackedScene;
        private readonly Node m_Node;

        /// <summary>
        /// 初始化已加载场景记录的新实例。
        /// </summary>
        /// <param name="sceneAssetName">场景资源名称。</param>
        /// <param name="packedScene">场景资源。</param>
        /// <param name="node">场景实例根节点。</param>
        public SceneInstance(string sceneAssetName, PackedScene packedScene, Node node)
        {
            m_SceneAssetName = sceneAssetName;
            m_PackedScene = packedScene;
            m_Node = node;
        }

        /// <summary>
        /// 获取场景资源名称。
        /// </summary>
        public string SceneAssetName
        {
            get
            {
                return m_SceneAssetName;
            }
        }

        /// <summary>
        /// 获取场景资源。
        /// </summary>
        public PackedScene PackedScene
        {
            get
            {
                return m_PackedScene;
            }
        }

        /// <summary>
        /// 获取场景实例根节点。
        /// </summary>
        public Node Node
        {
            get
            {
                return m_Node;
            }
        }
    }

    /// <summary>
    /// 场景加载的中间上下文。
    /// </summary>
    /// <remarks>
    /// 场景加载分两段（先按“场景”加载资源，再把 <see cref="PackedScene"/> 实例化成节点），
    /// 第一段的 <c>LoadSceneSuccessEventArgs</c> 会被核心库的引用池立即回收，
    /// 因此这里把需要的标量值复制出来，随第二段的 <c>userData</c> 继续传递。
    /// </remarks>
    internal sealed class SceneLoadContext
    {
        private readonly string m_SceneAssetName;
        private readonly float m_Duration;
        private readonly object m_UserData;

        /// <summary>
        /// 初始化场景加载上下文的新实例。
        /// </summary>
        /// <param name="sceneAssetName">场景资源名称。</param>
        /// <param name="duration">第一段（加载场景资源）已耗时。</param>
        /// <param name="userData">用户自定义数据。</param>
        public SceneLoadContext(string sceneAssetName, float duration, object userData)
        {
            m_SceneAssetName = sceneAssetName;
            m_Duration = duration;
            m_UserData = userData;
        }

        /// <summary>
        /// 获取场景资源名称。
        /// </summary>
        public string SceneAssetName
        {
            get
            {
                return m_SceneAssetName;
            }
        }

        /// <summary>
        /// 获取第一段（加载场景资源）已耗时。
        /// </summary>
        public float Duration
        {
            get
            {
                return m_Duration;
            }
        }

        /// <summary>
        /// 获取用户自定义数据。
        /// </summary>
        public object UserData
        {
            get
            {
                return m_UserData;
            }
        }
    }
}
