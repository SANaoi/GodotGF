//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
//------------------------------------------------------------

using System.Collections.Generic;
using Godot;

namespace GodotDemo.GameMain
{
    /// <summary>一帧的玩家输入。</summary>
    public struct PlayerInputFrame
    {
        public Vector2 Move;
        public bool Run;
        public bool Dash;
        public bool Aim;
        public bool Shoot;
    }

    /// <summary>玩家输入源抽象。</summary>
    public interface IPlayerInputSource
    {
        PlayerInputFrame Read();
    }

    /// <summary>键盘+鼠标输入源（保留 Q 瞄准 / E 射击以便无鼠标测试）。</summary>
    public sealed class KeyboardPlayerInput : IPlayerInputSource
    {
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

            bool mouseCaptured = Input.MouseMode == Input.MouseModeEnum.Captured;
            return new PlayerInputFrame
            {
                Move = move,
                Run = Input.IsPhysicalKeyPressed(Key.Shift),
                Dash = Input.IsPhysicalKeyPressed(Key.Space),
                Aim = Input.IsPhysicalKeyPressed(Key.Q) || (mouseCaptured && Input.IsMouseButtonPressed(MouseButton.Right)),
                Shoot = Input.IsPhysicalKeyPressed(Key.E) || (mouseCaptured && Input.IsMouseButtonPressed(MouseButton.Left)),
            };
        }
    }

    /// <summary>脚本输入源：用于 headless 自动化验证双状态机与弹道。</summary>
    public sealed class ScriptedPlayerInput : IPlayerInputSource
    {
        private readonly List<Step> m_Steps = new List<Step>();
        private int m_Index;
        private float m_Elapsed;

        public bool Finished => m_Index >= m_Steps.Count;

        public ScriptedPlayerInput Add(float duration, PlayerInputFrame frame)
        {
            m_Steps.Add(new Step { Duration = duration, Frame = frame });
            return this;
        }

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

            PlayerInputFrame frame = step.Frame;
            if (step.Duration >= 0f && m_Elapsed > 1f / 60f)
            {
                frame.Dash = false;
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
