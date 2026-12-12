//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/Event/PickupItemEventArgs.cs
// Original project: Game Framework by Jiang Yin (MIT)
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.Event;

namespace GodotDemo.GameMain
{
    /// <summary>
    /// 拾取物品事件（对应 RE_BA 的 <c>PickupItemEventArgs</c>）。
    /// </summary>
    /// <remarks>
    /// 与 RE_BA 一致：事件参数走引用池，<see cref="Clear"/> 必须复位全部字段。
    /// 差异：RE_BA 把「物品编号 / 数量 / 来源实体」放在事件里，这里额外带上是否成功，
    /// 让 UI 不必再去查背包状态。
    /// </remarks>
    public sealed class PickupItemEventArgs : GameEventArgs
    {
        /// <summary>事件编号。</summary>
        public static readonly int EventId = typeof(PickupItemEventArgs).GetHashCode();

        /// <inheritdoc/>
        public override int Id
        {
            get
            {
                return EventId;
            }
        }

        /// <summary>物品编号。</summary>
        public int ItemId { get; private set; }

        /// <summary>数量。</summary>
        public int Count { get; private set; }

        /// <summary>是否拾取成功。</summary>
        public bool Success { get; private set; }

        /// <summary>来源实体编号（0 表示没有）。</summary>
        public int SourceEntityId { get; private set; }

        /// <summary>创建事件参数。</summary>
        public static PickupItemEventArgs Create(int itemId, int count, bool success, int sourceEntityId)
        {
            PickupItemEventArgs eventArgs = ReferencePool.Acquire<PickupItemEventArgs>();
            eventArgs.ItemId = itemId;
            eventArgs.Count = count;
            eventArgs.Success = success;
            eventArgs.SourceEntityId = sourceEntityId;
            return eventArgs;
        }

        /// <inheritdoc/>
        public override void Clear()
        {
            ItemId = 0;
            Count = 0;
            Success = false;
            SourceEntityId = 0;
        }
    }
}
