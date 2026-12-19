//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/FSM/PlayerState/MoveState/
//------------------------------------------------------------

using GameFramework;
using GameFramework.Fsm;
using Godot;

namespace GodotDemo.GameMain
{
    public sealed class PlayerMoveState : FsmState<PlayerLogic>, IReference
    {
        public static PlayerMoveState Create() => ReferencePool.Acquire<PlayerMoveState>();

        protected override void OnEnter(IFsm<PlayerLogic> fsm)
        {
            base.OnEnter(fsm);
            fsm.Owner.OnMoveStateChanged(nameof(PlayerMoveState));
        }

        protected override void OnUpdate(IFsm<PlayerLogic> fsm, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(fsm, elapseSeconds, realElapseSeconds);
            PlayerLogic owner = fsm.Owner;

            if (owner.TryConsumeDash())
            {
                ChangeState<PlayerDashState>(fsm);
                return;
            }

            Vector3 direction = owner.GetMoveDirection();
            if (direction == Vector3.Zero)
            {
                owner.DesiredVelocity = Vector3.Zero;
                ChangeState<PlayerIdleState>(fsm);
                return;
            }

            if (owner.InputFrame.Run && !owner.IsAimOrShootState)
            {
                ChangeState<PlayerRunState>(fsm);
                return;
            }

            float speed = owner.BaseSpeed * (owner.IsAimOrShootState ? PlayerConstantData.AimMoveMultiplier : 1f);
            owner.DesiredForward = direction;
            owner.DesiredVelocity = direction * speed;
        }

        public void Clear()
        {
        }
    }
}
