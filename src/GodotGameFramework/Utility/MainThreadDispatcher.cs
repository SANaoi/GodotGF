//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using System;
using System.Collections.Concurrent;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 主线程派发器。
    /// </summary>
    /// <remarks>
    /// 核心库的 <c>TaskPool</c>、文件读取、网络下载等回调可能在线程池线程上触发，
    /// 而 Godot 的 Node / Resource 只能在主线程访问。
    /// 所有“回到主线程”的动作都经过这里，由 <see cref="GameEntryHost"/> 每帧排空。
    /// </remarks>
    public static class MainThreadDispatcher
    {
        private static readonly ConcurrentQueue<Action> s_Queue = new ConcurrentQueue<Action>();
        private static readonly ConcurrentQueue<Exception> s_Errors = new ConcurrentQueue<Exception>();

        /// <summary>
        /// 获取排队中的动作数量。
        /// </summary>
        public static int PendingCount
        {
            get
            {
                return s_Queue.Count;
            }
        }

        /// <summary>
        /// 将一个动作排队到主线程执行。
        /// </summary>
        /// <param name="action">要执行的动作。</param>
        public static void Enqueue(Action action)
        {
            if (action == null)
            {
                return;
            }

            s_Queue.Enqueue(action);
        }

        /// <summary>
        /// 排空队列（仅由主线程调用）。
        /// </summary>
        public static void Pump()
        {
            while (s_Queue.TryDequeue(out Action action))
            {
                try
                {
                    action();
                }
                catch (Exception exception)
                {
                    s_Errors.Enqueue(exception);
                    Log.Error("Main thread action failed: {0}", exception);
                }
            }
        }

        /// <summary>
        /// 取出一个已捕获的派发异常（供测试或调试器消费）。
        /// </summary>
        /// <param name="exception">异常。</param>
        /// <returns>是否取到异常。</returns>
        public static bool TryGetError(out Exception exception)
        {
            return s_Errors.TryDequeue(out exception);
        }

        /// <summary>
        /// 清空队列（关闭框架时调用）。
        /// </summary>
        public static void Clear()
        {
            while (s_Queue.TryDequeue(out _))
            {
            }

            while (s_Errors.TryDequeue(out _))
            {
            }
        }
    }
}
