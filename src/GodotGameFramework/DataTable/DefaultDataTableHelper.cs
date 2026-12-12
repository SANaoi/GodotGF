//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.DataTable;
using GameFramework.Resource;
using Godot;
using System;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 默认数据表辅助器。
    /// </summary>
    /// <remarks>
    /// 二进制解析逻辑与上游 <c>UnityGameFramework.Runtime.DefaultDataTableHelper</c> 一致：
    /// 循环“读行长度 → 把该行交给 <see cref="DataTableBase.AddDataRow(byte[], int, int, object)"/>”，
    /// 行内容由生成的 <c>DRxxx.ParseDataRow(byte[], int, int, object)</c> 解析。
    /// 差别只有两点：
    /// 1. 行长度前缀支持 7 bit 变长（上游运行时）与 32 位定长（本仓库 ref 里那份生成工具）两种，
    ///    默认 <see cref="DataTableBinaryFormat.Auto"/> 自动识别，见 <see cref="DataTableBinary"/>；
    /// 2. 多了 <see cref="DataTableHelperBase.ReadDataFromFile"/>，可直接按路径读表。
    /// </remarks>
    public partial class DefaultDataTableHelper : DataTableHelperBase
    {
        private static readonly char[] LineSplitSeparators = new char[] { '\r', '\n' };

        /// <summary>
        /// 行长度前缀的编码方式，默认自动识别。
        /// </summary>
        public DataTableBinaryFormat RowLengthFormat { get; set; } = DataTableBinaryFormat.Auto;

        /// <summary>
        /// 读取数据表。
        /// </summary>
        /// <param name="dataTable">数据表。</param>
        /// <param name="dataTableAssetName">数据表资源名称。</param>
        /// <param name="dataTableAsset">数据表资源。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否读取数据表成功。</returns>
        public override bool ReadData(DataTableBase dataTable, string dataTableAssetName, object dataTableAsset, object userData)
        {
            if (dataTableAsset is byte[] dataTableBytes)
            {
                return IsBytesAsset(dataTableAssetName)
                    ? dataTable.ParseData(dataTableBytes, userData)
                    : dataTable.ParseData(DecodeText(dataTableBytes, 0, dataTableBytes.Length), userData);
            }

            if (dataTableAsset is string dataTableString)
            {
                return dataTable.ParseData(dataTableString, userData);
            }

            Log.Warning("Data table asset '{0}' is invalid.", dataTableAssetName);
            return false;
        }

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
        public override bool ReadData(DataTableBase dataTable, string dataTableAssetName, byte[] dataTableBytes, int startIndex, int length, object userData)
        {
            if (IsBytesAsset(dataTableAssetName))
            {
                return dataTable.ParseData(dataTableBytes, startIndex, length, userData);
            }

            return dataTable.ParseData(DecodeText(dataTableBytes, startIndex, length), userData);
        }

        /// <summary>
        /// 解析数据表。
        /// </summary>
        /// <param name="dataTable">数据表。</param>
        /// <param name="dataTableString">要解析的数据表字符串。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否解析数据表成功。</returns>
        public override bool ParseData(DataTableBase dataTable, string dataTableString, object userData)
        {
            return ParseDataTableText(dataTable, dataTableString, userData);
        }

        /// <summary>
        /// 解析数据表文本（纯逻辑，静态版本，便于在没有 Godot 运行时的环境下测试）。
        /// </summary>
        /// <param name="dataTable">数据表。</param>
        /// <param name="dataTableString">要解析的数据表字符串。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否解析数据表成功。</returns>
        public static bool ParseDataTableText(DataTableBase dataTable, string dataTableString, object userData)
        {
            if (dataTable == null)
            {
                throw new GameFrameworkException("Data table is invalid.");
            }

            if (dataTableString == null)
            {
                throw new GameFrameworkException("Data table string is invalid.");
            }

            try
            {
                string[] lines = dataTableString.Split(LineSplitSeparators, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < lines.Length; i++)
                {
                    string dataRowString = lines[i];
                    if (dataRowString.Length > 0 && dataRowString[0] == '#')
                    {
                        continue;
                    }

                    if (!dataTable.AddDataRow(dataRowString, userData))
                    {
                        Log.Warning("Can not parse data row string '{0}'.", dataRowString);
                        return false;
                    }
                }

                return true;
            }
            catch (Exception exception)
            {
                Log.Warning("Can not parse data table string with exception '{0}'.", exception);
                return false;
            }
        }

        /// <summary>
        /// 解析数据表。
        /// </summary>
        /// <param name="dataTable">数据表。</param>
        /// <param name="dataTableBytes">要解析的数据表二进制流。</param>
        /// <param name="startIndex">数据表二进制流的起始位置。</param>
        /// <param name="length">数据表二进制流的长度。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否解析数据表成功。</returns>
        public override bool ParseData(DataTableBase dataTable, byte[] dataTableBytes, int startIndex, int length, object userData)
        {
            return ParseDataTableBytes(dataTable, dataTableBytes, startIndex, length, RowLengthFormat, userData);
        }

        /// <summary>
        /// 解析数据表二进制流（纯逻辑，静态版本，便于在没有 Godot 运行时的环境下测试）。
        /// </summary>
        /// <param name="dataTable">数据表。</param>
        /// <param name="dataTableBytes">要解析的数据表二进制流。</param>
        /// <param name="startIndex">数据表二进制流的起始位置。</param>
        /// <param name="length">数据表二进制流的长度。</param>
        /// <param name="format">行长度前缀编码方式。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否解析数据表成功。</returns>
        public static bool ParseDataTableBytes(DataTableBase dataTable, byte[] dataTableBytes, int startIndex, int length, DataTableBinaryFormat format, object userData)
        {
            if (dataTable == null)
            {
                throw new GameFrameworkException("Data table is invalid.");
            }

            if (dataTableBytes == null)
            {
                throw new GameFrameworkException("Data table bytes is invalid.");
            }

            try
            {
                DataTableBinaryFormat binaryFormat = format == DataTableBinaryFormat.Auto
                    ? DataTableBinary.DetectFormat(dataTableBytes, startIndex, length)
                    : format;

                int position = 0;
                while (position < length)
                {
                    if (!DataTableBinary.TryNextRow(dataTableBytes, startIndex, length, ref position, binaryFormat, out int rowOffset, out int rowLength))
                    {
                        break;
                    }

                    // 注意：这里把“整个字节数组 + 绝对偏移”传下去（与上游一致），
                    // 生成的 ParseDataRow 会用 new MemoryStream(dataRowBytes, startIndex, length) 切片。
                    if (!dataTable.AddDataRow(dataTableBytes, rowOffset, rowLength, userData))
                    {
                        Log.Warning("Can not parse data row bytes.");
                        return false;
                    }
                }

                if (position != length)
                {
                    Log.Warning("Can not parse data table bytes, trailing bytes are not a complete row.");
                    return false;
                }

                return true;
            }
            catch (Exception exception)
            {
                Log.Warning("Can not parse data table bytes with exception '{0}'.", exception);
                return false;
            }
        }

        /// <summary>
        /// 释放数据表资源。
        /// </summary>
        /// <param name="dataTable">数据表。</param>
        /// <param name="dataTableAsset">要释放的数据表资源。</param>
        public override void ReleaseDataAsset(DataTableBase dataTable, object dataTableAsset)
        {
            if (dataTableAsset == null)
            {
                return;
            }

            IResourceManager resourceManager = GameFrameworkEntry.GetModule<IResourceManager>();
            if (resourceManager != null)
            {
                resourceManager.UnloadAsset(dataTableAsset);
            }
        }
    }
}
