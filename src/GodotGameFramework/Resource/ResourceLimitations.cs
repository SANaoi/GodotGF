//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 资源模块的已知限制（与上游 <c>GameFramework.Resource</c> 的差异说明）。
    /// </summary>
    /// <remarks>
    /// 这些不是“待办事项”，而是 Godot 与 Unity 的资源模型差异导致的、有意为之的取舍：
    /// Godot 没有 AssetBundle、没有二进制版本清单、热更新单位是 <c>.pck</c>。
    /// 调用方可以读取 <see cref="GodotResourceManager.Limitations"/> / <see cref="ResourceComponent.Limitations"/>
    /// 在运行时打印或展示这些限制（例如启动日志、调试面板）。
    /// </remarks>
    public static partial class ResourceLimitations
    {
        /// <summary>
        /// 没有 AssetBundle / 二进制版本资源列表，清单是可读的 JSON。
        /// </summary>
        public const string NoAssetBundle = "Godot 没有 AssetBundle：资源是独立文件，清单（JSON）描述 资源名 → 路径 + 依赖 + 分组，不提供 bundle 打包与二进制版本清单。";

        /// <summary>
        /// 更新以 pck 为单位，没有单文件增量更新。
        /// </summary>
        public const string PackLevelUpdate = "热更新以 .pck 为最小单位（ProjectSettings.LoadResourcePack），不支持上游的单文件增量、断点续传与单文件 CRC 校验。";

        /// <summary>
        /// VerifyResources 只校验文件存在性与大小。
        /// </summary>
        public const string VerifyByFileSize = "VerifyResources 校验清单中每个资源的『文件存在性 + 大小』，不做 CRC/Hash 校验（Godot 导入产物与源文件大小不同，逐字节校验意义不大）。";

        /// <summary>
        /// VerifyResourcePack 只做 pck 头的结构校验。
        /// </summary>
        public const string VerifyPackByMagic = "VerifyResourcePack 检查资源包是否存在、非空、文件头为 Godot pck 魔数（GCPD），不解包、不校验内容。";

        /// <summary>
        /// CheckResources 的移动/移除统计为 0。
        /// </summary>
        public const string CheckResourcesPartial = "CheckResources 只比较『当前清单』与读写区清单的差异（可更新数量与总大小）；Godot 没有变体资源搬移机制，movedCount / removedCount 恒为 0。";

        /// <summary>
        /// 文件系统 / 下载 / 对象池管理器只在接口上兼容。
        /// </summary>
        public const string ManagersStoredOnly = "SetObjectPoolManager / SetFileSystemManager / SetDownloadManager / SetDecryptResourceCallback 只保存引用以满足接口契约；Godot 侧不用 ObjectPool/FileSystem/Download 模块，解密由引擎 pck 层负责。";

        /// <summary>
        /// 版本资源列表重建长度未被使用。
        /// </summary>
        public const string GenerateVersionListUnused = "GenerateReadWriteVersionListLength 只保存数值不生效：本移植的版本资源列表就是清单 JSON，不做二进制重建。";

        /// <summary>
        /// 二进制资源不在文件系统中。
        /// </summary>
        public const string NoFileSystemBinary = "GetBinaryPath 的 storageInFileSystem 恒为 false（Godot 无文件系统模块），二进制资源直接从 res:// 或 user:// 读取。";

        /// <summary>
        /// 场景卸载只清理框架缓存。
        /// </summary>
        public const string SceneUnloadPartial = "UnloadScene 只释放资源模块里的缓存与引用计数；场景节点本身的释放由调用方（Node.QueueFree / ChangeSceneToPacked）负责。";

        /// <summary>
        /// 使用时下载模式没有独立实现。
        /// </summary>
        public const string NoWhilePlayingUpdate = "UpdatableWhilePlaying 模式没有独立的按需下载队列：UpdateWaitingWhilePlayingCount 恒为 0，所有更新都走 UpdateResources 的显式流程。";

        /// <summary>
        /// 获取全部限制说明。
        /// </summary>
        /// <returns>限制说明数组。</returns>
        public static string[] GetAll()
        {
            return new string[]
            {
                NoAssetBundle,
                PackLevelUpdate,
                VerifyByFileSize,
                VerifyPackByMagic,
                CheckResourcesPartial,
                ManagersStoredOnly,
                GenerateVersionListUnused,
                NoFileSystemBinary,
                SceneUnloadPartial,
                NoWhilePlayingUpdate,
            };
        }
    }
}
