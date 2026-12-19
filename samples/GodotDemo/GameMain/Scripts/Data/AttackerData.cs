//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/Entity/EntityLogic/Player/AttackerData.cs
//------------------------------------------------------------

using GameFramework;

namespace GodotDemo.GameMain
{
    /// <summary>攻击者数据（随引用池复用，发射子弹时传入）。</summary>
    public sealed class AttackerData : IReference
    {
        public int AttackerId { get; private set; }

        public CampType CampType { get; private set; }

        public int ProjectileEntityId { get; private set; }

        public string ProjectileType { get; private set; }

        public static AttackerData Create(int attackerId, CampType campType, int projectileEntityId, string projectileType)
        {
            AttackerData data = ReferencePool.Acquire<AttackerData>();
            data.AttackerId = attackerId;
            data.CampType = campType;
            data.ProjectileEntityId = projectileEntityId;
            data.ProjectileType = projectileType ?? string.Empty;
            return data;
        }

        public void Clear()
        {
            AttackerId = 0;
            CampType = CampType.Unknown;
            ProjectileEntityId = 0;
            ProjectileType = string.Empty;
        }
    }
}
