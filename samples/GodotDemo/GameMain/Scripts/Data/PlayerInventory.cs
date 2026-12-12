//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/Level/PlayerInventory.cs
// Original project: Game Framework by Jiang Yin (MIT)
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework.DataTable;
using GodotGameFramework.Runtime;
using System;
using System.Collections.Generic;

namespace GodotDemo.GameMain
{
    /// <summary>
    /// 背包里的一格物品堆叠。
    /// </summary>
    public sealed class InventoryItemStack
    {
        private string m_CachedNameKey;

        /// <summary>物品编号（对应 DRItem.Id）。</summary>
        public int ItemId { get; private set; }

        /// <summary>数量。</summary>
        public int Count { get; private set; }

        /// <summary>
        /// 名称文本 Id。
        /// </summary>
        /// <remarks>
        /// RE_BA 原实现每次读这个属性都会查一次数据表（UI 每帧刷新时是灾难）。
        /// 这里查一次即缓存；数据表不会在运行期变化，缓存是安全的。
        /// </remarks>
        public string NameKey
        {
            get
            {
                if (m_CachedNameKey == null)
                {
                    IDataTable<DRItem> itemTable = GameEntry.GetComponent<DataTableComponent>()?.GetDataTable<DRItem>();
                    DRItem row = itemTable?.GetDataRow(ItemId);
                    m_CachedNameKey = row != null ? row.NameKey : string.Empty;
                }

                return m_CachedNameKey;
            }
        }

        /// <summary>构造一个物品堆叠。</summary>
        public InventoryItemStack(int itemId, int count)
        {
            ItemId = itemId;
            Count = count;
        }

        /// <summary>增加数量。</summary>
        public void Add(int count)
        {
            Count += count;
        }

        /// <summary>减少数量，返回是否已清空。</summary>
        public bool Remove(int count)
        {
            Count -= count;
            return Count <= 0;
        }
    }

    /// <summary>
    /// 玩家背包（对应 RE_BA 的 <c>PlayerInventory</c>）。
    /// </summary>
    /// <remarks>
    /// 纯数据类，不依赖 Godot 节点，方便单测。
    /// 与 RE_BA 的差异：拾取时合并同 Id 堆叠；容量可配置；变更通过事件通知 UI。
    /// </remarks>
    public sealed class PlayerInventory
    {
        private readonly List<InventoryItemStack> m_Items = new List<InventoryItemStack>();
        private readonly int m_Capacity;

        /// <summary>背包内容变更事件。</summary>
        public event Action Changed;

        /// <summary>构造背包。</summary>
        /// <param name="capacity">格子数量。</param>
        public PlayerInventory(int capacity = 24)
        {
            m_Capacity = capacity > 0 ? capacity : 24;
        }

        /// <summary>格子数量。</summary>
        public int Capacity
        {
            get
            {
                return m_Capacity;
            }
        }

        /// <summary>已用格子数量。</summary>
        public int UsedSlotCount
        {
            get
            {
                return m_Items.Count;
            }
        }

        /// <summary>只读的物品列表（按加入顺序）。</summary>
        public IReadOnlyList<InventoryItemStack> Items
        {
            get
            {
                return m_Items;
            }
        }

        /// <summary>
        /// 拾取物品：同 Id 叠加，否则占用新格子。返回是否成功。
        /// </summary>
        public bool AddItem(int itemId, int count = 1)
        {
            if (itemId <= 0 || count <= 0)
            {
                return false;
            }

            for (int i = 0; i < m_Items.Count; i++)
            {
                if (m_Items[i].ItemId == itemId)
                {
                    m_Items[i].Add(count);
                    Changed?.Invoke();
                    return true;
                }
            }

            if (m_Items.Count >= m_Capacity)
            {
                return false;
            }

            m_Items.Add(new InventoryItemStack(itemId, count));
            Changed?.Invoke();
            return true;
        }

        /// <summary>按编号移除，返回是否成功。</summary>
        public bool RemoveItem(int itemId, int count = 1)
        {
            for (int i = 0; i < m_Items.Count; i++)
            {
                if (m_Items[i].ItemId != itemId)
                {
                    continue;
                }

                if (m_Items[i].Remove(count))
                {
                    m_Items.RemoveAt(i);
                }

                Changed?.Invoke();
                return true;
            }

            return false;
        }

        /// <summary>清空背包。</summary>
        public void Clear()
        {
            m_Items.Clear();
            Changed?.Invoke();
        }
    }
}
