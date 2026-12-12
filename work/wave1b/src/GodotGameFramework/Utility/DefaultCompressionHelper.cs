//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using System.IO;
using System.IO.Compression;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 默认压缩解压缩辅助器。
    /// </summary>
    /// <remarks>
    /// 上游依赖 ICSharpCode.SharpZipLib 的 GZip 实现。
    /// 本移植改用 BCL 自带的 <see cref="GZipStream"/>，格式完全兼容（同为 gzip 容器），
    /// 好处是少一个二进制依赖，且 Godot 各导出平台都能用。
    /// </remarks>
    public class DefaultCompressionHelper : Utility.Compression.ICompressionHelper
    {
        /// <summary>
        /// 压缩数据。
        /// </summary>
        /// <param name="bytes">要压缩的数据的二进制流。</param>
        /// <param name="offset">要压缩的数据的二进制流的偏移。</param>
        /// <param name="length">要压缩的数据的二进制流的长度。</param>
        /// <param name="compressedStream">压缩后的数据的二进制流。</param>
        /// <returns>是否压缩数据成功。</returns>
        public bool Compress(byte[] bytes, int offset, int length, Stream compressedStream)
        {
            if (bytes == null || compressedStream == null)
            {
                return false;
            }

            using (GZipStream gZipStream = new GZipStream(compressedStream, CompressionMode.Compress, true))
            {
                gZipStream.Write(bytes, offset, length);
            }

            return true;
        }

        /// <summary>
        /// 压缩数据。
        /// </summary>
        /// <param name="stream">要压缩的数据的二进制流。</param>
        /// <param name="compressedStream">压缩后的数据的二进制流。</param>
        /// <returns>是否压缩数据成功。</returns>
        public bool Compress(Stream stream, Stream compressedStream)
        {
            if (stream == null || compressedStream == null)
            {
                return false;
            }

            using (GZipStream gZipStream = new GZipStream(compressedStream, CompressionMode.Compress, true))
            {
                stream.CopyTo(gZipStream);
            }

            return true;
        }

        /// <summary>
        /// 解压缩数据。
        /// </summary>
        /// <param name="bytes">要解压缩的数据的二进制流。</param>
        /// <param name="offset">要解压缩的数据的二进制流的偏移。</param>
        /// <param name="length">要解压缩的数据的二进制流的长度。</param>
        /// <param name="decompressedStream">解压缩后的数据的二进制流。</param>
        /// <returns>是否解压缩数据成功。</returns>
        public bool Decompress(byte[] bytes, int offset, int length, Stream decompressedStream)
        {
            if (bytes == null || decompressedStream == null)
            {
                return false;
            }

            using (MemoryStream memoryStream = new MemoryStream(bytes, offset, length))
            using (GZipStream gZipStream = new GZipStream(memoryStream, CompressionMode.Decompress))
            {
                gZipStream.CopyTo(decompressedStream);
            }

            return true;
        }

        /// <summary>
        /// 解压缩数据。
        /// </summary>
        /// <param name="stream">要解压缩的数据的二进制流。</param>
        /// <param name="decompressedStream">解压缩后的数据的二进制流。</param>
        /// <returns>是否解压缩数据成功。</returns>
        public bool Decompress(Stream stream, Stream decompressedStream)
        {
            if (stream == null || decompressedStream == null)
            {
                return false;
            }

            using (GZipStream gZipStream = new GZipStream(stream, CompressionMode.Decompress, true))
            {
                gZipStream.CopyTo(decompressedStream);
            }

            return true;
        }
    }
}
