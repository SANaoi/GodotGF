//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using System;
using System.Collections.Generic;
using GameFramework;
using GameFramework.WebRequest;
using Godot;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// Web 请求组件。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 公开成员与上游 <c>UnityGameFramework.Runtime.WebRequestComponent</c> 对齐，
    /// 差异只有三处（均为引擎侧不得不改的部分）：
    /// </para>
    /// <list type="number">
    /// <item>上游的 <c>WWWForm</c> 重载改成 <c>System.Collections.Generic.Dictionary&lt;string, string&gt;</c> 表单重载
    /// （Godot 没有 <c>WWWForm</c>）；</item>
    /// <item>上游通过 <c>EventComponent.Fire</c> 抛事件，本移植改为组件上的 C# 事件
    /// （<see cref="WebRequestStart"/> / <see cref="WebRequestSuccess"/> / <see cref="WebRequestFailure"/>）；</item>
    /// <item>额外提供 <see cref="Request"/> 系列与代理辅助器管理成员（<see cref="AddWebRequestAgentHelper"/>、
    /// <see cref="RemoveWebRequestAgentHelper"/>、<see cref="GetAllWebRequestAgentHelpers"/>、<see cref="WebRequestCount"/>），
    /// 方便在代码里直接装配与观察进度。</item>
    /// </list>
    /// <para>
    /// 事件均在主线程触发：核心库的 <c>WebRequestManager</c> 在主线程轮询，
    /// 代理辅助器的回调也经 <see cref="MainThreadDispatcher"/> 回主线程。
    /// </para>
    /// </remarks>
    public partial class WebRequestComponent : GameFrameworkComponent
    {
        private const string DefaultWebRequestAgentHelperTypeName = "GodotGameFramework.Runtime.HttpWebRequestAgentHelper";

        private IWebRequestManager m_WebRequestManager = null;
        private readonly List<IWebRequestAgentHelper> m_WebRequestAgentHelpers = new List<IWebRequestAgentHelper>();

        [Export]
        protected NodePath m_InstanceRoot = null;

        [Export]
        protected string m_WebRequestAgentHelperTypeName = DefaultWebRequestAgentHelperTypeName;

        [Export]
        protected int m_WebRequestAgentHelperCount = 1;

        [Export]
        protected float m_Timeout = 30f;

        [Export]
        protected Godot.Collections.Dictionary<string, string> m_DefaultHeaders = null;

        /// <summary>
        /// Web 请求开始事件。
        /// </summary>
        public event EventHandler<WebRequestStartEventArgs> WebRequestStart;

        /// <summary>
        /// Web 请求成功事件。
        /// </summary>
        public event EventHandler<WebRequestSuccessEventArgs> WebRequestSuccess;

        /// <summary>
        /// Web 请求失败事件。
        /// </summary>
        public event EventHandler<WebRequestFailureEventArgs> WebRequestFailure;

        /// <summary>
        /// Web 请求进度事件（本移植新增，由代理辅助器的进度事件转发而来）。
        /// </summary>
        public event EventHandler<WebRequestAgentHelperUpdateEventArgs> WebRequestUpdate;

        /// <summary>
        /// 获取 Web 请求代理总数量。
        /// </summary>
        public int TotalAgentCount
        {
            get
            {
                return m_WebRequestManager != null ? m_WebRequestManager.TotalAgentCount : 0;
            }
        }

        /// <summary>
        /// 获取可用 Web 请求代理数量。
        /// </summary>
        public int FreeAgentCount
        {
            get
            {
                return m_WebRequestManager != null ? m_WebRequestManager.FreeAgentCount : 0;
            }
        }

        /// <summary>
        /// 获取工作中 Web 请求代理数量。
        /// </summary>
        public int WorkingAgentCount
        {
            get
            {
                return m_WebRequestManager != null ? m_WebRequestManager.WorkingAgentCount : 0;
            }
        }

        /// <summary>
        /// 获取等待 Web 请求数量。
        /// </summary>
        public int WaitingTaskCount
        {
            get
            {
                return m_WebRequestManager != null ? m_WebRequestManager.WaitingTaskCount : 0;
            }
        }

        /// <summary>
        /// 获取当前 Web 请求数量（等待中 + 进行中）。
        /// </summary>
        public int WebRequestCount
        {
            get
            {
                return WaitingTaskCount + WorkingAgentCount;
            }
        }

        /// <summary>
        /// 获取或设置 Web 请求超时时长，以秒为单位。
        /// </summary>
        public float Timeout
        {
            get
            {
                return m_WebRequestManager != null ? m_WebRequestManager.Timeout : m_Timeout;
            }
            set
            {
                m_Timeout = value;
                if (m_WebRequestManager != null)
                {
                    m_WebRequestManager.Timeout = value;
                }
            }
        }

        /// <summary>
        /// 获取本组件登记的 Web 请求代理辅助器数量。
        /// </summary>
        public int WebRequestAgentHelperCount
        {
            get
            {
                return m_WebRequestAgentHelpers.Count;
            }
        }

        /// <summary>
        /// 游戏框架组件初始化。
        /// </summary>
        protected override void OnGameFrameworkComponentInit()
        {
            m_WebRequestManager = GameFrameworkEntry.GetModule<IWebRequestManager>();
            if (m_WebRequestManager == null)
            {
                Log.Fatal("Web request manager is invalid.");
                return;
            }

            m_WebRequestManager.Timeout = m_Timeout;
            m_WebRequestManager.WebRequestStart += OnWebRequestStart;
            m_WebRequestManager.WebRequestSuccess += OnWebRequestSuccess;
            m_WebRequestManager.WebRequestFailure += OnWebRequestFailure;

            CreateWebRequestAgentHelpers();
        }

        /// <inheritdoc/>
        public override void _ExitTree()
        {
            if (m_WebRequestManager != null)
            {
                m_WebRequestManager.WebRequestStart -= OnWebRequestStart;
                m_WebRequestManager.WebRequestSuccess -= OnWebRequestSuccess;
                m_WebRequestManager.WebRequestFailure -= OnWebRequestFailure;
            }

            for (int i = m_WebRequestAgentHelpers.Count - 1; i >= 0; i--)
            {
                ReleaseWebRequestAgentHelper(m_WebRequestAgentHelpers[i]);
            }

            m_WebRequestAgentHelpers.Clear();
            base._ExitTree();
        }

        /// <summary>
        /// 增加 Web 请求代理辅助器。
        /// </summary>
        /// <param name="webRequestAgentHelper">要增加的 Web 请求代理辅助器。</param>
        public void AddWebRequestAgentHelper(IWebRequestAgentHelper webRequestAgentHelper)
        {
            if (webRequestAgentHelper == null)
            {
                Log.Error("Web request agent helper is invalid.");
                return;
            }

            if (m_WebRequestManager == null)
            {
                Log.Fatal("Web request manager is invalid.");
                return;
            }

            m_WebRequestManager.AddWebRequestAgentHelper(webRequestAgentHelper);
            m_WebRequestAgentHelpers.Add(webRequestAgentHelper);

            WebRequestAgentHelperBase webRequestAgentHelperBase = webRequestAgentHelper as WebRequestAgentHelperBase;
            if (webRequestAgentHelperBase != null)
            {
                webRequestAgentHelperBase.WebRequestAgentHelperUpdate += OnWebRequestAgentHelperUpdate;
            }
        }

        /// <summary>
        /// 移除 Web 请求代理辅助器。
        /// </summary>
        /// <param name="webRequestAgentHelper">要移除的 Web 请求代理辅助器。</param>
        /// <returns>是否移除成功。</returns>
        /// <remarks>
        /// 限制：核心库 <see cref="IWebRequestManager"/> 没有“移除代理”的接口，
        /// 代理槽位会保留到框架关闭；本方法只能把辅助器从组件登记表移除并释放其资源，
        /// 该辅助器上尚未完成的请求会随之中断（由核心库回调失败）。
        /// </remarks>
        public bool RemoveWebRequestAgentHelper(IWebRequestAgentHelper webRequestAgentHelper)
        {
            if (webRequestAgentHelper == null)
            {
                return false;
            }

            if (!m_WebRequestAgentHelpers.Remove(webRequestAgentHelper))
            {
                return false;
            }

            ReleaseWebRequestAgentHelper(webRequestAgentHelper);
            Log.Warning("Web request agent helper removed from component, but the core web request manager keeps the agent slot until shutdown.");
            return true;
        }

        /// <summary>
        /// 获取本组件登记的所有 Web 请求代理辅助器。
        /// </summary>
        /// <returns>所有 Web 请求代理辅助器。</returns>
        public IWebRequestAgentHelper[] GetAllWebRequestAgentHelpers()
        {
            return m_WebRequestAgentHelpers.ToArray();
        }

        /// <summary>
        /// 根据 Web 请求任务的序列编号获取 Web 请求任务的信息。
        /// </summary>
        /// <param name="serialId">要获取信息的 Web 请求任务的序列编号。</param>
        /// <returns>Web 请求任务的信息。</returns>
        public TaskInfo GetWebRequestInfo(int serialId)
        {
            return m_WebRequestManager.GetWebRequestInfo(serialId);
        }

        /// <summary>
        /// 根据 Web 请求任务的标签获取 Web 请求任务的信息。
        /// </summary>
        /// <param name="tag">要获取信息的 Web 请求任务的标签。</param>
        /// <returns>Web 请求任务的信息。</returns>
        public TaskInfo[] GetWebRequestInfos(string tag)
        {
            return m_WebRequestManager.GetWebRequestInfos(tag);
        }

        /// <summary>
        /// 根据 Web 请求任务的标签获取 Web 请求任务的信息。
        /// </summary>
        /// <param name="tag">要获取信息的 Web 请求任务的标签。</param>
        /// <param name="results">Web 请求任务的信息。</param>
        public void GetAllWebRequestInfos(string tag, List<TaskInfo> results)
        {
            m_WebRequestManager.GetAllWebRequestInfos(tag, results);
        }

        /// <summary>
        /// 获取所有 Web 请求任务的信息。
        /// </summary>
        /// <returns>所有 Web 请求任务的信息。</returns>
        public TaskInfo[] GetAllWebRequestInfos()
        {
            return m_WebRequestManager.GetAllWebRequestInfos();
        }

        /// <summary>
        /// 获取所有 Web 请求任务的信息。
        /// </summary>
        /// <param name="results">所有 Web 请求任务的信息。</param>
        public void GetAllWebRequestInfos(List<TaskInfo> results)
        {
            m_WebRequestManager.GetAllWebRequestInfos(results);
        }

        /// <summary>
        /// 增加 Web 请求任务（GET）。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <returns>新增 Web 请求任务的序列编号。</returns>
        public int AddWebRequest(string webRequestUri)
        {
            return AddWebRequestCore(webRequestUri, null, null, null, null, null, null, 0, null);
        }

        /// <summary>
        /// 增加 Web 请求任务（POST 字节体）。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="postData">要发送的数据流。</param>
        /// <returns>新增 Web 请求任务的序列编号。</returns>
        public int AddWebRequest(string webRequestUri, byte[] postData)
        {
            return AddWebRequestCore(webRequestUri, postData, null, null, null, null, null, 0, null);
        }

        /// <summary>
        /// 增加 Web 请求任务（POST 表单）。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="formFields">表单字段。</param>
        /// <returns>新增 Web 请求任务的序列编号。</returns>
        public int AddWebRequest(string webRequestUri, Dictionary<string, string> formFields)
        {
            return AddWebRequestCore(webRequestUri, null, null, formFields, null, null, null, 0, null);
        }

        /// <summary>
        /// 增加 Web 请求任务。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="tag">Web 请求任务的标签。</param>
        /// <returns>新增 Web 请求任务的序列编号。</returns>
        public int AddWebRequest(string webRequestUri, string tag)
        {
            return AddWebRequestCore(webRequestUri, null, null, null, null, null, tag, 0, null);
        }

        /// <summary>
        /// 增加 Web 请求任务。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="priority">Web 请求任务的优先级。</param>
        /// <returns>新增 Web 请求任务的序列编号。</returns>
        public int AddWebRequest(string webRequestUri, int priority)
        {
            return AddWebRequestCore(webRequestUri, null, null, null, null, null, null, priority, null);
        }

        /// <summary>
        /// 增加 Web 请求任务。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>新增 Web 请求任务的序列编号。</returns>
        public int AddWebRequest(string webRequestUri, object userData)
        {
            return AddWebRequestCore(webRequestUri, null, null, null, null, null, null, 0, userData);
        }

        /// <summary>
        /// 增加 Web 请求任务。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="postData">要发送的数据流。</param>
        /// <param name="tag">Web 请求任务的标签。</param>
        /// <returns>新增 Web 请求任务的序列编号。</returns>
        public int AddWebRequest(string webRequestUri, byte[] postData, string tag)
        {
            return AddWebRequestCore(webRequestUri, postData, null, null, null, null, tag, 0, null);
        }

        /// <summary>
        /// 增加 Web 请求任务。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="formFields">表单字段。</param>
        /// <param name="tag">Web 请求任务的标签。</param>
        /// <returns>新增 Web 请求任务的序列编号。</returns>
        public int AddWebRequest(string webRequestUri, Dictionary<string, string> formFields, string tag)
        {
            return AddWebRequestCore(webRequestUri, null, null, formFields, null, null, tag, 0, null);
        }

        /// <summary>
        /// 增加 Web 请求任务。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="postData">要发送的数据流。</param>
        /// <param name="priority">Web 请求任务的优先级。</param>
        /// <returns>新增 Web 请求任务的序列编号。</returns>
        public int AddWebRequest(string webRequestUri, byte[] postData, int priority)
        {
            return AddWebRequestCore(webRequestUri, postData, null, null, null, null, null, priority, null);
        }

        /// <summary>
        /// 增加 Web 请求任务。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="formFields">表单字段。</param>
        /// <param name="priority">Web 请求任务的优先级。</param>
        /// <returns>新增 Web 请求任务的序列编号。</returns>
        public int AddWebRequest(string webRequestUri, Dictionary<string, string> formFields, int priority)
        {
            return AddWebRequestCore(webRequestUri, null, null, formFields, null, null, null, priority, null);
        }

        /// <summary>
        /// 增加 Web 请求任务。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="postData">要发送的数据流。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>新增 Web 请求任务的序列编号。</returns>
        public int AddWebRequest(string webRequestUri, byte[] postData, object userData)
        {
            return AddWebRequestCore(webRequestUri, postData, null, null, null, null, null, 0, userData);
        }

        /// <summary>
        /// 增加 Web 请求任务。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="formFields">表单字段。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>新增 Web 请求任务的序列编号。</returns>
        public int AddWebRequest(string webRequestUri, Dictionary<string, string> formFields, object userData)
        {
            return AddWebRequestCore(webRequestUri, null, null, formFields, null, null, null, 0, userData);
        }

        /// <summary>
        /// 增加 Web 请求任务。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="tag">Web 请求任务的标签。</param>
        /// <param name="priority">Web 请求任务的优先级。</param>
        /// <returns>新增 Web 请求任务的序列编号。</returns>
        public int AddWebRequest(string webRequestUri, string tag, int priority)
        {
            return AddWebRequestCore(webRequestUri, null, null, null, null, null, tag, priority, null);
        }

        /// <summary>
        /// 增加 Web 请求任务。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="tag">Web 请求任务的标签。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>新增 Web 请求任务的序列编号。</returns>
        public int AddWebRequest(string webRequestUri, string tag, object userData)
        {
            return AddWebRequestCore(webRequestUri, null, null, null, null, null, tag, 0, userData);
        }

        /// <summary>
        /// 增加 Web 请求任务。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="priority">Web 请求任务的优先级。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>新增 Web 请求任务的序列编号。</returns>
        public int AddWebRequest(string webRequestUri, int priority, object userData)
        {
            return AddWebRequestCore(webRequestUri, null, null, null, null, null, null, priority, userData);
        }

        /// <summary>
        /// 增加 Web 请求任务。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="postData">要发送的数据流。</param>
        /// <param name="tag">Web 请求任务的标签。</param>
        /// <param name="priority">Web 请求任务的优先级。</param>
        /// <returns>新增 Web 请求任务的序列编号。</returns>
        public int AddWebRequest(string webRequestUri, byte[] postData, string tag, int priority)
        {
            return AddWebRequestCore(webRequestUri, postData, null, null, null, null, tag, priority, null);
        }

        /// <summary>
        /// 增加 Web 请求任务。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="formFields">表单字段。</param>
        /// <param name="tag">Web 请求任务的标签。</param>
        /// <param name="priority">Web 请求任务的优先级。</param>
        /// <returns>新增 Web 请求任务的序列编号。</returns>
        public int AddWebRequest(string webRequestUri, Dictionary<string, string> formFields, string tag, int priority)
        {
            return AddWebRequestCore(webRequestUri, null, null, formFields, null, null, tag, priority, null);
        }

        /// <summary>
        /// 增加 Web 请求任务。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="postData">要发送的数据流。</param>
        /// <param name="tag">Web 请求任务的标签。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>新增 Web 请求任务的序列编号。</returns>
        public int AddWebRequest(string webRequestUri, byte[] postData, string tag, object userData)
        {
            return AddWebRequestCore(webRequestUri, postData, null, null, null, null, tag, 0, userData);
        }

        /// <summary>
        /// 增加 Web 请求任务。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="formFields">表单字段。</param>
        /// <param name="tag">Web 请求任务的标签。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>新增 Web 请求任务的序列编号。</returns>
        public int AddWebRequest(string webRequestUri, Dictionary<string, string> formFields, string tag, object userData)
        {
            return AddWebRequestCore(webRequestUri, null, null, formFields, null, null, tag, 0, userData);
        }

        /// <summary>
        /// 增加 Web 请求任务。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="postData">要发送的数据流。</param>
        /// <param name="priority">Web 请求任务的优先级。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>新增 Web 请求任务的序列编号。</returns>
        public int AddWebRequest(string webRequestUri, byte[] postData, int priority, object userData)
        {
            return AddWebRequestCore(webRequestUri, postData, null, null, null, null, null, priority, userData);
        }

        /// <summary>
        /// 增加 Web 请求任务。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="formFields">表单字段。</param>
        /// <param name="priority">Web 请求任务的优先级。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>新增 Web 请求任务的序列编号。</returns>
        public int AddWebRequest(string webRequestUri, Dictionary<string, string> formFields, int priority, object userData)
        {
            return AddWebRequestCore(webRequestUri, null, null, formFields, null, null, null, priority, userData);
        }

        /// <summary>
        /// 增加 Web 请求任务。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="tag">Web 请求任务的标签。</param>
        /// <param name="priority">Web 请求任务的优先级。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>新增 Web 请求任务的序列编号。</returns>
        public int AddWebRequest(string webRequestUri, string tag, int priority, object userData)
        {
            return AddWebRequestCore(webRequestUri, null, null, null, null, null, tag, priority, userData);
        }

        /// <summary>
        /// 增加 Web 请求任务。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="postData">要发送的数据流。</param>
        /// <param name="tag">Web 请求任务的标签。</param>
        /// <param name="priority">Web 请求任务的优先级。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>新增 Web 请求任务的序列编号。</returns>
        public int AddWebRequest(string webRequestUri, byte[] postData, string tag, int priority, object userData)
        {
            return AddWebRequestCore(webRequestUri, postData, null, null, null, null, tag, priority, userData);
        }

        /// <summary>
        /// 增加 Web 请求任务。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="formFields">表单字段。</param>
        /// <param name="tag">Web 请求任务的标签。</param>
        /// <param name="priority">Web 请求任务的优先级。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>新增 Web 请求任务的序列编号。</returns>
        public int AddWebRequest(string webRequestUri, Dictionary<string, string> formFields, string tag, int priority, object userData)
        {
            return AddWebRequestCore(webRequestUri, null, null, formFields, null, null, tag, priority, userData);
        }

        /// <summary>
        /// 发起 Web 请求（GET）。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <returns>Web 请求任务的序列编号。</returns>
        public int Request(string webRequestUri)
        {
            return AddWebRequestCore(webRequestUri, null, null, null, null, null, null, 0, null);
        }

        /// <summary>
        /// 发起 Web 请求（POST 字节体）。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="postData">要发送的数据流。</param>
        /// <returns>Web 请求任务的序列编号。</returns>
        public int Request(string webRequestUri, byte[] postData)
        {
            return AddWebRequestCore(webRequestUri, postData, null, null, null, null, null, 0, null);
        }

        /// <summary>
        /// 发起 Web 请求（POST 表单）。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="formFields">表单字段。</param>
        /// <returns>Web 请求任务的序列编号。</returns>
        public int Request(string webRequestUri, Dictionary<string, string> formFields)
        {
            return AddWebRequestCore(webRequestUri, null, null, formFields, null, null, null, 0, null);
        }

        /// <summary>
        /// 发起 Web 请求（完整控制）。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="webRequestInfo">Web 请求附加信息（请求方法、请求头、表单、字节体、Content-Type、用户数据）。</param>
        /// <returns>Web 请求任务的序列编号。</returns>
        public int Request(string webRequestUri, WebRequestInfo webRequestInfo)
        {
            if (webRequestInfo == null)
            {
                return AddWebRequestCore(webRequestUri, null, null, null, null, null, null, 0, null);
            }

            return AddWebRequestCore(webRequestUri, webRequestInfo.PostBytes, webRequestInfo.Headers, webRequestInfo.FormFields, webRequestInfo.ContentType, webRequestInfo.Method, null, 0, webRequestInfo.UserData);
        }

        /// <summary>
        /// 发起 Web 请求（完整控制 + 调度参数）。
        /// </summary>
        /// <param name="webRequestUri">Web 请求地址。</param>
        /// <param name="method">HTTP 请求方法（为 <c>null</c> 时按有无请求体推断）。</param>
        /// <param name="headers">请求头（可为 <c>null</c>）。</param>
        /// <param name="formFields">表单字段（可为 <c>null</c>）。</param>
        /// <param name="postData">原始请求体（可为 <c>null</c>）。</param>
        /// <param name="contentType">请求体 Content-Type（可为 <c>null</c>）。</param>
        /// <param name="tag">Web 请求任务的标签。</param>
        /// <param name="priority">Web 请求任务的优先级。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>Web 请求任务的序列编号。</returns>
        public int Request(string webRequestUri, string method, Dictionary<string, string> headers, Dictionary<string, string> formFields, byte[] postData, string contentType, string tag, int priority, object userData)
        {
            return AddWebRequestCore(webRequestUri, postData, headers, formFields, contentType, method, tag, priority, userData);
        }

        /// <summary>
        /// 根据 Web 请求任务的序列编号移除 Web 请求任务。
        /// </summary>
        /// <param name="serialId">要移除 Web 请求任务的序列编号。</param>
        /// <returns>是否移除 Web 请求任务成功。</returns>
        public bool RemoveWebRequest(int serialId)
        {
            return m_WebRequestManager.RemoveWebRequest(serialId);
        }

        /// <summary>
        /// 根据 Web 请求任务的标签移除 Web 请求任务。
        /// </summary>
        /// <param name="tag">要移除 Web 请求任务的标签。</param>
        /// <returns>移除 Web 请求任务的数量。</returns>
        public int RemoveWebRequests(string tag)
        {
            return m_WebRequestManager.RemoveWebRequests(tag);
        }

        /// <summary>
        /// 移除所有 Web 请求任务。
        /// </summary>
        /// <returns>移除 Web 请求任务的数量。</returns>
        public int RemoveAllWebRequests()
        {
            return m_WebRequestManager.RemoveAllWebRequests();
        }

        private int AddWebRequestCore(string webRequestUri, byte[] postData, Dictionary<string, string> headers, Dictionary<string, string> formFields, string contentType, string method, string tag, int priority, object userData)
        {
            if (m_WebRequestManager == null)
            {
                Log.Fatal("Web request manager is invalid.");
                return 0;
            }

            WebRequestInfo webRequestInfo = WebRequestInfo.Create(method, headers, formFields, null, contentType, userData);
            try
            {
                return m_WebRequestManager.AddWebRequest(webRequestUri, postData, tag, priority, webRequestInfo);
            }
            catch
            {
                // 请求没有进入任务池，包装对象必须立刻归还引用池，避免泄漏。
                ReferencePool.Release(webRequestInfo);
                throw;
            }
        }

        private void CreateWebRequestAgentHelpers()
        {
            int count = m_WebRequestAgentHelperCount > 0 ? m_WebRequestAgentHelperCount : 1;
            for (int i = 0; i < count; i++)
            {
                CreateWebRequestAgentHelper(i);
            }
        }

        private void CreateWebRequestAgentHelper(int index)
        {
            WebRequestAgentHelperBase webRequestAgentHelper = CreateWebRequestAgentHelperInstance(m_WebRequestAgentHelperTypeName);
            if (webRequestAgentHelper == null)
            {
                Log.Error("Can not create web request agent helper.");
                return;
            }

            webRequestAgentHelper.Name = Utility.Text.Format("WebRequestAgentHelper-{0}", index);

            HttpWebRequestAgentHelper httpWebRequestAgentHelper = webRequestAgentHelper as HttpWebRequestAgentHelper;
            if (httpWebRequestAgentHelper != null && m_DefaultHeaders != null)
            {
                httpWebRequestAgentHelper.DefaultHeaders = m_DefaultHeaders;
            }

            AddWebRequestAgentHelper(webRequestAgentHelper);
            GetInstanceRoot().AddChild(webRequestAgentHelper);
        }

        private WebRequestAgentHelperBase CreateWebRequestAgentHelperInstance(string typeName)
        {
            if (string.IsNullOrEmpty(typeName))
            {
                typeName = DefaultWebRequestAgentHelperTypeName;
            }

            Type type = Type.GetType(typeName);
            if (type == null)
            {
                type = typeof(WebRequestAgentHelperBase).Assembly.GetType(typeName);
            }

            if (type == null)
            {
                Log.Error("Can not find web request agent helper type '{0}'.", typeName);
                return null;
            }

            if (!typeof(WebRequestAgentHelperBase).IsAssignableFrom(type))
            {
                Log.Error("Web request agent helper type '{0}' is invalid.", typeName);
                return null;
            }

            try
            {
                return (WebRequestAgentHelperBase)Activator.CreateInstance(type);
            }
            catch (Exception exception)
            {
                Log.Error("Can not create web request agent helper '{0}': {1}", typeName, exception);
                return null;
            }
        }

        private Node GetInstanceRoot()
        {
            if (m_InstanceRoot != null && !m_InstanceRoot.IsEmpty)
            {
                Node instanceRoot = GetNodeOrNull<Node>(m_InstanceRoot);
                if (instanceRoot != null)
                {
                    return instanceRoot;
                }

                Log.Warning("Web request agent helper instance root '{0}' is invalid, fallback to the component itself.", m_InstanceRoot);
            }

            return this;
        }

        private void ReleaseWebRequestAgentHelper(IWebRequestAgentHelper webRequestAgentHelper)
        {
            WebRequestAgentHelperBase webRequestAgentHelperBase = webRequestAgentHelper as WebRequestAgentHelperBase;
            if (webRequestAgentHelperBase != null)
            {
                webRequestAgentHelperBase.WebRequestAgentHelperUpdate -= OnWebRequestAgentHelperUpdate;
                webRequestAgentHelperBase.Shutdown();
            }

            Node node = webRequestAgentHelper as Node;
            if (node != null && IsInstanceValid(node) && !node.IsQueuedForDeletion())
            {
                node.QueueFree();
            }
        }

        private void OnWebRequestStart(object sender, GameFramework.WebRequest.WebRequestStartEventArgs e)
        {
            EventHandler<WebRequestStartEventArgs> handler = WebRequestStart;
            if (handler == null)
            {
                return;
            }

            WebRequestStartEventArgs eventArgs = WebRequestStartEventArgs.Create(e);
            try
            {
                handler(this, eventArgs);
            }
            finally
            {
                ReferencePool.Release(eventArgs);
            }
        }

        private void OnWebRequestSuccess(object sender, GameFramework.WebRequest.WebRequestSuccessEventArgs e)
        {
            EventHandler<WebRequestSuccessEventArgs> handler = WebRequestSuccess;
            if (handler == null)
            {
                return;
            }

            WebRequestSuccessEventArgs eventArgs = WebRequestSuccessEventArgs.Create(e);
            try
            {
                handler(this, eventArgs);
            }
            finally
            {
                ReferencePool.Release(eventArgs);
            }
        }

        private void OnWebRequestFailure(object sender, GameFramework.WebRequest.WebRequestFailureEventArgs e)
        {
            Log.Warning("Web request failure, web request serial id '{0}', web request uri '{1}', error message '{2}'.", e.SerialId, e.WebRequestUri, e.ErrorMessage);

            EventHandler<WebRequestFailureEventArgs> handler = WebRequestFailure;
            if (handler == null)
            {
                return;
            }

            WebRequestFailureEventArgs eventArgs = WebRequestFailureEventArgs.Create(e);
            try
            {
                handler(this, eventArgs);
            }
            finally
            {
                ReferencePool.Release(eventArgs);
            }
        }

        private void OnWebRequestAgentHelperUpdate(object sender, WebRequestAgentHelperUpdateEventArgs e)
        {
            // 进度事件可能每帧多次，这里不打日志，避免刷屏。
            EventHandler<WebRequestAgentHelperUpdateEventArgs> handler = WebRequestUpdate;
            if (handler == null)
            {
                return;
            }

            handler(this, e);
        }
    }
}
