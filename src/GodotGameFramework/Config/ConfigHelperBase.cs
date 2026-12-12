//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.Config;
using Godot;
using System;
using GodotFileAccess = Godot.FileAccess;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 全局配置辅助器基类。
    /// </summary>
    /// <remarks>
    /// 上游是 <c>MonoBehaviour</c>；Godot 的对应物是 <see cref="Node"/>。
    /// 注意这里<b>不</b>继承 <see cref="GameFrameworkComponent"/>：辅助器是组件的“零件”，
    /// 不参与 <see cref="GameEntry"/> 的组件注册（上游同样只是挂成子节点，不是框架组件）。
    /// <para>
    /// 与上游相比只多了一个 Godot 专用入口 <see cref="ReadDataFromFile"/>：
    /// 上游的 <c>ReadData</c> 走 <c>IDataProvider</c> + <c>IResourceManager</c> 加载资源，
    /// 在 Godot 适配层资源系统（Resource/ 模块）落地之前，用这个方法可以直接按路径读文件，
    /// 语义与 <c>ReadData</c> 完全一致（读到内容后转交 <c>ParseData</c>）。
    /// </para>
    /// </remarks>
    public abstract partial class ConfigHelperBase : Node, IDataProviderHelper<IConfigManager>, IConfigHelper
    {
        /// <summary>
        /// 二进制配置资源扩展名。
        /// </summary>
        protected static readonly string BytesAssetExtension = ".bytes";

        /// <summary>
        /// 读取全局配置。
        /// </summary>
        /// <param name="configManager">全局配置管理器。</param>
        /// <param name="configAssetName">全局配置资源名称。</param>
        /// <param name="configAsset">全局配置资源。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否读取全局配置成功。</returns>
        public abstract bool ReadData(IConfigManager configManager, string configAssetName, object configAsset, object userData);

        /// <summary>
        /// 读取全局配置。
        /// </summary>
        /// <param name="configManager">全局配置管理器。</param>
        /// <param name="configAssetName">全局配置资源名称。</param>
        /// <param name="configBytes">全局配置二进制流。</param>
        /// <param name="startIndex">全局配置二进制流的起始位置。</param>
        /// <param name="length">全局配置二进制流的长度。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否读取全局配置成功。</returns>
        public abstract bool ReadData(IConfigManager configManager, string configAssetName, byte[] configBytes, int startIndex, int length, object userData);

        /// <summary>
        /// 解析全局配置。
        /// </summary>
        /// <param name="configManager">全局配置管理器。</param>
        /// <param name="configString">要解析的全局配置字符串。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否解析全局配置成功。</returns>
        public abstract bool ParseData(IConfigManager configManager, string configString, object userData);

        /// <summary>
        /// 解析全局配置。
        /// </summary>
        /// <param name="configManager">全局配置管理器。</param>
        /// <param name="configBytes">要解析的全局配置二进制流。</param>
        /// <param name="startIndex">全局配置二进制流的起始位置。</param>
        /// <param name="length">全局配置二进制流的长度。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否解析全局配置成功。</returns>
        public abstract bool ParseData(IConfigManager configManager, byte[] configBytes, int startIndex, int length, object userData);

        /// <summary>
        /// 释放全局配置资源。
        /// </summary>
        /// <param name="configManager">全局配置管理器。</param>
        /// <param name="configAsset">要释放的全局配置资源。</param>
        public abstract void ReleaseDataAsset(IConfigManager configManager, object configAsset);

        /// <summary>
        /// 按路径读取并解析全局配置（Godot 追加的入口，等价于上游“加载资源 + ReadData”两步）。
        /// </summary>
        /// <param name="configManager">全局配置管理器。</param>
        /// <param name="configFilePath">全局配置文件路径（<c>res://</c>、<c>user://</c> 或绝对路径）。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否读取全局配置成功。</returns>
        public virtual bool ReadDataFromFile(IConfigManager configManager, string configFilePath, object userData)
        {
            if (configManager == null)
            {
                throw new GameFrameworkException("Config manager is invalid.");
            }

            if (string.IsNullOrEmpty(configFilePath))
            {
                Log.Warning("Config file path is invalid.");
                return false;
            }

            // PathUtil 只做“绝对路径 -> res://user://”的归一化；FileAccess 本身两种路径都接受。
            string path = PathUtil.ToGodotPath(configFilePath);
            byte[] bytes = ReadAllBytes(path);
            if (bytes == null)
            {
                return false;
            }

            if (IsBytesAsset(path))
            {
                return ParseData(configManager, bytes, 0, bytes.Length, userData);
            }

            return ParseData(configManager, DecodeText(bytes, 0, bytes.Length), userData);
        }

        /// <summary>
        /// 判断资源名是否为二进制配置。
        /// </summary>
        /// <param name="assetName">资源名或路径。</param>
        /// <returns>是否为二进制配置。</returns>
        protected static bool IsBytesAsset(string assetName)
        {
            return !string.IsNullOrEmpty(assetName) && assetName.EndsWith(BytesAssetExtension, StringComparison.Ordinal);
        }

        /// <summary>
        /// 用 Godot FileAccess 读取整个文件。
        /// </summary>
        /// <param name="path">文件路径。</param>
        /// <returns>文件字节流；读取失败返回 null。</returns>
        protected static byte[] ReadAllBytes(string path)
        {
            if (!GodotFileAccess.FileExists(path))
            {
                Log.Warning("File '{0}' is not exist.", path);
                return null;
            }

            using (GodotFileAccess fileAccess = GodotFileAccess.Open(path, GodotFileAccess.ModeFlags.Read))
            {
                if (fileAccess == null)
                {
                    Log.Warning("Can not open file '{0}' with error '{1}'.", path, GodotFileAccess.GetOpenError());
                    return null;
                }

                return fileAccess.GetBuffer((long)fileAccess.GetLength());
            }
        }

        /// <summary>
        /// 把字节流按 UTF-8 解码为文本，并去掉可能存在的 UTF-8 BOM。
        /// </summary>
        /// <param name="bytes">字节流。</param>
        /// <param name="startIndex">起始位置。</param>
        /// <param name="length">长度。</param>
        /// <returns>解码后的文本。</returns>
        protected static string DecodeText(byte[] bytes, int startIndex, int length)
        {
            if (bytes == null)
            {
                throw new GameFrameworkException("Bytes is invalid.");
            }

            // Godot 的文本资源统一按 UTF-8 处理，带 BOM 的文件（Windows 记事本另存）需要先跳过 BOM，
            // 否则第一行会多出一个不可见字符，导致 "#" 注释判断或首列名称判断失效。
            if (length >= 3 && bytes[startIndex] == 0xEF && bytes[startIndex + 1] == 0xBB && bytes[startIndex + 2] == 0xBF)
            {
                startIndex += 3;
                length -= 3;
            }

            return Utility.Converter.GetString(bytes, startIndex, length);
        }
    }
}
