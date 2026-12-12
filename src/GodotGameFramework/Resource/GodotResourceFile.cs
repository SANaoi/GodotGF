//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using Godot;
using System;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// Godot 文件读取工具（统一 <c>res://</c> / <c>user://</c> 与真实路径的差异）。
    /// </summary>
    /// <remarks>
    /// 三种路径必须区别对待：
    /// <list type="bullet">
    /// <item><c>res://</c> 在编辑器里是真实目录，导出后在 pck 内：只能用 Godot 的 <see cref="Godot.FileAccess"/>；</item>
    /// <item><c>user://</c> 永远是真实目录，可以用 <see cref="Godot.FileAccess"/>，也可以用 System.IO；</item>
    /// <item>普通绝对路径（下载到磁盘的 pck）用 System.IO 更自然。</item>
    /// </list>
    /// 本类把“先试 Godot 虚拟文件系统、再试真实文件系统”的顺序收敛到一处。
    /// </remarks>
    internal static partial class GodotResourceFile
    {
        /// <summary>
        /// 判断文件是否存在（Godot 虚拟文件系统或真实文件系统）。
        /// </summary>
        /// <param name="path">路径。</param>
        /// <returns>是否存在。</returns>
        public static bool Exists(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return false;
            }

            if (Godot.FileAccess.FileExists(path))
            {
                return true;
            }

            if (!PathUtil.IsGodotPath(path) && System.IO.File.Exists(path))
            {
                return true;
            }

            string absolutePath = PathUtil.ToAbsolutePath(path);
            return !string.IsNullOrEmpty(absolutePath) && System.IO.File.Exists(absolutePath);
        }

        /// <summary>
        /// 获取文件大小。
        /// </summary>
        /// <param name="path">路径。</param>
        /// <returns>文件大小（字节）；无法获取时返回 -1。</returns>
        public static long GetLength(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return -1L;
            }

            if (Godot.FileAccess.FileExists(path))
            {
                using (Godot.FileAccess file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read))
                {
                    if (file != null)
                    {
                        return (long)file.GetLength();
                    }
                }
            }

            string absolutePath = PathUtil.ToAbsolutePath(path);
            if (!string.IsNullOrEmpty(absolutePath) && System.IO.File.Exists(absolutePath))
            {
                return new System.IO.FileInfo(absolutePath).Length;
            }

            return -1L;
        }

        /// <summary>
        /// 读取文件的全部字节。
        /// </summary>
        /// <param name="path">路径。</param>
        /// <returns>文件字节；读取失败时返回 null。</returns>
        public static byte[] ReadAllBytes(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            // pck 内的文件（res://）只能走 Godot 的虚拟文件系统。
            if (Godot.FileAccess.FileExists(path))
            {
                try
                {
                    return Godot.FileAccess.GetFileAsBytes(path);
                }
                catch (Exception exception)
                {
                    Log.Error("读取文件 '{0}' 失败：{1}", path, exception.Message);
                    return null;
                }
            }

            string absolutePath = PathUtil.ToAbsolutePath(path);
            if (!string.IsNullOrEmpty(absolutePath) && System.IO.File.Exists(absolutePath))
            {
                try
                {
                    return System.IO.File.ReadAllBytes(absolutePath);
                }
                catch (Exception exception)
                {
                    Log.Error("读取文件 '{0}' 失败：{1}", absolutePath, exception.Message);
                    return null;
                }
            }

            return null;
        }

        /// <summary>
        /// 读取文件开头的若干字节（用于 pck 魔数等结构校验）。
        /// </summary>
        /// <param name="path">路径。</param>
        /// <param name="count">要读取的字节数。</param>
        /// <returns>读到的字节（可能少于 <paramref name="count"/>）；失败返回 null。</returns>
        public static byte[] ReadHead(string path, int count)
        {
            if (string.IsNullOrEmpty(path) || count <= 0)
            {
                return null;
            }

            if (Godot.FileAccess.FileExists(path))
            {
                using (Godot.FileAccess file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read))
                {
                    if (file == null)
                    {
                        return null;
                    }

                    return file.GetBuffer(count);
                }
            }

            string absolutePath = PathUtil.ToAbsolutePath(path);
            if (!string.IsNullOrEmpty(absolutePath) && System.IO.File.Exists(absolutePath))
            {
                byte[] buffer = new byte[count];
                using (System.IO.FileStream stream = System.IO.File.OpenRead(absolutePath))
                {
                    int read = stream.Read(buffer, 0, count);
                    if (read <= 0)
                    {
                        return null;
                    }

                    if (read == count)
                    {
                        return buffer;
                    }

                    byte[] partial = new byte[read];
                    Array.Copy(buffer, partial, read);
                    return partial;
                }
            }

            return null;
        }

        /// <summary>
        /// 拼接 Godot 路径（结果始终使用 <c>/</c>，不会重复斜杠）。
        /// </summary>
        /// <param name="root">根路径。</param>
        /// <param name="relativePath">相对路径。</param>
        /// <returns>拼接后的路径。</returns>
        public static string Combine(string root, string relativePath)
        {
            if (string.IsNullOrEmpty(root))
            {
                return relativePath ?? string.Empty;
            }

            if (string.IsNullOrEmpty(relativePath))
            {
                return root;
            }

            string left = root.EndsWith("/", StringComparison.Ordinal) ? root : root + "/";
            string right = relativePath.StartsWith("/", StringComparison.Ordinal) ? relativePath.Substring(1) : relativePath;
            return left + right;
        }

        /// <summary>
        /// 获取相对路径（用于 <c>GetBinaryPath</c> 的 out 参数）；无法求相对路径时返回原路径。
        /// </summary>
        /// <param name="root">根路径。</param>
        /// <param name="path">路径。</param>
        /// <returns>相对路径。</returns>
        public static string GetRelativePath(string root, string path)
        {
            if (string.IsNullOrEmpty(root) || string.IsNullOrEmpty(path))
            {
                return path;
            }

            string prefix = root.EndsWith("/", StringComparison.Ordinal) ? root : root + "/";
            if (path.StartsWith(prefix, StringComparison.Ordinal))
            {
                return path.Substring(prefix.Length);
            }

            return path;
        }

        /// <summary>
        /// 获取文件的真实绝对路径（用于 System.IO 或外部工具）。
        /// </summary>
        /// <param name="path">路径。</param>
        /// <returns>绝对路径。</returns>
        public static string GetAbsolutePath(string path)
        {
            return PathUtil.ToAbsolutePath(path);
        }
    }
}
