//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using System;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 显示实体信息（内部传参对象）。
    /// </summary>
    /// <remarks>
    /// 对应上游 <c>UnityGameFramework.Runtime.ShowEntityInfo</c>。
    /// 核心库的 <c>EntityManager</c> 会把调用方传入的 <c>userData</c> 原样带到
    /// <see cref="IEntity.OnInit"/>、<see cref="IEntity.OnShow"/> 里，适配层用它携带
    /// 「实体逻辑类型 + 用户自定义数据」这两件事。
    /// 注意它是 <see cref="IReference"/>，由引用池管理，因此不要长期持有。
    /// </remarks>
    internal sealed class ShowEntityInfo : IReference
    {
        private Type m_EntityLogicType;
        private object m_UserData;

        /// <summary>
        /// 初始化显示实体信息的新实例。
        /// </summary>
        public ShowEntityInfo()
        {
            m_EntityLogicType = null;
            m_UserData = null;
        }

        /// <summary>
        /// 获取实体逻辑类型。
        /// </summary>
        public Type EntityLogicType
        {
            get
            {
                return m_EntityLogicType;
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
        /// 创建显示实体信息。
        /// </summary>
        /// <param name="entityLogicType">实体逻辑类型。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>创建的显示实体信息。</returns>
        public static ShowEntityInfo Create(Type entityLogicType, object userData)
        {
            ShowEntityInfo showEntityInfo = ReferencePool.Acquire<ShowEntityInfo>();
            showEntityInfo.m_EntityLogicType = entityLogicType;
            showEntityInfo.m_UserData = userData;
            return showEntityInfo;
        }

        /// <summary>
        /// 清理显示实体信息。
        /// </summary>
        public void Clear()
        {
            m_EntityLogicType = null;
            m_UserData = null;
        }
    }
}
