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
    /// 资源清单。
    /// </summary>
    /// <remarks>
    /// 上游用二进制版本资源列表（<c>PackageVersionList</c> / <c>UpdatableVersionList</c>）描述
    /// “资源名 → 资源（在哪个 FileSystem 里）→ 依赖”。Godot 没有 FileSystem（AssetBundle）概念，
    /// 资源是独立文件，因此这里用一份可读的 JSON 清单描述“资源名 → 路径 + 类型 + 依赖 + 分组”。
    /// <para>
    /// 清单同时被编辑期工具（<c>tools/ResourceManifestBuilder</c>）与运行时（<c>GodotResourceManager</c>）使用，
    /// 所有校验（重名、依赖存在性、循环依赖、分组一致性）都在本类内完成，保证“工具生成即合法”。
    /// </para>
    /// </remarks>
    public sealed partial class ResourceManifest
    {
        /// <summary>
        /// 当前清单格式的版本号（与 <see cref="InternalResourceVersion"/> 无关，后者是资源内容版本）。
        /// </summary>
        public const int FormatVersion = 1;

        /// <summary>
        /// 初始化资源清单的新实例。
        /// </summary>
        public ResourceManifest()
        {
        }

        /// <summary>
        /// 获取或设置清单格式版本号。
        /// </summary>
        [JsonPropertyName("formatVersion")]
        public int FormatVersionNumber
        {
            get;
            set;
        } = FormatVersion;

        /// <summary>
        /// 获取或设置当前资源适用的游戏版本号。
        /// </summary>
        [JsonPropertyName("applicableGameVersion")]
        public string ApplicableGameVersion
        {
            get;
            set;
        } = "0.0.0";

        /// <summary>
        /// 获取或设置当前内部资源版本号。
        /// </summary>
        [JsonPropertyName("internalResourceVersion")]
        public int InternalResourceVersion
        {
            get;
            set;
        }

        /// <summary>
        /// 获取或设置当前变体（对应上游 CurrentVariant，空字符串表示默认变体）。
        /// </summary>
        [JsonPropertyName("currentVariant")]
        public string CurrentVariant
        {
            get;
            set;
        } = string.Empty;

        /// <summary>
        /// 获取或设置全部资源记录。
        /// </summary>
        [JsonPropertyName("assets")]
        public List<ManifestAsset> Assets
        {
            get;
            set;
        } = new List<ManifestAsset>();

        /// <summary>
        /// 获取或设置全部分组记录。
        /// </summary>
        [JsonPropertyName("groups")]
        public List<ManifestGroup> Groups
        {
            get;
            set;
        } = new List<ManifestGroup>();

        /// <summary>
        /// 获取资源数量。
        /// </summary>
        [JsonIgnore]
        public int AssetCount
        {
            get
            {
                return Assets.Count;
            }
        }

        /// <summary>
        /// 获取分组数量。
        /// </summary>
        [JsonIgnore]
        public int GroupCount
        {
            get
            {
                return Groups.Count;
            }
        }

        /// <summary>
        /// 按名称获取资源记录。
        /// </summary>
        /// <param name="assetName">资源名称。</param>
        /// <returns>资源记录；不存在时返回 null。</returns>
        public ManifestAsset GetAsset(string assetName)
        {
            if (string.IsNullOrEmpty(assetName))
            {
                return null;
            }

            for (int i = 0; i < Assets.Count; i++)
            {
                ManifestAsset asset = Assets[i];
                if (asset != null && string.Equals(asset.Name, assetName, StringComparison.Ordinal))
                {
                    return asset;
                }
            }

            return null;
        }

        /// <summary>
        /// 按名称获取资源记录。
        /// </summary>
        /// <param name="assetName">资源名称。</param>
        /// <param name="asset">资源记录。</param>
        /// <returns>是否获取成功。</returns>
        public bool TryGetAsset(string assetName, out ManifestAsset asset)
        {
            asset = GetAsset(assetName);
            return asset != null;
        }

        /// <summary>
        /// 按名称获取分组。
        /// </summary>
        /// <param name="groupName">分组名称。</param>
        /// <returns>分组；不存在时返回 null。</returns>
        public ManifestGroup GetGroup(string groupName)
        {
            if (groupName == null)
            {
                return null;
            }

            for (int i = 0; i < Groups.Count; i++)
            {
                ManifestGroup group = Groups[i];
                if (group != null && string.Equals(group.Name, groupName, StringComparison.Ordinal))
                {
                    return group;
                }
            }

            return null;
        }

        /// <summary>
        /// 获取全部资源名称（按序号排序，结果稳定）。
        /// </summary>
        /// <returns>资源名称数组。</returns>
        public string[] GetAssetNames()
        {
            List<string> names = new List<string>(Assets.Count);
            for (int i = 0; i < Assets.Count; i++)
            {
                if (Assets[i] != null)
                {
                    names.Add(Assets[i].Name);
                }
            }

            names.Sort(StringComparer.Ordinal);
            return names.ToArray();
        }

        /// <summary>
        /// 获取指定资源集合所属的全部分组名称（结果稳定）。
        /// </summary>
        /// <param name="assetNames">资源名称集合。</param>
        /// <returns>分组名称数组。</returns>
        public string[] GetGroupNames(IEnumerable<string> assetNames)
        {
            HashSet<string> groupNames = new HashSet<string>(StringComparer.Ordinal);
            if (assetNames != null)
            {
                foreach (string assetName in assetNames)
                {
                    ManifestAsset asset = GetAsset(assetName);
                    if (asset == null)
                    {
                        continue;
                    }

                    for (int i = 0; i < asset.Groups.Count; i++)
                    {
                        if (!string.IsNullOrEmpty(asset.Groups[i]))
                        {
                            groupNames.Add(asset.Groups[i]);
                        }
                    }
                }
            }

            List<string> results = new List<string>(groupNames);
            results.Sort(StringComparer.Ordinal);
            return results.ToArray();
        }

        /// <summary>
        /// 规范化清单：资源按名称排序、依赖与分组去重排序、分组内资源排序。
        /// </summary>
        /// <remarks>这是“同一输入两次生成结果一致”的基础，工具在保存前调用。</remarks>
        public void Sort()
        {
            for (int i = 0; i < Assets.Count; i++)
            {
                ManifestAsset asset = Assets[i];
                if (asset == null)
                {
                    continue;
                }

                asset.Groups = SortedDistinct(asset.Groups);
                asset.Dependencies = SortedDistinct(asset.Dependencies);
            }

            for (int i = 0; i < Groups.Count; i++)
            {
                ManifestGroup group = Groups[i];
                if (group == null)
                {
                    continue;
                }

                group.Assets = SortedDistinct(group.Assets);
            }

            Assets.Sort(CompareAsset);
            Groups.Sort(CompareGroup);
        }

        /// <summary>
        /// 校验清单。
        /// </summary>
        /// <returns>校验结果。</returns>
        public ManifestValidationResult Validate()
        {
            ManifestValidationResult result = new ManifestValidationResult();
            Dictionary<string, ManifestAsset> assetMap = new Dictionary<string, ManifestAsset>(StringComparer.Ordinal);
            Dictionary<string, string> pathMap = new Dictionary<string, string>(StringComparer.Ordinal);

            for (int i = 0; i < Assets.Count; i++)
            {
                ManifestAsset asset = Assets[i];
                if (asset == null)
                {
                    result.Errors.Add(string.Format("资源记录（索引 {0}）为空。", i));
                    continue;
                }

                if (string.IsNullOrEmpty(asset.Name))
                {
                    result.Errors.Add(string.Format("资源记录（索引 {0}，路径 '{1}'）缺少名称。", i, asset.Path));
                    continue;
                }

                if (assetMap.ContainsKey(asset.Name))
                {
                    result.Errors.Add(string.Format("资源名称 '{0}' 重复。", asset.Name));
                    continue;
                }

                assetMap.Add(asset.Name, asset);

                if (string.IsNullOrEmpty(asset.Path))
                {
                    result.Errors.Add(string.Format("资源 '{0}' 缺少路径。", asset.Name));
                }
                else if (pathMap.TryGetValue(asset.Path, out string otherName))
                {
                    result.Errors.Add(string.Format("资源 '{0}' 与 '{1}' 使用了相同路径 '{2}'。", asset.Name, otherName, asset.Path));
                }
                else
                {
                    pathMap.Add(asset.Path, asset.Name);
                }

                if (string.IsNullOrEmpty(asset.Type))
                {
                    result.Errors.Add(string.Format("资源 '{0}' 缺少类型。", asset.Name));
                }

                if (asset.Length < 0)
                {
                    result.Errors.Add(string.Format("资源 '{0}' 的大小为负数。", asset.Name));
                }
            }

            // 分组：重名、空名、组内资源存在性与一致性。
            Dictionary<string, ManifestGroup> groupMap = new Dictionary<string, ManifestGroup>(StringComparer.Ordinal);
            for (int i = 0; i < Groups.Count; i++)
            {
                ManifestGroup group = Groups[i];
                if (group == null)
                {
                    result.Errors.Add(string.Format("分组记录（索引 {0}）为空。", i));
                    continue;
                }

                if (string.IsNullOrEmpty(group.Name))
                {
                    result.Errors.Add(string.Format("分组记录（索引 {0}）缺少名称。", i));
                    continue;
                }

                if (groupMap.ContainsKey(group.Name))
                {
                    result.Errors.Add(string.Format("分组名称 '{0}' 重复。", group.Name));
                    continue;
                }

                groupMap.Add(group.Name, group);

                HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
                for (int j = 0; j < group.Assets.Count; j++)
                {
                    string assetName = group.Assets[j];
                    if (string.IsNullOrEmpty(assetName))
                    {
                        result.Errors.Add(string.Format("分组 '{0}' 包含空的资源名称。", group.Name));
                        continue;
                    }

                    if (!seen.Add(assetName))
                    {
                        result.Errors.Add(string.Format("分组 '{0}' 重复包含资源 '{1}'。", group.Name, assetName));
                        continue;
                    }

                    if (!assetMap.ContainsKey(assetName))
                    {
                        result.Errors.Add(string.Format("分组 '{0}' 引用了不存在的资源 '{1}'。", group.Name, assetName));
                    }
                }
            }

            // 资源与分组的双向一致性（只作为警告：允许“资源声明了分组但清单里没有该分组”的容忍态）。
            for (int i = 0; i < Assets.Count; i++)
            {
                ManifestAsset asset = Assets[i];
                if (asset == null || string.IsNullOrEmpty(asset.Name))
                {
                    continue;
                }

                HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
                for (int j = 0; j < asset.Groups.Count; j++)
                {
                    string groupName = asset.Groups[j];
                    if (string.IsNullOrEmpty(groupName))
                    {
                        result.Errors.Add(string.Format("资源 '{0}' 声明了空的分组名称。", asset.Name));
                        continue;
                    }

                    if (!seen.Add(groupName))
                    {
                        result.Errors.Add(string.Format("资源 '{0}' 重复声明分组 '{1}'。", asset.Name, groupName));
                        continue;
                    }

                    if (!groupMap.TryGetValue(groupName, out ManifestGroup group))
                    {
                        result.Warnings.Add(string.Format("资源 '{0}' 声明的分组 '{1}' 未在 groups 中定义，已忽略。", asset.Name, groupName));
                        continue;
                    }

                    if (!group.Assets.Contains(asset.Name))
                    {
                        result.Warnings.Add(string.Format("分组 '{0}' 的 assets 未包含资源 '{1}'。", groupName, asset.Name));
                    }
                }
            }

            // 依赖：存在性、自依赖、循环依赖。
            for (int i = 0; i < Assets.Count; i++)
            {
                ManifestAsset asset = Assets[i];
                if (asset == null || string.IsNullOrEmpty(asset.Name))
                {
                    continue;
                }

                HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
                for (int j = 0; j < asset.Dependencies.Count; j++)
                {
                    string dependencyName = asset.Dependencies[j];
                    if (string.IsNullOrEmpty(dependencyName))
                    {
                        result.Errors.Add(string.Format("资源 '{0}' 声明了空的依赖。", asset.Name));
                        continue;
                    }

                    if (!seen.Add(dependencyName))
                    {
                        result.Errors.Add(string.Format("资源 '{0}' 重复声明依赖 '{1}'。", asset.Name, dependencyName));
                        continue;
                    }

                    if (string.Equals(dependencyName, asset.Name, StringComparison.Ordinal))
                    {
                        result.Errors.Add(string.Format("资源 '{0}' 依赖了自身。", asset.Name));
                        continue;
                    }

                    if (!assetMap.ContainsKey(dependencyName))
                    {
                        result.Errors.Add(string.Format("资源 '{0}' 依赖的资源 '{1}' 不存在。", asset.Name, dependencyName));
                    }
                }
            }

            if (result.Errors.Count == 0)
            {
                string cycleError;
                List<string> order = null;
                if (!TryGetTopologicalOrder(out order, out cycleError))
                {
                    result.Errors.Add(cycleError);
                }
            }

            return result;
        }

        /// <summary>
        /// 获取依赖拓扑序（被依赖的资源在前，依赖者在后）。
        /// </summary>
        /// <returns>资源名称的拓扑序列。</returns>
        /// <exception cref="ManifestException">存在循环依赖或依赖缺失时抛出。</exception>
        public IReadOnlyList<string> GetTopologicalOrder()
        {
            string error;
            List<string> order;
            if (!TryGetTopologicalOrder(out order, out error))
            {
                throw new ManifestException(error);
            }

            return order;
        }

        /// <summary>
        /// 尝试获取依赖拓扑序（被依赖的资源在前，依赖者在后）。
        /// </summary>
        /// <param name="order">资源名称的拓扑序列。</param>
        /// <param name="error">失败原因。</param>
        /// <returns>是否成功。</returns>
        public bool TryGetTopologicalOrder(out List<string> order, out string error)
        {
            order = new List<string>(Assets.Count);
            error = null;

            Dictionary<string, ManifestAsset> assetMap = new Dictionary<string, ManifestAsset>(StringComparer.Ordinal);
            for (int i = 0; i < Assets.Count; i++)
            {
                ManifestAsset asset = Assets[i];
                if (asset == null || string.IsNullOrEmpty(asset.Name))
                {
                    continue;
                }

                if (!assetMap.ContainsKey(asset.Name))
                {
                    assetMap.Add(asset.Name, asset);
                }
            }

            // 0 = 未访问，1 = 访问中（在当前 DFS 路径上），2 = 已完成。
            Dictionary<string, int> states = new Dictionary<string, int>(StringComparer.Ordinal);
            List<string> path = new List<string>();
            List<string> names = new List<string>(assetMap.Keys);
            names.Sort(StringComparer.Ordinal);

            for (int i = 0; i < names.Count; i++)
            {
                if (!VisitForTopologicalOrder(names[i], assetMap, states, path, order, ref error))
                {
                    order = null;
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 获取分组统计（按分组名排序，结果稳定）。
        /// </summary>
        /// <returns>分组统计数组。</returns>
        public ManifestGroupStatistics[] GetGroupStatistics()
        {
            List<ManifestGroupStatistics> results = new List<ManifestGroupStatistics>();
            for (int i = 0; i < Groups.Count; i++)
            {
                ManifestGroup group = Groups[i];
                if (group == null || string.IsNullOrEmpty(group.Name))
                {
                    continue;
                }

                ManifestGroupStatistics statistics = new ManifestGroupStatistics(group.Name);
                for (int j = 0; j < group.Assets.Count; j++)
                {
                    ManifestAsset asset = GetAsset(group.Assets[j]);
                    if (asset == null)
                    {
                        continue;
                    }

                    statistics.AssetCount++;
                    statistics.TotalLength += asset.Length;
                }

                results.Add(statistics);
            }

            results.Sort((left, right) => string.CompareOrdinal(left.Name, right.Name));
            return results.ToArray();
        }

        /// <summary>
        /// 收集指定资源的全部传递依赖（结果稳定，去重，按拓扑序排列，不含自身）。
        /// </summary>
        /// <param name="assetName">资源名称。</param>
        /// <returns>传递依赖名称数组。</returns>
        /// <exception cref="ManifestException">存在循环依赖或依赖缺失时抛出。</exception>
        public string[] GetDependencyClosure(string assetName)
        {
            ManifestAsset asset = GetAsset(assetName);
            if (asset == null)
            {
                throw new ManifestException(string.Format("资源 '{0}' 不存在。", assetName));
            }

            List<string> ordered = new List<string>(GetTopologicalOrder());
            HashSet<string> closure = new HashSet<string>(StringComparer.Ordinal);
            CollectDependencies(assetName, closure);
            List<string> results = new List<string>(closure.Count);
            for (int i = 0; i < ordered.Count; i++)
            {
                if (closure.Contains(ordered[i]))
                {
                    results.Add(ordered[i]);
                }
            }

            return results.ToArray();
        }

        private void CollectDependencies(string assetName, HashSet<string> closure)
        {
            ManifestAsset asset = GetAsset(assetName);
            if (asset == null)
            {
                return;
            }

            for (int i = 0; i < asset.Dependencies.Count; i++)
            {
                string dependencyName = asset.Dependencies[i];
                if (string.IsNullOrEmpty(dependencyName) || !closure.Add(dependencyName))
                {
                    continue;
                }

                CollectDependencies(dependencyName, closure);
            }
        }

        private bool VisitForTopologicalOrder(string assetName, Dictionary<string, ManifestAsset> assetMap, Dictionary<string, int> states, List<string> path, List<string> order, ref string error)
        {
            int state;
            states.TryGetValue(assetName, out state);
            if (state == 2)
            {
                return true;
            }

            if (state == 1)
            {
                int index = path.IndexOf(assetName);
                List<string> cycle = index >= 0 ? path.GetRange(index, path.Count - index) : new List<string>(path);
                cycle.Add(assetName);
                error = string.Format("存在循环依赖：{0}。", string.Join(" -> ", cycle));
                return false;
            }

            ManifestAsset asset;
            if (!assetMap.TryGetValue(assetName, out asset))
            {
                error = string.Format("依赖的资源 '{0}' 不存在。", assetName);
                return false;
            }

            states[assetName] = 1;
            path.Add(assetName);

            List<string> dependencies = SortedDistinct(asset.Dependencies);
            for (int i = 0; i < dependencies.Count; i++)
            {
                if (!VisitForTopologicalOrder(dependencies[i], assetMap, states, path, order, ref error))
                {
                    return false;
                }
            }

            path.RemoveAt(path.Count - 1);
            states[assetName] = 2;
            order.Add(assetName);
            return true;
        }

        private static List<string> SortedDistinct(List<string> values)
        {
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            List<string> results = new List<string>(values == null ? 0 : values.Count);
            if (values != null)
            {
                for (int i = 0; i < values.Count; i++)
                {
                    string value = values[i];
                    if (!string.IsNullOrEmpty(value) && seen.Add(value))
                    {
                        results.Add(value);
                    }
                }
            }

            results.Sort(StringComparer.Ordinal);
            return results;
        }

        private static int CompareAsset(ManifestAsset left, ManifestAsset right)
        {
            if (ReferenceEquals(left, right))
            {
                return 0;
            }

            if (left == null)
            {
                return 1;
            }

            if (right == null)
            {
                return -1;
            }

            return string.CompareOrdinal(left.Name, right.Name);
        }

        private static int CompareGroup(ManifestGroup left, ManifestGroup right)
        {
            if (ReferenceEquals(left, right))
            {
                return 0;
            }

            if (left == null)
            {
                return 1;
            }

            if (right == null)
            {
                return -1;
            }

            return string.CompareOrdinal(left.Name, right.Name);
        }
    }
}
