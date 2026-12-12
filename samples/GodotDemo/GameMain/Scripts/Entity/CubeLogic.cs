//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Original project: Game Framework by Jiang Yin (MIT)
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>
    /// 立方体实体的逻辑（演示 <see cref="EntityLogic"/> 的用法）。
    /// </summary>
    /// <remarks>
    /// 与上游一致：实体的行为写在 EntityLogic 里，数据（EntityData）与逻辑分离。
    /// Godot 版差异：EntityLogic 不是 Node，节点操作通过 <see cref="EntityLogic.EntityNode"/>。
    /// </remarks>
    public class CubeLogic : EntityLogic
    {
        private float m_Elapsed;

        /// <summary>旋转速度（弧度/秒）。</summary>
        public float RotateSpeed { get; set; } = 1.2f;

        /// <inheritdoc/>
        protected override void OnShow(object userData)
        {
            base.OnShow(userData);
            int id = Entity != null ? Entity.Id : 0;
            string nodeName = EntityNode != null ? EntityNode.Name.ToString() : "null";
            Log.Info("实体 {0} OnShow，节点={1}", id, nodeName);
        }

        /// <inheritdoc/>
        protected override void OnHide(bool isShutdown, object userData)
        {
            int id = Entity != null ? Entity.Id : 0;
            Log.Info("实体 {0} OnHide（isShutdown={1}）", id, isShutdown);
            base.OnHide(isShutdown, userData);
        }

        /// <summary>
        /// 每帧旋转（由 <see cref="Entity"/> 的 _Process 转发）。
        /// </summary>
        public void OnProcess(float elapseSeconds, float realElapseSeconds)
        {
            m_Elapsed += elapseSeconds;
            if (EntityNode is Node3D node)
            {
                node.Rotation = new Vector3(0f, m_Elapsed * RotateSpeed, 0f);
            }
        }
    }
}
