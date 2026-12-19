//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/Entity/EntityLogic/Player/PlayerLogic.cs
//------------------------------------------------------------

using System;
using GameFramework;
using GameFramework.Fsm;
using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>
    /// 玩家实体逻辑（继承 EntityTargetableBase）。
    /// 持有双并行有限状态机：MoveFsm（Idle/Move/Run/Dash）与 ShootFsm（Normal/Aim/Shoot）。
    /// </summary>
    public sealed class PlayerLogic : EntityTargetableBase
    {
        public const string MoveFsmName = "PlayerMoveFsm";
        public const string ShootFsmName = "PlayerShootFsm";

        private IFsm<PlayerLogic> m_MoveFsm;
        private IFsm<PlayerLogic> m_ShootFsm;
        private EntityDataPlayer m_PlayerData;
        private AttackerData m_AttackerData;
        private PlayerActor m_Actor;
        private float m_DashCooldownRemaining;
        private float m_LastCrosshairSize = -1f;

        public override float MaxHP => m_PlayerData != null ? m_PlayerData.MaxHP : 100f;

        public float BaseSpeed => m_PlayerData != null ? m_PlayerData.Speed : 3f;

        public IPlayerInputSource InputSource { get; private set; }

        public PlayerInputFrame InputFrame { get; private set; }

        public Vector3 DesiredVelocity { get; set; }

        public Vector3 DesiredForward { get; set; } = Vector3.Forward;

        public bool IsDashing { get; set; }

        public bool IsAimOrShootState { get; set; }

        public bool DashRequested { get; private set; }

        public bool CanDash => m_DashCooldownRemaining <= 0f;

        public string CurrentMoveStateName => m_MoveFsm?.CurrentState?.GetType().Name ?? string.Empty;

        public string CurrentShootStateName => m_ShootFsm?.CurrentState?.GetType().Name ?? string.Empty;

        public PlayerActor Actor => m_Actor;

        public AttackerData AttackerData => m_AttackerData;

        public Vector3 GetMoveDirection()
        {
            Vector2 input = InputFrame.Move;
            if (input.LengthSquared() < 0.0001f)
            {
                return Vector3.Zero;
            }

            Vector3 forward = m_Actor?.CameraRig?.HorizontalForward ?? Vector3.Forward;
            Vector3 right = m_Actor?.CameraRig?.HorizontalRight ?? Vector3.Right;
            Vector3 direction = right * input.X + forward * input.Y;
            return direction.LengthSquared() > 1f ? direction.Normalized() : direction;
        }

        public bool TryConsumeDash()
        {
            if (!DashRequested || IsDashing)
            {
                return false;
            }

            DashRequested = false;
            m_DashCooldownRemaining = PlayerConstantData.DashData.DashCooldown;
            return true;
        }

        public void FireProjectile()
        {
            if (m_AttackerData == null || m_Actor == null || m_AttackerData.ProjectileEntityId == 0)
            {
                return;
            }

            Type logicType = TypeUtility.GetEntityLogicType(m_AttackerData.ProjectileType) ?? typeof(ProjectileRifleLogic);
            Vector3 origin = m_Actor.MuzzleGlobalPosition;
            Vector3 direction = m_Actor.GetAimDirection();

            EntityDataProjectile data = EntityDataProjectile.Create(
                GameEntry.Entity.GenerateEntitySerialId(),
                m_AttackerData.ProjectileEntityId,
                m_AttackerData.AttackerId,
                m_AttackerData.CampType,
                origin,
                direction);

            GameEntry.Event?.Fire(this, ShowEntityInLevelEventArgs.Create(
                logicType,
                Constant.EntityGroup.Projectile,
                "Entity",
                Constant.AssetPriority.ProjectileAsset,
                null,
                data));
        }

        protected override void OnShow(object userData)
        {
            m_PlayerData = userData as EntityDataPlayer;
            base.OnShow(userData);

            m_Actor = EntityNode as PlayerActor;
            if (m_Actor == null)
            {
                Log.Error("PlayerLogic requires a PlayerActor root node.");
                return;
            }

            InputSource = m_PlayerData?.InputSource ?? new KeyboardPlayerInput();
            m_AttackerData = AttackerData.Create(
                Id,
                m_PlayerData?.OwnerCamp ?? CampType.Player,
                m_PlayerData?.ProjectileEntityId ?? (int)EntityId.Projectile,
                m_PlayerData?.ProjectileType ?? nameof(ProjectileRifleLogic));

            m_DashCooldownRemaining = 0f;
            m_LastCrosshairSize = -1f;
            IsDashing = false;
            IsAimOrShootState = false;
            DesiredVelocity = Vector3.Zero;
            DesiredForward = Vector3.Forward;

            m_Actor.Bind(this);
            CreateStateMachines();
            PublishCrosshairSize(force: true);
        }

        protected override void OnHide(bool isShutdown, object userData)
        {
            DestroyStateMachines();

            if (m_AttackerData != null)
            {
                ReferencePool.Release(m_AttackerData);
                m_AttackerData = null;
            }

            m_Actor?.Unbind(this);
            m_Actor = null;
            m_PlayerData = null;
            InputSource = null;
            InputFrame = default;
            DashRequested = false;
            IsDashing = false;
            IsAimOrShootState = false;
            DesiredVelocity = Vector3.Zero;

            base.OnHide(isShutdown, userData);
        }

        protected override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);
            PublishCrosshairSize(force: false);
        }

        protected override void OnPhysicsProcess(double delta)
        {
            float dt = (float)delta;
            if (m_DashCooldownRemaining > 0f)
            {
                m_DashCooldownRemaining -= dt;
            }

            if (IsPaused || UIWindowController.IsGameplayInputLocked)
            {
                InputFrame = default;
                DashRequested = false;
                DesiredVelocity = Vector3.Zero;
                m_Actor?.ApplyLogicFrame(delta);
                return;
            }

            InputFrame = InputSource?.Read() ?? default;
            if (InputFrame.Dash && CanDash && !IsDashing)
            {
                DashRequested = true;
            }

            m_Actor?.ApplyLogicFrame(delta);
        }

        public void OnMoveStateChanged(string to)
        {
            Log.Info("玩家移动状态：{0}", to);
            m_Actor?.PulseVisual();
        }

        public void OnShootStateChanged(string to)
        {
            Log.Info("玩家射击状态：{0}", to);
            m_Actor?.PulseVisual();
        }

        private void PublishCrosshairSize(bool force)
        {
            float size = PlayerConstantData.CrosshairData.RestingSize;
            if (InputFrame.Shoot || CurrentShootStateName == nameof(PlayerShootState))
            {
                size += PlayerConstantData.CrosshairData.ShootSpread;
            }

            if (InputFrame.Move.LengthSquared() > 0.0001f)
            {
                size += CurrentMoveStateName == nameof(PlayerRunState)
                    ? PlayerConstantData.CrosshairData.RunSpread
                    : PlayerConstantData.CrosshairData.WalkSpread;
            }

            if (IsAimOrShootState)
            {
                size += PlayerConstantData.CrosshairData.AimSpread;
            }

            size = Mathf.Clamp(size, PlayerConstantData.CrosshairData.MinSize, PlayerConstantData.CrosshairData.MaxSize);
            if (!force && Mathf.Abs(size - m_LastCrosshairSize) < 0.1f)
            {
                return;
            }

            m_LastCrosshairSize = size;
            GameEntry.Event?.Fire(this, PlayerCrosshairChangeEventArgs.Create(size));
        }

        private void CreateStateMachines()
        {
            if (GameEntry.Fsm == null)
            {
                Log.Error("PlayerLogic: FsmComponent missing.");
                return;
            }

            m_MoveFsm = GameEntry.Fsm.CreateFsm(
                MoveFsmName,
                this,
                PlayerIdleState.Create(),
                PlayerMoveState.Create(),
                PlayerRunState.Create(),
                PlayerDashState.Create());
            m_MoveFsm.Start<PlayerIdleState>();

            m_ShootFsm = GameEntry.Fsm.CreateFsm(
                ShootFsmName,
                this,
                PlayerNormalState.Create(),
                PlayerAimState.Create(),
                PlayerShootState.Create());
            m_ShootFsm.Start<PlayerNormalState>();

            Log.Info("玩家双状态机已启动：{0} / {1}", CurrentMoveStateName, CurrentShootStateName);
        }

        private void DestroyStateMachines()
        {
            DestroyFsmAndReleaseStates(ref m_MoveFsm);
            DestroyFsmAndReleaseStates(ref m_ShootFsm);
        }

        private static void DestroyFsmAndReleaseStates(ref IFsm<PlayerLogic> fsm)
        {
            if (fsm == null)
            {
                return;
            }

            FsmState<PlayerLogic>[] states = fsm.GetAllStates();
            GameEntry.Fsm?.DestroyFsm(fsm);
            fsm = null;

            if (states == null)
            {
                return;
            }

            for (int i = 0; i < states.Length; i++)
            {
                if (states[i] is IReference reference)
                {
                    ReferencePool.Release(reference);
                }
            }
        }
    }
}
