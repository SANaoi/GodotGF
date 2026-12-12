//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework.Resource;
using System.Collections.Generic;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 资源组集合（Godot 实现）。
    /// </summary>
    /// <remarks>
    /// 对应上游 <c>ResourceGroupCollection</c>：把若干资源组当成一个整体统计，
    /// 用于“这批资源都准备好了吗”这类判断。
    /// </remarks>
    internal sealed partial class ResourceGroupCollection : IResourceGroupCollection
    {
        private readonly List<IResourceGroup> m_ResourceGroups;

        /// <summary>
        /// 初始化资源组集合的新实例。
        /// </summary>
        /// <param name="resourceGroups">资源组集合。</param>
        public ResourceGroupCollection(IEnumerable<IResourceGroup> resourceGroups)
        {
            m_ResourceGroups = new List<IResourceGroup>();
            if (resourceGroups != null)
            {
                foreach (IResourceGroup resourceGroup in resourceGroups)
                {
                    if (resourceGroup != null && !m_ResourceGroups.Contains(resourceGroup))
                    {
                        m_ResourceGroups.Add(resourceGroup);
                    }
                }
            }
        }

        /// <summary>
        /// 获取资源组集合是否准备完毕。
        /// </summary>
        public bool Ready
        {
            get
            {
                for (int i = 0; i < m_ResourceGroups.Count; i++)
                {
                    if (!m_ResourceGroups[i].Ready)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        /// <summary>
        /// 获取资源组集合包含资源数量。
        /// </summary>
        public int TotalCount
        {
            get
            {
                int total = 0;
                for (int i = 0; i < m_ResourceGroups.Count; i++)
                {
                    total += m_ResourceGroups[i].TotalCount;
                }

                return total;
            }
        }

        /// <summary>
        /// 获取资源组集合中已准备完成资源数量。
        /// </summary>
        public int ReadyCount
        {
            get
            {
                int total = 0;
                for (int i = 0; i < m_ResourceGroups.Count; i++)
                {
                    total += m_ResourceGroups[i].ReadyCount;
                }

                return total;
            }
        }

        /// <summary>
        /// 获取资源组集合包含资源的总大小。
        /// </summary>
        public long TotalLength
        {
            get
            {
                long total = 0L;
                for (int i = 0; i < m_ResourceGroups.Count; i++)
                {
                    total += m_ResourceGroups[i].TotalLength;
                }

                return total;
            }
        }

        /// <summary>
        /// 获取资源组集合包含资源压缩后的总大小。
        /// </summary>
        public long TotalCompressedLength
        {
            get
            {
                long total = 0L;
                for (int i = 0; i < m_ResourceGroups.Count; i++)
                {
                    total += m_ResourceGroups[i].TotalCompressedLength;
                }

                return total;
            }
        }

        /// <summary>
        /// 获取资源组集合中已准备完成资源的总大小。
        /// </summary>
        public long ReadyLength
        {
            get
            {
                long total = 0L;
                for (int i = 0; i < m_ResourceGroups.Count; i++)
                {
                    total += m_ResourceGroups[i].ReadyLength;
                }

                return total;
            }
        }

        /// <summary>
        /// 获取资源组集合中已准备完成资源压缩后的总大小。
        /// </summary>
        public long ReadyCompressedLength
        {
            get
            {
                long total = 0L;
                for (int i = 0; i < m_ResourceGroups.Count; i++)
                {
                    total += m_ResourceGroups[i].ReadyCompressedLength;
                }

                return total;
            }
        }

        /// <summary>
        /// 获取资源组集合的完成进度。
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
        /// 获取资源组集合包含的资源组列表。
        /// </summary>
        /// <returns>资源组集合包含的资源组列表。</returns>
        public IResourceGroup[] GetResourceGroups()
        {
            return m_ResourceGroups.ToArray();
        }

        /// <summary>
        /// 获取资源组集合包含的资源名称列表。
        /// </summary>
        /// <returns>资源组集合包含的资源名称列表。</returns>
        public string[] GetResourceNames()
        {
            List<string> results = new List<string>();
            GetResourceNames(results);
            results.Sort(System.StringComparer.Ordinal);
            return results.ToArray();
        }

        /// <summary>
        /// 获取资源组集合包含的资源名称列表。
        /// </summary>
        /// <param name="results">资源组集合包含的资源名称列表。</param>
        public void GetResourceNames(List<string> results)
        {
            if (results == null)
            {
                return;
            }

            for (int i = 0; i < m_ResourceGroups.Count; i++)
            {
                m_ResourceGroups[i].GetResourceNames(results);
            }
        }
    }
}
