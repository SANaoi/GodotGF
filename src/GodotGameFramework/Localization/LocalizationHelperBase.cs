//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.Localization;
using Godot;
using System;
using GodotFileAccess = Godot.FileAccess;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 本地化辅助器基类。
    /// </summary>
    /// <remarks>
    /// 上游是 <c>MonoBehaviour</c>；这里继承 <see cref="Node"/>，且<b>不</b>是
    /// <see cref="GameFrameworkComponent"/>（辅助器不参与 <see cref="GameEntry"/> 的组件注册）。
    /// 与上游相比多一个 Godot 专用入口 <see cref="ReadDataFromFile"/>，理由同
    /// <see cref="ConfigHelperBase"/>：资源系统落地前也能直接按路径读字典文件。
    /// </remarks>
    public abstract partial class LocalizationHelperBase : Node, IDataProviderHelper<ILocalizationManager>, ILocalizationHelper
    {
        /// <summary>
        /// 二进制字典资源扩展名。
        /// </summary>
        protected static readonly string BytesAssetExtension = ".bytes";

        /// <summary>
        /// 获取系统语言。
        /// </summary>
        public abstract Language SystemLanguage
        {
            get;
        }

        /// <summary>
        /// 读取字典。
        /// </summary>
        /// <param name="localizationManager">本地化管理器。</param>
        /// <param name="dictionaryAssetName">字典资源名称。</param>
        /// <param name="dictionaryAsset">字典资源。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否读取字典成功。</returns>
        public abstract bool ReadData(ILocalizationManager localizationManager, string dictionaryAssetName, object dictionaryAsset, object userData);

        /// <summary>
        /// 读取字典。
        /// </summary>
        /// <param name="localizationManager">本地化管理器。</param>
        /// <param name="dictionaryAssetName">字典资源名称。</param>
        /// <param name="dictionaryBytes">字典二进制流。</param>
        /// <param name="startIndex">字典二进制流的起始位置。</param>
        /// <param name="length">字典二进制流的长度。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否读取字典成功。</returns>
        public abstract bool ReadData(ILocalizationManager localizationManager, string dictionaryAssetName, byte[] dictionaryBytes, int startIndex, int length, object userData);

        /// <summary>
        /// 解析字典。
        /// </summary>
        /// <param name="localizationManager">本地化管理器。</param>
        /// <param name="dictionaryString">要解析的字典字符串。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否解析字典成功。</returns>
        public abstract bool ParseData(ILocalizationManager localizationManager, string dictionaryString, object userData);

        /// <summary>
        /// 解析字典。
        /// </summary>
        /// <param name="localizationManager">本地化管理器。</param>
        /// <param name="dictionaryBytes">要解析的字典二进制流。</param>
        /// <param name="startIndex">字典二进制流的起始位置。</param>
        /// <param name="length">字典二进制流的长度。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否解析字典成功。</returns>
        public abstract bool ParseData(ILocalizationManager localizationManager, byte[] dictionaryBytes, int startIndex, int length, object userData);

        /// <summary>
        /// 释放字典资源。
        /// </summary>
        /// <param name="localizationManager">本地化管理器。</param>
        /// <param name="dictionaryAsset">要释放的字典资源。</param>
        public abstract void ReleaseDataAsset(ILocalizationManager localizationManager, object dictionaryAsset);

        /// <summary>
        /// 按路径读取并解析字典（Godot 追加的入口）。
        /// </summary>
        /// <param name="localizationManager">本地化管理器。</param>
        /// <param name="dictionaryFilePath">字典文件路径（<c>res://</c>、<c>user://</c> 或绝对路径）。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否读取字典成功。</returns>
        public virtual bool ReadDataFromFile(ILocalizationManager localizationManager, string dictionaryFilePath, object userData)
        {
            if (localizationManager == null)
            {
                throw new GameFrameworkException("Localization manager is invalid.");
            }

            if (string.IsNullOrEmpty(dictionaryFilePath))
            {
                Log.Warning("Dictionary file path is invalid.");
                return false;
            }

            string path = PathUtil.ToGodotPath(dictionaryFilePath);
            byte[] bytes = ReadAllBytes(path);
            if (bytes == null)
            {
                return false;
            }

            if (IsBytesAsset(path))
            {
                return ParseData(localizationManager, bytes, 0, bytes.Length, userData);
            }

            return ParseData(localizationManager, DecodeText(bytes, 0, bytes.Length), userData);
        }

        /// <summary>
        /// 判断资源名是否为二进制字典。
        /// </summary>
        /// <param name="assetName">资源名或路径。</param>
        /// <returns>是否为二进制字典。</returns>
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
        /// 把字节流按 UTF-8 解码为文本，并跳过可能存在的 UTF-8 BOM。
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

            if (length >= 3 && bytes[startIndex] == 0xEF && bytes[startIndex + 1] == 0xBB && bytes[startIndex + 2] == 0xBF)
            {
                startIndex += 3;
                length -= 3;
            }

            return Utility.Converter.GetString(bytes, startIndex, length);
        }
    }
}
