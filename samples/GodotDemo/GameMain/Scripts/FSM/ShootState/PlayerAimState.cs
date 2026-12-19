//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/FSM/PlayerState/ShootState/PlayerAimState.cs
//------------------------------------------------------------

using GameFramework;
using GameFramework.Fsm;

namespace GodotDemo.GameMain
{
    public sealed class PlayerAimState : FsmState<PlayerLogic>, IReference
    {
        public static PlayerAimState Create() => ReferencePool.Acquire<PlayerAimState>();

        protected override void OnEnter(IFsm<PlayerLogic> fsm)
        {
            base.OnEnter(fsm);
            fsm.Owner.IsAimOrShootState = true;
            fsm.Owner.OnShootStateChanged(nameof(PlayerAimState));
        }

        protected override void OnUpdate(IFsm<PlayerLogic> fsm, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(fsm, elapseSeconds, realElapseSeconds);
            PlayerLogic owner = fsm.Owner;
            if (!owner.InputFrame.Aim && !owner.InputFrame.Shoot)
            {
                ChangeState<PlayerNormalState>(fsm);
            }
            else if (owner.InputFrame.Shoot)
            {
                ChangeState<PlayerShootState>(fsm);
            }
        }

        public void Clear()
        {
        }
    }
}
