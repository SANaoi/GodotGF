//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.FileSystem;
using Godot;
using System;
using System.IO;
using GodotFileAccess = Godot.FileAccess;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// Godot 文件系统流。
    /// </summary>
    /// <remarks>
    /// 核心库的 <see cref="FileSystemStream"/> 要求一个“可随机读写、可设长度”的字节流，
    /// 上游为此提供了 <c>CommonFileSystemStream</c>（<c>System.IO.FileStream</c>）与安卓专用的
    /// <c>AndroidFileSystemStream</c>。Godot 的差异在于 <c>res://</c> 导出后在 pck 内、
    /// 只能通过 <c>Godot.FileAccess</c> 访问，因此这里做一个等价适配：
    /// <list type="bullet">
    /// <item>位置/长度/随机定位 → <c>GetPosition / GetLength / Seek / SeekEnd</c>；</item>
    /// <item>设置长度 → <c>Resize</c>；</item>
    /// <item>按块读写 → <c>GetBuffer / StoreBuffer</c>，避免逐字节调用跨 native 边界。</item>
    /// </list>
    /// 注意：本类只处理 Godot 虚拟路径（res://、user://）。真实文件系统路径请继续用核心库的
    /// <see cref="CommonFileSystemStream"/>，那里 <c>FileStream</c> 的语义更完整（文件共享、异常类型等）。
    /// </remarks>
    public sealed class GodotFileSystemStream : FileSystemStream, IDisposable
    {
        private readonly GodotFileAccess m_FileAccess;
        private bool m_Closed;

        /// <summary>
        /// 初始化 Godot 文件系统流的新实例。
        /// </summary>
        /// <param name="fullPath">要加载的文件系统的完整路径（必须是 Godot 虚拟路径）。</param>
        /// <param name="access">要加载的文件系统的访问方式。</param>
        /// <param name="createNew">是否创建新的文件系统流。</param>
        public GodotFileSystemStream(string fullPath, FileSystemAccess access, bool createNew)
        {
            if (string.IsNullOrEmpty(fullPath))
            {
                throw new GameFrameworkException("Full path is invalid.");
            }

            string godotPath = PathUtil.ToGodotPath(fullPath);
            if (!PathUtil.IsGodotPath(godotPath))
            {
                throw new GameFrameworkException(Utility.Text.Format("Path '{0}' is not a Godot virtual path.", fullPath));
            }

            GodotFileAccess.ModeFlags modeFlags;
            switch (access)
            {
                case FileSystemAccess.Read:
                    // 上游读模式忽略 createNew（FileMode.Open），这里保持一致。
                    modeFlags = GodotFileAccess.ModeFlags.Read;
                    break;

                case FileSystemAccess.Write:
                    // 对应 FileMode.Create / FileMode.Open：Godot 的 Write 会创建并截断，ReadWrite 只打开已存在的文件。
                    modeFlags = createNew ? GodotFileAccess.ModeFlags.Write : GodotFileAccess.ModeFlags.ReadWrite;
                    break;

                case FileSystemAccess.ReadWrite:
                    // 对应 FileMode.Create / FileMode.Open 的读写版本。
                    modeFlags = createNew ? GodotFileAccess.ModeFlags.WriteRead : GodotFileAccess.ModeFlags.ReadWrite;
                    break;

                default:
                    throw new GameFrameworkException("Access is invalid.");
            }

            if (createNew)
            {
                EnsureParentDirectory(godotPath);
            }

            m_FileAccess = GodotFileAccess.Open(godotPath, modeFlags);
            if (m_FileAccess == null)
            {
                throw new GameFrameworkException(Utility.Text.Format("Open file '{0}' failure with error '{1}'.", fullPath, GodotFileAccess.GetOpenError()));
            }
        }

        /// <summary>
        /// 获取或设置文件系统流位置。
        /// </summary>
        protected internal override long Position
        {
            get
            {
                return (long)m_FileAccess.GetPosition();
            }
            set
            {
                if (value < 0)
                {
                    throw new GameFrameworkException(Utility.Text.Format("Position '{0}' is invalid.", value));
                }

                m_FileAccess.Seek((ulong)value);
            }
        }

        /// <summary>
        /// 获取文件系统流长度。
        /// </summary>
        protected internal override long Length
        {
            get
            {
                return (long)m_FileAccess.GetLength();
            }
        }

        /// <summary>
        /// 设置文件系统流长度。
        /// </summary>
        /// <param name="length">要设置的文件系统流的长度。</param>
        protected internal override void SetLength(long length)
        {
            if (length < 0)
            {
                throw new GameFrameworkException(Utility.Text.Format("Length '{0}' is invalid.", length));
            }

            m_FileAccess.Resize(length);
        }

        /// <summary>
        /// 定位文件系统流位置。
        /// </summary>
        /// <param name="offset">要定位的文件系统流位置的偏移。</param>
        /// <param name="origin">要定位的文件系统流位置的方式。</param>
        protected internal override void Seek(long offset, SeekOrigin origin)
        {
            long target;
            switch (origin)
            {
                case SeekOrigin.Begin:
                    target = offset;
                    break;

                case SeekOrigin.Current:
                    target = Position + offset;
                    break;

                case SeekOrigin.End:
                    target = Length + offset;
                    break;

                default:
                    throw new GameFrameworkException("Origin is invalid.");
            }

            if (target < 0)
            {
                throw new GameFrameworkException(Utility.Text.Format("Seek target '{0}' is invalid.", target));
            }

            m_FileAccess.Seek((ulong)target);
        }

        /// <summary>
        /// 从文件系统流中读取一个字节。
        /// </summary>
        /// <returns>读取的字节，若已经到达文件结尾，则返回 -1。</returns>
        protected internal override int ReadByte()
        {
            // 不能用 EofReached() 判断：实测 Godot 4.8 里 Seek 到文件尾后 eof_reached() 仍为 false，
            // 要等一次失败的读取才会置位；直接比位置/长度才能稳定返回 -1（与 Stream.ReadByte 语义一致）。
            if (Position >= Length)
            {
                return -1;
            }

            return m_FileAccess.Get8();
        }

        /// <summary>
        /// 从文件系统流中读取二进制流。
        /// </summary>
        /// <param name="buffer">存储读取文件内容的二进制流。</param>
        /// <param name="startIndex">存储读取文件内容的二进制流的起始位置。</param>
        /// <param name="length">存储读取文件内容的二进制流的长度。</param>
        /// <returns>实际读取了多少字节。</returns>
        protected internal override int Read(byte[] buffer, int startIndex, int length)
        {
            if (buffer == null)
            {
                throw new GameFrameworkException("Buffer is invalid.");
            }

            if (length <= 0)
            {
                return 0;
            }

            // Godot 的 GetBuffer 在越过文件尾时行为依实现而定（可能补零），所以先按剩余长度截断，保证返回值语义与 Stream.Read 一致。
            long bytesLeft = Length - Position;
            if (bytesLeft <= 0)
            {
                return 0;
            }

            int bytesToRead = (int)Math.Min(length, bytesLeft);
            byte[] bytes = m_FileAccess.GetBuffer(bytesToRead);
            int bytesRead = bytes == null ? 0 : Math.Min(bytes.Length, bytesToRead);
            if (bytesRead > 0)
            {
                Array.Copy(bytes, 0, buffer, startIndex, bytesRead);
            }

            return bytesRead;
        }

        /// <summary>
        /// 向文件系统流中写入一个字节。
        /// </summary>
        /// <param name="value">要写入的字节。</param>
        protected internal override void WriteByte(byte value)
        {
            m_FileAccess.Store8(value);
        }

        /// <summary>
        /// 向文件系统流中写入二进制流。
        /// </summary>
        /// <param name="buffer">存储写入文件内容的二进制流。</param>
        /// <param name="startIndex">存储写入文件内容的二进制流的起始位置。</param>
        /// <param name="length">存储写入文件内容的二进制流的长度。</param>
        protected internal override void Write(byte[] buffer, int startIndex, int length)
        {
            if (buffer == null)
            {
                throw new GameFrameworkException("Buffer is invalid.");
            }

            if (length <= 0)
            {
                return;
            }

            m_FileAccess.StoreBuffer(new ReadOnlySpan<byte>(buffer, startIndex, length));
        }

        /// <summary>
        /// 将文件系统流立刻更新到存储介质中。
        /// </summary>
        protected internal override void Flush()
        {
            m_FileAccess.Flush();
        }

        /// <summary>
        /// 关闭文件系统流。
        /// </summary>
        protected internal override void Close()
        {
            if (m_Closed)
            {
                return;
            }

            m_Closed = true;
            if (m_FileAccess.IsOpen())
            {
                m_FileAccess.Close();
            }
        }

        /// <summary>
        /// 销毁文件系统流。
        /// </summary>
        public void Dispose()
        {
            Close();
            m_FileAccess.Dispose();
        }

        /// <summary>
        /// 确保父目录存在（仅 user://，res:// 导出后只读）。
        /// </summary>
        /// <param name="godotPath">Godot 路径。</param>
        private static void EnsureParentDirectory(string godotPath)
        {
            if (!godotPath.StartsWith("user://", StringComparison.Ordinal))
            {
                return;
            }

            int position = godotPath.LastIndexOf('/');
            if (position < "user://".Length)
            {
                return;
            }

            string directory = godotPath.Substring(0, position);
            if (!DirAccess.DirExistsAbsolute(directory))
            {
                PathUtil.EnsureDirectory(directory);
            }
        }
    }
}
