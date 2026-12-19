//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/Entity/EntityLogic/Projectile/ProjectileLogicRifle.cs
//------------------------------------------------------------

using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>步枪子弹逻辑：使用 Godot 3D 射线检测命中、扣血并生成受击特效。</summary>
    public sealed class ProjectileRifleLogic : ProjectileLogic
    {
        protected override bool CheckHit(Node3D node, Vector3 from, Vector3 to)
        {
            World3D world = node.GetWorld3D();
            PhysicsDirectSpaceState3D spaceState = world?.DirectSpaceState;
            if (spaceState == null)
            {
                return false;
            }

            PhysicsRayQueryParameters3D query = PhysicsRayQueryParameters3D.Create(from, to);
            Entity ownerEntity = ProjectileData != null ? GameEntry.Entity?.GetEntity(ProjectileData.OwnerId) : null;
            if (ownerEntity?.EntityNode is CollisionObject3D ownerBody)
            {
                query.Exclude = new Godot.Collections.Array<Rid> { ownerBody.GetRid() };
            }

            Godot.Collections.Dictionary hit = spaceState.IntersectRay(query);
            if (hit == null || hit.Count == 0)
            {
                return false;
            }

            Vector3 hitPoint = hit["position"].AsVector3();
            Vector3 hitNormal = hit["normal"].AsVector3();
            Node collider = hit["collider"].AsGodotObject() as Node;

            node.GlobalPosition = hitPoint;
            SpawnCollisionParticles(hitPoint + hitNormal * 0.02f, hitNormal);

            EntityTargetableBase target = FindTargetableLogic(collider);
            if (target != null && ProjectileData != null && target.Id != ProjectileData.OwnerId)
            {
                target.TakeDamage(ProjectileData.Damage);
            }

            GameEntry.Event?.Fire(this, HideEntityInLevelEventArgs.Create(Id));
            return true;
        }

        private static EntityTargetableBase FindTargetableLogic(Node node)
        {
            Node current = node;
            while (current != null)
            {
                if (current.GetNodeOrNull<Entity>(Entity.EntityNodeName) is Entity entity
                    && entity.Logic is EntityTargetableBase targetable)
                {
                    return targetable;
                }

                current = current.GetParent();
            }

            return null;
        }
    }
}
