//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using System;
using Godot;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 游戏框架宿主节点（autoload）。
    /// </summary>
    /// <remarks>
    /// 对应上游 <c>BaseComponent.Update()</c> 中那一行 <c>GameFrameworkEntry.Update(...)</c>。
    /// 放在 autoload 而不是某个组件里，是为了保证：
    /// 1. 无论当前场景怎么切换，框架都会持续轮询；
    /// 2. 轮询发生时机早于场景内节点的 _Process，避免“本帧注册的模块漏掉一帧”。
    /// </remarks>
    public partial class GameEntryHost : Node
    {
        /// <summary>
        /// 宿主节点单例。
        /// </summary>
        public static GameEntryHost Instance { get; private set; }

        private double m_LastRealTimeSeconds;
        private bool m_Shutdown;

        /// <summary>
        /// 当前逻辑流逝时间（受游戏速度影响）。
        /// </summary>
        public float ElapseSeconds { get; private set; }

        /// <summary>
        /// 当前真实流逝时间（不受游戏速度影响）。
        /// </summary>
        public float RealElapseSeconds { get; private set; }

        /// <summary>
        /// 关闭类型（退出时使用）。
        /// </summary>
        [Export]
        public ShutdownType ShutdownType { get; set; } = ShutdownType.Quit;

        /// <inheritdoc/>
        public override void _EnterTree()
        {
            Instance = this;
            ProcessMode = ProcessModeEnum.Always;
            m_LastRealTimeSeconds = Now();

            // 先装一个默认日志辅助器：组件是子节点、_Ready 晚于本节点，
            // 若不在这里兜底，框架启动早期的日志（含 BaseComponent 的类型解析错误）会被静默丢弃。
            // BaseComponent 初始化后可以按配置换成自定义 ILogHelper。
            GameFrameworkLog.SetLogHelper(new DefaultLogHelper());

        }

        /// <inheritdoc/>
        public override void _Process(double delta)
        {
            double now = Now();
            float realElapseSeconds = (float)(now - m_LastRealTimeSeconds);
            if (realElapseSeconds < 0f)
            {
                // 系统时间被改动或首帧计时抖动，退化为使用 delta，避免模块收到负数时间。
                realElapseSeconds = (float)delta;
            }

            m_LastRealTimeSeconds = now;

            RealElapseSeconds = realElapseSeconds;
            ElapseSeconds = (float)delta;

            GameFrameworkEntry.Update(ElapseSeconds, RealElapseSeconds);
            MainThreadDispatcher.Pump();
        }

        /// <inheritdoc/>
        public override void _ExitTree()
        {
            try
            {
                if (!m_Shutdown)
                {
                    m_Shutdown = true;

                    // 关闭过程会依次回调各模块的 Shutdown（隐藏实体、释放资源、保存设置……）。
                    // 这些回调里任何一处异常都不应该穿过 Godot 的原生回调边界（会变成引擎级 fatal），
                    // 因此这里兜底记录，保证进程能正常退出。
                    GameFrameworkEntry.Shutdown();
                }
            }
            catch (Exception exception)
            {
                GD.PrintErr("Game Framework shutdown failed: " + exception);
            }
            finally
            {
                // 模块 Shutdown 期间仍需通过宿主访问 ResourceComponent 等依赖。
                if (Instance == this)
                {
                    Instance = null;
                }
            }
        }

        /// <summary>
        /// 请求重启当前场景。
        /// </summary>
        public void Restart()
        {
            m_Shutdown = true;
            GameFrameworkEntry.Shutdown();
            GetTree().ReloadCurrentScene();
        }

        /// <summary>
        /// 请求退出游戏。
        /// </summary>
        public void Quit()
        {
            m_Shutdown = true;
            GameFrameworkEntry.Shutdown();
            GetTree().Quit();
        }

        private static double Now()
        {
            return Time.GetTicksUsec() / 1000000.0;
        }
    }
}
