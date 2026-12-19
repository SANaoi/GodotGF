//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/Entity/EntityLogic/Particle/PaticleAutoHideLogic.cs
//------------------------------------------------------------

using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>受击特效实体逻辑：短暂缩放闪现后自动广播 HideEntityInLevelEventArgs 回收。</summary>
    public sealed class ParticleAutoHideLogic : EntityLogicBase
    {
        private const float LifeTime = 0.35f;
        private float m_Elapsed;
        private bool m_HideRequested;

        protected override void OnShow(object userData)
        {
            base.OnShow(userData);
            m_Elapsed = 0f;
            m_HideRequested = false;
            if (EntityNode is Node3D node)
            {
                node.Scale = Vector3.One * 0.35f;
            }
        }

        protected override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);
            if (m_HideRequested || IsPaused)
            {
                return;
            }

            m_Elapsed += elapseSeconds;
            float t = Mathf.Clamp(m_Elapsed / LifeTime, 0f, 1f);
            if (EntityNode is Node3D node)
            {
                float scale = Mathf.Lerp(0.35f, 1.35f, t);
                node.Scale = new Vector3(scale, scale, scale);
            }

            if (m_Elapsed >= LifeTime)
            {
                m_HideRequested = true;
                GameEntry.Event?.Fire(this, HideEntityInLevelEventArgs.Create(Id));
            }
        }
    }
}
