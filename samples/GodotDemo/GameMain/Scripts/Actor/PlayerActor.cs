//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
//------------------------------------------------------------

using Godot;

namespace GodotDemo.GameMain
{
    /// <summary>Godot 玩家物理和外观节点；业务状态与双 FSM 由 PlayerLogic 持有。</summary>
    public partial class PlayerActor : CharacterBody3D
    {
        private const float Gravity = -9.8f;

        private MeshInstance3D m_Mesh;
        private PlayerCameraRig m_CameraRig;
        private Marker3D m_Muzzle;
        private PlayerLogic m_Logic;
        private float m_VisualPulse;

        public PlayerCameraRig CameraRig => m_CameraRig;

        public PlayerLogic Logic => m_Logic;

        public Vector3 MuzzleGlobalPosition =>
            m_Muzzle != null && GodotObject.IsInstanceValid(m_Muzzle)
                ? m_Muzzle.GlobalPosition
                : GlobalPosition + new Vector3(0f, 1.0f, 0f) + (-GlobalTransform.Basis.Z) * 0.5f;

        public override void _Ready()
        {
            m_Mesh = GetNodeOrNull<MeshInstance3D>("Mesh");
            m_CameraRig = GetNodeOrNull<PlayerCameraRig>("CameraRig");
            m_Muzzle = GetNodeOrNull<Marker3D>("Muzzle");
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

        /// <summary>计算从枪口指向屏幕中心瞄准点的方向（headless 下退化为角色正前方）。</summary>
        public Vector3 GetAimDirection()
        {
            Camera3D camera = m_CameraRig?.Camera;
            if (camera != null && GodotObject.IsInstanceValid(camera))
            {
                Vector2 viewportSize = GetViewport()?.GetVisibleRect().Size ?? Vector2.Zero;
                if (viewportSize.X > 1f && viewportSize.Y > 1f)
                {
                    Vector2 center = viewportSize * 0.5f;
                    Vector3 rayOrigin = camera.ProjectRayOrigin(center);
                    Vector3 rayDir = camera.ProjectRayNormal(center);
                    Vector3 aimPoint = rayOrigin + rayDir * 100f;

                    PhysicsDirectSpaceState3D spaceState = GetWorld3D()?.DirectSpaceState;
                    if (spaceState != null)
                    {
                        PhysicsRayQueryParameters3D query = PhysicsRayQueryParameters3D.Create(rayOrigin, aimPoint);
                        query.Exclude = new Godot.Collections.Array<Rid> { GetRid() };
                        Godot.Collections.Dictionary hit = spaceState.IntersectRay(query);
                        if (hit != null && hit.Count > 0)
                        {
                            aimPoint = hit["position"].AsVector3();
                        }
                    }

                    Vector3 toTarget = aimPoint - MuzzleGlobalPosition;
                    if (toTarget.LengthSquared() > 0.001f)
                    {
                        return toTarget.Normalized();
                    }
                }
            }

            Vector3 forward = m_Logic?.DesiredForward ?? (-GlobalTransform.Basis.Z);
            return forward.LengthSquared() > 0.001f ? forward.Normalized() : Vector3.Forward;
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

            Vector3 facing = m_Logic.IsAimOrShootState && m_CameraRig != null
                ? m_CameraRig.HorizontalForward
                : m_Logic.DesiredForward;
            if (facing.LengthSquared() > 0.001f)
            {
                LookAt(GlobalPosition + facing.Normalized(), Vector3.Up);
            }

            UpdateVisual(dt, m_Logic.CurrentMoveStateName, m_Logic.CurrentShootStateName);
        }

        public void PulseVisual()
        {
            m_VisualPulse = 1f;
        }

        private void UpdateVisual(float dt, string moveStateName, string shootStateName)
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
                if (shootStateName == nameof(PlayerShootState))
                {
                    material.AlbedoColor = new Color(1f, 0.35f, 0.35f);
                }
                else if (shootStateName == nameof(PlayerAimState))
                {
                    material.AlbedoColor = new Color(0.9f, 0.35f, 0.75f);
                }
                else
                {
                    material.AlbedoColor = moveStateName switch
                    {
                        nameof(PlayerDashState) => new Color(1f, 0.55f, 0.15f),
                        nameof(PlayerRunState) => new Color(0.25f, 0.85f, 0.45f),
                        nameof(PlayerMoveState) => new Color(0.29f, 0.65f, 0.96f),
                        _ => new Color(0.75f, 0.75f, 0.8f),
                    };
                }
            }
        }
    }
}
