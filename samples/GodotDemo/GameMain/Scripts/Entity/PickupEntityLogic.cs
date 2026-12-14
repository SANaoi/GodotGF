using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>可拾取信封的实体表现逻辑。</summary>
    public sealed class PickupEntityLogic : EntityLogic
    {
        private float m_Elapsed;

        protected override void OnInit(object userData)
        {
            base.OnInit(userData);
            if (EntityNode is Node3D node)
            {
                node.Position = new Vector3(1.5f, 0.35f, 0f);
            }
        }

        protected override void OnProcess(double delta)
        {
            m_Elapsed += (float)delta;
            if (EntityNode is Node3D node)
            {
                node.Rotation = new Vector3(0f, m_Elapsed, 0f);
                node.Position = new Vector3(1.5f, 0.35f + Mathf.Sin(m_Elapsed * 2f) * 0.08f, 0f);
            }
        }
    }
}
