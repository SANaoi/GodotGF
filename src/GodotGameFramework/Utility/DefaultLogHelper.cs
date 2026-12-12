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
    /// 默认游戏框架日志辅助器。
    /// </summary>
    /// <remarks>
    /// 上游把 Debug 级别输出成 Unity 富文本灰色；Godot 的 <c>GD.PrintRich</c> 使用 BBCode，
    /// 这里改用 <c>GD.Print</c> + 统一前缀，保证在编辑器输出面板与日志文件里都能读。
    /// Fatal 与上游一致：打印后抛出异常终止流程。
    /// </remarks>
    public class DefaultLogHelper : GameFrameworkLog.ILogHelper
    {
        /// <summary>
        /// 记录日志。
        /// </summary>
        /// <param name="level">日志等级。</param>
        /// <param name="message">日志内容。</param>
        public void Log(GameFrameworkLogLevel level, object message)
        {
            string text = message == null ? string.Empty : message.ToString();

            // 调试器控制台需要日志历史；Godot 没有全局日志回调，所以在唯一出口处记一份。
            LogHistory.Add(level, text);
            switch (level)
            {
                case GameFrameworkLogLevel.Debug:
                    GD.Print("[DEBUG] " + text);
                    break;

                case GameFrameworkLogLevel.Info:
                    GD.Print(text);
                    break;

                case GameFrameworkLogLevel.Warning:
                    GD.PushWarning(text);
                    break;

                case GameFrameworkLogLevel.Error:
                    GD.PrintErr(text);
                    break;

                default:
                    GD.PrintErr(text);
                    throw new GameFrameworkException(text);
            }
        }
    }
}
