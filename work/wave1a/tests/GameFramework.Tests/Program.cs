//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using System;
using System.Linq;

namespace GameFramework.Tests
{
    /// <summary>
    /// 测试入口。
    /// </summary>
    public static class Program
    {
        /// <summary>
        /// 运行所有测试。
        /// </summary>
        /// <param name="args">可选的测试类名过滤。</param>
        /// <returns>进程退出码（0 成功）。</returns>
        public static int Main(string[] args)
        {
            Type[] types = typeof(Program).Assembly.GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract)
                .OrderBy(t => t.FullName, StringComparer.Ordinal)
                .ToArray();

            if (args.Length > 0)
            {
                types = types.Where(t => args.Any(a => t.Name.Contains(a, StringComparison.OrdinalIgnoreCase))).ToArray();
            }

            Console.WriteLine($"running {types.Length} test classes");
            return TestRunner.RunAll(types);
        }
    }
}
