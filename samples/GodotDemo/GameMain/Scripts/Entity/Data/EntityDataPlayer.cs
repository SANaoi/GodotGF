//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/Entity/EntityData/EntityDataPlayer.cs
//------------------------------------------------------------

using GameFramework;
using GameFramework.DataTable;
using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>玩家实体数据（自动从 DRPlayer 配置表读取属性）。</summary>
    public sealed class EntityDataPlayer : EntityDataCharacter
    {
        public float MaxHP { get; private set; }

        public float Speed { get; private set; }

        public int ProjectileEntityId { get; private set; }

        public string ProjectileType { get; private set; } = string.Empty;

        public IPlayerInputSource InputSource { get; private set; }

        public static EntityDataPlayer Create(
            int entityId,
            int typeId,
            CampType ownerCamp,
            Vector3 position,
            IPlayerInputSource inputSource)
        {
            EntityDataPlayer data = ReferencePool.Acquire<EntityDataPlayer>();
            data.Id = entityId;
            data.TypeId = typeId;
            data.OwnerCamp = ownerCamp;
            data.Position = position;
            data.Rotation = Quaternion.Identity;
            data.InputSource = inputSource;

            IDataTable<DRPlayer> dtPlayer = GameEntry.DataTable?.LoadDataTableFromFile<DRPlayer>("Player");
            DRPlayer row = dtPlayer?.GetDataRow(typeId);
            if (row != null)
            {
                data.MaxHP = row.HP;
                data.Speed = row.Speed;
                data.ProjectileEntityId = row.ProjectileEntityId;
                data.ProjectileType = row.ProjectileType;
            }
            else
            {
                Log.Warning("Can not find Player id '{0}' in Player data table.", typeId);
                data.MaxHP = 100f;
                data.Speed = 3f;
                data.ProjectileEntityId = (int)EntityId.Projectile;
                data.ProjectileType = nameof(ProjectileRifleLogic);
            }

            return data;
        }

        public override void Clear()
        {
            base.Clear();
            MaxHP = 0f;
            Speed = 0f;
            ProjectileEntityId = 0;
            ProjectileType = string.Empty;
            InputSource = null;
        }
    }
}
