//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/Event/PickupItemEventArgs.cs
//------------------------------------------------------------

using GameFramework;
using GameFramework.Event;

namespace GodotDemo.GameMain
{
    /// <summary>拾取物品事件。</summary>
    public sealed class PickupItemEventArgs : GameEventArgs
    {
        public static readonly int EventId = typeof(PickupItemEventArgs).GetHashCode();

        public override int Id => EventId;

        /// <summary>场景中物品实体的序列编号（用于拾取后回收实体）。</summary>
        public int ItemEntityId { get; private set; }

        /// <summary>物品配置表编号（对应 DRItem.Id）。</summary>
        public int ItemId { get; private set; }

        /// <summary>拾取数量。</summary>
        public int Count { get; private set; }

        /// <summary>拾取者实体编号。</summary>
        public int PickerEntityId { get; private set; }

        public static PickupItemEventArgs Create(int itemEntityId, int itemId, int count, int pickerEntityId)
        {
            PickupItemEventArgs args = ReferencePool.Acquire<PickupItemEventArgs>();
            args.ItemEntityId = itemEntityId;
            args.ItemId = itemId;
            args.Count = count;
            args.PickerEntityId = pickerEntityId;
            return args;
        }

        public override void Clear()
        {
            ItemEntityId = 0;
            ItemId = 0;
            Count = 0;
            PickerEntityId = 0;
        }
    }
}
