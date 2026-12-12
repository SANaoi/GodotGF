//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/Entity/EntityLogic/Player/PlayerLogic.cs
// Original project: Game Framework by Jiang Yin (MIT)
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.Fsm;
using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>
    /// 玩家常量数据（对应 RE_BA 的 <c>PlayerConstantData</c> / <c>DRPlayer</c>）。
    /// </summary>
    public sealed class PlayerConstantData
    {
        /// <summary>基础移动速度（米/秒）。</summary>
        public float Speed = 3f;

        /// <summary>奔跑倍率。</summary>
        public float RunMultiplier = 2f;

        /// <summary>瞄准时的移动倍率。</summary>
        public float AimMoveMultiplier = 0.3f;

        /// <summary>冲刺速度。</summary>
        public float DashSpeed = 12f;

        /// <summary>冲刺持续时间（秒）。</summary>
        public float DashDuration = 0.25f;

        /// <summary>冲刺冷却（秒）。</summary>
        public float DashCooldown = 0.6f;
    }

    /// <summary>
    /// 玩家逻辑：把输入 → 状态机 → 位移串起来。
    /// </summary>
    /// <remarks>
    /// RE_BA 的 <c>PlayerLogic</c> 挂在 Entity 的实体上（459 行，含相机/动画/瞄准）。
    /// Godot 版做了三处简化，其余结构保持一致：
    /// <list type="bullet">
    /// <item>动画用颜色/缩放反馈代替 Animator；</item>
    /// <item>相机是场景里的固定机位，不做 RE_BA 的第三人称跟随；</item>
    /// <item>输入通过 <see cref="IPlayerInputSource"/> 注入，便于 headless 验证。</item>
    /// </list>
    /// 状态机复用框架的 <c>FsmComponent</c>，状态定义见 <see cref="PlayerFsmStates"/>。
    /// </remarks>
    public partial class PlayerLogic : CharacterBody3D
    {
        private const float Gravity = -9.8f;

        private IFsm<PlayerLogic> m_Fsm;
        private MeshInstance3D m_Mesh;
        private float m_DashCooldownRemaining;
        private float m_VisualPulse;

        /// <summary>玩家常量数据。</summary>
        public PlayerConstantData ConstantData { get; } = new PlayerConstantData();

        /// <summary>输入源。</summary>
        public IPlayerInputSource InputSource { get; set; } = new KeyboardPlayerInput();

        /// <summary>当前帧输入。</summary>
        public PlayerInputFrame InputFrame { get; private set; }

        /// <summary>状态机写入的目标速度（水平）。</summary>
        public Vector3 DesiredVelocity { get; set; }

        /// <summary>状态机要求的面朝方向。</summary>
        public Vector3 DesiredForward { get; set; } = Vector3.Forward;

        /// <summary>本帧是否请求冲刺。</summary>
        public bool DashRequested { get; set; }

        /// <summary>是否处于瞄准。</summary>
        public bool Aiming { get; private set; }

        /// <summary>冲刺是否就绪。</summary>
        public bool CanDash
        {
            get
            {
                return m_DashCooldownRemaining <= 0f;
            }
        }

        /// <summary>当前状态名。</summary>
        public string CurrentStateName
        {
            get
            {
                return m_Fsm != null && m_Fsm.CurrentState != null ? m_Fsm.CurrentState.GetType().Name : string.Empty;
            }
        }

        /// <inheritdoc/>
        public override void _Ready()
        {
            m_Mesh = GetNodeOrNull<MeshInstance3D>("Mesh");

            FsmComponent fsmComponent = GameEntry.GetComponent<FsmComponent>();
            if (fsmComponent == null)
            {
                Log.Error("PlayerLogic: FsmComponent missing.");
                return;
            }

            m_Fsm = fsmComponent.CreateFsm("Player", this,
                new PlayerIdleState(),
                new PlayerMoveState(),
                new PlayerRunState(),
                new PlayerDashState(),
                new PlayerAimState());

            m_Fsm.Start<PlayerIdleState>();
            Log.Info("玩家状态机已启动：{0}", CurrentStateName);
        }

        /// <inheritdoc/>
        public override void _PhysicsProcess(double delta)
        {
            float dt = (float)delta;
            if (m_DashCooldownRemaining > 0f)
            {
                m_DashCooldownRemaining -= dt;
            }

            InputFrame = InputSource != null ? InputSource.Read() : default;
            DashRequested = InputFrame.Dash && CanDash;
            Aiming = InputFrame.Aim;

            // 状态机由 GameFrameworkEntry.Update 驱动（GameEntryHost._Process），这里只负责应用结果。
            Vector3 velocity = DesiredVelocity;
            velocity.Y = IsOnFloor() ? 0f : Velocity.Y + Gravity * dt;
            Velocity = velocity;
            MoveAndSlide();

            if (DesiredForward.LengthSquared() > 0.001f)
            {
                Vector3 forward = DesiredForward.Normalized();
                LookAt(GlobalPosition + forward, Vector3.Up);
            }

            UpdateVisual(dt);
        }

        /// <summary>
        /// 状态切换时的日志与冷却处理。
        /// </summary>
        public void OnStateChanged(string from, string to)
        {
            Log.Info("玩家状态：{0} -> {1}", from, to);
            if (to == nameof(PlayerDashState))
            {
                m_DashCooldownRemaining = ConstantData.DashCooldown;
            }

            m_VisualPulse = 1f;
        }

        private void UpdateVisual(float dt)
        {
            if (m_Mesh == null)
            {
                return;
            }

            m_VisualPulse = Mathf.Max(0f, m_VisualPulse - dt * 3f);
            float scale = 1f + m_VisualPulse * 0.15f;
            m_Mesh.Scale = new Vector3(scale, scale, scale);

            StandardMaterial3D material = m_Mesh.MaterialOverride as StandardMaterial3D;
            if (material != null)
            {
                Color color = CurrentStateName switch
                {
                    nameof(PlayerDashState) => new Color(1f, 0.55f, 0.15f),
                    nameof(PlayerRunState) => new Color(0.25f, 0.85f, 0.45f),
                    nameof(PlayerMoveState) => new Color(0.29f, 0.65f, 0.96f),
                    nameof(PlayerAimState) => new Color(0.9f, 0.35f, 0.75f),
                    _ => new Color(0.75f, 0.75f, 0.8f),
                };
                material.AlbedoColor = color;
            }
        }
    }
}
