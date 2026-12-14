using GameFramework;
using GameFramework.Event;

namespace GodotDemo.GameMain
{
    /// <summary>菜单“开始游戏”请求。</summary>
    public sealed class GameStartRequestedEventArgs : GameEventArgs
    {
        public static readonly int EventId = typeof(GameStartRequestedEventArgs).GetHashCode();
        public override int Id => EventId;

        public static GameStartRequestedEventArgs Create()
        {
            return ReferencePool.Acquire<GameStartRequestedEventArgs>();
        }

        public override void Clear()
        {
        }
    }
}
