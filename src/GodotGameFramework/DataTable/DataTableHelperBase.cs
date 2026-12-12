//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.DataTable;
using Godot;
using System;
using GodotFileAccess = Godot.FileAccess;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 数据表辅助器基类。
    /// </summary>
    /// <remarks>
    /// 上游是 <c>MonoBehaviour</c>；这里继承 <see cref="Node"/>，且<b>不</b>是
    /// <see cref="GameFrameworkComponent"/>（辅助器不参与 <see cref="GameEntry"/> 的组件注册）。
    /// 与上游相比多一个 Godot 专用入口 <see cref="ReadDataFromFile"/>：资源系统落地前也能直接按路径读表。
    /// </remarks>
    public abstract partial class DataTableHelperBase : Node, IDataProviderHelper<DataTableBase>, IDataTableHelper
    {
        /// <summary>
        /// 二进制数据表资源扩展名。
        /// </summary>
        protected static readonly string BytesAssetExtension = ".bytes";

        /// <summary>
        /// 读取数据表。
        /// </summary>
        /// <param name="dataTable">数据表。</param>
        /// <param name="dataTableAssetName">数据表资源名称。</param>
        /// <param name="dataTableAsset">数据表资源。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否读取数据表成功。</returns>
        public abstract bool ReadData(DataTableBase dataTable, string dataTableAssetName, object dataTableAsset, object userData);

        /// <summary>
        /// 读取数据表。
        /// </summary>
        /// <param name="dataTable">数据表。</param>
        /// <param name="dataTableAssetName">数据表资源名称。</param>
        /// <param name="dataTableBytes">数据表二进制流。</param>
        /// <param name="startIndex">数据表二进制流的起始位置。</param>
        /// <param name="length">数据表二进制流的长度。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否读取数据表成功。</returns>
        public abstract bool ReadData(DataTableBase dataTable, string dataTableAssetName, byte[] dataTableBytes, int startIndex, int length, object userData);

        /// <summary>
        /// 解析数据表。
        /// </summary>
        /// <param name="dataTable">数据表。</param>
        /// <param name="dataTableString">要解析的数据表字符串。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否解析数据表成功。</returns>
        public abstract bool ParseData(DataTableBase dataTable, string dataTableString, object userData);

        /// <summary>
        /// 解析数据表。
        /// </summary>
        /// <param name="dataTable">数据表。</param>
        /// <param name="dataTableBytes">要解析的数据表二进制流。</param>
        /// <param name="startIndex">数据表二进制流的起始位置。</param>
        /// <param name="length">数据表二进制流的长度。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否解析数据表成功。</returns>
        public abstract bool ParseData(DataTableBase dataTable, byte[] dataTableBytes, int startIndex, int length, object userData);

        /// <summary>
        /// 释放数据表资源。
        /// </summary>
        /// <param name="dataTable">数据表。</param>
        /// <param name="dataTableAsset">要释放的数据表资源。</param>
        public abstract void ReleaseDataAsset(DataTableBase dataTable, object dataTableAsset);

        /// <summary>
        /// 按路径读取并解析数据表（Godot 追加的入口）。
        /// </summary>
        /// <param name="dataTable">数据表。</param>
        /// <param name="dataTableFilePath">数据表文件路径（<c>res://</c>、<c>user://</c> 或绝对路径）。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否读取数据表成功。</returns>
        public virtual bool ReadDataFromFile(DataTableBase dataTable, string dataTableFilePath, object userData)
        {
            if (dataTable == null)
            {
                throw new GameFrameworkException("Data table is invalid.");
            }

            if (string.IsNullOrEmpty(dataTableFilePath))
            {
                Log.Warning("Data table file path is invalid.");
                return false;
            }

            string path = PathUtil.ToGodotPath(dataTableFilePath);
            if (!GodotFileAccess.FileExists(path))
            {
                Log.Warning("Data table file '{0}' is not exist.", path);
                return false;
            }

            byte[] bytes;
            using (GodotFileAccess fileAccess = GodotFileAccess.Open(path, GodotFileAccess.ModeFlags.Read))
            {
                if (fileAccess == null)
                {
                    Log.Warning("Can not open data table file '{0}' with error '{1}'.", path, GodotFileAccess.GetOpenError());
                    return false;
                }

                bytes = fileAccess.GetBuffer((long)fileAccess.GetLength());
            }

            if (IsBytesAsset(path))
            {
                return ParseData(dataTable, bytes, 0, bytes.Length, userData);
            }

            return ParseData(dataTable, DecodeText(bytes, 0, bytes.Length), userData);
        }

        /// <summary>
        /// 判断资源名是否为二进制数据表。
        /// </summary>
        /// <param name="assetName">资源名或路径。</param>
        /// <returns>是否为二进制数据表。</returns>
        protected static bool IsBytesAsset(string assetName)
        {
            return !string.IsNullOrEmpty(assetName) && assetName.EndsWith(BytesAssetExtension, StringComparison.Ordinal);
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
