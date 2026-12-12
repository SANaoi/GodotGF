//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using System;
using System.IO;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 数据表二进制流的“行长度前缀”编码方式。
    /// </summary>
    public enum DataTableBinaryFormat
    {
        /// <summary>
        /// 自动识别（默认）：先按 7 bit 变长编码试解析，失败再按 32 位定长编码试解析。
        /// </summary>
        Auto = 0,

        /// <summary>
        /// 7 bit 变长编码（上游 <c>BinaryWriter.Write7BitEncodedInt32</c> 的写法）。
        /// </summary>
        SevenBitEncoded = 1,

        /// <summary>
        /// 32 位小端定长编码（<c>BinaryWriter.Write(int)</c> 的写法）。
        /// </summary>
        Int32 = 2,
    }

    /// <summary>
    /// 数据表二进制流的分帧与编解码。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 上游 <c>.bytes</c> 的布局（来自 <c>DataTableGenerator</c> + <c>DefaultDataTableHelper</c>）是
    /// “一行一个长度前缀”的重复结构，<b>没有</b>行数 / 列数 / 字符串池头：
    /// </para>
    /// <code>
    /// 重复到文件结束：
    ///     行长度（7 bit 变长整数，或 32 位小端定长整数）
    ///     行内容（行长度个字节，由生成的 DRxxx.ParseDataRow(byte[]...) 解析）
    /// </code>
    /// <para>
    /// 行内容本身（生成的代码决定）大致是：Id（7 bit 变长整数）、各字段（int/uint/long/ulong 用 7 bit 变长，
    /// string 用 7 bit 长度前缀 + UTF-8，其余用 <see cref="BinaryWriter"/> 的定长写法，数组是“32 位元素个数 + 元素”）。
    /// </para>
    /// <para>
    /// 为什么保留两种长度前缀：上游运行时（<c>DefaultDataTableHelper</c>）读的是 7 bit 变长，
    /// 而本仓库 <c>ref/RE_BA</c> 里那份 <c>DataTableProcessor</c> 写的是 32 位定长（工具与运行时不匹配），
    /// 所以这里提供显式选择 + 自动识别，两种历史数据都能读。
    /// </para>
    /// </remarks>
    public static class DataTableBinary
    {
        /// <summary>
        /// 读取 7 bit 变长编码的 32 位有符号整数。
        /// </summary>
        /// <param name="bytes">字节流。</param>
        /// <param name="startIndex">字节流起始位置（切片起点）。</param>
        /// <param name="length">字节流长度。</param>
        /// <param name="position">当前相对位置；读取成功后前移到下一个字段。</param>
        /// <returns>读取的整数。</returns>
        public static int ReadSevenBitEncodedInt32(byte[] bytes, int startIndex, int length, ref int position)
        {
            int value = 0;
            int shift = 0;
            while (true)
            {
                if (position >= length)
                {
                    throw new GameFrameworkException("Data table bytes is truncated while reading 7 bit encoded int.");
                }

                if (shift >= 35)
                {
                    throw new GameFrameworkException("7 bit encoded int is invalid.");
                }

                byte b = bytes[startIndex + position];
                position++;
                value |= (b & 0x7F) << shift;
                shift += 7;
                if ((b & 0x80) == 0)
                {
                    return value;
                }
            }
        }

        /// <summary>
        /// 读取 32 位小端整数。
        /// </summary>
        /// <param name="bytes">字节流。</param>
        /// <param name="startIndex">字节流起始位置（切片起点）。</param>
        /// <param name="length">字节流长度。</param>
        /// <param name="position">当前相对位置；读取成功后前移 4 字节。</param>
        /// <returns>读取的整数。</returns>
        public static int ReadInt32(byte[] bytes, int startIndex, int length, ref int position)
        {
            if (position + 4 > length)
            {
                throw new GameFrameworkException("Data table bytes is truncated while reading 32 bit int.");
            }

            int offset = startIndex + position;
            position += 4;
            return bytes[offset] | (bytes[offset + 1] << 8) | (bytes[offset + 2] << 16) | (bytes[offset + 3] << 24);
        }

        /// <summary>
        /// 计算某个长度值在指定编码下的前缀字节数。
        /// </summary>
        /// <param name="value">长度值。</param>
        /// <param name="format">编码方式。</param>
        /// <returns>前缀字节数。</returns>
        public static int GetLengthPrefixSize(int value, DataTableBinaryFormat format)
        {
            if (format == DataTableBinaryFormat.Int32)
            {
                return 4;
            }

            int size = 1;
            uint remaining = (uint)value;
            while (remaining >= 0x80)
            {
                remaining >>= 7;
                size++;
            }

            return size;
        }

        /// <summary>
        /// 把长度值写入目标缓冲区。
        /// </summary>
        /// <param name="buffer">目标缓冲区。</param>
        /// <param name="offset">写入位置。</param>
        /// <param name="value">长度值。</param>
        /// <param name="format">编码方式。</param>
        /// <returns>写入的字节数。</returns>
        public static int WriteLength(byte[] buffer, int offset, int value, DataTableBinaryFormat format)
        {
            if (buffer == null)
            {
                throw new GameFrameworkException("Buffer is invalid.");
            }

            if (format == DataTableBinaryFormat.Int32)
            {
                buffer[offset] = (byte)value;
                buffer[offset + 1] = (byte)(value >> 8);
                buffer[offset + 2] = (byte)(value >> 16);
                buffer[offset + 3] = (byte)(value >> 24);
                return 4;
            }

            uint remaining = (uint)value;
            int position = offset;
            while (remaining >= 0x80)
            {
                buffer[position++] = (byte)(remaining | 0x80);
                remaining >>= 7;
            }

            buffer[position++] = (byte)remaining;
            return position - offset;
        }

        /// <summary>
        /// 按指定编码把一行写进 <see cref="BinaryWriter"/>（供 Godot 侧的数据表导出工具使用）。
        /// </summary>
        /// <param name="binaryWriter">目标二进制流。</param>
        /// <param name="rowBytes">行内容字节流。</param>
        /// <param name="format">编码方式（不可为 <see cref="DataTableBinaryFormat.Auto"/>）。</param>
        public static void WriteRow(BinaryWriter binaryWriter, byte[] rowBytes, DataTableBinaryFormat format)
        {
            if (binaryWriter == null)
            {
                throw new GameFrameworkException("Binary writer is invalid.");
            }

            if (rowBytes == null)
            {
                throw new GameFrameworkException("Row bytes is invalid.");
            }

            if (format == DataTableBinaryFormat.Auto)
            {
                throw new GameFrameworkException("You must specify a concrete data table binary format when writing.");
            }

            if (format == DataTableBinaryFormat.Int32)
            {
                binaryWriter.Write(rowBytes.Length);
            }
            else
            {
                uint remaining = (uint)rowBytes.Length;
                while (remaining >= 0x80)
                {
                    binaryWriter.Write((byte)(remaining | 0x80));
                    remaining >>= 7;
                }

                binaryWriter.Write((byte)remaining);
            }

            binaryWriter.Write(rowBytes);
        }

        /// <summary>
        /// 试解析整个缓冲区的分帧结构（不写入任何数据表行）。
        /// </summary>
        /// <param name="bytes">字节流。</param>
        /// <param name="startIndex">起始位置。</param>
        /// <param name="length">长度。</param>
        /// <param name="format">编码方式（不可为 <see cref="DataTableBinaryFormat.Auto"/>）。</param>
        /// <param name="rowCount">解析到的行数。</param>
        /// <returns>分帧结构是否恰好覆盖整个缓冲区。</returns>
        public static bool TryMeasure(byte[] bytes, int startIndex, int length, DataTableBinaryFormat format, out int rowCount)
        {
            rowCount = 0;
            if (bytes == null || startIndex < 0 || length < 0 || startIndex + length > bytes.Length)
            {
                return false;
            }

            if (format == DataTableBinaryFormat.Auto)
            {
                return false;
            }

            try
            {
                int position = 0;
                while (position < length)
                {
                    int rowLength = format == DataTableBinaryFormat.Int32
                        ? ReadInt32(bytes, startIndex, length, ref position)
                        : ReadSevenBitEncodedInt32(bytes, startIndex, length, ref position);

                    if (rowLength < 0 || position + rowLength > length)
                    {
                        return false;
                    }

                    position += rowLength;
                    rowCount++;
                }

                return position == length;
            }
            catch (GameFrameworkException)
            {
                return false;
            }
        }

        /// <summary>
        /// 自动识别行长度前缀的编码方式。
        /// </summary>
        /// <param name="bytes">字节流。</param>
        /// <param name="startIndex">起始位置。</param>
        /// <param name="length">长度。</param>
        /// <returns>识别出的编码方式（只会返回 7 bit 或 32 位定长）。</returns>
        /// <exception cref="GameFrameworkException">两种编码都无法覆盖整个缓冲区。</exception>
        public static DataTableBinaryFormat DetectFormat(byte[] bytes, int startIndex, int length)
        {
            // 先按上游运行时的 7 bit 变长编码试；两种编码都可能“恰好”成功时以 7 bit 为准（与上游一致）。
            if (TryMeasure(bytes, startIndex, length, DataTableBinaryFormat.SevenBitEncoded, out _))
            {
                return DataTableBinaryFormat.SevenBitEncoded;
            }

            if (TryMeasure(bytes, startIndex, length, DataTableBinaryFormat.Int32, out _))
            {
                return DataTableBinaryFormat.Int32;
            }

            throw new GameFrameworkException("Can not detect data table binary format, bytes may be corrupted.");
        }

        /// <summary>
        /// 尝试读取下一行（不解析行内容）。
        /// </summary>
        /// <param name="bytes">字节流。</param>
        /// <param name="startIndex">起始位置。</param>
        /// <param name="length">长度。</param>
        /// <param name="position">当前相对位置；读取成功后前移到下一行开头。</param>
        /// <param name="format">编码方式。</param>
        /// <param name="rowOffset">行内容在 <paramref name="bytes"/> 中的绝对起始位置。</param>
        /// <param name="rowLength">行内容长度。</param>
        /// <returns>是否读到了一行；返回 false 表示已到末尾。</returns>
        public static bool TryNextRow(byte[] bytes, int startIndex, int length, ref int position, DataTableBinaryFormat format, out int rowOffset, out int rowLength)
        {
            rowOffset = 0;
            rowLength = 0;

            if (position >= length)
            {
                return false;
            }

            if (format == DataTableBinaryFormat.Auto)
            {
                throw new GameFrameworkException("You must specify a concrete data table binary format.");
            }

            rowLength = format == DataTableBinaryFormat.Int32
                ? ReadInt32(bytes, startIndex, length, ref position)
                : ReadSevenBitEncodedInt32(bytes, startIndex, length, ref position);

            if (rowLength < 0 || position + rowLength > length)
            {
                throw new GameFrameworkException(Utility.Text.Format("Data table row length '{0}' is out of range.", rowLength.ToString()));
            }

            rowOffset = startIndex + position;
            position += rowLength;
            return true;
        }
    }
}
