//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
//------------------------------------------------------------

using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>可射击旋转靶子实体逻辑（演示 EntityTargetableBase + OnUpdate 受击闪白与重置）。</summary>
    public sealed class CubeLogic : EntityTargetableBase
    {
        private static readonly Color NormalColor = new Color(0.95f, 0.72f, 0.25f);
        private static readonly Color HitColor = new Color(1f, 0.28f, 0.22f);

        private float m_Elapsed;
        private float m_HitFlash;
        private float m_MaxHP = 100f;
        private StandardMaterial3D m_Material;

        public float RotateSpeed { get; set; } = 1.2f;

        public override float MaxHP => m_MaxHP;

        protected override void OnShow(object userData)
        {
            if (userData is EntityDataTargetable targetData)
            {
                m_MaxHP = targetData.MaxHP > 0f ? targetData.MaxHP : 100f;
            }
            else
            {
                m_MaxHP = 100f;
            }

            base.OnShow(userData);
            m_Elapsed = 0f;
            m_HitFlash = 0f;

            MeshInstance3D mesh = EntityNode?.GetNodeOrNull<MeshInstance3D>("Mesh");
            if (mesh?.MaterialOverride is StandardMaterial3D mat)
            {
                m_Material = mat;
                m_Material.AlbedoColor = NormalColor;
            }

            string nodeName = EntityNode != null ? EntityNode.Name.ToString() : "null";
            Log.Info("实体 {0} OnShow，节点={1} HP={2}/{3}", Id, nodeName, HP, MaxHP);
        }

        protected override void OnHide(bool isShutdown, object userData)
        {
            Log.Info("实体 {0} OnHide（isShutdown={1}）", Id, isShutdown);
            m_Material = null;
            base.OnHide(isShutdown, userData);
        }

        protected override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);
            if (IsPaused)
            {
                return;
            }

            m_Elapsed += elapseSeconds;
            if (EntityNode is Node3D node)
            {
                node.Rotation = new Vector3(0f, m_Elapsed * RotateSpeed, 0f);
            }

            if (m_HitFlash > 0f && m_Material != null)
            {
                m_HitFlash = Mathf.Max(0f, m_HitFlash - elapseSeconds * 5f);
                m_Material.AlbedoColor = NormalColor.Lerp(HitColor, m_HitFlash);
            }
        }

        public override void TakeDamage(float damage)
        {
            base.TakeDamage(damage);
            m_HitFlash = 1f;
            Log.Info("靶子 {0} 受击 -{1}，当前 HP={2}/{3}", Id, damage, HP, MaxHP);
        }

        protected override void Dead()
        {
            base.Dead();
            Log.Info("靶子 {0} 被摧毁，自动重置 HP={1}", Id, MaxHP);
            HP = MaxHP;
        }
    }
}
