//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/Entity/EntityLogic/Projectile/ProjectileLogic.cs
//------------------------------------------------------------

using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>投射物基类：沿方向在物理帧推进，并委托子类做命中检测与特效生成。</summary>
    public abstract class ProjectileLogic : EntityLogicBase
    {
        protected EntityDataProjectile ProjectileData { get; private set; }

        private float m_ElapsedTime;
        private float m_LifeTime = 3f;
        private bool m_HitOrExpired;

        protected override void OnShow(object userData)
        {
            base.OnShow(userData);
            ProjectileData = userData as EntityDataProjectile;
            m_ElapsedTime = 0f;
            m_HitOrExpired = false;
        }

        protected override void OnHide(bool isShutdown, object userData)
        {
            ProjectileData = null;
            m_ElapsedTime = 0f;
            m_HitOrExpired = false;
            base.OnHide(isShutdown, userData);
        }

        protected override void OnPhysicsProcess(double delta)
        {
            if (m_HitOrExpired || IsPaused || ProjectileData == null || EntityNode is not Node3D node)
            {
                return;
            }

            float dt = (float)delta;
            Vector3 from = node.GlobalPosition;
            Vector3 to = from + ProjectileData.Direction * (ProjectileData.Speed * dt);

            if (CheckHit(node, from, to))
            {
                m_HitOrExpired = true;
                return;
            }

            node.GlobalPosition = to;
            m_ElapsedTime += dt;
            if (m_ElapsedTime >= m_LifeTime)
            {
                m_HitOrExpired = true;
                GameEntry.Event?.Fire(this, HideEntityInLevelEventArgs.Create(Id));
            }
        }

        protected abstract bool CheckHit(Node3D node, Vector3 from, Vector3 to);

        protected void SpawnCollisionParticles(Vector3 position, Vector3 normal)
        {
            if (ProjectileData == null || ProjectileData.HitEffectId == 0)
            {
                return;
            }

            Vector3 up = Mathf.Abs(normal.Dot(Vector3.Up)) > 0.99f ? Vector3.Forward : Vector3.Up;
            Quaternion rotation = Basis.LookingAt(normal.LengthSquared() > 0.0001f ? normal.Normalized() : Vector3.Up, up).GetRotationQuaternion();

            GameEntry.Event?.Fire(this, ShowEntityInLevelEventArgs.Create(
                typeof(ParticleAutoHideLogic),
                Constant.EntityGroup.Effect,
                "Entity",
                Constant.AssetPriority.EffectAsset,
                null,
                EntityData.Create(
                    GameEntry.Entity.GenerateEntitySerialId(),
                    ProjectileData.HitEffectId,
                    position,
                    rotation)));
        }
    }
}
