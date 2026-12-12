//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using Godot;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 游戏框架组件抽象类。
    /// </summary>
    /// <remarks>
    /// 上游是 <c>MonoBehaviour</c> + <c>Awake()</c>；Godot 的对应物是 <see cref="Node"/> + <c>_Ready()</c>。
    /// 注意 Godot 的 _Ready 是“子节点先、父节点后”，所以 GameEntry 里做依赖解析时不能假设兄弟组件已注册，
    /// 需要用到其它组件时请在 <c>Start</c> 阶段（第一次 _Process）或由 GameEntry 统一延后调用。
    /// </remarks>
    public abstract partial class GameFrameworkComponent : Node
    {
        /// <summary>
        /// 游戏框架组件初始化。
        /// </summary>
        public override void _Ready()
        {
            base._Ready();
            GameEntry.RegisterComponent(this);
            OnGameFrameworkComponentInit();
        }

        /// <inheritdoc/>
        public override void _ExitTree()
        {
            GameEntry.UnregisterComponent(this);
            base._ExitTree();
        }

        /// <summary>
        /// 组件初始化回调（等价于上游 <c>Awake()</c> 中 <c>base.Awake()</c> 之后的部分）。
        /// </summary>
        protected virtual void OnGameFrameworkComponentInit()
        {
        }
    }
}
