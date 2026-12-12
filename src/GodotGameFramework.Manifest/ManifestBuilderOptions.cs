//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace GodotGameFramework.Manifest
{
    /// <summary>
    /// 清单生成器选项。
    /// </summary>
    public sealed partial class ManifestBuilderOptions
    {
        /// <summary>
        /// 获取或设置要扫描的资源根目录（绝对路径或相对当前目录的路径）。
        /// </summary>
        public string RootDirectory
        {
            get;
            set;
        } = string.Empty;

        /// <summary>
        /// 获取或设置写入清单的路径前缀（如 <c>res://Assets</c>，末尾斜杠会被去掉）。
        /// </summary>
        public string ResourcePrefix
        {
            get;
            set;
        } = "res://Assets";

        /// <summary>
        /// 获取或设置清单中记录的游戏版本号。
        /// </summary>
        public string ApplicableGameVersion
        {
            get;
            set;
        } = "0.0.0";

        /// <summary>
        /// 获取或设置清单中记录的内部资源版本号。
        /// </summary>
        public int InternalResourceVersion
        {
            get;
            set;
        } = 1;

        /// <summary>
        /// 获取或设置清单中记录的当前变体。
        /// </summary>
        public string CurrentVariant
        {
            get;
            set;
        } = string.Empty;

        /// <summary>
        /// 获取或设置是否在资源没有显式声明分组时，用相对路径的首段目录作为分组。
        /// </summary>
        public bool GroupByTopDirectory
        {
            get;
            set;
        } = true;

        /// <summary>
        /// 获取或设置依赖声明文件的扩展名（默认 <c>.meta</c>，即 <c>MenuForm.tscn.meta</c>）。
        /// </summary>
        public string SidecarExtension
        {
            get;
            set;
        } = ".meta";

        /// <summary>
        /// 获取或设置“全局声明覆盖”文件名（放在根目录，按资源名覆盖依赖/分组/类型）。
        /// </summary>
        public string OverridesFileName
        {
            get;
            set;
        } = "resource-manifest.overrides.json";

        /// <summary>
        /// 获取或设置只扫描的扩展名集合（形如 <c>.tscn</c>，区分大小写；null 或空表示不限制）。
        /// </summary>
        public List<string> IncludeExtensions
        {
            get;
            set;
        } = new List<string>();

        /// <summary>
        /// 获取或设置自定义扩展名 → 类型名映射（覆盖内置映射）。
        /// </summary>
        public Dictionary<string, string> TypeMap
        {
            get;
            set;
        } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// 获取或设置要排除的文件绝对路径（例如工具自己输出的清单文件）。
        /// </summary>
        public List<string> ExcludePaths
        {
            get;
            set;
        } = new List<string>();

        /// <summary>
        /// 复制一份选项（生成器内部会规范化 RootDirectory / ResourcePrefix）。
        /// </summary>
        /// <returns>复制出来的选项。</returns>
        public ManifestBuilderOptions Clone()
        {
            ManifestBuilderOptions clone = new ManifestBuilderOptions
            {
                RootDirectory = RootDirectory,
                ResourcePrefix = ResourcePrefix,
                ApplicableGameVersion = ApplicableGameVersion,
                InternalResourceVersion = InternalResourceVersion,
                CurrentVariant = CurrentVariant,
                GroupByTopDirectory = GroupByTopDirectory,
                SidecarExtension = SidecarExtension,
                OverridesFileName = OverridesFileName,
                IncludeExtensions = new List<string>(IncludeExtensions ?? new List<string>()),
                TypeMap = new Dictionary<string, string>(TypeMap ?? new Dictionary<string, string>(), StringComparer.OrdinalIgnoreCase),
                ExcludePaths = new List<string>(ExcludePaths ?? new List<string>()),
            };

            return clone;
        }
    }
}
