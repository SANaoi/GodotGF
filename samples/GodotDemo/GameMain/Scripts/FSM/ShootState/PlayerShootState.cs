//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/FSM/PlayerState/ShootState/PlayerShootState.cs
//------------------------------------------------------------

using GameFramework;
using GameFramework.Fsm;

namespace GodotDemo.GameMain
{
    public sealed class PlayerShootState : FsmState<PlayerLogic>, IReference
    {
        private float m_ShootTimer;

        public static PlayerShootState Create() => ReferencePool.Acquire<PlayerShootState>();

        protected override void OnEnter(IFsm<PlayerLogic> fsm)
        {
            base.OnEnter(fsm);
            PlayerLogic owner = fsm.Owner;
            owner.IsAimOrShootState = true;
            owner.OnShootStateChanged(nameof(PlayerShootState));

            // 进入射击状态时立即开火一次（对齐 RE_BA）。
            m_ShootTimer = PlayerConstantData.ShootData.ShootInterval;
        }

        protected override void OnUpdate(IFsm<PlayerLogic> fsm, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(fsm, elapseSeconds, realElapseSeconds);
            PlayerLogic owner = fsm.Owner;

            if (!owner.InputFrame.Aim && !owner.InputFrame.Shoot)
            {
                ChangeState<PlayerNormalState>(fsm);
                return;
            }

            if (owner.InputFrame.Aim && !owner.InputFrame.Shoot)
            {
                ChangeState<PlayerAimState>(fsm);
                return;
            }

            m_ShootTimer += elapseSeconds;
            if (m_ShootTimer >= PlayerConstantData.ShootData.ShootInterval)
            {
                m_ShootTimer = 0f;
                owner.FireProjectile();
            }
        }

        public void Clear()
        {
            m_ShootTimer = 0f;
        }
    }
}
