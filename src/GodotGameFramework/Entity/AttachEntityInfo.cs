//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using Godot;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 附加实体信息（内部传参对象）。
    /// </summary>
    /// <remarks>
    /// 对应上游 <c>UnityGameFramework.Runtime.AttachEntityInfo</c>，唯一差异是
    /// 「挂点」从 Unity 的 <c>Transform</c> 换成 Godot 的 <see cref="Node"/>：
    /// <list type="bullet">
    /// <item>上游 <c>transform.Find(path)</c> → 本移植 <see cref="Node.GetNodeOrNull{T}(NodePath)"/>；</item>
    /// <item>上游 <c>transform.SetParent(...)</c> → 本移植 <see cref="Node.Reparent"/>。</item>
    /// </list>
    /// 挂点可以是父实体实例里的任意节点（例如手部骨骼、枪口挂点），
    /// 也可以就是父实体的实例根节点（此时等价上游直接挂在父实体上）。
    /// </remarks>
    internal sealed class AttachEntityInfo : IReference
    {
        private Node m_ParentNode;
        private object m_UserData;

        /// <summary>
        /// 初始化附加实体信息的新实例。
        /// </summary>
        public AttachEntityInfo()
        {
            m_ParentNode = null;
            m_UserData = null;
        }

        /// <summary>
        /// 获取挂点节点（被附加父实体中的节点）。
        /// </summary>
        public Node ParentNode
        {
            get
            {
                return m_ParentNode;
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
        /// 创建附加实体信息。
        /// </summary>
        /// <param name="parentNode">挂点节点。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>创建的附加实体信息。</returns>
        public static AttachEntityInfo Create(Node parentNode, object userData)
        {
            AttachEntityInfo attachEntityInfo = ReferencePool.Acquire<AttachEntityInfo>();
            attachEntityInfo.m_ParentNode = parentNode;
            attachEntityInfo.m_UserData = userData;
            return attachEntityInfo;
        }

        /// <summary>
        /// 清理附加实体信息。
        /// </summary>
        public void Clear()
        {
            m_ParentNode = null;
            m_UserData = null;
        }
    }
}
