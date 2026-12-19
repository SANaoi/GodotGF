//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/Entity/EntityData/EntiyDataItem.cs
//------------------------------------------------------------

using GameFramework;
using GameFramework.DataTable;
using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>可拾取物品实体数据（校验 DRItem 配置表）。</summary>
    public sealed class EntityDataItem : EntityData
    {
        public int ItemId { get; private set; }

        public int Count { get; private set; }

        public static EntityDataItem Create(int entityId, int typeId, int count, Vector3 position)
        {
            EntityDataItem data = ReferencePool.Acquire<EntityDataItem>();
            data.Id = entityId;
            data.TypeId = typeId;
            data.ItemId = typeId;
            data.Count = count;
            data.Position = position;
            data.Rotation = Quaternion.Identity;

            IDataTable<DRItem> dtItem = GameEntry.DataTable?.LoadDataTableFromFile<DRItem>("Item");
            if (dtItem?.GetDataRow(typeId) == null)
            {
                Log.Warning("Can not find Item id '{0}' in Item data table.", typeId);
            }

            return data;
        }

        public override void Clear()
        {
            base.Clear();
            ItemId = 0;
            Count = 0;
        }
    }
}
