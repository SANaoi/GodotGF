//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace GodotGameFramework.Manifest
{
    /// <summary>
    /// 清单中的一条资源记录。
    /// </summary>
    /// <remarks>
    /// 对应上游 <c>PackageVersionList.Asset</c> 的语义：一个可以用名字定位的“资源”。
    /// 上游的资源名对应 AssetBundle 内的一个资源，本移植里对应 Godot 的一个独立文件。
    /// </remarks>
    public sealed partial class ManifestAsset
    {
        /// <summary>
        /// 二进制资源使用的类型名（<see cref="Type"/> 取该值时走 <c>LoadBinary</c> 路径，而不是 ResourceLoader）。
        /// </summary>
        public const string BinaryTypeName = "Binary";

        /// <summary>
        /// 初始化清单资源记录的新实例。
        /// </summary>
        public ManifestAsset()
        {
        }

        /// <summary>
        /// 初始化清单资源记录的新实例。
        /// </summary>
        /// <param name="name">资源名称。</param>
        /// <param name="path">资源路径。</param>
        /// <param name="type">资源类型名称。</param>
        /// <param name="length">资源大小。</param>
        public ManifestAsset(string name, string path, string type, long length)
        {
            Name = name;
            Path = path;
            Type = type;
            Length = length;
        }

        /// <summary>
        /// 获取或设置资源名称（以 <c>/</c> 分隔的虚拟路径，不含扩展名，与上游 assetName 等价）。
        /// </summary>
        [JsonPropertyName("name")]
        public string Name
        {
            get;
            set;
        } = string.Empty;

        /// <summary>
        /// 获取或设置资源的 Godot 路径（<c>res://</c> 或 <c>user://</c>；也允许写相对路径，运行时按只读区补全）。
        /// </summary>
        [JsonPropertyName("path")]
        public string Path
        {
            get;
            set;
        } = string.Empty;

        /// <summary>
        /// 获取或设置资源类型名称（Godot 类型名，如 <c>PackedScene</c>，或 <c>Binary</c>）。
        /// </summary>
        [JsonPropertyName("type")]
        public string Type
        {
            get;
            set;
        } = "Resource";

        /// <summary>
        /// 获取或设置资源大小（字节，用于校验与分组统计；0 表示未知）。
        /// </summary>
        [JsonPropertyName("length")]
        public long Length
        {
            get;
            set;
        }

        /// <summary>
        /// 获取或设置资源所属的分组名称集合。
        /// </summary>
        [JsonPropertyName("groups")]
        public List<string> Groups
        {
            get;
            set;
        } = new List<string>();

        /// <summary>
        /// 获取或设置资源依赖的资源名称集合。
        /// </summary>
        [JsonPropertyName("dependencies")]
        public List<string> Dependencies
        {
            get;
            set;
        } = new List<string>();

        /// <summary>
        /// 获取该资源是否为二进制资源。
        /// </summary>
        [JsonIgnore]
        public bool IsBinary
        {
            get
            {
                return string.Equals(Type, BinaryTypeName, StringComparison.OrdinalIgnoreCase);
            }
        }

        /// <summary>
        /// 获取该资源的扩展名（小写，含点号；无扩展名时返回空字符串）。
        /// </summary>
        [JsonIgnore]
        public string Extension
        {
            get
            {
                if (string.IsNullOrEmpty(Path))
                {
                    return string.Empty;
                }

                int index = Path.LastIndexOf('.');
                if (index < 0 || index < Path.LastIndexOf('/'))
                {
                    return string.Empty;
                }

                return Path.Substring(index).ToLowerInvariant();
            }
        }

        /// <summary>
        /// 复制一条资源记录。
        /// </summary>
        /// <returns>复制出来的资源记录。</returns>
        public ManifestAsset Clone()
        {
            ManifestAsset clone = new ManifestAsset(Name, Path, Type, Length);
            clone.Groups.AddRange(Groups);
            clone.Dependencies.AddRange(Dependencies);
            return clone;
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            return string.IsNullOrEmpty(Name) ? base.ToString() : Name;
        }
    }
}
