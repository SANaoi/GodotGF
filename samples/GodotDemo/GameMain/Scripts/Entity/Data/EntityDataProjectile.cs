//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/Entity/EntityData/EntityDataProjectile.cs
//------------------------------------------------------------

using GameFramework;
using GameFramework.DataTable;
using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>投射物实体数据（自动从 DRProjectile 配置表读取伤害、射速与命中特效）。</summary>
    public sealed class EntityDataProjectile : EntityData
    {
        public int OwnerId { get; private set; }

        public CampType OwnerCamp { get; private set; }

        public float Damage { get; private set; }

        public float Speed { get; private set; }

        public float SplashDamage { get; private set; }

        public float SplashRange { get; private set; }

        public int HitEffectId { get; private set; }

        public Vector3 Direction { get; private set; } = Vector3.Forward;

        public static EntityDataProjectile Create(
            int entityId,
            int typeId,
            int ownerId,
            CampType ownerCamp,
            Vector3 position,
            Vector3 direction)
        {
            EntityDataProjectile data = ReferencePool.Acquire<EntityDataProjectile>();
            data.Id = entityId;
            data.TypeId = typeId;
            data.OwnerId = ownerId;
            data.OwnerCamp = ownerCamp;
            data.Position = position;
            Vector3 normalizedDir = direction.LengthSquared() > 0.0001f ? direction.Normalized() : Vector3.Forward;
            data.Direction = normalizedDir;
            data.Rotation = Basis.LookingAt(normalizedDir, Vector3.Up).GetRotationQuaternion();

            IDataTable<DRProjectile> dtProjectile = GameEntry.DataTable?.LoadDataTableFromFile<DRProjectile>("Projectile");
            DRProjectile row = dtProjectile?.GetDataRow(typeId);
            if (row != null)
            {
                data.Damage = row.Damage;
                data.Speed = row.Speed;
                data.SplashDamage = row.SplashDamage;
                data.SplashRange = row.SplashRange;
                data.HitEffectId = row.HitEffectId;
            }
            else
            {
                Log.Warning("Can not find projectile id '{0}' in Projectile data table.", typeId);
                data.Damage = 25f;
                data.Speed = 24f;
                data.HitEffectId = (int)EntityId.HitEffect;
            }

            return data;
        }

        public override void Clear()
        {
            base.Clear();
            OwnerId = 0;
            OwnerCamp = CampType.Unknown;
            Damage = 0f;
            Speed = 0f;
            SplashDamage = 0f;
            SplashRange = 0f;
            HitEffectId = 0;
            Direction = Vector3.Forward;
        }
    }
}
