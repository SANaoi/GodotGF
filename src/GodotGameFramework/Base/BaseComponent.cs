//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using Godot;
using System;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 基础组件。
    /// </summary>
    /// <remarks>
    /// 与上游 <c>BaseComponent</c> 的差异：
    /// <list type="bullet">
    /// <item>上游把 <c>GameFrameworkEntry.Update</c> 放在本组件的 Update 里；本移植放在 <see cref="GameEntryHost"/>，
    /// 因为 Godot 的场景切换会销毁场景节点，而 autoload 不会。</item>
    /// <item>上游 <c>Time.timeScale</c> 允许为 0（暂停）；Godot 的 <c>Engine.TimeScale</c> 必须大于 0，
    /// 所以暂停时用一个极小值近似，并用 <see cref="IsGamePaused"/> 表达真实语义。</item>
    /// </list>
    /// </remarks>
    public partial class BaseComponent : GameFrameworkComponent
    {
        private const int DefaultDpi = 96;  // default windows dpi
        private const double PausedTimeScale = 0.0001;

        protected string m_TextHelperTypeName = "GodotGameFramework.Runtime.DefaultTextHelper";
        protected string m_VersionHelperTypeName = "GodotGameFramework.Runtime.DefaultVersionHelper";
        protected string m_LogHelperTypeName = "GodotGameFramework.Runtime.DefaultLogHelper";
        protected string m_CompressionHelperTypeName = "GodotGameFramework.Runtime.DefaultCompressionHelper";
        protected string m_JsonHelperTypeName = "GodotGameFramework.Runtime.DefaultJsonHelper";

        protected int m_FrameRate = 60;
        protected float m_GameSpeed = 1f;
        protected bool m_RunInBackground = true;
        protected bool m_NeverSleep = true;

        private float m_GameSpeedBeforePause = 1f;

        /// <summary>
        /// 获取或设置游戏帧率。
        /// </summary>
        [ExportGroup("Runtime")]
        [Export]
        public int FrameRate
        {
            get
            {
                return m_FrameRate;
            }
            set
            {
                m_FrameRate = value;
                if (IsNodeReady())
                {
                    Engine.MaxFps = value;
                }
            }
        }

        /// <summary>
        /// 获取或设置游戏速度。
        /// </summary>
        [Export]
        public float GameSpeed
        {
            get
            {
                return m_GameSpeed;
            }
            set
            {
                m_GameSpeed = value >= 0f ? value : 0f;
                if (IsNodeReady())
                {
                    Engine.TimeScale = m_GameSpeed <= 0f ? PausedTimeScale : m_GameSpeed;
                }
            }
        }

        /// <summary>
        /// 获取游戏是否暂停。
        /// </summary>
        public bool IsGamePaused
        {
            get
            {
                return m_GameSpeed <= 0f;
            }
        }

        /// <summary>
        /// 获取是否正常游戏速度。
        /// </summary>
        public bool IsNormalGameSpeed
        {
            get
            {
                return Math.Abs(m_GameSpeed - 1f) < 1e-6f;
            }
        }

        /// <summary>
        /// 获取或设置是否允许后台运行。
        /// </summary>
        /// <remarks>
        /// Godot 没有 “runInBackground” 开关，但有低处理器占用模式；
        /// 允许后台运行 = 关闭低占用模式，避免窗口失焦后被降频。
        /// </remarks>
        [Export]
        public bool RunInBackground
        {
            get
            {
                return m_RunInBackground;
            }
            set
            {
                m_RunInBackground = value;
                if (IsNodeReady())
                {
                    OS.LowProcessorUsageMode = !value;
                }
            }
        }

        /// <summary>
        /// 获取或设置是否禁止休眠。
        /// </summary>
        [Export]
        public bool NeverSleep
        {
            get
            {
                return m_NeverSleep;
            }
            set
            {
                m_NeverSleep = value;
                if (IsNodeReady())
                {
                    DisplayServer.ScreenSetKeepOn(value);
                }
            }
        }

        [ExportGroup("Helpers")]
        [Export]
        public string TextHelperTypeName
        {
            get => m_TextHelperTypeName;
            set => m_TextHelperTypeName = value;
        }

        [Export]
        public string VersionHelperTypeName
        {
            get => m_VersionHelperTypeName;
            set => m_VersionHelperTypeName = value;
        }

        [Export]
        public string LogHelperTypeName
        {
            get => m_LogHelperTypeName;
            set => m_LogHelperTypeName = value;
        }

        [Export]
        public string CompressionHelperTypeName
        {
            get => m_CompressionHelperTypeName;
            set => m_CompressionHelperTypeName = value;
        }

        [Export]
        public string JsonHelperTypeName
        {
            get => m_JsonHelperTypeName;
            set => m_JsonHelperTypeName = value;
        }

        /// <summary>以强类型方式设置文本辅助器（必须在第一次 <c>_Ready</c> 之前调用）。</summary>
        public void SetTextHelper<THelper>() where THelper : Utility.Text.ITextHelper => m_TextHelperTypeName = typeof(THelper).FullName;

        /// <summary>以强类型方式设置版本辅助器（必须在第一次 <c>_Ready</c> 之前调用）。</summary>
        public void SetVersionHelper<THelper>() where THelper : GameFramework.Version.IVersionHelper => m_VersionHelperTypeName = typeof(THelper).FullName;

        /// <summary>以强类型方式设置日志辅助器（必须在第一次 <c>_Ready</c> 之前调用）。</summary>
        public void SetLogHelper<THelper>() where THelper : GameFrameworkLog.ILogHelper => m_LogHelperTypeName = typeof(THelper).FullName;

        /// <summary>以强类型方式设置压缩辅助器（必须在第一次 <c>_Ready</c> 之前调用）。</summary>
        public void SetCompressionHelper<THelper>() where THelper : Utility.Compression.ICompressionHelper => m_CompressionHelperTypeName = typeof(THelper).FullName;

        /// <summary>以强类型方式设置 JSON 辅助器（必须在第一次 <c>_Ready</c> 之前调用）。</summary>
        public void SetJsonHelper<THelper>() where THelper : Utility.Json.IJsonHelper => m_JsonHelperTypeName = typeof(THelper).FullName;

        /// <summary>
        /// 获取游戏框架组件初始化。
        /// </summary>
        protected override void OnGameFrameworkComponentInit()
        {
            InitTextHelper();
            InitVersionHelper();
            InitLogHelper();
            InitCompressionHelper();
            InitJsonHelper();

            Log.Info("Game Framework Version: {0}", GameFramework.Version.GameFrameworkVersion);
            Log.Info("Game Version: {0} ({1})", GameFramework.Version.GameVersion, GameFramework.Version.InternalGameVersion);
            Log.Info("Godot Version: {0}", Engine.GetVersionInfo()["string"]);
            Log.Info(".NET Version: {0}", System.Environment.Version);

            int dpi = DisplayServer.ScreenGetDpi();
            Utility.Converter.ScreenDpi = dpi > 0 ? dpi : DefaultDpi;

            Engine.MaxFps = m_FrameRate;
            Engine.TimeScale = m_GameSpeed <= 0f ? PausedTimeScale : m_GameSpeed;
            OS.LowProcessorUsageMode = !m_RunInBackground;
            DisplayServer.ScreenSetKeepOn(m_NeverSleep);
        }

        /// <inheritdoc/>
        public override void _Notification(int what)
        {
            if (what == NotificationWMCloseRequest)
            {
                GameEntry.Shutdown(ShutdownType.Quit);
            }
        }

        /// <summary>
        /// 暂停游戏。
        /// </summary>
        public void PauseGame()
        {
            if (IsGamePaused)
            {
                return;
            }

            m_GameSpeedBeforePause = GameSpeed;
            GameSpeed = 0f;
        }

        /// <summary>
        /// 恢复游戏。
        /// </summary>
        public void ResumeGame()
        {
            if (!IsGamePaused)
            {
                return;
            }

            GameSpeed = m_GameSpeedBeforePause;
        }

        /// <summary>
        /// 重置为正常游戏速度。
        /// </summary>
        public void ResetNormalGameSpeed()
        {
            if (IsNormalGameSpeed)
            {
                return;
            }

            GameSpeed = 1f;
        }

        internal void Shutdown()
        {
            QueueFree();
        }

        private void InitTextHelper()
        {
            if (string.IsNullOrEmpty(m_TextHelperTypeName))
            {
                return;
            }

            Type textHelperType = Utility.Assembly.GetType(m_TextHelperTypeName);
            if (textHelperType == null)
            {
                Log.Error("Can not find text helper type '{0}'.", m_TextHelperTypeName);
                return;
            }

            Utility.Text.ITextHelper textHelper = (Utility.Text.ITextHelper)Activator.CreateInstance(textHelperType);
            if (textHelper == null)
            {
                Log.Error("Can not create text helper instance '{0}'.", m_TextHelperTypeName);
                return;
            }

            Utility.Text.SetTextHelper(textHelper);
        }

        private void InitVersionHelper()
        {
            if (string.IsNullOrEmpty(m_VersionHelperTypeName))
            {
                return;
            }

            Type versionHelperType = Utility.Assembly.GetType(m_VersionHelperTypeName);
            if (versionHelperType == null)
            {
                throw new GameFrameworkException(Utility.Text.Format("Can not find version helper type '{0}'.", m_VersionHelperTypeName));
            }

            GameFramework.Version.IVersionHelper versionHelper = (GameFramework.Version.IVersionHelper)Activator.CreateInstance(versionHelperType);
            if (versionHelper == null)
            {
                throw new GameFrameworkException(Utility.Text.Format("Can not create version helper instance '{0}'.", m_VersionHelperTypeName));
            }

            GameFramework.Version.SetVersionHelper(versionHelper);
        }

        private void InitLogHelper()
        {
            if (string.IsNullOrEmpty(m_LogHelperTypeName))
            {
                return;
            }

            Type logHelperType = Utility.Assembly.GetType(m_LogHelperTypeName);
            if (logHelperType == null)
            {
                throw new GameFrameworkException(Utility.Text.Format("Can not find log helper type '{0}'.", m_LogHelperTypeName));
            }

            GameFrameworkLog.ILogHelper logHelper = (GameFrameworkLog.ILogHelper)Activator.CreateInstance(logHelperType);
            if (logHelper == null)
            {
                throw new GameFrameworkException(Utility.Text.Format("Can not create log helper instance '{0}'.", m_LogHelperTypeName));
            }

            GameFrameworkLog.SetLogHelper(logHelper);
        }

        private void InitCompressionHelper()
        {
            if (string.IsNullOrEmpty(m_CompressionHelperTypeName))
            {
                return;
            }

            Type compressionHelperType = Utility.Assembly.GetType(m_CompressionHelperTypeName);
            if (compressionHelperType == null)
            {
                Log.Error("Can not find compression helper type '{0}'.", m_CompressionHelperTypeName);
                return;
            }

            Utility.Compression.ICompressionHelper compressionHelper = (Utility.Compression.ICompressionHelper)Activator.CreateInstance(compressionHelperType);
            if (compressionHelper == null)
            {
                Log.Error("Can not create compression helper instance '{0}'.", m_CompressionHelperTypeName);
                return;
            }

            Utility.Compression.SetCompressionHelper(compressionHelper);
        }

        private void InitJsonHelper()
        {
            if (string.IsNullOrEmpty(m_JsonHelperTypeName))
            {
                return;
            }

            Type jsonHelperType = Utility.Assembly.GetType(m_JsonHelperTypeName);
            if (jsonHelperType == null)
            {
                Log.Error("Can not find JSON helper type '{0}'.", m_JsonHelperTypeName);
                return;
            }

            Utility.Json.IJsonHelper jsonHelper = (Utility.Json.IJsonHelper)Activator.CreateInstance(jsonHelperType);
            if (jsonHelper == null)
            {
                Log.Error("Can not create JSON helper instance '{0}'.", m_JsonHelperTypeName);
                return;
            }

            Utility.Json.SetJsonHelper(jsonHelper);
        }
    }
}
