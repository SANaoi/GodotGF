//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework.Sound;
using Godot;
using System;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 声音代理辅助器基类。
    /// </summary>
    /// <remarks>
    /// 一个声音代理辅助器 = 一个（可复用的）播放节点。上游是“MonoBehaviour + AudioSource”，
    /// 本移植把播放节点下沉到具体实现里（见 <see cref="GodotSoundAgentHelper"/>），
    /// 因此基类只保留与引擎无关的接线口。与上游相比有三处差异：
    /// <list type="bullet">
    /// <item><see cref="SpatialMode"/> / <see cref="Bus"/>：Godot 的音频节点分 2D/3D/非定位三种，
    /// 且混音走音频总线，这两项要在创建时就定下来；</item>
    /// <item><see cref="SetBindingNode"/>：上游绑定的是 <c>Entity</c>，本适配层尚无 Entity 模块，
    /// 改为直接绑定任意 <see cref="Node"/>（跟随其全局位置）；</item>
    /// <item><see cref="SetWorldPosition"/> 保持同名同语义（世界坐标；2D 模式取 XY 分量）。</item>
    /// </list>
    /// </remarks>
    public abstract partial class SoundAgentHelperBase : Node, ISoundAgentHelper
    {
        /// <summary>
        /// 获取当前是否正在播放。
        /// </summary>
        public abstract bool IsPlaying
        {
            get;
        }

        /// <summary>
        /// 获取声音长度（秒）。
        /// </summary>
        public abstract float Length
        {
            get;
        }

        /// <summary>
        /// 获取或设置播放位置（秒）。
        /// </summary>
        public abstract float Time
        {
            get;
            set;
        }

        /// <summary>
        /// 获取或设置是否静音。
        /// </summary>
        public abstract bool Mute
        {
            get;
            set;
        }

        /// <summary>
        /// 获取或设置是否循环播放。
        /// </summary>
        public abstract bool Loop
        {
            get;
            set;
        }

        /// <summary>
        /// 获取或设置声音优先级。
        /// </summary>
        public abstract int Priority
        {
            get;
            set;
        }

        /// <summary>
        /// 获取或设置音量大小（线性，0~1）。
        /// </summary>
        public abstract float Volume
        {
            get;
            set;
        }

        /// <summary>
        /// 获取或设置声音音调。
        /// </summary>
        public abstract float Pitch
        {
            get;
            set;
        }

        /// <summary>
        /// 获取或设置声音立体声声相。
        /// </summary>
        public abstract float PanStereo
        {
            get;
            set;
        }

        /// <summary>
        /// 获取或设置声音空间混合量（0 = 2D，1 = 3D）。
        /// </summary>
        public abstract float SpatialBlend
        {
            get;
            set;
        }

        /// <summary>
        /// 获取或设置声音最大距离。
        /// </summary>
        public abstract float MaxDistance
        {
            get;
            set;
        }

        /// <summary>
        /// 获取或设置声音多普勒等级。
        /// </summary>
        public abstract float DopplerLevel
        {
            get;
            set;
        }

        /// <summary>
        /// 获取或设置使用的 Godot 音频节点类型（Godot 追加）。
        /// </summary>
        public abstract SoundSpatialMode SpatialMode
        {
            get;
            set;
        }

        /// <summary>
        /// 获取或设置所在的音频总线名（Godot 追加，等价上游 <c>AudioMixerGroup</c>）。
        /// </summary>
        public abstract string Bus
        {
            get;
            set;
        }

        /// <summary>
        /// 重置声音代理事件。
        /// </summary>
        public abstract event EventHandler<ResetSoundAgentEventArgs> ResetSoundAgent;

        /// <summary>
        /// 播放声音。
        /// </summary>
        /// <param name="fadeInSeconds">声音淡入时间，以秒为单位。</param>
        public abstract void Play(float fadeInSeconds);

        /// <summary>
        /// 停止播放声音。
        /// </summary>
        /// <param name="fadeOutSeconds">声音淡出时间，以秒为单位。</param>
        public abstract void Stop(float fadeOutSeconds);

        /// <summary>
        /// 暂停播放声音。
        /// </summary>
        /// <param name="fadeOutSeconds">声音淡出时间，以秒为单位。</param>
        public abstract void Pause(float fadeOutSeconds);

        /// <summary>
        /// 恢复播放声音。
        /// </summary>
        /// <param name="fadeInSeconds">声音淡入时间，以秒为单位。</param>
        public abstract void Resume(float fadeInSeconds);

        /// <summary>
        /// 重置声音代理辅助器。
        /// </summary>
        public abstract void Reset();

        /// <summary>
        /// 设置声音资源。
        /// </summary>
        /// <param name="soundAsset">声音资源。</param>
        /// <returns>是否设置声音资源成功。</returns>
        public abstract bool SetSoundAsset(object soundAsset);

        /// <summary>
        /// 设置声音绑定的节点（等价上游 <c>SetBindingEntity</c>，Godot 追加）。
        /// </summary>
        /// <param name="bindingNode">声音绑定的节点；为空表示解绑。</param>
        public abstract void SetBindingNode(Node bindingNode);

        /// <summary>
        /// 设置声音所在的世界坐标。
        /// </summary>
        /// <param name="worldPosition">声音所在的世界坐标。</param>
        public abstract void SetWorldPosition(Vector3 worldPosition);
    }
}
