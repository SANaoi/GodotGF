//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.FileSystem;
using System;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 默认文件系统辅助器。
    /// </summary>
    /// <remarks>
    /// 上游在这里只区分“安卓 jar 内资产”和“普通文件”两种来源：
    /// <list type="bullet">
    /// <item>普通文件 → 核心库的 <see cref="CommonFileSystemStream"/>（<c>System.IO.FileStream</c>）；</item>
    /// <item>安卓 → <c>AndroidFileSystemStream</c>（走 AssetManager）。</item>
    /// </list>
    /// Godot 里没有 AssetManager，取而代之的是两套路径语义：
    /// <list type="bullet">
    /// <item><c>res://</c>：导出后位于 pck 内，只能用 <c>Godot.FileAccess</c> 读取；</item>
    /// <item><c>user://</c>（以及绝对路径）：是真实目录，但 <c>res://</c> 出现在同一份配置文件里时也必须能读写。</item>
    /// </list>
    /// 因此按路径前缀分派：Godot 虚拟路径交给 <see cref="GodotFileSystemStream"/>，其余仍走核心库的通用实现。
    /// 这样“文件系统”本身的格式、头部、碎片整理逻辑都仍然由核心库负责，适配层只是换了底层字节流。
    /// </remarks>
    public partial class DefaultFileSystemHelper : FileSystemHelperBase
    {
        private const string AndroidFileSystemPrefixString = "jar:";
        private const string AndroidAssetSplitFlag = "!/assets/";

        /// <summary>
        /// 创建文件系统流。
        /// </summary>
        /// <param name="fullPath">要加载的文件系统的完整路径。</param>
        /// <param name="access">要加载的文件系统的访问方式。</param>
        /// <param name="createNew">是否创建新的文件系统流。</param>
        /// <returns>创建的文件系统流。</returns>
        public override FileSystemStream CreateFileSystemStream(string fullPath, FileSystemAccess access, bool createNew)
        {
            if (string.IsNullOrEmpty(fullPath))
            {
                throw new GameFrameworkException("Full path is invalid.");
            }

            string path = fullPath;
            if (path.StartsWith(AndroidFileSystemPrefixString, StringComparison.Ordinal))
            {
                // 兼容从 Unity 工程照搬过来的配置：jar:file:///...!/assets/game.dat 在 Godot 中就是 res://game.dat。
                path = ConvertAndroidPathToGodotPath(path);
            }

            if (PathUtil.IsGodotPath(path))
            {
                return new GodotFileSystemStream(path, access, createNew);
            }

            // 纯文件系统路径：直接复用核心库实现，行为与上游完全一致（FileShare.Read 等细节都相同）。
            return new CommonFileSystemStream(path, access, createNew);
        }

        private static string ConvertAndroidPathToGodotPath(string fullPath)
        {
            int position = fullPath.LastIndexOf(AndroidAssetSplitFlag, StringComparison.Ordinal);
            if (position < 0)
            {
                throw new GameFrameworkException(Utility.Text.Format("Can not find split flag in full path '{0}'.", fullPath));
            }

            string assetPath = fullPath.Substring(position + AndroidAssetSplitFlag.Length);
            return "res://" + assetPath;
        }
    }
}
