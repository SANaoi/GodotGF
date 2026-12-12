//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace GameFramework.Tests
{
    /// <summary>
    /// 极简测试运行器。
    /// </summary>
    /// <remarks>
    /// 本机处于离线环境，无法从 NuGet 拉取 xunit/NUnit，所以自带一个最小实现：
    /// 一个 [Test] 方法的反射扫描 + 断言。够用、零依赖、可以在任何 .NET SDK 下跑。
    /// </remarks>
    public static class TestRunner
    {
        private static readonly List<string> s_Failures = new List<string>();
        private static int s_Passed;
        private static int s_Failed;

        /// <summary>
        /// 执行所有标记了 <see cref="TestAttribute"/> 的方法。
        /// </summary>
        /// <param name="assemblyTypes">要扫描的类型。</param>
        /// <returns>失败数量。</returns>
        public static int RunAll(IEnumerable<Type> assemblyTypes)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            foreach (Type type in assemblyTypes)
            {
                if (type.IsAbstract)
                {
                    continue;
                }

                foreach (System.Reflection.MethodInfo method in type.GetMethods())
                {
                    if (method.GetCustomAttributes(typeof(TestAttribute), false).Length == 0)
                    {
                        continue;
                    }

                    if (method.GetParameters().Length != 0)
                    {
                        Fail(type.Name, method.Name, "test method must have no parameters");
                        continue;
                    }

                    object instance = Activator.CreateInstance(type);
                    try
                    {
                        method.Invoke(instance, null);
                        s_Passed++;
                        Console.WriteLine($"  PASS {type.Name}.{method.Name}");
                    }
                    catch (System.Reflection.TargetInvocationException e)
                    {
                        Fail(type.Name, method.Name, e.InnerException?.Message ?? e.Message);
                    }
                    catch (Exception e)
                    {
                        Fail(type.Name, method.Name, e.Message);
                    }
                }
            }

            stopwatch.Stop();
            Console.WriteLine();
            Console.WriteLine($"passed: {s_Passed}, failed: {s_Failed}, elapsed: {stopwatch.ElapsedMilliseconds} ms");
            if (s_Failed > 0)
            {
                Console.WriteLine();
                Console.WriteLine("failures:");
                foreach (string failure in s_Failures)
                {
                    Console.WriteLine("  " + failure);
                }
            }

            return s_Failed;
        }

        private static void Fail(string typeName, string methodName, string message)
        {
            s_Failed++;
            string line = $"{typeName}.{methodName}: {message}";
            s_Failures.Add(line);
            Console.WriteLine($"  FAIL {line}");
        }
    }

    /// <summary>
    /// 标记一个测试方法。
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class TestAttribute : Attribute
    {
    }

    /// <summary>
    /// 断言。
    /// </summary>
    public static class Assert
    {
        /// <summary>断言为真。</summary>
        public static void True(bool condition, string message = null)
        {
            if (!condition)
            {
                throw new Exception(message ?? "expected true");
            }
        }

        /// <summary>断言为假。</summary>
        public static void False(bool condition, string message = null)
        {
            True(!condition, message ?? "expected false");
        }

        /// <summary>断言相等。</summary>
        public static void Equal<T>(T expected, T actual, string message = null)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new Exception(message ?? $"expected <{expected}> but was <{actual}>");
            }
        }

        /// <summary>断言不相等。</summary>
        public static void NotEqual<T>(T expected, T actual, string message = null)
        {
            if (EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new Exception(message ?? $"did not expect <{actual}>");
            }
        }

        /// <summary>断言不为空。</summary>
        public static void NotNull(object value, string message = null)
        {
            True(value != null, message ?? "expected not null");
        }

        /// <summary>断言为空。</summary>
        public static void Null(object value, string message = null)
        {
            True(value == null, message ?? "expected null");
        }

        /// <summary>断言抛出指定异常。</summary>
        public static void Throws<TException>(Action action, string message = null) where TException : Exception
        {
            try
            {
                action();
            }
            catch (TException)
            {
                return;
            }
            catch (Exception e)
            {
                throw new Exception(message ?? $"expected {typeof(TException).Name} but was {e.GetType().Name}");
            }

            throw new Exception(message ?? $"expected {typeof(TException).Name} but nothing was thrown");
        }
    }
}
