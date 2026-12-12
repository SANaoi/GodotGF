//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework.FileSystem;
using Godot;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 文件系统辅助器基类。
    /// </summary>
    /// <remarks>
    /// 上游基类是 <c>MonoBehaviour</c>：辅助器需要在 Inspector 里挂载/序列化，也会被放到组件节点下一起销毁。
    /// Godot 的对应物是 <see cref="Node"/>，所以这里同样继承 Node；
    /// 真正被核心库使用的只有 <see cref="CreateFileSystemStream"/>，节点身份只是为了让自定义辅助器能像上游一样被场景引用。
    /// </remarks>
    public abstract partial class FileSystemHelperBase : Node, IFileSystemHelper
    {
        /// <summary>
        /// 创建文件系统流。
        /// </summary>
        /// <param name="fullPath">要加载的文件系统的完整路径。</param>
        /// <param name="access">要加载的文件系统的访问方式。</param>
        /// <param name="createNew">是否创建新的文件系统流。</param>
        /// <returns>创建的文件系统流。</returns>
        public abstract FileSystemStream CreateFileSystemStream(string fullPath, FileSystemAccess access, bool createNew);
    }
}
