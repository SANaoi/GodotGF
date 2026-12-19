//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/Event/HideEntityInLevelEventArgs.cs
//------------------------------------------------------------

using GameFramework;
using GameFramework.Event;

namespace GodotDemo.GameMain
{
    /// <summary>请求关卡控制器（LevelControl）隐藏并回收指定实体。</summary>
    public sealed class HideEntityInLevelEventArgs : GameEventArgs
    {
        public static readonly int EventId = typeof(HideEntityInLevelEventArgs).GetHashCode();

        public override int Id => EventId;

        public int EntityId { get; private set; }

        public static HideEntityInLevelEventArgs Create(int entityId)
        {
            HideEntityInLevelEventArgs args = ReferencePool.Acquire<HideEntityInLevelEventArgs>();
            args.EntityId = entityId;
            return args;
        }

        public override void Clear()
        {
            EntityId = 0;
        }
    }
}
