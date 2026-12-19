//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
//------------------------------------------------------------

using GameFramework;
using Godot;

namespace GodotDemo.GameMain
{
    /// <summary>通用可受击目标实体数据（用于靶子、木箱等）。</summary>
    public sealed class EntityDataTargetable : EntityDataCharacter
    {
        public float MaxHP { get; private set; }

        public static EntityDataTargetable Create(
            int entityId,
            int typeId,
            CampType ownerCamp,
            Vector3 position,
            float maxHP = 100f)
        {
            EntityDataTargetable data = ReferencePool.Acquire<EntityDataTargetable>();
            data.Id = entityId;
            data.TypeId = typeId;
            data.OwnerCamp = ownerCamp;
            data.Position = position;
            data.Rotation = Quaternion.Identity;
            data.MaxHP = maxHP;
            return data;
        }

        public override void Clear()
        {
            base.Clear();
            MaxHP = 0f;
        }
    }
}
