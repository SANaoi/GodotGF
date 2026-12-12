//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using System.Collections.Generic;
using GameFramework;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// Web 请求附加信息（请求方法、请求头、表单、字节体、用户自定义数据）。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 对应上游 <c>UnityGameFramework.Runtime.WWWFormInfo</c>。上游用它是为了让
    /// “用户自定义数据”与“WWWForm”一起穿过核心库的 <c>userData</c> 通道，到达代理辅助器。
    /// Godot 版没有 <c>WWWForm</c>，改用本类承载 GET/POST 方法、请求头、表单字段与字节体。
    /// </para>
    /// <para>
    /// 核心库对 <c>userData</c> 只做透传，因此 <see cref="WebRequestComponent"/> 在
    /// 发起请求时把用户数据包装进本类，成功后的事件里再由组件还原出真正的用户数据。
    /// 自定义代理辅助器可以直接读取本类；若拿到的是别的类型，应当按“用户数据”处理。
    /// </para>
    /// </remarks>
    public sealed partial class WebRequestInfo : IReference
    {
        /// <summary>
        /// 初始化 Web 请求附加信息的新实例。
        /// </summary>
        public WebRequestInfo()
        {
            Method = null;
            ContentType = null;
            Headers = null;
            FormFields = null;
            PostBytes = null;
            UserData = null;
        }

        /// <summary>
        /// 获取 HTTP 请求方法（"GET"/"POST" 等）；为 <c>null</c> 时由代理辅助器按有无请求体推断。
        /// </summary>
        public string Method
        {
            get;
            private set;
        }

        /// <summary>
        /// 获取请求体的 Content-Type；为 <c>null</c> 时使用代理辅助器的默认值。
        /// </summary>
        public string ContentType
        {
            get;
            private set;
        }

        /// <summary>
        /// 获取请求头集合（可为 <c>null</c>）。
        /// </summary>
        public Dictionary<string, string> Headers
        {
            get;
            private set;
        }

        /// <summary>
        /// 获取表单字段集合（可为 <c>null</c>）；非空时以 <c>application/x-www-form-urlencoded</c> 提交。
        /// </summary>
        public Dictionary<string, string> FormFields
        {
            get;
            private set;
        }

        /// <summary>
        /// 获取原始请求体（可为 <c>null</c>）。
        /// </summary>
        public byte[] PostBytes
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
        /// 创建 Web 请求附加信息。
        /// </summary>
        /// <param name="method">HTTP 请求方法（可为 <c>null</c>）。</param>
        /// <param name="headers">请求头集合（可为 <c>null</c>）。</param>
        /// <param name="formFields">表单字段集合（可为 <c>null</c>）。</param>
        /// <param name="postBytes">原始请求体（可为 <c>null</c>）。</param>
        /// <param name="contentType">请求体 Content-Type（可为 <c>null</c>）。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>创建的 Web 请求附加信息。</returns>
        public static WebRequestInfo Create(string method, Dictionary<string, string> headers, Dictionary<string, string> formFields, byte[] postBytes, string contentType, object userData)
        {
            WebRequestInfo webRequestInfo = ReferencePool.Acquire<WebRequestInfo>();
            webRequestInfo.Method = method;
            webRequestInfo.Headers = headers;
            webRequestInfo.FormFields = formFields;
            webRequestInfo.PostBytes = postBytes;
            webRequestInfo.ContentType = contentType;
            webRequestInfo.UserData = userData;
            return webRequestInfo;
        }

        /// <summary>
        /// 清理 Web 请求附加信息。
        /// </summary>
        public void Clear()
        {
            Method = null;
            ContentType = null;
            Headers = null;
            FormFields = null;
            PostBytes = null;
            UserData = null;
        }
    }
}
