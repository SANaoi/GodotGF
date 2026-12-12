//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace GodotGameFramework.Manifest
{
    /// <summary>
    /// 清单中的一个资源分组。
    /// </summary>
    /// <remarks>
    /// 对应上游 <c>PackageVersionList.ResourceGroup</c>：分组用于批量加载/卸载、更新统计与按组更新。
    /// 与上游一样，资源的分组关系是“资源 → 分组”的反向索引，这里显式写出来是为了清单可读、可 diff。
    /// </remarks>
    public sealed partial class ManifestGroup
    {
        /// <summary>
        /// 初始化资源分组的新实例。
        /// </summary>
        public ManifestGroup()
        {
        }

        /// <summary>
        /// 初始化资源分组的新实例。
        /// </summary>
        /// <param name="name">分组名称。</param>
        public ManifestGroup(string name)
        {
            Name = name;
        }

        /// <summary>
        /// 获取或设置分组名称。
        /// </summary>
        [JsonPropertyName("name")]
        public string Name
        {
            get;
            set;
        } = string.Empty;

        /// <summary>
        /// 获取或设置分组包含的资源名称集合。
        /// </summary>
        [JsonPropertyName("assets")]
        public List<string> Assets
        {
            get;
            set;
        } = new List<string>();

        /// <inheritdoc/>
        public override string ToString()
        {
            return string.IsNullOrEmpty(Name) ? base.ToString() : Name;
        }
    }
}
