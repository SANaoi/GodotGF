//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.Sound;
using Godot;
using System;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// Godot 声音代理辅助器。
    /// </summary>
    /// <remarks>
    /// 等价上游 <c>UnityGameFramework.Runtime.DefaultSoundAgentHelper</c>，一个实例对应一个播放节点：
    /// <list type="bullet">
    /// <item><see cref="SoundSpatialMode.TwoD"/> → <c>AudioStreamPlayer2D</c>；</item>
    /// <item><see cref="SoundSpatialMode.ThreeD"/> → <c>AudioStreamPlayer3D</c>；</item>
    /// <item><see cref="SoundSpatialMode.NonPositional"/> → <c>AudioStreamPlayer</c>。</item>
    /// </list>
    /// 与上游的实现差异（都是 Godot 的引擎差异，不是能力缺失）：
    /// <list type="bullet">
    /// <item>播放结束用 <c>Finished</c> 信号（C# 事件 <c>player.Finished += ...</c>）判定，
    /// 不需要上游那种“每帧比较 <c>isPlaying</c>”的轮询；</item>
    /// <item>淡入淡出改为 <see cref="_Process"/> 里的线性音量插值（上游用协程），
    /// 淡入淡出只影响“临时音量倍数”，不会改写 <see cref="Volume"/> 的语义值；</item>
    /// <item>静音没有独立属性，用 <c>VolumeDb = -80</c> 实现；</item>
    /// <item><see cref="Priority"/>/<see cref="PanStereo"/> 在 Godot 里没有对应属性，
    /// 只保存数值供框架的“优先级替换”逻辑使用（见类注释末尾的已知限制）。</item>
    /// </list>
    /// <para>
    /// 已知限制：
    /// <list type="bullet">
    /// <item><c>PanStereo</c> 无法作用于单个播放节点（Godot 的声像由位置/总线决定），仅保存；</item>
    /// <item><c>DopplerLevel</c> 只能映射成“开/关”（<c>DopplerTracking</c>），没有等级量；</item>
    /// <item><c>Loop</c> 依赖音频资源自身的循环标记（<c>AudioStreamWav.LoopMode</c>、
    /// <c>AudioStreamOggVorbis.Loop</c>、<c>AudioStreamMP3.Loop</c>），因此会**改写共享资源**；
    /// 若多个代理对同一资源要求不同的循环设置，请为它们准备不同的资源副本。
    /// 没有循环标记的流类型退化为“每次 <c>Finished</c> 重新播放”。</item>
    /// </list>
    /// </para>
    /// </remarks>
    public partial class GodotSoundAgentHelper : SoundAgentHelperBase
    {
        private const float MinVolumeDb = -80f;
        private const float MinLinearVolume = 0.0001f;
        private const float DefaultMaxDistance = 100f;
        private const float DefaultDopplerLevel = 1f;

        /// <summary>
        /// 淡入淡出阶段。
        /// </summary>
        private enum FadeKind
        {
            /// <summary>没有进行中的淡入淡出。</summary>
            None = 0,

            /// <summary>淡入到目标音量。</summary>
            FadeIn = 1,

            /// <summary>淡出到静音，结束后停止播放。</summary>
            FadeOutToStop = 2,

            /// <summary>淡出到静音，结束后暂停播放。</summary>
            FadeOutToPause = 3,
        }

        private Node m_Player = null;
        private AudioStream m_Stream = null;
        private Node m_BindingNode = null;
        private SoundSpatialMode m_SpatialMode = SoundSpatialMode.TwoD;
        private string m_Bus = SoundGroupHelperBase.DefaultBus;
        private bool m_Mute = false;
        private bool m_Loop = false;
        private int m_Priority = 0;
        private float m_Volume = 1f;
        private float m_Pitch = 1f;
        private float m_PanStereo = 0f;
        private float m_SpatialBlend = 0f;
        private float m_MaxDistance = DefaultMaxDistance;
        private float m_DopplerLevel = DefaultDopplerLevel;
        private float m_FadeScale = 1f;
        private FadeKind m_FadeKind = FadeKind.None;
        private float m_FadeFrom = 1f;
        private float m_FadeTo = 1f;
        private float m_FadeDuration = 0f;
        private float m_FadeElapsed = 0f;
        private EventHandler<ResetSoundAgentEventArgs> m_ResetSoundAgentEventHandler = null;

        /// <summary>
        /// 获取当前是否正在播放（暂停中的播放视为“未在播放”，与 Unity 的 <c>AudioSource.isPlaying</c> 一致）。
        /// </summary>
        public override bool IsPlaying
        {
            get
            {
                if (m_Player is AudioStreamPlayer3D player3D)
                {
                    return player3D.Playing && !player3D.StreamPaused;
                }

                if (m_Player is AudioStreamPlayer2D player2D)
                {
                    return player2D.Playing && !player2D.StreamPaused;
                }

                if (m_Player is AudioStreamPlayer player)
                {
                    return player.Playing && !player.StreamPaused;
                }

                return false;
            }
        }

        /// <summary>
        /// 获取声音长度（秒）。
        /// </summary>
        public override float Length
        {
            get
            {
                return m_Stream != null ? (float)m_Stream.GetLength() : 0f;
            }
        }

        /// <summary>
        /// 获取或设置播放位置（秒）。
        /// </summary>
        public override float Time
        {
            get
            {
                if (m_Player is AudioStreamPlayer3D player3D)
                {
                    return (float)player3D.GetPlaybackPosition();
                }

                if (m_Player is AudioStreamPlayer2D player2D)
                {
                    return (float)player2D.GetPlaybackPosition();
                }

                if (m_Player is AudioStreamPlayer player)
                {
                    return (float)player.GetPlaybackPosition();
                }

                return 0f;
            }
            set
            {
                if (m_Player is AudioStreamPlayer3D player3D)
                {
                    player3D.Seek(value);
                }
                else if (m_Player is AudioStreamPlayer2D player2D)
                {
                    player2D.Seek(value);
                }
                else if (m_Player is AudioStreamPlayer player)
                {
                    player.Seek(value);
                }
            }
        }

        /// <summary>
        /// 获取或设置是否静音。
        /// </summary>
        public override bool Mute
        {
            get
            {
                return m_Mute;
            }
            set
            {
                if (m_Mute == value)
                {
                    return;
                }

                m_Mute = value;
                ApplyVolume();
            }
        }

        /// <summary>
        /// 获取或设置是否循环播放。
        /// </summary>
        public override bool Loop
        {
            get
            {
                return m_Loop;
            }
            set
            {
                if (m_Loop == value)
                {
                    return;
                }

                m_Loop = value;
                ApplyLoop();
            }
        }

        /// <summary>
        /// 获取或设置声音优先级。
        /// </summary>
        public override int Priority
        {
            get
            {
                return m_Priority;
            }
            set
            {
                m_Priority = value;
            }
        }

        /// <summary>
        /// 获取或设置音量大小（线性，0~1）。
        /// </summary>
        public override float Volume
        {
            get
            {
                return m_Volume;
            }
            set
            {
                m_Volume = Mathf.Clamp(value, 0f, 1f);
                ApplyVolume();
            }
        }

        /// <summary>
        /// 获取或设置声音音调。
        /// </summary>
        public override float Pitch
        {
            get
            {
                return m_Pitch;
            }
            set
            {
                m_Pitch = value;
                ApplyPitch();
            }
        }

        /// <summary>
        /// 获取或设置声音立体声声相（Godot 无对应属性，仅保存）。
        /// </summary>
        public override float PanStereo
        {
            get
            {
                return m_PanStereo;
            }
            set
            {
                m_PanStereo = Mathf.Clamp(value, -1f, 1f);
            }
        }

        /// <summary>
        /// 获取或设置声音空间混合量（0 = 2D，1 = 3D）。
        /// </summary>
        /// <remarks>
        /// 只有在 <see cref="SpatialMode"/> 为 <see cref="SoundSpatialMode.Auto"/> 时才会影响节点类型；
        /// 其它模式下仅保存数值，因为 Godot 的 2D/3D 播放节点是不同类型、运行期不能互相转换。
        /// </remarks>
        public override float SpatialBlend
        {
            get
            {
                return m_SpatialBlend;
            }
            set
            {
                m_SpatialBlend = Mathf.Clamp(value, 0f, 1f);
                ApplySpatial();
            }
        }

        /// <summary>
        /// 获取或设置声音最大距离（只在 3D 模式下生效）。
        /// </summary>
        public override float MaxDistance
        {
            get
            {
                return m_MaxDistance;
            }
            set
            {
                m_MaxDistance = value;
                ApplySpatial();
            }
        }

        /// <summary>
        /// 获取或设置声音多普勒等级（0 表示关闭，其余按“开启”处理）。
        /// </summary>
        public override float DopplerLevel
        {
            get
            {
                return m_DopplerLevel;
            }
            set
            {
                m_DopplerLevel = value;
                ApplySpatial();
            }
        }

        /// <summary>
        /// 获取或设置使用的 Godot 音频节点类型。
        /// </summary>
        /// <remarks>
        /// 赋值会切换到对应的播放节点；切换时保留音频流与各项音量/音调设置，但不保留播放进度。
        /// </remarks>
        public override SoundSpatialMode SpatialMode
        {
            get
            {
                return m_SpatialMode;
            }
            set
            {
                if (m_SpatialMode == value)
                {
                    return;
                }

                m_SpatialMode = value;
                EnsurePlayer();
            }
        }

        /// <summary>
        /// 获取或设置所在的音频总线名。
        /// </summary>
        public override string Bus
        {
            get
            {
                return m_Bus;
            }
            set
            {
                m_Bus = string.IsNullOrEmpty(value) ? SoundGroupHelperBase.DefaultBus : value;
                ApplyBus();
            }
        }

        /// <summary>
        /// 重置声音代理事件。
        /// </summary>
        public override event EventHandler<ResetSoundAgentEventArgs> ResetSoundAgent
        {
            add
            {
                m_ResetSoundAgentEventHandler += value;
            }
            remove
            {
                m_ResetSoundAgentEventHandler -= value;
            }
        }

        /// <inheritdoc/>
        public override void _Ready()
        {
            base._Ready();
            EnsurePlayer();
        }

        /// <inheritdoc/>
        public override void _Process(double delta)
        {
            if (m_FadeKind != FadeKind.None)
            {
                StepFade((float)delta);
            }

            if (m_BindingNode != null)
            {
                SyncBindingPosition();
            }
        }

        /// <summary>
        /// 播放声音。
        /// </summary>
        /// <param name="fadeInSeconds">声音淡入时间，以秒为单位。</param>
        public override void Play(float fadeInSeconds)
        {
            if (m_Stream == null)
            {
                Log.Warning("Sound agent helper '{0}' can not play because sound asset is invalid.", Name);
                return;
            }

            EnsurePlayer();
            m_FadeKind = FadeKind.None;
            m_FadeScale = fadeInSeconds > 0f ? 0f : 1f;
            ApplyVolume();

            if (m_Player is AudioStreamPlayer3D player3D)
            {
                player3D.Play(0f);
            }
            else if (m_Player is AudioStreamPlayer2D player2D)
            {
                player2D.Play(0f);
            }
            else if (m_Player is AudioStreamPlayer player)
            {
                player.Play(0f);
            }
            else
            {
                Log.Error("Sound agent helper '{0}' has no audio player node.", Name);
                return;
            }

            if (fadeInSeconds > 0f)
            {
                StartFade(FadeKind.FadeIn, 1f, fadeInSeconds);
            }
        }

        /// <summary>
        /// 停止播放声音。
        /// </summary>
        /// <param name="fadeOutSeconds">声音淡出时间，以秒为单位。</param>
        public override void Stop(float fadeOutSeconds)
        {
            if (fadeOutSeconds > 0f && IsPlaying)
            {
                StartFade(FadeKind.FadeOutToStop, 0f, fadeOutSeconds);
                return;
            }

            StopNow();
        }

        /// <summary>
        /// 暂停播放声音。
        /// </summary>
        /// <param name="fadeOutSeconds">声音淡出时间，以秒为单位。</param>
        public override void Pause(float fadeOutSeconds)
        {
            if (fadeOutSeconds > 0f && IsPlaying)
            {
                StartFade(FadeKind.FadeOutToPause, 0f, fadeOutSeconds);
                return;
            }

            PauseNow();
        }

        /// <summary>
        /// 恢复播放声音。
        /// </summary>
        /// <param name="fadeInSeconds">声音淡入时间，以秒为单位。</param>
        public override void Resume(float fadeInSeconds)
        {
            m_FadeKind = FadeKind.None;
            if (m_Player is AudioStreamPlayer3D player3D)
            {
                player3D.StreamPaused = false;
            }
            else if (m_Player is AudioStreamPlayer2D player2D)
            {
                player2D.StreamPaused = false;
            }
            else if (m_Player is AudioStreamPlayer player)
            {
                player.StreamPaused = false;
            }

            if (fadeInSeconds > 0f)
            {
                m_FadeScale = 0f;
                ApplyVolume();
                StartFade(FadeKind.FadeIn, 1f, fadeInSeconds);
                return;
            }

            m_FadeScale = 1f;
            ApplyVolume();
        }

        /// <summary>
        /// 重置声音代理辅助器。
        /// </summary>
        public override void Reset()
        {
            m_FadeKind = FadeKind.None;
            m_FadeScale = 1f;
            m_BindingNode = null;

            // 先停止并解绑音频流，再去释放资源：资源归还给资源模块后可能被卸载。
            StopNow();
            m_Stream = null;
            ApplyStream();

            m_Mute = false;
            m_Loop = false;
            m_Priority = 0;
            m_Volume = 1f;
            m_Pitch = 1f;
            m_PanStereo = 0f;
            m_SpatialBlend = 0f;
            m_MaxDistance = DefaultMaxDistance;
            m_DopplerLevel = DefaultDopplerLevel;

            ApplyVolume();
            ApplyPitch();
            ApplyLoop();
            ApplySpatial();
            ResetPosition();
        }

        /// <summary>
        /// 设置声音资源。
        /// </summary>
        /// <param name="soundAsset">声音资源。</param>
        /// <returns>是否设置声音资源成功。</returns>
        public override bool SetSoundAsset(object soundAsset)
        {
            if (!(soundAsset is AudioStream audioStream))
            {
                Log.Warning("Sound agent helper '{0}' requires an AudioStream asset, but got '{1}'.",
                    Name, soundAsset == null ? "null" : soundAsset.GetType().Name);
                return false;
            }

            Reset();
            m_Stream = audioStream;
            EnsurePlayer();
            ApplyStream();
            ApplyLoop();
            return true;
        }

        /// <summary>
        /// 设置声音绑定的节点。
        /// </summary>
        /// <param name="bindingNode">声音绑定的节点；为空表示解绑并重置代理。</param>
        public override void SetBindingNode(Node bindingNode)
        {
            m_BindingNode = bindingNode;
            if (m_BindingNode == null || !GodotObject.IsInstanceValid(m_BindingNode))
            {
                m_BindingNode = null;
                FireResetSoundAgent();
                return;
            }

            SyncBindingPosition();
        }

        /// <summary>
        /// 设置声音所在的世界坐标。
        /// </summary>
        /// <param name="worldPosition">声音所在的世界坐标。</param>
        public override void SetWorldPosition(Vector3 worldPosition)
        {
            m_BindingNode = null;
            ApplyWorldPosition(worldPosition);
        }

        private void OnPlayerFinished()
        {
            if (m_Loop)
            {
                // 流本身不支持循环标记时的兜底：播完立刻重播。
                Play(0f);
                return;
            }

            // 播放自然结束：通知框架重置代理（框架会顺带释放音频资源）。
            FireResetSoundAgent();
        }

        private void StartFade(FadeKind fadeKind, float targetScale, float duration)
        {
            m_FadeKind = fadeKind;
            m_FadeFrom = m_FadeScale;
            m_FadeTo = Mathf.Clamp(targetScale, 0f, 1f);
            m_FadeDuration = duration;
            m_FadeElapsed = 0f;

            if (duration <= 0f)
            {
                CompleteFade();
            }
        }

        private void StepFade(float delta)
        {
            m_FadeElapsed += delta;
            if (m_FadeDuration <= 0f || m_FadeElapsed >= m_FadeDuration)
            {
                m_FadeScale = m_FadeTo;
                ApplyVolume();
                CompleteFade();
                return;
            }

            m_FadeScale = Mathf.Lerp(m_FadeFrom, m_FadeTo, m_FadeElapsed / m_FadeDuration);
            ApplyVolume();
        }

        private void CompleteFade()
        {
            FadeKind fadeKind = m_FadeKind;
            m_FadeKind = FadeKind.None;
            switch (fadeKind)
            {
                case FadeKind.FadeIn:
                    m_FadeScale = 1f;
                    ApplyVolume();
                    break;

                case FadeKind.FadeOutToStop:
                    StopNow();
                    break;

                case FadeKind.FadeOutToPause:
                    PauseNow();
                    break;
            }
        }

        private void StopNow()
        {
            m_FadeKind = FadeKind.None;
            m_FadeScale = 1f;
            if (m_Player is AudioStreamPlayer3D player3D)
            {
                player3D.Stop();
            }
            else if (m_Player is AudioStreamPlayer2D player2D)
            {
                player2D.Stop();
            }
            else if (m_Player is AudioStreamPlayer player)
            {
                player.Stop();
            }

            ApplyVolume();
        }

        private void PauseNow()
        {
            m_FadeKind = FadeKind.None;
            if (m_Player is AudioStreamPlayer3D player3D)
            {
                player3D.StreamPaused = true;
            }
            else if (m_Player is AudioStreamPlayer2D player2D)
            {
                player2D.StreamPaused = true;
            }
            else if (m_Player is AudioStreamPlayer player)
            {
                player.StreamPaused = true;
            }
        }

        private void FireResetSoundAgent()
        {
            m_BindingNode = null;
            if (m_ResetSoundAgentEventHandler == null)
            {
                return;
            }

            ResetSoundAgentEventArgs resetSoundAgentEventArgs = ResetSoundAgentEventArgs.Create();
            m_ResetSoundAgentEventHandler(this, resetSoundAgentEventArgs);
            ReferencePool.Release(resetSoundAgentEventArgs);
        }

        private void SyncBindingPosition()
        {
            Node bindingNode = m_BindingNode;
            if (bindingNode == null)
            {
                return;
            }

            if (!GodotObject.IsInstanceValid(bindingNode) || !bindingNode.IsInsideTree())
            {
                // 等价上游“绑定实体的逻辑不可用”：解绑并重置代理。
                m_BindingNode = null;
                FireResetSoundAgent();
                return;
            }

            if (bindingNode is Node3D node3D)
            {
                ApplyWorldPosition(node3D.GlobalPosition);
                return;
            }

            if (bindingNode is Node2D node2D)
            {
                ApplyWorldPosition(new Vector3(node2D.GlobalPosition.X, node2D.GlobalPosition.Y, 0f));
                return;
            }

            // 绑定节点既不是 Node2D 也不是 Node3D（例如纯 Node）：没有坐标可跟随，解绑并提示一次。
            m_BindingNode = null;
            Log.Warning("Sound agent helper '{0}' can not follow binding node '{1}' because it has no 2D/3D position.",
                Name, bindingNode.Name);
        }

        private void ApplyWorldPosition(Vector3 worldPosition)
        {
            if (m_Player is AudioStreamPlayer3D player3D)
            {
                player3D.GlobalPosition = worldPosition;
                return;
            }

            if (m_Player is AudioStreamPlayer2D player2D)
            {
                player2D.GlobalPosition = new Vector2(worldPosition.X, worldPosition.Y);
            }

            // 非定位节点（AudioStreamPlayer）没有位置，忽略即可。
        }

        private void ResetPosition()
        {
            ApplyWorldPosition(Vector3.Zero);
        }

        private void EnsurePlayer()
        {
            SoundSpatialMode desiredMode = GetEffectiveSpatialMode();
            if (m_Player != null && GodotObject.IsInstanceValid(m_Player) && GetPlayerMode(m_Player) == desiredMode)
            {
                return;
            }

            if (IsPlaying)
            {
                Log.Info("Sound agent helper '{0}' switches audio player to '{1}', current playing will be stopped.", Name, desiredMode);
            }

            DestroyPlayer();

            switch (desiredMode)
            {
                case SoundSpatialMode.ThreeD:
                {
                    AudioStreamPlayer3D player3D = new AudioStreamPlayer3D();
                    player3D.Name = "Audio Stream Player 3D";
                    player3D.Autoplay = false;
                    player3D.Finished += OnPlayerFinished;
                    m_Player = player3D;
                    break;
                }

                case SoundSpatialMode.NonPositional:
                {
                    AudioStreamPlayer player = new AudioStreamPlayer();
                    player.Name = "Audio Stream Player";
                    player.Autoplay = false;
                    player.Finished += OnPlayerFinished;
                    m_Player = player;
                    break;
                }

                default:
                {
                    AudioStreamPlayer2D player2D = new AudioStreamPlayer2D();
                    player2D.Name = "Audio Stream Player 2D";
                    player2D.Autoplay = false;
                    player2D.Finished += OnPlayerFinished;
                    m_Player = player2D;
                    break;
                }
            }

            AddChild(m_Player);

            ApplyStream();
            ApplyBus();
            ApplyVolume();
            ApplyPitch();
            ApplySpatial();
        }

        private void DestroyPlayer()
        {
            if (m_Player == null)
            {
                return;
            }

            if (GodotObject.IsInstanceValid(m_Player))
            {
                if (m_Player is AudioStreamPlayer3D player3D)
                {
                    player3D.Finished -= OnPlayerFinished;
                }
                else if (m_Player is AudioStreamPlayer2D player2D)
                {
                    player2D.Finished -= OnPlayerFinished;
                }
                else if (m_Player is AudioStreamPlayer player)
                {
                    player.Finished -= OnPlayerFinished;
                }

                Node parent = m_Player.GetParent();
                if (parent != null)
                {
                    parent.RemoveChild(m_Player);
                }

                m_Player.QueueFree();
            }

            m_Player = null;
        }

        private SoundSpatialMode GetEffectiveSpatialMode()
        {
            if (m_SpatialMode != SoundSpatialMode.Auto)
            {
                return m_SpatialMode;
            }

            return m_SpatialBlend > 0.5f ? SoundSpatialMode.ThreeD : SoundSpatialMode.TwoD;
        }

        private static SoundSpatialMode GetPlayerMode(Node player)
        {
            if (player is AudioStreamPlayer3D)
            {
                return SoundSpatialMode.ThreeD;
            }

            if (player is AudioStreamPlayer2D)
            {
                return SoundSpatialMode.TwoD;
            }

            return SoundSpatialMode.NonPositional;
        }

        private void ApplyStream()
        {
            if (m_Player is AudioStreamPlayer3D player3D)
            {
                player3D.Stream = m_Stream;
            }
            else if (m_Player is AudioStreamPlayer2D player2D)
            {
                player2D.Stream = m_Stream;
            }
            else if (m_Player is AudioStreamPlayer player)
            {
                player.Stream = m_Stream;
            }
        }

        private void ApplyBus()
        {
            StringName bus = string.IsNullOrEmpty(m_Bus) ? SoundGroupHelperBase.DefaultBus : m_Bus;
            if (m_Player is AudioStreamPlayer3D player3D)
            {
                player3D.Bus = bus;
            }
            else if (m_Player is AudioStreamPlayer2D player2D)
            {
                player2D.Bus = bus;
            }
            else if (m_Player is AudioStreamPlayer player)
            {
                player.Bus = bus;
            }
        }

        private void ApplyVolume()
        {
            float linearVolume = m_Mute ? 0f : Mathf.Clamp(m_Volume * m_FadeScale, 0f, 1f);
            float volumeDb = linearVolume <= MinLinearVolume ? MinVolumeDb : Mathf.LinearToDb(linearVolume);
            if (m_Player is AudioStreamPlayer3D player3D)
            {
                player3D.VolumeDb = volumeDb;
            }
            else if (m_Player is AudioStreamPlayer2D player2D)
            {
                player2D.VolumeDb = volumeDb;
            }
            else if (m_Player is AudioStreamPlayer player)
            {
                player.VolumeDb = volumeDb;
            }
        }

        private void ApplyPitch()
        {
            if (m_Player is AudioStreamPlayer3D player3D)
            {
                player3D.PitchScale = m_Pitch;
            }
            else if (m_Player is AudioStreamPlayer2D player2D)
            {
                player2D.PitchScale = m_Pitch;
            }
            else if (m_Player is AudioStreamPlayer player)
            {
                player.PitchScale = m_Pitch;
            }
        }

        private void ApplyLoop()
        {
            if (m_Stream == null)
            {
                return;
            }

            // Godot 的循环标记在音频资源上，没有播放节点级别的开关。
            if (m_Stream is AudioStreamWav audioStreamWav)
            {
                audioStreamWav.LoopMode = m_Loop ? AudioStreamWav.LoopModeEnum.Forward : AudioStreamWav.LoopModeEnum.Disabled;
            }
            else if (m_Stream is AudioStreamOggVorbis audioStreamOggVorbis)
            {
                audioStreamOggVorbis.Loop = m_Loop;
            }
            else if (m_Stream is AudioStreamMP3 audioStreamMp3)
            {
                audioStreamMp3.Loop = m_Loop;
            }
        }

        private void ApplySpatial()
        {
            if (m_Player is AudioStreamPlayer3D player3D)
            {
                player3D.MaxDistance = m_MaxDistance;
                player3D.DopplerTracking = m_DopplerLevel > 0f
                    ? AudioStreamPlayer3D.DopplerTrackingEnum.IdleStep
                    : AudioStreamPlayer3D.DopplerTrackingEnum.Disabled;
                return;
            }

            if (m_Player is AudioStreamPlayer2D player2D)
            {
                // 上游 2D 音源不随距离衰减；Godot 的 2D 节点默认按距离衰减，故把指数设成 0。
                player2D.Attenuation = m_SpatialBlend > 0.5f ? 1f : 0f;
            }
        }
    }
}
