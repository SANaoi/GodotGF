//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
//------------------------------------------------------------

namespace GodotDemo.GameMain
{
    /// <summary>可暂停对象接口（对应 RE_BA IPause）。</summary>
    public interface IPause
    {
        void Pause();

        void Resume();
    }
}
