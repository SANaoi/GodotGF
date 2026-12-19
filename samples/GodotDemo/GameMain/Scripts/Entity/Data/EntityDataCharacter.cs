//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/Entity/EntityData/EntityDataCharacter.cs
//------------------------------------------------------------

namespace GodotDemo.GameMain
{
    /// <summary>角色/带阵营实体的公共数据基类。</summary>
    public class EntityDataCharacter : EntityData
    {
        public CampType OwnerCamp { get; set; } = CampType.Unknown;

        public override void Clear()
        {
            base.Clear();
            OwnerCamp = CampType.Unknown;
        }
    }
}
