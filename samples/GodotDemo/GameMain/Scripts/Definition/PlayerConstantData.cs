//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
//------------------------------------------------------------

namespace GodotDemo.GameMain
{
    /// <summary>玩家控制、冲刺、射击与准星常量配置。</summary>
    public static class PlayerConstantData
    {
        public const float RunMultiplier = 2f;
        public const float AimMoveMultiplier = 0.45f;
        public const float PickupRadius = 1.8f;

        public static class DashData
        {
            public const float DashSpeed = 12f;
            public const float DashDuration = 0.25f;
            public const float DashCooldown = 0.6f;
        }

        public static class ShootData
        {
            public const float ShootInterval = 0.2f;
        }

        public static class CrosshairData
        {
            public const float RestingSize = 24f;
            public const float WalkSpread = 12f;
            public const float RunSpread = 24f;
            public const float AimSpread = -8f;
            public const float ShootSpread = 16f;
            public const float MinSize = 14f;
            public const float MaxSize = 72f;
            public const float LerpSpeed = 12f;
        }
    }
}
