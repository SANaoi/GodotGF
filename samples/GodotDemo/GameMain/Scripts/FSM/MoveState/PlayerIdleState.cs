//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/FSM/PlayerState/MoveState/
//------------------------------------------------------------

using GameFramework;
using GameFramework.Fsm;
using Godot;

namespace GodotDemo.GameMain
{
    public sealed class PlayerIdleState : FsmState<PlayerLogic>, IReference
    {
        public static PlayerIdleState Create() => ReferencePool.Acquire<PlayerIdleState>();

        protected override void OnEnter(IFsm<PlayerLogic> fsm)
        {
            base.OnEnter(fsm);
            fsm.Owner.OnMoveStateChanged(nameof(PlayerIdleState));
        }

        protected override void OnUpdate(IFsm<PlayerLogic> fsm, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(fsm, elapseSeconds, realElapseSeconds);
            PlayerLogic owner = fsm.Owner;
            owner.DesiredVelocity = Vector3.Zero;

            if (owner.TryConsumeDash())
            {
                ChangeState<PlayerDashState>(fsm);
                return;
            }

            Vector3 direction = owner.GetMoveDirection();
            if (direction != Vector3.Zero)
            {
                owner.DesiredForward = direction;
                bool shouldRun = owner.InputFrame.Run && !owner.IsAimOrShootState;
                ChangeState(fsm, shouldRun ? typeof(PlayerRunState) : typeof(PlayerMoveState));
            }
        }

        public void Clear()
        {
        }
    }
}
