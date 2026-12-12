//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/FSM/PlayerState/
// Original project: Game Framework by Jiang Yin (MIT)
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework.Fsm;
using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>
    /// 玩家状态基类。
    /// </summary>
    /// <remarks>
    /// RE_BA 的每个状态都单独一个文件、并且实现 <c>IReference</c> 走引用池。
    /// 这里合并到一个文件，并去掉引用池（状态实例在 <c>CreateFsm</c> 时一次性创建，
    /// 生命周期与玩家一致，池化没有收益）。
    /// 切换优先级沿用 RE_BA 的注释：冲刺 &gt; 瞄准 &gt; 奔跑 &gt; 移动 &gt; 待机。
    /// </remarks>
    public abstract class PlayerStateBase : FsmState<PlayerLogic>
    {
        /// <inheritdoc/>
        protected override void OnEnter(IFsm<PlayerLogic> fsm)
        {
            base.OnEnter(fsm);
            fsm.Owner.OnStateChanged(string.Empty, GetType().Name);
        }

        /// <inheritdoc/>
        protected override void OnUpdate(IFsm<PlayerLogic> fsm, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(fsm, elapseSeconds, realElapseSeconds);
            PlayerLogic owner = fsm.Owner;
            UpdateState(fsm, owner, elapseSeconds);
        }

        /// <summary>
        /// 状态逻辑。
        /// </summary>
        protected abstract void UpdateState(IFsm<PlayerLogic> fsm, PlayerLogic owner, float elapseSeconds);

        /// <summary>
        /// 输入方向（世界空间，按相机 Y 轴投影；示例里相机固定看向 -Z）。
        /// </summary>
        protected static Vector3 GetMoveDirection(PlayerLogic owner)
        {
            Vector2 input = owner.InputFrame.Move;
            if (input.LengthSquared() < 0.0001f)
            {
                return Vector3.Zero;
            }

            // 相机固定朝 -Z，所以 x 是世界 X、y 是世界 -Z。
            Vector3 direction = new Vector3(input.X, 0f, -input.Y);
            return direction.LengthSquared() > 1f ? direction.Normalized() : direction;
        }

        /// <summary>
        /// 处理所有状态共有的高优先级切换（冲刺/瞄准/无输入）。
        /// </summary>
        /// <returns>是否已经切换状态。</returns>
        protected bool TryHandleCommonTransitions(IFsm<PlayerLogic> fsm, PlayerLogic owner)
        {
            if (owner.DashRequested && !(fsm.CurrentState is PlayerDashState))
            {
                owner.DashRequested = false;
                ChangeState<PlayerDashState>(fsm);
                return true;
            }

            return false;
        }
    }

    /// <summary>待机。</summary>
    public sealed class PlayerIdleState : PlayerStateBase
    {
        /// <inheritdoc/>
        protected override void UpdateState(IFsm<PlayerLogic> fsm, PlayerLogic owner, float elapseSeconds)
        {
            owner.DesiredVelocity = Vector3.Zero;

            if (TryHandleCommonTransitions(fsm, owner))
            {
                return;
            }

            Vector3 direction = GetMoveDirection(owner);
            if (direction != Vector3.Zero)
            {
                owner.DesiredForward = direction;
                ChangeState(fsm, owner.InputFrame.Run ? typeof(PlayerRunState) : typeof(PlayerMoveState));
                return;
            }

            if (owner.Aiming)
            {
                ChangeState<PlayerAimState>(fsm);
            }
        }
    }

    /// <summary>移动。</summary>
    public sealed class PlayerMoveState : PlayerStateBase
    {
        /// <inheritdoc/>
        protected override void UpdateState(IFsm<PlayerLogic> fsm, PlayerLogic owner, float elapseSeconds)
        {
            if (TryHandleCommonTransitions(fsm, owner))
            {
                return;
            }

            Vector3 direction = GetMoveDirection(owner);
            if (direction == Vector3.Zero)
            {
                owner.DesiredVelocity = Vector3.Zero;
                ChangeState<PlayerIdleState>(fsm);
                return;
            }

            if (owner.Aiming)
            {
                ChangeState<PlayerAimState>(fsm);
                return;
            }

            if (owner.InputFrame.Run)
            {
                ChangeState<PlayerRunState>(fsm);
                return;
            }

            owner.DesiredForward = direction;
            owner.DesiredVelocity = direction * owner.ConstantData.Speed;
        }
    }

    /// <summary>奔跑。</summary>
    public sealed class PlayerRunState : PlayerStateBase
    {
        /// <inheritdoc/>
        protected override void UpdateState(IFsm<PlayerLogic> fsm, PlayerLogic owner, float elapseSeconds)
        {
            if (TryHandleCommonTransitions(fsm, owner))
            {
                return;
            }

            Vector3 direction = GetMoveDirection(owner);
            if (direction == Vector3.Zero)
            {
                owner.DesiredVelocity = Vector3.Zero;
                ChangeState<PlayerIdleState>(fsm);
                return;
            }

            if (owner.Aiming | !owner.InputFrame.Run)
            {
                ChangeState<PlayerMoveState>(fsm);
                return;
            }

            owner.DesiredForward = direction;
            owner.DesiredVelocity = direction * owner.ConstantData.Speed * owner.ConstantData.RunMultiplier;
        }
    }

    /// <summary>冲刺。</summary>
    public sealed class PlayerDashState : PlayerStateBase
    {
        private float m_Elapsed;
        private Vector3 m_Direction;

        /// <inheritdoc/>
        protected override void OnEnter(IFsm<PlayerLogic> fsm)
        {
            base.OnEnter(fsm);
            PlayerLogic owner = fsm.Owner;
            m_Elapsed = 0f;
            Vector3 direction = GetMoveDirection(owner);
            m_Direction = direction != Vector3.Zero ? direction : owner.DesiredForward;
            if (m_Direction.LengthSquared() < 0.0001f)
            {
                m_Direction = Vector3.Forward;
            }

            m_Direction = m_Direction.Normalized();
            owner.DesiredForward = m_Direction;
        }

        /// <inheritdoc/>
        protected override void UpdateState(IFsm<PlayerLogic> fsm, PlayerLogic owner, float elapseSeconds)
        {
            m_Elapsed += elapseSeconds;
            owner.DesiredVelocity = m_Direction * owner.ConstantData.DashSpeed;

            if (m_Elapsed < owner.ConstantData.DashDuration)
            {
                return;
            }

            owner.DesiredVelocity = Vector3.Zero;
            if (GetMoveDirection(owner) != Vector3.Zero)
            {
                ChangeState(fsm, owner.InputFrame.Run ? typeof(PlayerRunState) : typeof(PlayerMoveState));
            }
            else
            {
                ChangeState<PlayerIdleState>(fsm);
            }
        }
    }

    /// <summary>瞄准（移动速度降低，可射击）。</summary>
    public sealed class PlayerAimState : PlayerStateBase
    {
        /// <inheritdoc/>
        protected override void UpdateState(IFsm<PlayerLogic> fsm, PlayerLogic owner, float elapseSeconds)
        {
            if (TryHandleCommonTransitions(fsm, owner))
            {
                return;
            }

            if (!owner.Aiming)
            {
                owner.DesiredVelocity = Vector3.Zero;
                ChangeState(fsm, GetMoveDirection(owner) != Vector3.Zero ? typeof(PlayerMoveState) : typeof(PlayerIdleState));
                return;
            }

            if (owner.InputFrame.Shoot)
            {
                Log.Info("玩家射击（示例：无弹道实现）");
            }

            Vector3 direction = GetMoveDirection(owner);
            owner.DesiredVelocity = direction * owner.ConstantData.Speed * owner.ConstantData.AimMoveMultiplier;
            if (direction != Vector3.Zero)
            {
                owner.DesiredForward = direction;
            }
        }
    }
}
