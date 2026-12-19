//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/Entity/EntityData/EntityData.cs
//------------------------------------------------------------

using GameFramework;
using Godot;

namespace GodotDemo.GameMain
{
    /// <summary>实体数据基类（实现引用池复用，所有 ShowEntity 调用必须传 EntityData 子类）。</summary>
    public class EntityData : IReference
    {
        public int Id { get; set; }

        public int TypeId { get; set; }

        public Vector3 Position { get; set; } = Vector3.Zero;

        public Quaternion Rotation { get; set; } = Quaternion.Identity;

        public object UserData { get; protected set; }

        public static EntityData Create(int entityId, int typeId, Vector3 position, Quaternion rotation, object userData = null)
        {
            EntityData data = ReferencePool.Acquire<EntityData>();
            data.Id = entityId;
            data.TypeId = typeId;
            data.Position = position;
            data.Rotation = rotation;
            data.UserData = userData;
            return data;
        }

        public virtual void Clear()
        {
            Id = 0;
            TypeId = 0;
            Position = Vector3.Zero;
            Rotation = Quaternion.Identity;
            UserData = null;
        }
    }
}
