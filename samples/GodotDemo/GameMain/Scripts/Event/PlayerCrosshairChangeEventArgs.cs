//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/Event/PlayerCrosshairChangeEventArgs.cs
//------------------------------------------------------------

using GameFramework;
using GameFramework.Event;

namespace GodotDemo.GameMain
{
    /// <summary>准星扩散大小变化事件。</summary>
    public sealed class PlayerCrosshairChangeEventArgs : GameEventArgs
    {
        public static readonly int EventId = typeof(PlayerCrosshairChangeEventArgs).GetHashCode();

        public override int Id => EventId;

        public float CrosshairSize { get; private set; }

        public static PlayerCrosshairChangeEventArgs Create(float crosshairSize)
        {
            PlayerCrosshairChangeEventArgs args = ReferencePool.Acquire<PlayerCrosshairChangeEventArgs>();
            args.CrosshairSize = crosshairSize;
            return args;
        }

        public override void Clear()
        {
            CrosshairSize = 0f;
        }
    }
}
