//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.Resource;
using GameFramework.Sound;
using Godot;
using System;
using System.Collections.Generic;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 声音组件。
    /// </summary>
    /// <remarks>
    /// 与上游 <c>UnityGameFramework.Runtime.SoundComponent</c> 的公开成员一一对应
    /// （<see cref="SoundGroupCount"/>、<see cref="PlaySound(string, string)"/> 的 12 个重载、
    /// <see cref="StopSound(int)"/>、<see cref="PauseSound(int)"/>、<see cref="ResumeSound(int)"/>、
    /// <see cref="StopAllLoadedSounds"/>、<see cref="AddSoundGroup(string, int)"/> 等），差异如下：
    /// <list type="bullet">
    /// <item>上游的 <c>Entity bindingEntity</c> 重载改为 <see cref="Node"/>：本适配层尚无 Entity 模块，
    /// 声音会跟随该节点的全局位置（见 <see cref="SoundAgentHelperBase.SetBindingNode"/>）；</item>
    /// <item>上游的 <c>AudioMixer</c> 概念换成 Godot 的**音频总线**：见每个声音组辅助器的
    /// <see cref="SoundGroupHelperBase.Bus"/> 与组件级的 <see cref="MasterBus"/>；</item>
    /// <item><see cref="Mute"/> / <see cref="Volume"/> 是 Godot 追加的“主总线总开关”
    /// （上游的静音/音量在 <c>ISoundGroup</c> 上，本移植仍然保留在那里）；</item>
    /// <item>上游会自己维护 <c>AudioListener</c> 并在场景切换后刷新；Godot 的监听器由
    /// <c>Camera3D</c>/<c>AudioListener3D</c> 提供，组件不再代管；</item>
    /// <item>事件沿用核心库的 <c>GameFramework.Sound.*EventArgs</c>（不重复定义），
    /// 参数对象由框架在事件回调返回后归还对象池，订阅者只能在回调内读取。</item>
    /// </list>
    /// <para>
    /// 初始化顺序（与上游 <c>Awake</c> + <c>Start</c> 的两段式对应）：
    /// <see cref="OnGameFrameworkComponentInit"/> 取模块并挂事件；
    /// <see cref="_Ready"/> 里再注入资源管理器、创建辅助器、建声音组（Godot 的 <c>_Ready</c> 是同步的，
    /// 所以顺序可控，不需要上游那种“靠 Start 错开”的写法）。
    /// </para>
    /// </remarks>
    public partial class SoundComponent : GameFrameworkComponent
    {
        private const int DefaultPriority = 0;

        private ISoundManager m_SoundManager = null;
        private SoundHelperBase m_SoundHelper = null;
        private Node m_InstanceRoot = null;
        private bool m_Mute = false;
        private float m_Volume = 1f;
        private Type m_SoundGroupHelperFallbackType = null;
        private Type m_SoundAgentHelperFallbackType = null;

        private readonly Dictionary<int, PlaySoundInfo> m_PlaySoundInfos = new Dictionary<int, PlaySoundInfo>();

        [ExportGroup("Events")]
        [Export]
        protected bool m_EnablePlaySoundUpdateEvent = false;

        [Export]
        protected bool m_EnablePlaySoundDependencyAssetEvent = false;

        [ExportGroup("Audio")]
        [Export]
        protected SoundSpatialMode m_SpatialMode = SoundSpatialMode.TwoD;

        [Export]
        protected string m_MasterBus = "Master";

        [ExportGroup("Helpers")]
        [Export]
        protected string m_SoundHelperTypeName = "GodotGameFramework.Runtime.DefaultSoundHelper";

        [Export]
        protected SoundHelperBase m_CustomSoundHelper = null;

        [Export]
        protected string m_SoundGroupHelperTypeName = "GodotGameFramework.Runtime.DefaultSoundGroupHelper";

        [Export]
        protected SoundGroupHelperBase m_CustomSoundGroupHelper = null;

        [Export]
        protected string m_SoundAgentHelperTypeName = "GodotGameFramework.Runtime.GodotSoundAgentHelper";

        [Export]
        protected SoundAgentHelperBase m_CustomSoundAgentHelper = null;

        [ExportGroup("Sound Groups")]
        [Export]
        protected Godot.Collections.Array<SoundGroupSetting> m_SoundGroups = new Godot.Collections.Array<SoundGroupSetting>();

        /// <summary>以强类型方式设置声音辅助器（必须在第一次 <c>_Ready</c> 之前调用）。</summary>
        public void SetSoundHelper<THelper>() where THelper : SoundHelperBase
        {
            m_SoundHelperTypeName = typeof(THelper).FullName;
        }

        /// <summary>
        /// 播放声音成功事件（Godot 惯用出口）。
        /// </summary>
        public event EventHandler<PlaySoundSuccessEventArgs> PlaySoundSuccess;

        /// <summary>
        /// 播放声音失败事件（Godot 惯用出口）。
        /// </summary>
        public event EventHandler<PlaySoundFailureEventArgs> PlaySoundFailure;

        /// <summary>
        /// 播放声音更新事件（Godot 惯用出口）。
        /// </summary>
        public event EventHandler<PlaySoundUpdateEventArgs> PlaySoundUpdate;

        /// <summary>
        /// 播放声音时加载依赖资源事件（Godot 惯用出口）。
        /// </summary>
        public event EventHandler<PlaySoundDependencyAssetEventArgs> PlaySoundDependencyAsset;

        /// <summary>
        /// 获取声音组数量。
        /// </summary>
        public int SoundGroupCount
        {            get
            {
                return m_SoundManager != null ? m_SoundManager.SoundGroupCount : 0;
            }
        }

        /// <summary>
        /// 获取当前使用的音频节点类型（Godot 追加，见 <see cref="SoundSpatialMode"/>）。
        /// </summary>
        /// <remarks>
        /// 运行期修改只影响**之后新建**的声音代理；已经存在的声音代理保持原来的节点类型。
        /// </remarks>
        public SoundSpatialMode SpatialMode
        {
            get
            {
                return m_SpatialMode;
            }
            set
            {
                m_SpatialMode = value;
            }
        }

        /// <summary>
        /// 获取或设置主音频总线名（Godot 追加，供 <see cref="Mute"/> / <see cref="Volume"/> 使用）。
        /// </summary>
        public string MasterBus
        {
            get
            {
                return m_MasterBus;
            }
            set
            {
                m_MasterBus = string.IsNullOrEmpty(value) ? SoundGroupHelperBase.DefaultBus : value;
                ApplyMasterBus();
            }
        }

        /// <summary>
        /// 获取或设置是否主静音（Godot 追加：直接静音 <see cref="MasterBus"/> 总线）。
        /// </summary>
        public bool Mute
        {
            get
            {
                return m_Mute;
            }
            set
            {
                m_Mute = value;
                ApplyMasterBus();
            }
        }

        /// <summary>
        /// 获取或设置主音量（Godot 追加：线性 0~1，直接写 <see cref="MasterBus"/> 总线音量）。
        /// </summary>
        public float Volume
        {
            get
            {
                return m_Volume;
            }
            set
            {
                m_Volume = Mathf.Clamp(value, 0f, 1f);
                ApplyMasterBus();
            }
        }

        /// <summary>
        /// 获取当前使用的声音辅助器。
        /// </summary>
        public SoundHelperBase SoundHelper
        {
            get
            {
                return m_SoundHelper;
            }
        }

        /// <summary>
        /// 声音模块的已知限制（与上游的差异，运行时可打印）。
        /// </summary>
        public static IReadOnlyList<string> Limitations
        {
            get
            {
                return SoundLimitations.GetAll();
            }
        }

        /// <summary>
        /// 游戏框架组件初始化（等价上游 <c>Awake()</c>）。
        /// </summary>
        protected override void OnGameFrameworkComponentInit()
        {
            m_SoundManager = GameFrameworkEntry.GetModule<ISoundManager>();
            if (m_SoundManager == null)
            {
                Log.Fatal("Sound manager is invalid.");
                return;
            }

            m_SoundManager.PlaySoundSuccess += OnPlaySoundSuccess;
            m_SoundManager.PlaySoundFailure += OnPlaySoundFailure;

            if (m_EnablePlaySoundUpdateEvent)
            {
                m_SoundManager.PlaySoundUpdate += OnPlaySoundUpdate;
            }

            if (m_EnablePlaySoundDependencyAssetEvent)
            {
                m_SoundManager.PlaySoundDependencyAsset += OnPlaySoundDependencyAsset;
            }
        }

        /// <inheritdoc/>
        public override void _Ready()
        {
            base._Ready();

            // 以下等价上游 Start()。
            if (m_SoundManager == null)
            {
                return;
            }

            IResourceManager resourceManager = GetResourceManager();
            if (resourceManager != null)
            {
                m_SoundManager.SetResourceManager(resourceManager);
            }
            else
            {
                Log.Error("Resource manager is invalid, sound can not be loaded from assets.");
            }

            m_SoundHelper = CreateHelper(m_SoundHelperTypeName, m_CustomSoundHelper, "Sound Helper", this, null);
            if (m_SoundHelper == null)
            {
                Log.Error("Can not create sound helper.");
                return;
            }

            m_SoundManager.SetSoundHelper(m_SoundHelper);

            m_InstanceRoot = new Node();
            m_InstanceRoot.Name = "Sound Instances";
            AddChild(m_InstanceRoot);

            foreach (SoundGroupSetting soundGroup in m_SoundGroups)
            {
                if (soundGroup == null)
                {
                    continue;
                }

                if (string.IsNullOrEmpty(soundGroup.Name))
                {
                    Log.Warning("Sound group name is invalid, skip it.");
                    continue;
                }

                if (!AddSoundGroup(soundGroup.Name, soundGroup.AvoidBeingReplacedBySamePriority,
                    soundGroup.Mute, soundGroup.Volume, soundGroup.AgentHelperCount))
                {
                    Log.Warning("Add sound group '{0}' failure.", soundGroup.Name);
                }
            }
        }

        /// <inheritdoc/>
        public override void _ExitTree()
        {
            if (m_SoundManager != null)
            {
                m_SoundManager.PlaySoundSuccess -= OnPlaySoundSuccess;
                m_SoundManager.PlaySoundFailure -= OnPlaySoundFailure;
                m_SoundManager.PlaySoundUpdate -= OnPlaySoundUpdate;
                m_SoundManager.PlaySoundDependencyAsset -= OnPlaySoundDependencyAsset;
            }

            ReleaseAllPlaySoundInfos();
            base._ExitTree();
        }

        /// <summary>
        /// 预加载声音资源（Godot 追加：按 <see cref="AudioStream"/> 类型向资源组件申请加载）。
        /// </summary>
        /// <param name="soundAssetName">声音资源名称。</param>
        /// <param name="loadAssetCallbacks">加载资源回调函数集。</param>
        /// <param name="priority">加载声音资源的优先级。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <remarks>
        /// 播放流程本身由核心库的 <c>SoundManager</c> 触发加载（同样走资源管理器），本方法只用于“提前预热/校验类型”。
        /// 注意资源模块按引用计数管理，预加载得到的资源如果不再使用，需要调用方自行 <c>UnloadAsset</c>。
        /// </remarks>
        public void LoadSoundAsset(string soundAssetName, LoadAssetCallbacks loadAssetCallbacks, int priority = DefaultPriority, object userData = null)
        {
            ResourceComponent resourceComponent = GameEntry.GetComponent<ResourceComponent>();
            if (resourceComponent == null)
            {
                Log.Error("Resource component is invalid, can not load sound asset '{0}'.", soundAssetName);
                return;
            }

            resourceComponent.LoadAsset(soundAssetName, typeof(AudioStream), priority, loadAssetCallbacks, userData);
        }

        /// <summary>
        /// 设置声音辅助器（Godot 追加的运行时入口）。
        /// </summary>
        /// <param name="soundHelper">声音辅助器；为空表示无效。</param>
        /// <remarks>等价上游改写 <c>SoundHelperTypeName</c>/<c>CustomSoundHelper</c> 字段，只对之后的操作生效。</remarks>
        public void SetSoundHelper(SoundHelperBase soundHelper)
        {
            if (soundHelper == null)
            {
                Log.Warning("Sound helper is invalid.");
                return;
            }

            m_CustomSoundHelper = soundHelper;
        }

        /// <summary>
        /// 设置声音组辅助器（Godot 追加的运行时入口）。
        /// </summary>
        /// <param name="soundGroupHelper">声音组辅助器；为空表示无效。</param>
        /// <remarks>之后新建的声音组会使用它（第一个组直接复用该实例，其余组按它的类型新建）。</remarks>
        public void SetSoundGroupHelper(SoundGroupHelperBase soundGroupHelper)
        {
            if (soundGroupHelper == null)
            {
                Log.Warning("Sound group helper is invalid.");
                return;
            }

            m_CustomSoundGroupHelper = soundGroupHelper;
        }

        /// <summary>
        /// 设置声音代理辅助器（Godot 追加的运行时入口）。
        /// </summary>
        /// <param name="soundAgentHelper">声音代理辅助器；为空表示无效。</param>
        /// <remarks>之后新建的声音代理会使用它（第一个代理直接复用该实例，其余代理按它的类型新建）。</remarks>
        public void SetSoundAgentHelper(SoundAgentHelperBase soundAgentHelper)
        {
            if (soundAgentHelper == null)
            {
                Log.Warning("Sound agent helper is invalid.");
                return;
            }

            m_CustomSoundAgentHelper = soundAgentHelper;
        }

        /// <summary>
        /// 是否存在指定声音组。
        /// </summary>
        /// <param name="soundGroupName">声音组名称。</param>
        /// <returns>指定声音组是否存在。</returns>
        public bool HasSoundGroup(string soundGroupName)
        {
            if (m_SoundManager == null)
            {
                Log.Error("Sound manager is invalid.");
                return false;
            }

            return m_SoundManager.HasSoundGroup(soundGroupName);
        }

        /// <summary>
        /// 获取指定声音组。
        /// </summary>
        /// <param name="soundGroupName">声音组名称。</param>
        /// <returns>要获取的声音组。</returns>
        public ISoundGroup GetSoundGroup(string soundGroupName)
        {
            if (m_SoundManager == null)
            {
                Log.Error("Sound manager is invalid.");
                return null;
            }

            return m_SoundManager.GetSoundGroup(soundGroupName);
        }

        /// <summary>
        /// 获取所有声音组。
        /// </summary>
        /// <returns>所有声音组。</returns>
        public ISoundGroup[] GetAllSoundGroups()
        {
            if (m_SoundManager == null)
            {
                Log.Error("Sound manager is invalid.");
                return new ISoundGroup[0];
            }

            return m_SoundManager.GetAllSoundGroups();
        }

        /// <summary>
        /// 获取所有声音组。
        /// </summary>
        /// <param name="results">所有声音组。</param>
        public void GetAllSoundGroups(List<ISoundGroup> results)
        {
            if (m_SoundManager == null)
            {
                Log.Error("Sound manager is invalid.");
                return;
            }

            m_SoundManager.GetAllSoundGroups(results);
        }

        /// <summary>
        /// 增加声音组。
        /// </summary>
        /// <param name="soundGroupName">声音组名称。</param>
        /// <param name="soundAgentHelperCount">声音代理辅助器数量。</param>
        /// <returns>是否增加声音组成功。</returns>
        public bool AddSoundGroup(string soundGroupName, int soundAgentHelperCount)
        {
            return AddSoundGroup(soundGroupName, false, false, 1f, soundAgentHelperCount);
        }

        /// <summary>
        /// 增加声音组。
        /// </summary>
        /// <param name="soundGroupName">声音组名称。</param>
        /// <param name="soundGroupAvoidBeingReplacedBySamePriority">声音组中的声音是否避免被同优先级声音替换。</param>
        /// <param name="soundGroupMute">声音组是否静音。</param>
        /// <param name="soundGroupVolume">声音组音量。</param>
        /// <param name="soundAgentHelperCount">声音代理辅助器数量。</param>
        /// <returns>是否增加声音组成功。</returns>
        public bool AddSoundGroup(string soundGroupName, bool soundGroupAvoidBeingReplacedBySamePriority, bool soundGroupMute, float soundGroupVolume, int soundAgentHelperCount)
        {
            if (m_SoundManager == null)
            {
                Log.Error("Sound manager is invalid.");
                return false;
            }

            if (m_InstanceRoot == null)
            {
                Log.Error("Sound instance root is invalid, maybe the component is not ready yet.");
                return false;
            }

            if (string.IsNullOrEmpty(soundGroupName))
            {
                Log.Warning("Sound group name is invalid.");
                return false;
            }

            if (m_SoundManager.HasSoundGroup(soundGroupName))
            {
                return false;
            }

            SoundGroupHelperBase soundGroupHelper = CreateHelper(m_SoundGroupHelperTypeName, m_CustomSoundGroupHelper,
                Utility.Text.Format("Sound Group - {0}", soundGroupName), m_InstanceRoot,
                m_CustomSoundGroupHelper != null ? m_CustomSoundGroupHelper.GetType() : m_SoundGroupHelperFallbackType);
            if (soundGroupHelper == null)
            {
                Log.Error("Can not create sound group helper.");
                return false;
            }

            // 同组的代理共用组辅助器的总线；自定义辅助器只复用一次，之后按类型新建。
            if (ReferenceEquals(soundGroupHelper, m_CustomSoundGroupHelper))
            {
                m_SoundGroupHelperFallbackType = soundGroupHelper.GetType();
                m_CustomSoundGroupHelper = null;
            }

            if (!m_SoundManager.AddSoundGroup(soundGroupName, soundGroupAvoidBeingReplacedBySamePriority, soundGroupMute, soundGroupVolume, soundGroupHelper))
            {
                return false;
            }

            for (int i = 0; i < soundAgentHelperCount; i++)
            {
                if (!AddSoundAgentHelper(soundGroupName, soundGroupHelper, i))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 获取所有正在加载声音的序列编号。
        /// </summary>
        /// <returns>所有正在加载声音的序列编号。</returns>
        public int[] GetAllLoadingSoundSerialIds()
        {
            if (m_SoundManager == null)
            {
                Log.Error("Sound manager is invalid.");
                return new int[0];
            }

            return m_SoundManager.GetAllLoadingSoundSerialIds();
        }

        /// <summary>
        /// 获取所有正在加载声音的序列编号。
        /// </summary>
        /// <param name="results">所有正在加载声音的序列编号。</param>
        public void GetAllLoadingSoundSerialIds(List<int> results)
        {
            if (m_SoundManager == null)
            {
                Log.Error("Sound manager is invalid.");
                return;
            }

            m_SoundManager.GetAllLoadingSoundSerialIds(results);
        }

        /// <summary>
        /// 是否正在加载声音。
        /// </summary>
        /// <param name="serialId">声音序列编号。</param>
        /// <returns>是否正在加载声音。</returns>
        public bool IsLoadingSound(int serialId)
        {
            if (m_SoundManager == null)
            {
                Log.Error("Sound manager is invalid.");
                return false;
            }

            return m_SoundManager.IsLoadingSound(serialId);
        }

        /// <summary>
        /// 播放声音。
        /// </summary>
        /// <param name="soundAssetName">声音资源名称。</param>
        /// <param name="soundGroupName">声音组名称。</param>
        /// <returns>声音的序列编号。</returns>
        public int PlaySound(string soundAssetName, string soundGroupName)
        {
            return PlaySound(soundAssetName, soundGroupName, DefaultPriority, null, null, null);
        }

        /// <summary>
        /// 播放声音。
        /// </summary>
        /// <param name="soundAssetName">声音资源名称。</param>
        /// <param name="soundGroupName">声音组名称。</param>
        /// <param name="priority">加载声音资源的优先级。</param>
        /// <returns>声音的序列编号。</returns>
        public int PlaySound(string soundAssetName, string soundGroupName, int priority)
        {
            return PlaySound(soundAssetName, soundGroupName, priority, null, null, null);
        }

        /// <summary>
        /// 播放声音。
        /// </summary>
        /// <param name="soundAssetName">声音资源名称。</param>
        /// <param name="soundGroupName">声音组名称。</param>
        /// <param name="playSoundParams">播放声音参数。</param>
        /// <returns>声音的序列编号。</returns>
        public int PlaySound(string soundAssetName, string soundGroupName, PlaySoundParams playSoundParams)
        {
            return PlaySound(soundAssetName, soundGroupName, DefaultPriority, playSoundParams, null, null);
        }

        /// <summary>
        /// 播放声音。
        /// </summary>
        /// <param name="soundAssetName">声音资源名称。</param>
        /// <param name="soundGroupName">声音组名称。</param>
        /// <param name="bindingNode">声音绑定的节点（等价上游 <c>bindingEntity</c>）。</param>
        /// <returns>声音的序列编号。</returns>
        public int PlaySound(string soundAssetName, string soundGroupName, Node bindingNode)
        {
            return PlaySound(soundAssetName, soundGroupName, DefaultPriority, null, bindingNode, null);
        }

        /// <summary>
        /// 播放声音。
        /// </summary>
        /// <param name="soundAssetName">声音资源名称。</param>
        /// <param name="soundGroupName">声音组名称。</param>
        /// <param name="worldPosition">声音所在的世界坐标。</param>
        /// <returns>声音的序列编号。</returns>
        public int PlaySound(string soundAssetName, string soundGroupName, Vector3 worldPosition)
        {
            return PlaySound(soundAssetName, soundGroupName, DefaultPriority, null, worldPosition, null);
        }

        /// <summary>
        /// 播放声音。
        /// </summary>
        /// <param name="soundAssetName">声音资源名称。</param>
        /// <param name="soundGroupName">声音组名称。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>声音的序列编号。</returns>
        public int PlaySound(string soundAssetName, string soundGroupName, object userData)
        {
            return PlaySound(soundAssetName, soundGroupName, DefaultPriority, null, null, userData);
        }

        /// <summary>
        /// 播放声音。
        /// </summary>
        /// <param name="soundAssetName">声音资源名称。</param>
        /// <param name="soundGroupName">声音组名称。</param>
        /// <param name="priority">加载声音资源的优先级。</param>
        /// <param name="playSoundParams">播放声音参数。</param>
        /// <returns>声音的序列编号。</returns>
        public int PlaySound(string soundAssetName, string soundGroupName, int priority, PlaySoundParams playSoundParams)
        {
            return PlaySound(soundAssetName, soundGroupName, priority, playSoundParams, null, null);
        }

        /// <summary>
        /// 播放声音。
        /// </summary>
        /// <param name="soundAssetName">声音资源名称。</param>
        /// <param name="soundGroupName">声音组名称。</param>
        /// <param name="priority">加载声音资源的优先级。</param>
        /// <param name="playSoundParams">播放声音参数。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>声音的序列编号。</returns>
        public int PlaySound(string soundAssetName, string soundGroupName, int priority, PlaySoundParams playSoundParams, object userData)
        {
            return PlaySound(soundAssetName, soundGroupName, priority, playSoundParams, null, userData);
        }

        /// <summary>
        /// 播放声音。
        /// </summary>
        /// <param name="soundAssetName">声音资源名称。</param>
        /// <param name="soundGroupName">声音组名称。</param>
        /// <param name="priority">加载声音资源的优先级。</param>
        /// <param name="playSoundParams">播放声音参数。</param>
        /// <param name="bindingNode">声音绑定的节点（等价上游 <c>bindingEntity</c>）。</param>
        /// <returns>声音的序列编号。</returns>
        public int PlaySound(string soundAssetName, string soundGroupName, int priority, PlaySoundParams playSoundParams, Node bindingNode)
        {
            return PlaySound(soundAssetName, soundGroupName, priority, playSoundParams, bindingNode, null);
        }

        /// <summary>
        /// 播放声音。
        /// </summary>
        /// <param name="soundAssetName">声音资源名称。</param>
        /// <param name="soundGroupName">声音组名称。</param>
        /// <param name="priority">加载声音资源的优先级。</param>
        /// <param name="playSoundParams">播放声音参数。</param>
        /// <param name="bindingNode">声音绑定的节点（等价上游 <c>bindingEntity</c>）。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>声音的序列编号。</returns>
        public int PlaySound(string soundAssetName, string soundGroupName, int priority, PlaySoundParams playSoundParams, Node bindingNode, object userData)
        {
            return InternalPlaySound(soundAssetName, soundGroupName, priority, playSoundParams, bindingNode, Vector3.Zero, userData);
        }

        /// <summary>
        /// 播放声音。
        /// </summary>
        /// <param name="soundAssetName">声音资源名称。</param>
        /// <param name="soundGroupName">声音组名称。</param>
        /// <param name="priority">加载声音资源的优先级。</param>
        /// <param name="playSoundParams">播放声音参数。</param>
        /// <param name="worldPosition">声音所在的世界坐标。</param>
        /// <returns>声音的序列编号。</returns>
        public int PlaySound(string soundAssetName, string soundGroupName, int priority, PlaySoundParams playSoundParams, Vector3 worldPosition)
        {
            return PlaySound(soundAssetName, soundGroupName, priority, playSoundParams, worldPosition, null);
        }

        /// <summary>
        /// 播放声音。
        /// </summary>
        /// <param name="soundAssetName">声音资源名称。</param>
        /// <param name="soundGroupName">声音组名称。</param>
        /// <param name="priority">加载声音资源的优先级。</param>
        /// <param name="playSoundParams">播放声音参数。</param>
        /// <param name="worldPosition">声音所在的世界坐标。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>声音的序列编号。</returns>
        public int PlaySound(string soundAssetName, string soundGroupName, int priority, PlaySoundParams playSoundParams, Vector3 worldPosition, object userData)
        {
            return InternalPlaySound(soundAssetName, soundGroupName, priority, playSoundParams, null, worldPosition, userData);
        }

        /// <summary>
        /// 停止播放声音。
        /// </summary>
        /// <param name="serialId">要停止播放声音的序列编号。</param>
        /// <returns>是否停止播放声音成功。</returns>
        public bool StopSound(int serialId)
        {
            return StopSound(serialId, 0f);
        }

        /// <summary>
        /// 停止播放声音。
        /// </summary>
        /// <param name="serialId">要停止播放声音的序列编号。</param>
        /// <param name="fadeOutSeconds">声音淡出时间，以秒为单位。</param>
        /// <returns>是否停止播放声音成功。</returns>
        public bool StopSound(int serialId, float fadeOutSeconds)
        {
            if (m_SoundManager == null)
            {
                Log.Error("Sound manager is invalid.");
                return false;
            }

            // 还在加载中的声音被停止后，框架不会再回调成功/失败事件，这里顺手回收绑定信息。
            if (m_SoundManager.IsLoadingSound(serialId))
            {
                ReleasePlaySoundInfo(serialId);
            }

            return m_SoundManager.StopSound(serialId, fadeOutSeconds);
        }

        /// <summary>
        /// 停止所有已加载的声音。
        /// </summary>
        public void StopAllLoadedSounds()
        {
            StopAllLoadedSounds(0f);
        }

        /// <summary>
        /// 停止所有已加载的声音。
        /// </summary>
        /// <param name="fadeOutSeconds">声音淡出时间，以秒为单位。</param>
        public void StopAllLoadedSounds(float fadeOutSeconds)
        {
            if (m_SoundManager == null)
            {
                Log.Error("Sound manager is invalid.");
                return;
            }

            m_SoundManager.StopAllLoadedSounds(fadeOutSeconds);
        }

        /// <summary>
        /// 停止所有正在加载的声音。
        /// </summary>
        public void StopAllLoadingSounds()
        {
            if (m_SoundManager == null)
            {
                Log.Error("Sound manager is invalid.");
                return;
            }

            m_SoundManager.StopAllLoadingSounds();
            ReleaseAllPlaySoundInfos();
        }

        /// <summary>
        /// 暂停播放声音。
        /// </summary>
        /// <param name="serialId">要暂停播放声音的序列编号。</param>
        public void PauseSound(int serialId)
        {
            PauseSound(serialId, 0f);
        }

        /// <summary>
        /// 暂停播放声音。
        /// </summary>
        /// <param name="serialId">要暂停播放声音的序列编号。</param>
        /// <param name="fadeOutSeconds">声音淡出时间，以秒为单位。</param>
        public void PauseSound(int serialId, float fadeOutSeconds)
        {
            if (m_SoundManager == null)
            {
                Log.Error("Sound manager is invalid.");
                return;
            }

            m_SoundManager.PauseSound(serialId, fadeOutSeconds);
        }

        /// <summary>
        /// 恢复播放声音。
        /// </summary>
        /// <param name="serialId">要恢复播放声音的序列编号。</param>
        public void ResumeSound(int serialId)
        {
            ResumeSound(serialId, 0f);
        }

        /// <summary>
        /// 恢复播放声音。
        /// </summary>
        /// <param name="serialId">要恢复播放声音的序列编号。</param>
        /// <param name="fadeInSeconds">声音淡入时间，以秒为单位。</param>
        public void ResumeSound(int serialId, float fadeInSeconds)
        {
            if (m_SoundManager == null)
            {
                Log.Error("Sound manager is invalid.");
                return;
            }

            m_SoundManager.ResumeSound(serialId, fadeInSeconds);
        }

        /// <summary>
        /// 增加声音代理辅助器。
        /// </summary>
        /// <param name="soundGroupName">声音组名称。</param>
        /// <param name="soundGroupHelper">声音组辅助器。</param>
        /// <param name="index">声音代理辅助器索引。</param>
        /// <returns>是否增加声音代理辅助器成功。</returns>
        private bool AddSoundAgentHelper(string soundGroupName, SoundGroupHelperBase soundGroupHelper, int index)
        {
            SoundAgentHelperBase soundAgentHelper = null;
            if (index == 0 && m_CustomSoundAgentHelper != null)
            {
                soundAgentHelper = m_CustomSoundAgentHelper;
            }

            if (soundAgentHelper == null)
            {
                Type fallbackType = m_CustomSoundAgentHelper != null ? m_CustomSoundAgentHelper.GetType() : m_SoundAgentHelperFallbackType;
                Type helperType = ResolveHelperType(m_SoundAgentHelperTypeName, fallbackType);
                if (helperType == null)
                {
                    Log.Error("Can not find sound agent helper type '{0}'.", m_SoundAgentHelperTypeName);
                    return false;
                }

                soundAgentHelper = Activator.CreateInstance(helperType) as SoundAgentHelperBase;
                if (soundAgentHelper == null)
                {
                    Log.Error("Can not create sound agent helper instance '{0}'.", helperType.FullName);
                    return false;
                }

                m_SoundAgentHelperFallbackType = helperType;
            }

            soundAgentHelper.Name = Utility.Text.Format("Sound Agent Helper - {0} - {1}", soundGroupName, index);

            // 在挂进场景树之前定好节点类型与总线，避免 _Ready 里先建错播放节点再重建。
            soundAgentHelper.SpatialMode = m_SpatialMode;
            soundAgentHelper.Bus = soundGroupHelper.Bus;

            if (soundAgentHelper.GetParent() == null)
            {
                soundGroupHelper.AddChild(soundAgentHelper);
            }
            else
            {
                Log.Warning("Sound agent helper '{0}' is already in the scene tree, it will not be moved.", soundAgentHelper.Name);
            }

            if (index == 0 && ReferenceEquals(soundAgentHelper, m_CustomSoundAgentHelper))
            {
                m_CustomSoundAgentHelper = null;
            }

            m_SoundManager.AddSoundAgentHelper(soundGroupName, soundAgentHelper);
            return true;
        }

        private int InternalPlaySound(string soundAssetName, string soundGroupName, int priority, PlaySoundParams playSoundParams, Node bindingNode, Vector3 worldPosition, object userData)
        {
            if (m_SoundManager == null)
            {
                Log.Error("Sound manager is invalid.");
                return 0;
            }

            if (bindingNode != null && !GodotObject.IsInstanceValid(bindingNode))
            {
                Log.Warning("Binding node of sound '{0}' is invalid, it will be treated as world position.", soundAssetName);
                bindingNode = null;
            }

            PlaySoundInfo playSoundInfo = PlaySoundInfo.Create(soundAssetName, soundGroupName, playSoundParams, bindingNode, worldPosition, userData);
            int serialId = m_SoundManager.PlaySound(soundAssetName, soundGroupName, priority, playSoundParams, userData);
            playSoundInfo.SetSerialId(serialId);

            if (m_SoundManager.IsLoadingSound(serialId))
            {
                // 资源还在加载：等成功回调回来时再决定把代理摆到哪里。
                m_PlaySoundInfos[serialId] = playSoundInfo;
            }
            else
            {
                // 已经同步成功或失败（例如声音组不存在、或资源命中缓存），绑定信息不再需要。
                ReferencePool.Release(playSoundInfo);
            }

            return serialId;
        }

        private void ReleasePlaySoundInfo(int serialId)
        {
            PlaySoundInfo playSoundInfo = null;
            if (m_PlaySoundInfos.TryGetValue(serialId, out playSoundInfo))
            {
                m_PlaySoundInfos.Remove(serialId);
                ReferencePool.Release(playSoundInfo);
            }
        }

        private void ReleaseAllPlaySoundInfos()
        {
            foreach (KeyValuePair<int, PlaySoundInfo> playSoundInfo in m_PlaySoundInfos)
            {
                ReferencePool.Release(playSoundInfo.Value);
            }

            m_PlaySoundInfos.Clear();
        }

        private void ApplyMasterBus()
        {
            int busIndex = AudioServer.GetBusIndex(string.IsNullOrEmpty(m_MasterBus) ? SoundGroupHelperBase.DefaultBus : m_MasterBus);
            if (busIndex < 0)
            {
                Log.Warning("Audio bus '{0}' is not exist, master mute/volume will not work.", m_MasterBus);
                return;
            }

            AudioServer.SetBusMute(busIndex, m_Mute);
            AudioServer.SetBusVolumeDb(busIndex, m_Volume <= 0f ? -80f : Mathf.LinearToDb(m_Volume));
        }

        private IResourceManager GetResourceManager()
        {
            // 本移植的资源管理器实例挂在 ResourceComponent 上（GodotResourceManager 直接实现 IResourceManager，
            // 并不注册进 GameFrameworkEntry），所以优先从组件取；取不到再退回上游写法。
            ResourceComponent resourceComponent = GameEntry.GetComponent<ResourceComponent>();
            if (resourceComponent != null && resourceComponent.ResourceManager != null)
            {
                return resourceComponent.ResourceManager;
            }

            IResourceManager resourceManager = GameFrameworkEntry.GetModule<IResourceManager>();
            if (resourceManager != null)
            {
                Log.Warning("Resource component is not found, fallback to core resource manager, sound assets may not be loadable.");
            }

            return resourceManager;
        }

        private Type ResolveHelperType(string helperTypeName, Type fallbackType)
        {
            if (!string.IsNullOrEmpty(helperTypeName))
            {
                Type helperType = Utility.Assembly.GetType(helperTypeName);
                if (helperType != null)
                {
                    return helperType;
                }

                Log.Warning("Can not find helper type '{0}', fallback to '{1}'.", helperTypeName, fallbackType != null ? fallbackType.FullName : "null");
            }

            return fallbackType;
        }

        private T CreateHelper<T>(string helperTypeName, T customHelper, string helperName, Node parent, Type fallbackType) where T : Node
        {
            T helper = customHelper;
            if (helper == null)
            {
                Type helperType = ResolveHelperType(helperTypeName, fallbackType);
                if (helperType == null)
                {
                    Log.Error("Can not find helper type '{0}'.", helperTypeName);
                    return null;
                }

                helper = Activator.CreateInstance(helperType) as T;
                if (helper == null)
                {
                    Log.Error("Can not create helper instance '{0}'.", helperType.FullName);
                    return null;
                }
            }

            helper.Name = helperName;
            if (helper.GetParent() == null)
            {
                if (parent == null)
                {
                    Log.Error("Parent of helper '{0}' is invalid.", helperName);
                    return null;
                }

                parent.AddChild(helper);
            }

            return helper;
        }

        private void OnPlaySoundSuccess(object sender, PlaySoundSuccessEventArgs e)
        {
            PlaySoundInfo playSoundInfo = null;
            if (m_PlaySoundInfos.TryGetValue(e.SerialId, out playSoundInfo))
            {
                m_PlaySoundInfos.Remove(e.SerialId);

                SoundAgentHelperBase soundAgentHelper = e.SoundAgent != null ? e.SoundAgent.Helper as SoundAgentHelperBase : null;
                if (soundAgentHelper != null)
                {
                    if (playSoundInfo.BindingNode != null && GodotObject.IsInstanceValid(playSoundInfo.BindingNode))
                    {
                        soundAgentHelper.SetBindingNode(playSoundInfo.BindingNode);
                    }
                    else
                    {
                        soundAgentHelper.SetWorldPosition(playSoundInfo.WorldPosition);
                    }
                }
                else
                {
                    Log.Warning("Sound agent helper of sound '{0}' is invalid, can not set its position.", e.SoundAssetName);
                }

                ReferencePool.Release(playSoundInfo);
            }

            PlaySoundSuccess?.Invoke(this, e);
        }

        private void OnPlaySoundFailure(object sender, PlaySoundFailureEventArgs e)
        {
            ReleasePlaySoundInfo(e.SerialId);

            string logMessage = Utility.Text.Format("Play sound failure, asset name '{0}', sound group name '{1}', error code '{2}', error message '{3}'.",
                e.SoundAssetName, e.SoundGroupName, e.ErrorCode, e.ErrorMessage);
            if (e.ErrorCode == PlaySoundErrorCode.IgnoredDueToLowPriority)
            {
                Log.Info(logMessage);
            }
            else
            {
                Log.Warning(logMessage);
            }

            PlaySoundFailure?.Invoke(this, e);
        }

        private void OnPlaySoundUpdate(object sender, PlaySoundUpdateEventArgs e)
        {
            PlaySoundUpdate?.Invoke(this, e);
        }

        private void OnPlaySoundDependencyAsset(object sender, PlaySoundDependencyAssetEventArgs e)
        {
            PlaySoundDependencyAsset?.Invoke(this, e);
        }
    }
}
