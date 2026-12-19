//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/FSM/PlayerState/MoveState/
//------------------------------------------------------------

using GameFramework;
using GameFramework.Fsm;
using Godot;

namespace GodotDemo.GameMain
{
    public sealed class PlayerDashState : FsmState<PlayerLogic>, IReference
    {
        private float m_Elapsed;
        private Vector3 m_Direction;

        public static PlayerDashState Create() => ReferencePool.Acquire<PlayerDashState>();

        protected override void OnEnter(IFsm<PlayerLogic> fsm)
        {
            base.OnEnter(fsm);
            PlayerLogic owner = fsm.Owner;
            m_Elapsed = 0f;

            Vector3 direction = owner.GetMoveDirection();
            m_Direction = direction != Vector3.Zero ? direction : owner.DesiredForward;
            if (m_Direction.LengthSquared() < 0.0001f)
            {
                m_Direction = Vector3.Forward;
            }

            m_Direction = m_Direction.Normalized();
            owner.DesiredForward = m_Direction;
            owner.IsDashing = true;
            owner.OnMoveStateChanged(nameof(PlayerDashState));
        }

        protected override void OnUpdate(IFsm<PlayerLogic> fsm, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(fsm, elapseSeconds, realElapseSeconds);
            PlayerLogic owner = fsm.Owner;
            m_Elapsed += elapseSeconds;
            owner.DesiredVelocity = m_Direction * PlayerConstantData.DashData.DashSpeed;

            if (m_Elapsed < PlayerConstantData.DashData.DashDuration)
            {
                return;
            }

            owner.DesiredVelocity = Vector3.Zero;
            if (owner.GetMoveDirection() != Vector3.Zero)
            {
                bool shouldRun = owner.InputFrame.Run && !owner.IsAimOrShootState;
                ChangeState(fsm, shouldRun ? typeof(PlayerRunState) : typeof(PlayerMoveState));
            }
            else
            {
                ChangeState<PlayerIdleState>(fsm);
            }
        }

        protected override void OnLeave(IFsm<PlayerLogic> fsm, bool isShutdown)
        {
            if (fsm?.Owner != null)
            {
                fsm.Owner.IsDashing = false;
            }

            base.OnLeave(fsm, isShutdown);
        }

        public void Clear()
        {
            m_Elapsed = 0f;
            m_Direction = Vector3.Zero;
        }
    }
}
