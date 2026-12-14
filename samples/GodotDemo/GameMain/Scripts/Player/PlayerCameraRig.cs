using Godot;

namespace GodotDemo.GameMain
{
    /// <summary>独立跟随玩家的第三人称相机，可以用鼠标环绕观察。</summary>
    public partial class PlayerCameraRig : Node3D
    {
        [Export]
        public Node3D Target { get; set; }

        [Export]
        public Camera3D Camera { get; set; }

        [Export]
        public float FollowHeight { get; set; } = 1.2f;

        [Export]
        public float CameraDistance { get; set; } = 4.5f;

        [Export]
        public float MouseSensitivity { get; set; } = 0.0035f;

        [Export]
        public float MinPitchDegrees { get; set; } = -65f;

        [Export]
        public float MaxPitchDegrees { get; set; } = 15f;

        private float m_Yaw;
        private float m_Pitch = -0.24f;
        private bool m_MouseCaptured;

        public Vector3 HorizontalForward
        {
            get
            {
                Vector3 forward = Camera != null
                    ? Camera.GlobalTransform.Basis * Vector3.Forward
                    : GlobalTransform.Basis * Vector3.Forward;
                forward.Y = 0f;
                return forward.LengthSquared() > 0.0001f ? forward.Normalized() : Vector3.Forward;
            }
        }

        public Vector3 HorizontalRight
        {
            get
            {
                Vector3 right = Camera != null
                    ? Camera.GlobalTransform.Basis * Vector3.Right
                    : GlobalTransform.Basis * Vector3.Right;
                right.Y = 0f;
                return right.LengthSquared() > 0.0001f ? right.Normalized() : Vector3.Right;
            }
        }

        public override void _Ready()
        {
            Target ??= GetParent<Node3D>();
            Camera ??= GetNodeOrNull<Camera3D>("Camera3D");

            // 相机保留在玩家场景中随实体销毁，但不继承玩家的旋转。
            TopLevel = true;
            if (Camera != null)
            {
                Camera.MakeCurrent();
            }

            if (!DisplayServer.GetName().Equals("headless", System.StringComparison.OrdinalIgnoreCase))
            {
                CaptureMouse();
            }

            UpdateRigTransform();
        }

        public override void _Process(double delta)
        {
            UpdateRigTransform();
        }

        public override void _UnhandledInput(InputEvent @event)
        {
            if (@event is InputEventMouseMotion motion && m_MouseCaptured)
            {
                m_Yaw -= motion.Relative.X * MouseSensitivity;
                m_Pitch -= motion.Relative.Y * MouseSensitivity;
                float minPitch = MinPitchDegrees * Mathf.Pi / 180f;
                float maxPitch = MaxPitchDegrees * Mathf.Pi / 180f;
                m_Pitch = Mathf.Clamp(m_Pitch, minPitch, maxPitch);
                UpdateRigTransform();
                GetViewport().SetInputAsHandled();
                return;
            }

            if (@event is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.Escape)
            {
                ReleaseMouse();
                GetViewport().SetInputAsHandled();
                return;
            }

            if (@event is InputEventMouseButton mouseButton && mouseButton.Pressed &&
                mouseButton.ButtonIndex == MouseButton.Left && !m_MouseCaptured)
            {
                CaptureMouse();
                GetViewport().SetInputAsHandled();
            }
        }

        private void UpdateRigTransform()
        {
            if (!GodotObject.IsInstanceValid(Target))
            {
                return;
            }

            GlobalPosition = Target.GlobalPosition + Vector3.Up * FollowHeight;
            GlobalRotation = new Vector3(m_Pitch, m_Yaw, 0f);

            if (Camera != null)
            {
                Camera.Position = new Vector3(0f, 0f, CameraDistance);
            }
        }

        private void CaptureMouse()
        {
            Input.MouseMode = Input.MouseModeEnum.Captured;
            m_MouseCaptured = true;
        }

        private void ReleaseMouse()
        {
            Input.MouseMode = Input.MouseModeEnum.Visible;
            m_MouseCaptured = false;
        }
    }
}
