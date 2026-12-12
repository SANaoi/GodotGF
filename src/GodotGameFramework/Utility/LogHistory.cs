//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 一条日志记录。
    /// </summary>
    public struct LogRecord
    {
        /// <summary>日志等级。</summary>
        public GameFramework.GameFrameworkLogLevel Level;

        /// <summary>日志内容。</summary>
        public string Message;

        /// <summary>发生时间（本地时间）。</summary>
        public DateTime Time;
    }

    /// <summary>
    /// 日志历史环形缓冲。
    /// </summary>
    /// <remarks>
    /// 上游在 Unity 里用 <c>Application.logMessageReceived</c> 抓日志给调试器控制台用；
    /// Godot 没有等价的全局日志钩子（<c>GD.Print</c> 不会回调 C#），
    /// 所以这里在 <see cref="DefaultLogHelper"/> 这一唯一出口上记录一份。
    /// 只保留最近 <see cref="Capacity"/> 条，避免长时间运行吃内存。
    /// </remarks>
    public static class LogHistory
    {
        /// <summary>默认容量。</summary>
        public const int DefaultCapacity = 200;

        private static readonly object s_Lock = new object();
        private static readonly List<LogRecord> s_Records = new List<LogRecord>(DefaultCapacity);
        private static int s_Capacity = DefaultCapacity;
        private static int s_TotalCount;

        /// <summary>日志新增时触发（在主线程或调用日志的线程上）。</summary>
        public static event Action<LogRecord> RecordAdded;

        /// <summary>
        /// 获取或设置容量（会立即裁剪旧记录）。
        /// </summary>
        public static int Capacity
        {
            get
            {
                lock (s_Lock)
                {
                    return s_Capacity;
                }
            }
            set
            {
                lock (s_Lock)
                {
                    s_Capacity = value > 0 ? value : DefaultCapacity;
                    Trim();
                }
            }
        }

        /// <summary>
        /// 已记录的总条数（含已被裁剪的）。
        /// </summary>
        public static int TotalCount
        {
            get
            {
                lock (s_Lock)
                {
                    return s_TotalCount;
                }
            }
        }

        /// <summary>
        /// 追加一条日志。
        /// </summary>
        public static void Add(GameFramework.GameFrameworkLogLevel level, string message)
        {
            LogRecord record = new LogRecord
            {
                Level = level,
                Message = message ?? string.Empty,
                Time = DateTime.Now,
            };

            lock (s_Lock)
            {
                s_Records.Add(record);
                s_TotalCount++;
                Trim();
            }

            RecordAdded?.Invoke(record);
        }

        /// <summary>
        /// 拷贝当前全部记录（返回快照，调用方负责遍历）。
        /// </summary>
        public static LogRecord[] Snapshot()
        {
            lock (s_Lock)
            {
                return s_Records.ToArray();
            }
        }

        /// <summary>
        /// 清空历史。
        /// </summary>
        public static void Clear()
        {
            lock (s_Lock)
            {
                s_Records.Clear();
                s_TotalCount = 0;
            }
        }

        private static void Trim()
        {
            int overflow = s_Records.Count - s_Capacity;
            if (overflow > 0)
            {
                s_Records.RemoveRange(0, overflow);
            }
        }
    }
}
