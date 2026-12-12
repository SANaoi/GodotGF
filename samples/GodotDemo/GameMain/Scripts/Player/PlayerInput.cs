//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/Plugins/InputSystem + Definition/PlayerData
// Original project: Game Framework by Jiang Yin (MIT)
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using Godot;
using System.Collections.Generic;

namespace GodotDemo.GameMain
{
    /// <summary>
    /// 一帧的玩家输入。
    /// </summary>
    /// <remarks>
    /// RE_BA 用 Unity InputSystem 生成的 <c>PlayerInputAction</c>（600+ 行）。
    /// Godot 版把输入抽象成一个结构体 + 输入源接口：
    /// 键盘源给玩家用，脚本源给 headless 自动化验证用（这也是 RE_BA 里
    /// <c>InputProviderControl</c> 想做的事情）。
    /// </remarks>
    public struct PlayerInputFrame
    {
        /// <summary>移动轴（x 左右，y 前后），长度 ≤ 1。</summary>
        public Vector2 Move;

        /// <summary>是否按住奔跑。</summary>
        public bool Run;

        /// <summary>本帧是否按下冲刺。</summary>
        public bool Dash;

        /// <summary>是否按住瞄准。</summary>
        public bool Aim;

        /// <summary>本帧是否按下射击。</summary>
        public bool Shoot;
    }

    /// <summary>
    /// 玩家输入源。
    /// </summary>
    public interface IPlayerInputSource
    {
        /// <summary>
        /// 读取当前帧输入。
        /// </summary>
        PlayerInputFrame Read();
    }

    /// <summary>
    /// 键盘输入源。
    /// </summary>
    /// <remarks>
    /// 直接用 <see cref="Input.IsPhysicalKeyPressed"/>，不依赖项目里的 InputMap 配置，
    /// 这样把示例工程拷到任意 Godot 项目里都能直接跑。
    /// </remarks>
    public sealed class KeyboardPlayerInput : IPlayerInputSource
    {
        /// <inheritdoc/>
        public PlayerInputFrame Read()
        {
            Vector2 move = Vector2.Zero;
            if (Input.IsPhysicalKeyPressed(Key.W))
            {
                move.Y += 1f;
            }

            if (Input.IsPhysicalKeyPressed(Key.S))
            {
                move.Y -= 1f;
            }

            if (Input.IsPhysicalKeyPressed(Key.A))
            {
                move.X -= 1f;
            }

            if (Input.IsPhysicalKeyPressed(Key.D))
            {
                move.X += 1f;
            }

            if (move.LengthSquared() > 1f)
            {
                move = move.Normalized();
            }

            return new PlayerInputFrame
            {
                Move = move,
                Run = Input.IsPhysicalKeyPressed(Key.Shift),
                Dash = Input.IsPhysicalKeyPressed(Key.Space),
                Aim = Input.IsPhysicalKeyPressed(Key.Q),
                Shoot = Input.IsPhysicalKeyPressed(Key.E),
            };
        }
    }

    /// <summary>
    /// 脚本输入源：按预设片段依次输出输入。
    /// </summary>
    /// <remarks>
    /// headless 下没有键盘，用它驱动一段「静止 → 移动 → 奔跑 → 冲刺 → 瞄准 → 静止」的序列，
    /// 让 CI 也能验证状态机的切换。
    /// </remarks>
    public sealed class ScriptedPlayerInput : IPlayerInputSource
    {
        private readonly List<Step> m_Steps = new List<Step>();
        private int m_Index;
        private float m_Elapsed;

        /// <summary>脚本是否已经走完。</summary>
        public bool Finished
        {
            get
            {
                return m_Index >= m_Steps.Count;
            }
        }

        /// <summary>追加一段输入。</summary>
        public ScriptedPlayerInput Add(float duration, PlayerInputFrame frame)
        {
            m_Steps.Add(new Step { Duration = duration, Frame = frame });
            return this;
        }

        /// <inheritdoc/>
        public PlayerInputFrame Read()
        {
            if (m_Index >= m_Steps.Count)
            {
                return default;
            }

            Step step = m_Steps[m_Index];
            m_Elapsed += 1f / 60f;
            if (m_Elapsed >= step.Duration)
            {
                m_Elapsed = 0f;
                m_Index++;
            }

            // 冲刺/射击是「按下」语义：只在片段的第一帧为 true。
            PlayerInputFrame frame = step.Frame;
            if (step.Duration >= 0f && m_Elapsed > 1f / 60f)
            {
                frame.Dash = false;
                frame.Shoot = false;
            }

            return frame;
        }

        private sealed class Step
        {
            public float Duration;
            public PlayerInputFrame Frame;
        }
    }
}
