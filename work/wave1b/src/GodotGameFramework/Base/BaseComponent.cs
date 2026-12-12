//------------------------------------------------------------
// Game Framework - Godot port
// Copyright ﾂｩ 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using Godot;
using System;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 蝓ｺ遑扈・ｻｶ縲・    /// </summary>
    /// <remarks>
    /// 荳惹ｸ頑ｸｸ <c>BaseComponent</c> 逧・ｷｮ蠑ゑｼ・    /// <list type="bullet">
    /// <item>荳頑ｸｸ謚・<c>GameFrameworkEntry.Update</c> 謾ｾ蝨ｨ譛ｬ扈・ｻｶ逧・Update 驥鯉ｼ帶悽遘ｻ讀肴叛蝨ｨ <see cref="GameEntryHost"/>・・    /// 蝗荳ｺ Godot 逧・惻譎ｯ蛻・困莨夐楳豈∝惻譎ｯ闃らせ・瑚・autoload 荳堺ｼ壹・/item>
    /// <item>荳頑ｸｸ <c>Time.timeScale</c> 蜈∬ｮｸ荳ｺ 0・域嘯蛛懶ｼ会ｼ姆odot 逧・<c>Engine.TimeScale</c> 蠢・｡ｻ螟ｧ莠・0・・    /// 謇莉･證ょ●譌ｶ逕ｨ荳荳ｪ譫∝ｰ丞ｼ霑台ｼｼ・悟ｹｶ逕ｨ <see cref="IsGamePaused"/> 陦ｨ霎ｾ逵溷ｮ櫁ｯｭ荵峨・/item>
    /// </list>
    /// </remarks>
    public sealed partial class BaseComponent : GameFrameworkComponent
    {
        private const int DefaultDpi = 96;  // default windows dpi
        private const double PausedTimeScale = 0.0001;

        [Export]
        private string m_TextHelperTypeName = "GodotGameFramework.Runtime.DefaultTextHelper";

        [Export]
        private string m_VersionHelperTypeName = "GodotGameFramework.Runtime.DefaultVersionHelper";

        [Export]
        private string m_LogHelperTypeName = "GodotGameFramework.Runtime.DefaultLogHelper";

        [Export]
        private string m_CompressionHelperTypeName = "GodotGameFramework.Runtime.DefaultCompressionHelper";

        [Export]
        private string m_JsonHelperTypeName = "GodotGameFramework.Runtime.DefaultJsonHelper";

        [Export]
        private int m_FrameRate = 60;

        [Export]
        private float m_GameSpeed = 1f;

        [Export]
        private bool m_RunInBackground = true;

        [Export]
        private bool m_NeverSleep = true;

        private float m_GameSpeedBeforePause = 1f;

        /// <summary>
        /// 闔ｷ蜿匁・隶ｾ鄂ｮ貂ｸ謌丞ｸｧ邇・・        /// </summary>
        public int FrameRate
        {
            get
            {
                return m_FrameRate;
            }
            set
            {
                m_FrameRate = value;
                Engine.MaxFps = value;
            }
        }

        /// <summary>
        /// 闔ｷ蜿匁・隶ｾ鄂ｮ貂ｸ謌城溷ｺｦ縲・        /// </summary>
        public float GameSpeed
        {
            get
            {
                return m_GameSpeed;
            }
            set
            {
                m_GameSpeed = value >= 0f ? value : 0f;
                Engine.TimeScale = m_GameSpeed <= 0f ? PausedTimeScale : m_GameSpeed;
            }
        }

        /// <summary>
        /// 闔ｷ蜿匁ｸｸ謌乗弍蜷ｦ證ょ●縲・        /// </summary>
        public bool IsGamePaused
        {
            get
            {
                return m_GameSpeed <= 0f;
            }
        }

        /// <summary>
        /// 闔ｷ蜿匁弍蜷ｦ豁｣蟶ｸ貂ｸ謌城溷ｺｦ縲・        /// </summary>
        public bool IsNormalGameSpeed
        {
            get
            {
                return Math.Abs(m_GameSpeed - 1f) < 1e-6f;
            }
        }

        /// <summary>
        /// 闔ｷ蜿匁・隶ｾ鄂ｮ譏ｯ蜷ｦ蜈∬ｮｸ蜷主床霑占｡後・        /// </summary>
        /// <remarks>
        /// Godot 豐｡譛・窶徨unInBackground窶・蠑蜈ｳ・御ｽ・怏菴主､・炊蝎ｨ蜊逕ｨ讓｡蠑擾ｼ・        /// 蜈∬ｮｸ蜷主床霑占｡・= 蜈ｳ髣ｭ菴主頃逕ｨ讓｡蠑擾ｼ碁∩蜈咲ｪ怜哨螟ｱ辟ｦ蜷主●豁｢貂ｲ譟薙・        /// </remarks>
        public bool RunInBackground
        {
            get
            {
                return m_RunInBackground;
            }
            set
            {
                m_RunInBackground = value;
                OS.LowProcessorUsageMode = !value;
            }
        }

        /// <summary>
        /// 闔ｷ蜿匁・隶ｾ鄂ｮ譏ｯ蜷ｦ遖∵ｭ｢莨醍悛縲・        /// </summary>
        public bool NeverSleep
        {
            get
            {
                return m_NeverSleep;
            }
            set
            {
                m_NeverSleep = value;
                DisplayServer.ScreenSetKeepOn(value);
            }
        }

        /// <summary>
        /// 闔ｷ蜿匁ｸｸ謌乗｡・楔扈・ｻｶ蛻晏ｧ句喧縲・        /// </summary>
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
        /// 證ょ●貂ｸ謌上・        /// </summary>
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
        /// 諱｢螟肴ｸｸ謌上・        /// </summary>
        public void ResumeGame()
        {
            if (!IsGamePaused)
            {
                return;
            }

            GameSpeed = m_GameSpeedBeforePause;
        }

        /// <summary>
        /// 驥咲ｽｮ荳ｺ豁｣蟶ｸ貂ｸ謌城溷ｺｦ縲・        /// </summary>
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

