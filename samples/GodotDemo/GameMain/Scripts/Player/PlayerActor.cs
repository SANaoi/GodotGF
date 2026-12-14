using Godot;

namespace GodotDemo.GameMain
{
    /// <summary>Godot 物理和外观节点；状态逻辑由 EntityLogic 实例持有。</summary>
    public partial class PlayerActor : CharacterBody3D
    {
        private const float Gravity = -9.8f;
        private MeshInstance3D m_Mesh;
        private PlayerCameraRig m_CameraRig;
        private PlayerLogic m_Logic;
        private float m_VisualPulse;

        public PlayerCameraRig CameraRig => m_CameraRig;

        public override void _Ready()
        {
            m_Mesh = GetNodeOrNull<MeshInstance3D>("Mesh");
            m_CameraRig = GetNodeOrNull<PlayerCameraRig>("CameraRig");
        }

        public void Bind(PlayerLogic logic)
        {
            m_Logic = logic;
        }

        public void Unbind(PlayerLogic logic)
        {
            if (m_Logic == logic)
            {
                m_Logic = null;
            }
        }

        public void ApplyLogicFrame(double delta)
        {
            if (m_Logic == null)
            {
                return;
            }

            float dt = (float)delta;
            Vector3 velocity = m_Logic.DesiredVelocity;
            velocity.Y = IsOnFloor() ? 0f : Velocity.Y + Gravity * dt;
            Velocity = velocity;
            MoveAndSlide();

            Vector3 facing = m_Logic.Aiming && m_CameraRig != null
                ? m_CameraRig.HorizontalForward
                : m_Logic.DesiredForward;
            if (facing.LengthSquared() > 0.001f)
            {
                LookAt(GlobalPosition + facing.Normalized(), Vector3.Up);
            }

            UpdateVisual(dt, m_Logic.CurrentStateName);
        }

        public void PulseVisual()
        {
            m_VisualPulse = 1f;
        }

        private void UpdateVisual(float dt, string stateName)
        {
            if (m_Mesh == null)
            {
                return;
            }

            m_VisualPulse = Mathf.Max(0f, m_VisualPulse - dt * 3f);
            float scale = 1f + m_VisualPulse * 0.15f;
            m_Mesh.Scale = new Vector3(scale, scale, scale);

            if (m_Mesh.MaterialOverride is StandardMaterial3D material)
            {
                material.AlbedoColor = stateName switch
                {
                    nameof(PlayerDashState) => new Color(1f, 0.55f, 0.15f),
                    nameof(PlayerRunState) => new Color(0.25f, 0.85f, 0.45f),
                    nameof(PlayerMoveState) => new Color(0.29f, 0.65f, 0.96f),
                    nameof(PlayerAimState) => new Color(0.9f, 0.35f, 0.75f),
                    _ => new Color(0.75f, 0.75f, 0.8f),
                };
            }
        }
    }
}
