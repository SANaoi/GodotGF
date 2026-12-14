//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
//------------------------------------------------------------

using GameFramework;
using GameFramework.Event;
using GameFramework.Localization;

namespace GodotDemo.GameMain
{
    /// <summary>语言切换并重新加载字典后广播的事件（供菜单、HUD、背包等 UI 实时刷新）。</summary>
    public sealed class LanguageChangedEventArgs : GameEventArgs
    {
        public static readonly int EventId = typeof(LanguageChangedEventArgs).GetHashCode();

        public override int Id => EventId;

        public Language Language { get; private set; }

        public static LanguageChangedEventArgs Create(Language language)
        {
            LanguageChangedEventArgs args = ReferencePool.Acquire<LanguageChangedEventArgs>();
            args.Language = language;
            return args;
        }

        public override void Clear()
        {
            Language = Language.Unspecified;
        }
    }
}
