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
    /// Web 请求失败事件。
    /// </summary>
    /// <remarks>
    /// 字段与上游 <c>UnityGameFramework.Runtime.WebRequestFailureEventArgs</c> 一致；
    /// <see cref="UserData"/> 已从 <see cref="WebRequestInfo"/> 包装中还原。
    /// </remarks>
    public sealed partial class WebRequestFailureEventArgs : GameEventArgs
    {
        /// <summary>
        /// Web 请求失败事件编号。
        /// </summary>
        public static readonly int EventId = typeof(WebRequestFailureEventArgs).GetHashCode();

        /// <summary>
        /// 初始化 Web 请求失败事件的新实例。
        /// </summary>
        public WebRequestFailureEventArgs()
        {
            SerialId = 0;
            WebRequestUri = null;
            ErrorMessage = null;
            UserData = null;
        }

        /// <summary>
        /// 获取 Web 请求失败事件编号。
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
        /// 获取错误信息。
        /// </summary>
        public string ErrorMessage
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
        /// 创建 Web 请求失败事件。
        /// </summary>
        /// <param name="e">核心库的 Web 请求失败事件。</param>
        /// <returns>创建的 Web 请求失败事件。</returns>
        public static WebRequestFailureEventArgs Create(GameFramework.WebRequest.WebRequestFailureEventArgs e)
        {
            WebRequestFailureEventArgs webRequestFailureEventArgs = ReferencePool.Acquire<WebRequestFailureEventArgs>();
            webRequestFailureEventArgs.SerialId = e.SerialId;
            webRequestFailureEventArgs.WebRequestUri = e.WebRequestUri;
            webRequestFailureEventArgs.ErrorMessage = e.ErrorMessage;
            webRequestFailureEventArgs.UserData = WebRequestStartEventArgs.GetUserData(e.UserData);

            // 与上游一致：失败事件是这条请求的终点，在这里释放内部包装，交还引用池。
            WebRequestInfo webRequestInfo = e.UserData as WebRequestInfo;
            if (webRequestInfo != null)
            {
                ReferencePool.Release(webRequestInfo);
            }

            return webRequestFailureEventArgs;
        }

        /// <summary>
        /// 清理 Web 请求失败事件。
        /// </summary>
        public override void Clear()
        {
            SerialId = 0;
            WebRequestUri = null;
            ErrorMessage = null;
            UserData = null;
        }
    }
}
