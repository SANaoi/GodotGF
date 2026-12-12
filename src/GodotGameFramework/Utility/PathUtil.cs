//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using Godot;
using System.IO;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// Godot 路径工具。
    /// </summary>
    /// <remarks>
    /// 上游（Unity）到处直接使用操作系统路径；Godot 引入了 <c>res://</c> 与 <c>user://</c> 虚拟路径，
    /// 其中 <c>res://</c> 在编辑器里是一个真实目录、导出后是 pck 内的虚拟路径。
    /// 本类把这些差异收敛到一处：
    /// <list type="bullet">
    /// <item><see cref="ToAbsolutePath"/>：给只能用真实路径的 API（如 System.IO）用；</item>
    /// <item><see cref="ToGodotPath"/>：给 Godot 的 ResourceLoader / FileAccess 用。</item>
    /// </list>
    /// </remarks>
    public static class PathUtil
    {
        /// <summary>
        /// 是否为 Godot 虚拟路径（res://、user://）。
        /// </summary>
        /// <param name="path">路径。</param>
        /// <returns>是否为虚拟路径。</returns>
        public static bool IsGodotPath(string path)
        {
            return !string.IsNullOrEmpty(path)
                && (path.StartsWith("res://", System.StringComparison.Ordinal)
                    || path.StartsWith("user://", System.StringComparison.Ordinal));
        }

        /// <summary>
        /// 将 Godot 路径转换为绝对文件系统路径；普通路径原样返回。
        /// </summary>
        /// <param name="path">路径。</param>
        /// <returns>绝对路径。</returns>
        public static string ToAbsolutePath(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return path;
            }

            if (!IsGodotPath(path))
            {
                return path;
            }

            return ProjectSettings.GlobalizePath(path);
        }

        /// <summary>
        /// 将绝对路径转换为 Godot 路径（尽量）；普通路径原样返回。
        /// </summary>
        /// <param name="path">路径。</param>
        /// <returns>Godot 路径。</returns>
        public static string ToGodotPath(string path)
        {
            if (string.IsNullOrEmpty(path) || IsGodotPath(path))
            {
                return path;
            }

            string normalized = Utility.Path.GetRegularPath(path);
            string resourceRoot = Utility.Path.GetRegularPath(ProjectSettings.GlobalizePath("res://"));
            if (!resourceRoot.EndsWith("/"))
            {
                resourceRoot += "/";
            }

            if (normalized.StartsWith(resourceRoot, System.StringComparison.Ordinal))
            {
                return "res://" + normalized.Substring(resourceRoot.Length);
            }

            string userRoot = Utility.Path.GetRegularPath(ProjectSettings.GlobalizePath("user://"));
            if (!userRoot.EndsWith("/"))
            {
                userRoot += "/";
            }

            if (normalized.StartsWith(userRoot, System.StringComparison.Ordinal))
            {
                return "user://" + normalized.Substring(userRoot.Length);
            }

            return path;
        }

        /// <summary>
        /// 获取只读根目录（对应上游 <c>ReadOnlyPath</c>），默认 <c>res://</c>。
        /// </summary>
        /// <returns>只读根目录。</returns>
        public static string ReadOnlyPath
        {
            get
            {
                return "res://";
            }
        }

        /// <summary>
        /// 获取可读写根目录（对应上游 <c>ReadWritePath</c>），默认 <c>user://</c>。
        /// </summary>
        /// <returns>可读写根目录。</returns>
        public static string ReadWritePath
        {
            get
            {
                return "user://";
            }
        }

        /// <summary>
        /// 确保目录存在（仅对真实文件系统路径与 user:// 有效）。
        /// </summary>
        /// <param name="directory">目录。</param>
        /// <returns>是否成功。</returns>
        public static bool EnsureDirectory(string directory)
        {
            if (string.IsNullOrEmpty(directory))
            {
                return false;
            }

            if (IsGodotPath(directory))
            {
                if (!directory.StartsWith("user://", System.StringComparison.Ordinal))
                {
                    // res:// 在导出后是只读的 pck，不创建目录。
                    return false;
                }

                return DirAccess.MakeDirRecursiveAbsolute(directory) == Error.Ok;
            }

            Directory.CreateDirectory(directory);
            return true;
        }
    }
}
