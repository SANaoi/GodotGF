//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/Entity/EntityLogic/Item/ItemLogic.cs
//------------------------------------------------------------

using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>可拾取物品实体逻辑（支持 Area3D 碰撞自动拾取与手动按 F 拾取）。</summary>
    public sealed class ItemLogic : EntityLogicBase
    {
        private EntityDataItem m_ItemData;
        private Area3D m_Area;
        private Vector3 m_BasePosition;
        private float m_Elapsed;
        private bool m_IsPicked;

        public int ItemId => m_ItemData != null ? m_ItemData.ItemId : 0;

        public bool IsPicked => m_IsPicked;

        protected override void OnShow(object userData)
        {
            base.OnShow(userData);
            m_ItemData = userData as EntityDataItem;
            m_IsPicked = false;
            m_Elapsed = 0f;
            m_BasePosition = m_ItemData != null ? m_ItemData.Position : Vector3.Zero;

            m_Area = EntityNode?.GetNodeOrNull<Area3D>("Area");
            if (m_Area != null)
            {
                m_Area.BodyEntered += OnBodyEntered;
            }
        }

        protected override void OnHide(bool isShutdown, object userData)
        {
            if (m_Area != null && GodotObject.IsInstanceValid(m_Area))
            {
                m_Area.BodyEntered -= OnBodyEntered;
            }

            m_Area = null;
            m_ItemData = null;
            m_IsPicked = false;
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
                node.Rotation = new Vector3(0f, m_Elapsed, 0f);
                node.GlobalPosition = new Vector3(
                    m_BasePosition.X,
                    m_BasePosition.Y + Mathf.Sin(m_Elapsed * 2f) * 0.08f,
                    m_BasePosition.Z);
            }
        }

        public bool TryPickup(int pickerEntityId)
        {
            if (m_IsPicked || m_ItemData == null)
            {
                return false;
            }

            m_IsPicked = true;
            GameEntry.Event?.Fire(this, PickupItemEventArgs.Create(Id, m_ItemData.ItemId, m_ItemData.Count, pickerEntityId));
            return true;
        }

        private void OnBodyEntered(Node3D body)
        {
            if (body is PlayerActor playerActor && playerActor.Logic != null)
            {
                TryPickup(playerActor.Logic.Id);
            }
        }
    }
}
