//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.Event;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// Web 请求开始事件。
    /// </summary>
    /// <remarks>
    /// 字段与上游 <c>UnityGameFramework.Runtime.WebRequestStartEventArgs</c> 一致；
    /// 与核心库 <c>GameFramework.WebRequest.WebRequestStartEventArgs</c> 的区别是
    /// <see cref="UserData"/> 已经从内部的 <see cref="WebRequestInfo"/> 包装中还原。
    /// </remarks>
    public sealed partial class WebRequestStartEventArgs : GameEventArgs
    {
        /// <summary>
        /// Web 请求开始事件编号。
        /// </summary>
        public static readonly int EventId = typeof(WebRequestStartEventArgs).GetHashCode();

        /// <summary>
        /// 初始化 Web 请求开始事件的新实例。
        /// </summary>
        public WebRequestStartEventArgs()
        {
            SerialId = 0;
            WebRequestUri = null;
            UserData = null;
        }

        /// <summary>
        /// 获取 Web 请求开始事件编号。
        /// </summary>
        public override int Id
        {
            get
            {
                return EventId;
            }
        }

        /// <summary>
        /// 获取 Web 请求任务的序列编号。
        /// </summary>
        public int SerialId
        {
            get;
            private set;
        }

        /// <summary>
        /// 获取 Web 请求地址。
        /// </summary>
        public string WebRequestUri
        {
            get;
            private set;
        }

        /// <summary>
        /// 获取用户自定义数据。
        /// </summary>
        public object UserData
        {
            get;
            private set;
        }

        /// <summary>
        /// 创建 Web 请求开始事件。
        /// </summary>
        /// <param name="e">核心库的 Web 请求开始事件。</param>
        /// <returns>创建的 Web 请求开始事件。</returns>
        public static WebRequestStartEventArgs Create(GameFramework.WebRequest.WebRequestStartEventArgs e)
        {
            WebRequestStartEventArgs webRequestStartEventArgs = ReferencePool.Acquire<WebRequestStartEventArgs>();
            webRequestStartEventArgs.SerialId = e.SerialId;
            webRequestStartEventArgs.WebRequestUri = e.WebRequestUri;
            webRequestStartEventArgs.UserData = GetUserData(e.UserData);
            return webRequestStartEventArgs;
        }

        /// <summary>
        /// 清理 Web 请求开始事件。
        /// </summary>
        public override void Clear()
        {
            SerialId = 0;
            WebRequestUri = null;
            UserData = null;
        }

        internal static object GetUserData(object userData)
        {
            WebRequestInfo webRequestInfo = userData as WebRequestInfo;
            return webRequestInfo != null ? webRequestInfo.UserData : userData;
        }
    }
}
