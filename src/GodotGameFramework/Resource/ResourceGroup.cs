//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework.Resource;
using System;
using System.Collections.Generic;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 资源组（Godot 实现）。
    /// </summary>
    /// <remarks>
    /// 上游 <c>ResourceGroup</c> 统计的是“版本资源列表里的资源”，用于按组更新与批量卸载。
    /// Godot 没有 bundle，资源组直接对应清单里的 <c>groups</c>；本类的统计口径：
    /// <list type="bullet">
    /// <item><see cref="TotalCount"/> / <see cref="TotalLength"/>：组内资源总数与清单记录的总大小；</item>
    /// <item><see cref="ReadyCount"/> / <see cref="ReadyLength"/>：已经载入内存（引用计数 &gt; 0 或仍在对象池里）的资源；</item>
    /// <item><see cref="Ready"/>：组内资源是否全部就绪（可立即 <c>LoadAsset</c> 命中缓存）；</item>
    /// <item>“压缩后大小”没有意义（Godot 的 pck 压缩由引擎决定），因此与原始大小一致。</item>
    /// </list>
    /// 统计是惰性计算的（每次访问遍历组内资源名），资源组通常只有几十到几百个资源，开销可接受。
    /// </remarks>
    internal sealed partial class ResourceGroup : IResourceGroup
    {
        private readonly GodotResourceManager m_ResourceManager;
        private readonly List<string> m_AssetNames;

        /// <summary>
        /// 初始化资源组的新实例。
        /// </summary>
        /// <param name="resourceManager">所属资源管理器。</param>
        /// <param name="name">资源组名称。</param>
        /// <param name="assetNames">组内资源名称集合。</param>
        public ResourceGroup(GodotResourceManager resourceManager, string name, IEnumerable<string> assetNames)
        {
            m_ResourceManager = resourceManager;
            Name = name ?? string.Empty;
            m_AssetNames = new List<string>();
            if (assetNames != null)
            {
                foreach (string assetName in assetNames)
                {
                    if (!string.IsNullOrEmpty(assetName) && !m_AssetNames.Contains(assetName))
                    {
                        m_AssetNames.Add(assetName);
                    }
                }
            }

            m_AssetNames.Sort(StringComparer.Ordinal);
        }

        /// <summary>
        /// 获取资源组名称。
        /// </summary>
        public string Name
        {
            get;
        }

        /// <summary>
        /// 获取资源组是否准备完毕。
        /// </summary>
        public bool Ready
        {
            get
            {
                return ReadyCount >= TotalCount;
            }
        }

        /// <summary>
        /// 获取资源组包含资源数量。
        /// </summary>
        public int TotalCount
        {
            get
            {
                return m_AssetNames.Count;
            }
        }

        /// <summary>
        /// 获取资源组中已准备完成资源数量。
        /// </summary>
        public int ReadyCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < m_AssetNames.Count; i++)
                {
                    if (m_ResourceManager.IsAssetLoaded(m_AssetNames[i]))
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>
        /// 获取资源组包含资源的总大小。
        /// </summary>
        public long TotalLength
        {
            get
            {
                long total = 0L;
                for (int i = 0; i < m_AssetNames.Count; i++)
                {
                    total += m_ResourceManager.GetAssetLength(m_AssetNames[i]);
                }

                return total;
            }
        }

        /// <summary>
        /// 获取资源组包含资源压缩后的总大小。
        /// </summary>
        public long TotalCompressedLength
        {
            get
            {
                // Godot 的压缩由 pck / 导入管线决定，清单不记录压缩后大小，按未压缩处理。
                return TotalLength;
            }
        }

        /// <summary>
        /// 获取资源组中已准备完成资源的总大小。
        /// </summary>
        public long ReadyLength
        {
            get
            {
                long total = 0L;
                for (int i = 0; i < m_AssetNames.Count; i++)
                {
                    if (m_ResourceManager.IsAssetLoaded(m_AssetNames[i]))
                    {
                        total += m_ResourceManager.GetAssetLength(m_AssetNames[i]);
                    }
                }

                return total;
            }
        }

        /// <summary>
        /// 获取资源组中已准备完成资源压缩后的总大小。
        /// </summary>
        public long ReadyCompressedLength
        {
            get
            {
                return ReadyLength;
            }
        }

        /// <summary>
        /// 获取资源组的完成进度。
        /// </summary>
        public float Progress
        {
            get
            {
                int totalCount = TotalCount;
                if (totalCount <= 0)
                {
                    return 1f;
                }

                return (float)ReadyCount / totalCount;
            }
        }

        /// <summary>
        /// 获取资源组包含的资源名称列表。
        /// </summary>
        /// <returns>资源组包含的资源名称列表。</returns>
        public string[] GetResourceNames()
        {
            return m_AssetNames.ToArray();
        }

        /// <summary>
        /// 获取资源组包含的资源名称列表。
        /// </summary>
        /// <param name="results">资源组包含的资源名称列表。</param>
        public void GetResourceNames(List<string> results)
        {
            if (results == null)
            {
                return;
            }

            results.AddRange(m_AssetNames);
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            return string.Format("{0} ({1}/{2})", Name, ReadyCount, TotalCount);
        }
    }
}
