//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/FSM/PlayerState/ShootState/PlayerNormalState.cs
//------------------------------------------------------------

using GameFramework;
using GameFramework.Fsm;

namespace GodotDemo.GameMain
{
    public sealed class PlayerNormalState : FsmState<PlayerLogic>, IReference
    {
        public static PlayerNormalState Create() => ReferencePool.Acquire<PlayerNormalState>();

        protected override void OnEnter(IFsm<PlayerLogic> fsm)
        {
            base.OnEnter(fsm);
            fsm.Owner.IsAimOrShootState = false;
            fsm.Owner.OnShootStateChanged(nameof(PlayerNormalState));
        }

        protected override void OnUpdate(IFsm<PlayerLogic> fsm, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(fsm, elapseSeconds, realElapseSeconds);
            PlayerLogic owner = fsm.Owner;
            if (owner.InputFrame.Shoot)
            {
                ChangeState<PlayerShootState>(fsm);
            }
            else if (owner.InputFrame.Aim)
            {
                ChangeState<PlayerAimState>(fsm);
            }
        }

        public void Clear()
        {
        }
    }
}
