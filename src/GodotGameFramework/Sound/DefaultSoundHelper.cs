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
    /// 默认声音辅助器。
    /// </summary>
    /// <remarks>
    /// 与上游 <c>UnityGameFramework.Runtime.DefaultSoundHelper</c> 等价：把声音资源的释放转交给资源组件。
    /// <para>
    /// 上游在 <c>Start()</c> 里缓存 <c>ResourceComponent</c>；Godot 的组件注册顺序由场景树决定
    /// （<c>_Ready</c> 是子节点先、父节点后），因此这里改成**首次使用时惰性解析**，
    /// 避免“声音组件比资源组件先就绪”时拿到 null。
    /// </para>
    /// </remarks>
    public partial class DefaultSoundHelper : SoundHelperBase
    {
        private ResourceComponent m_ResourceComponent = null;

        /// <summary>
        /// 释放声音资源。
        /// </summary>
        /// <param name="soundAsset">要释放的声音资源。</param>
        public override void ReleaseSoundAsset(object soundAsset)
        {
            if (soundAsset == null)
            {
                return;
            }

            if (soundAsset is GodotObject godotObject && !GodotObject.IsInstanceValid(godotObject))
            {
                // 资源已经被引擎释放（例如场景切换时 Resource 被回收），无需再还引用计数。
                Log.Warning("Sound asset has been freed by Godot, ignore releasing it.");
                return;
            }

            ResourceComponent resourceComponent = GetResourceComponent();
            if (resourceComponent == null)
            {
                Log.Error("Can not release sound asset '{0}' because resource component is invalid.", soundAsset.GetType().Name);
                return;
            }

            resourceComponent.UnloadAsset(soundAsset);
        }

        private ResourceComponent GetResourceComponent()
        {
            if (m_ResourceComponent == null)
            {
                m_ResourceComponent = GameEntry.GetComponent<ResourceComponent>();
            }

            return m_ResourceComponent;
        }
    }
}
