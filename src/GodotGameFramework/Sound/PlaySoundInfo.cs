//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.Sound;
using Godot;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 播放声音信息。
    /// </summary>
    /// <remarks>
    /// 上游同名类只有“绑定实体 / 世界坐标 / 用户数据”三项，作为
    /// <see cref="SoundComponent.PlaySound(string, string, int, PlaySoundParams, Node)"/> 的
    /// <c>userData</c> 传给声音管理器，等播放成功事件回来时再决定把声音代理摆到哪里。
    /// <para>
    /// 本移植额外带上 <see cref="SerialId"/>、<see cref="SoundAssetName"/>、<see cref="SoundGroupName"/>、
    /// <see cref="PlaySoundParams"/> 四个**只读记录字段**，方便在回调里打日志与断点定位；
    /// 它们不参与播放逻辑。注意 <see cref="PlaySoundParams"/> 是核心库从对象池借出的实例，
    /// 播放流程结束会被归还（字段被清零），因此不要在回调之外读取。
    /// </para>
    /// </remarks>
    internal sealed class PlaySoundInfo : IReference
    {
        private int m_SerialId;
        private string m_SoundAssetName;
        private string m_SoundGroupName;
        private PlaySoundParams m_PlaySoundParams;
        private Node m_BindingNode;
        private Vector3 m_WorldPosition;
        private object m_UserData;

        /// <summary>
        /// 初始化播放声音信息的新实例。
        /// </summary>
        public PlaySoundInfo()
        {
            Clear();
        }

        /// <summary>
        /// 获取声音的序列编号（在播放成功/失败回调中回填）。
        /// </summary>
        public int SerialId
        {
            get
            {
                return m_SerialId;
            }
        }

        /// <summary>
        /// 获取声音资源名称。
        /// </summary>
        public string SoundAssetName
        {
            get
            {
                return m_SoundAssetName;
            }
        }

        /// <summary>
        /// 获取声音组名称。
        /// </summary>
        public string SoundGroupName
        {
            get
            {
                return m_SoundGroupName;
            }
        }

        /// <summary>
        /// 获取播放声音参数（仅供日志与调试读取）。
        /// </summary>
        public PlaySoundParams PlaySoundParams
        {
            get
            {
                return m_PlaySoundParams;
            }
        }

        /// <summary>
        /// 获取声音绑定的节点（等价上游 <c>BindingEntity</c>）。
        /// </summary>
        public Node BindingNode
        {
            get
            {
                return m_BindingNode;
            }
        }

        /// <summary>
        /// 获取声音所在的世界坐标。
        /// </summary>
        public Vector3 WorldPosition
        {
            get
            {
                return m_WorldPosition;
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

        /// <summary>
        /// 创建播放声音信息。
        /// </summary>
        /// <param name="soundAssetName">声音资源名称。</param>
        /// <param name="soundGroupName">声音组名称。</param>
        /// <param name="playSoundParams">播放声音参数。</param>
        /// <param name="bindingNode">声音绑定的节点。</param>
        /// <param name="worldPosition">声音所在的世界坐标。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>创建的播放声音信息。</returns>
        public static PlaySoundInfo Create(string soundAssetName, string soundGroupName, PlaySoundParams playSoundParams, Node bindingNode, Vector3 worldPosition, object userData)
        {
            PlaySoundInfo playSoundInfo = ReferencePool.Acquire<PlaySoundInfo>();
            playSoundInfo.m_SerialId = 0;
            playSoundInfo.m_SoundAssetName = soundAssetName;
            playSoundInfo.m_SoundGroupName = soundGroupName;
            playSoundInfo.m_PlaySoundParams = playSoundParams;
            playSoundInfo.m_BindingNode = bindingNode;
            playSoundInfo.m_WorldPosition = worldPosition;
            playSoundInfo.m_UserData = userData;
            return playSoundInfo;
        }

        /// <summary>
        /// 回填声音的序列编号。
        /// </summary>
        /// <param name="serialId">声音的序列编号。</param>
        public void SetSerialId(int serialId)
        {
            m_SerialId = serialId;
        }

        /// <summary>
        /// 清理播放声音信息。
        /// </summary>
        public void Clear()
        {
            m_SerialId = 0;
            m_SoundAssetName = null;
            m_SoundGroupName = null;
            m_PlaySoundParams = null;
            m_BindingNode = null;
            m_WorldPosition = Vector3.Zero;
            m_UserData = null;
        }
    }
}
