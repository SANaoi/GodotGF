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
using System.Collections.Generic;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 文件系统组件。
    /// </summary>
    /// <remarks>
    /// 与上游一致：组件本身不实现打包/解包，只把核心库 <see cref="IFileSystemManager"/> 的能力暴露给业务，
    /// 并在初始化时装配一个“文件系统辅助器”负责底层字节流。
    /// <para>
    /// 与 Unity 的差异都集中在辅助器上（见 <see cref="DefaultFileSystemHelper"/>），
    /// 组件这一层保持同名同义，`CreateFileSystem` / `LoadFileSystem` / `DestroyFileSystem` 的调用方式不变。
    /// </para>
    /// </remarks>
    public sealed partial class FileSystemComponent : GameFrameworkComponent
    {
        private IFileSystemManager m_FileSystemManager = null;

        [Export]
        private string m_FileSystemHelperTypeName = "GodotGameFramework.Runtime.DefaultFileSystemHelper";

        [Export]
        private FileSystemHelperBase m_CustomFileSystemHelper = null;

        /// <summary>
        /// 获取文件系统数量。
        /// </summary>
        public int Count
        {
            get
            {
                return m_FileSystemManager.Count;
            }
        }

        /// <summary>
        /// 获取文件系统管理器（供同程序集内的其它组件复用）。
        /// </summary>
        internal IFileSystemManager FileSystemManager
        {
            get
            {
                return m_FileSystemManager;
            }
        }

        /// <summary>
        /// 组件初始化（等价上游 <c>Awake</c>）。
        /// </summary>
        /// <remarks>
        /// 上游用 <c>Helper.CreateHelper(typeName, customHelper)</c> 统一处理“优先用场景里挂的自定义辅助器，
        /// 否则按类型名反射创建”。Godot 版没有对应的 Helper 工具类（它属于 Utility 目录，不在本模块范围内），
        /// 所以在这里内联同样的规则，行为保持一致。
        /// </remarks>
        protected override void OnGameFrameworkComponentInit()
        {
            m_FileSystemManager = GameFrameworkEntry.GetModule<IFileSystemManager>();
            if (m_FileSystemManager == null)
            {
                Log.Fatal("File system manager is invalid.");
                return;
            }

            FileSystemHelperBase fileSystemHelper = CreateFileSystemHelper();
            if (fileSystemHelper == null)
            {
                Log.Error("Can not create file system helper.");
                return;
            }

            // 辅助器是 Node，挂到组件下面：随组件一起销毁，也方便在远程场景树里看到它（等价上游 SetParent）。
            fileSystemHelper.Name = "FileSystemHelper";
            if (fileSystemHelper.GetParent() == null)
            {
                AddChild(fileSystemHelper);
            }

            m_FileSystemManager.SetFileSystemHelper(fileSystemHelper);
        }

        /// <summary>
        /// 检查是否存在文件系统。
        /// </summary>
        /// <param name="fullPath">要检查的文件系统的完整路径。</param>
        /// <returns>是否存在文件系统。</returns>
        public bool HasFileSystem(string fullPath)
        {
            return m_FileSystemManager.HasFileSystem(fullPath);
        }

        /// <summary>
        /// 获取文件系统。
        /// </summary>
        /// <param name="fullPath">要获取的文件系统的完整路径。</param>
        /// <returns>获取的文件系统。</returns>
        public IFileSystem GetFileSystem(string fullPath)
        {
            return m_FileSystemManager.GetFileSystem(fullPath);
        }

        /// <summary>
        /// 创建文件系统。
        /// </summary>
        /// <param name="fullPath">要创建的文件系统的完整路径。</param>
        /// <param name="access">要创建的文件系统的访问方式。</param>
        /// <param name="maxFileCount">要创建的文件系统的最大文件数量。</param>
        /// <param name="maxBlockCount">要创建的文件系统的最大块数据数量。</param>
        /// <returns>创建的文件系统。</returns>
        public IFileSystem CreateFileSystem(string fullPath, FileSystemAccess access, int maxFileCount, int maxBlockCount)
        {
            return m_FileSystemManager.CreateFileSystem(fullPath, access, maxFileCount, maxBlockCount);
        }

        /// <summary>
        /// 加载文件系统。
        /// </summary>
        /// <param name="fullPath">要加载的文件系统的完整路径。</param>
        /// <param name="access">要加载的文件系统的访问方式。</param>
        /// <returns>加载的文件系统。</returns>
        public IFileSystem LoadFileSystem(string fullPath, FileSystemAccess access)
        {
            return m_FileSystemManager.LoadFileSystem(fullPath, access);
        }

        /// <summary>
        /// 销毁文件系统。
        /// </summary>
        /// <param name="fileSystem">要销毁的文件系统。</param>
        /// <param name="deletePhysicalFile">是否删除文件系统对应的物理文件。</param>
        /// <remarks>
        /// 核心库用 <c>System.IO.File.Delete</c> 删除物理文件，对 <c>user://</c> 这类 Godot 虚拟路径无效，
        /// 所以这里在管理器关闭流之后再补一次 Godot 侧删除，保证“删除物理文件”的语义在两种路径下都成立。
        /// </remarks>
        public void DestroyFileSystem(IFileSystem fileSystem, bool deletePhysicalFile)
        {
            string fullPath = fileSystem != null ? fileSystem.FullPath : null;
            m_FileSystemManager.DestroyFileSystem(fileSystem, deletePhysicalFile);

            if (!deletePhysicalFile || string.IsNullOrEmpty(fullPath) || !PathUtil.IsGodotPath(fullPath))
            {
                return;
            }

            Error error = DirAccess.RemoveAbsolute(fullPath);
            if (error != Error.Ok)
            {
                Log.Warning("Delete file system file '{0}' failure with error '{1}'.", fullPath, error);
            }
        }

        /// <summary>
        /// 获取所有文件系统集合。
        /// </summary>
        /// <returns>获取的所有文件系统集合。</returns>
        public IFileSystem[] GetAllFileSystems()
        {
            return m_FileSystemManager.GetAllFileSystems();
        }

        /// <summary>
        /// 获取所有文件系统集合。
        /// </summary>
        /// <param name="results">获取的所有文件系统集合。</param>
        public void GetAllFileSystems(List<IFileSystem> results)
        {
            m_FileSystemManager.GetAllFileSystems(results);
        }

        /// <summary>
        /// 创建文件系统辅助器：优先使用场景里指定的自定义辅助器，否则按类型名反射创建。
        /// </summary>
        /// <returns>创建的文件系统辅助器。</returns>
        private FileSystemHelperBase CreateFileSystemHelper()
        {
            if (m_CustomFileSystemHelper != null)
            {
                return m_CustomFileSystemHelper;
            }

            if (string.IsNullOrEmpty(m_FileSystemHelperTypeName))
            {
                Log.Error("File system helper type name is invalid.");
                return null;
            }

            Type fileSystemHelperType = Utility.Assembly.GetType(m_FileSystemHelperTypeName);
            if (fileSystemHelperType == null)
            {
                Log.Error("Can not find file system helper type '{0}'.", m_FileSystemHelperTypeName);
                return null;
            }

            if (!typeof(FileSystemHelperBase).IsAssignableFrom(fileSystemHelperType))
            {
                Log.Error("File system helper type '{0}' is invalid.", m_FileSystemHelperTypeName);
                return null;
            }

            FileSystemHelperBase fileSystemHelper = (FileSystemHelperBase)Activator.CreateInstance(fileSystemHelperType);
            if (fileSystemHelper == null)
            {
                Log.Error("Can not create file system helper instance '{0}'.", m_FileSystemHelperTypeName);
                return null;
            }

            return fileSystemHelper;
        }
    }
}
