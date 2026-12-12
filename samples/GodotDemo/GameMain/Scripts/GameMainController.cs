//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Original project: Game Framework by Jiang Yin (MIT)
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using System;
using GameFramework;
using GameFramework.DataTable;
using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>
    /// RE_BA 玩法的整合示例：数据表 → 背包 → 拾取事件 → HUD。
    /// </summary>
    /// <remarks>
    /// 这条链路刻意串起了 4 个模块，用来验证「框架 + RE_BA 玩法层」能在 Godot 里跑通：
    /// <list type="number">
    /// <item>DataTableComponent：读取 RE_BA 产出的 <c>Item.bytes</c>；</item>
    /// <item>EventComponent：抛出/接收 <see cref="PickupItemEventArgs"/>；</item>
    /// <item>PlayerInventory：纯数据背包（RE_BA 的 <c>PlayerInventory</c> 移植）；</item>
    /// <item>HUD：把结果展示出来。</item>
    /// </list>
    /// </remarks>
    public partial class GameMainController : Node
    {
        private const int EnvelopeItemId = 5000;
        private const string ItemDataTablePath = "res://GameMain/DataTables/Item.bytes";
        private const string ItemDataTableName = "Item";

        private DataTableComponent m_DataTableComponent;
        private EventComponent m_EventComponent;
        private Label m_ItemInfoLabel;

        private PlayerInventory m_Inventory;
        private DRItem m_Envelope;

        private bool m_Initialized;
        private int m_PickupCount;

        /// <summary>当前玩家背包。</summary>
        public PlayerInventory Inventory
        {
            get
            {
                return m_Inventory;
            }
        }

        /// <inheritdoc/>
        public override void _Ready()
        {
            m_DataTableComponent = GameEntry.GetComponent<DataTableComponent>();
            m_EventComponent = GameEntry.GetComponent<EventComponent>();
            m_ItemInfoLabel = GetNodeOrNull<Label>("../HUD/ItemInfo");

            if (m_DataTableComponent == null || m_EventComponent == null)
            {
                Log.Error("GameMainController: DataTable/Event component missing.");
                return;
            }

            m_Inventory = new PlayerInventory(24);
            m_Inventory.Changed += OnInventoryChanged;

            m_EventComponent.Subscribe(PickupItemEventArgs.EventId, OnPickupItem);

            LoadItemDataTable();
        }

        /// <inheritdoc/>
        public override void _ExitTree()
        {
            m_EventComponent?.Unsubscribe(PickupItemEventArgs.EventId, OnPickupItem);
            if (m_Inventory != null)
            {
                m_Inventory.Changed -= OnInventoryChanged;
            }
        }

        /// <summary>
        /// 模拟拾取：把信封放进背包并抛出拾取事件。
        /// </summary>
        public void PickupEnvelope()
        {
            if (!m_Initialized)
            {
                return;
            }

            bool success = m_Inventory.AddItem(EnvelopeItemId, 1);
            m_PickupCount++;
            m_EventComponent.Fire(this, PickupItemEventArgs.Create(EnvelopeItemId, 1, success, 0));
        }

        private void LoadItemDataTable()
        {
            try
            {
                DataTableBase tableBase;
                if (m_DataTableComponent.HasDataTable<DRItem>(ItemDataTableName))
                {
                    tableBase = m_DataTableComponent.GetDataTable(typeof(DRItem), ItemDataTableName);
                }
                else
                {
                    tableBase = m_DataTableComponent.CreateDataTable(typeof(DRItem), ItemDataTableName);
                }

                if (!m_DataTableComponent.ReadDataFromFile(tableBase, ItemDataTablePath))
                {
                    Log.Error("读取物品数据表失败：{0}", ItemDataTablePath);
                    return;
                }

                IDataTable<DRItem> itemTable = m_DataTableComponent.GetDataTable<DRItem>(ItemDataTableName);
                m_Envelope = itemTable.GetDataRow(EnvelopeItemId);
                if (m_Envelope == null)
                {
                    Log.Error("数据表里找不到物品 {0}", EnvelopeItemId);
                    return;
                }

                m_Initialized = true;
                Log.Info("物品数据表加载完成：Id={0} NameKey={1} Icon={2}（共 {3} 行）",
                    m_Envelope.Id, m_Envelope.NameKey, m_Envelope.IconAsset, itemTable.Count);

                // 启动时先拾取一次，把完整链路跑起来。
                PickupEnvelope();
            }
            catch (Exception exception)
            {
                Log.Error("加载物品数据表异常：{0}", exception);
            }
        }

        private void OnPickupItem(object sender, GameFramework.Event.GameEventArgs e)
        {
            PickupItemEventArgs args = (PickupItemEventArgs)e;
            string nameKey = m_Envelope != null ? m_Envelope.NameKey : args.ItemId.ToString();
            Log.Info("拾取事件：ItemId={0} Count={1} Success={2} NameKey={3}",
                args.ItemId, args.Count, args.Success, nameKey);
        }

        private void OnInventoryChanged()
        {
            if (m_ItemInfoLabel == null)
            {
                return;
            }

            if (m_Inventory.UsedSlotCount == 0)
            {
                m_ItemInfoLabel.Text = "背包：空";
                return;
            }

            InventoryItemStack first = m_Inventory.Items[0];
            m_ItemInfoLabel.Text = $"背包：{first.NameKey} x{first.Count}（{m_Inventory.UsedSlotCount}/{m_Inventory.Capacity} 格，拾取 {m_PickupCount} 次）";
        }
    }
}
