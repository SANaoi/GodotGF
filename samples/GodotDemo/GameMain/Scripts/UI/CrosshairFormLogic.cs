//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/UI/CrosshairForm.cs
//------------------------------------------------------------

using GameFramework.Event;
using Godot;

namespace GodotDemo.GameMain
{
    /// <summary>动态准星界面：订阅 PlayerCrosshairChangeEventArgs 并平滑插值四向准星线。</summary>
    public sealed partial class CrosshairFormLogic : GodotUIFormBase
    {
        private ColorRect m_Top;
        private ColorRect m_Bottom;
        private ColorRect m_Left;
        private ColorRect m_Right;
        private float m_CurrentSize = PlayerConstantData.CrosshairData.RestingSize;
        private float m_TargetSize = PlayerConstantData.CrosshairData.RestingSize;

        protected override void OnInit(object userData)
        {
            base.OnInit(userData);
            m_Top = GetControl<ColorRect>("Center/Top");
            m_Bottom = GetControl<ColorRect>("Center/Bottom");
            m_Left = GetControl<ColorRect>("Center/Left");
            m_Right = GetControl<ColorRect>("Center/Right");
            ApplyCrosshairLayout(m_CurrentSize);
        }

        protected override void OnOpen(object userData)
        {
            base.OnOpen(userData);
            m_CurrentSize = PlayerConstantData.CrosshairData.RestingSize;
            m_TargetSize = m_CurrentSize;
            Subscribe(PlayerCrosshairChangeEventArgs.EventId, OnCrosshairChanged);
            ApplyCrosshairLayout(m_CurrentSize);
        }

        protected override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);
            if (Mathf.Abs(m_CurrentSize - m_TargetSize) < 0.05f)
            {
                return;
            }

            m_CurrentSize = Mathf.Lerp(
                m_CurrentSize,
                m_TargetSize,
                Mathf.Clamp(elapseSeconds * PlayerConstantData.CrosshairData.LerpSpeed, 0f, 1f));
            ApplyCrosshairLayout(m_CurrentSize);
        }

        private void OnCrosshairChanged(object sender, GameEventArgs e)
        {
            if (e is PlayerCrosshairChangeEventArgs args)
            {
                m_TargetSize = Mathf.Clamp(
                    args.CrosshairSize,
                    PlayerConstantData.CrosshairData.MinSize,
                    PlayerConstantData.CrosshairData.MaxSize);
            }
        }

        private void ApplyCrosshairLayout(float size)
        {
            float half = size * 0.5f;
            if (m_Top != null)
            {
                m_Top.Position = new Vector2(-1f, -half - 8f);
            }

            if (m_Bottom != null)
            {
                m_Bottom.Position = new Vector2(-1f, half);
            }

            if (m_Left != null)
            {
                m_Left.Position = new Vector2(-half - 8f, -1f);
            }

            if (m_Right != null)
            {
                m_Right.Position = new Vector2(half, -1f);
            }
        }
    }
}
