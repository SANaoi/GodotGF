//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
//------------------------------------------------------------

using Godot;

namespace GodotDemo.GameMain
{
    /// <summary>关卡常驻 HUD 界面：展示操作提示、玩家血量、背包摘要与拾取提示。</summary>
    public sealed partial class HudFormLogic : GodotUIFormBase
    {
        private LevelControl m_LevelControl;
        private Label m_ControlsLabel;
        private Label m_HpLabel;
        private Label m_InventoryLabel;
        private Label m_PickupHintLabel;

        protected override void OnInit(object userData)
        {
            base.OnInit(userData);
            m_ControlsLabel = GetControl<Label>("Panel/Layout/Controls");
            m_HpLabel = GetControl<Label>("Panel/Layout/Hp");
            m_InventoryLabel = GetControl<Label>("Panel/Layout/Inventory");
            m_PickupHintLabel = GetControl<Label>("Panel/Layout/PickupHint");
        }

        protected override void OnOpen(object userData)
        {
            base.OnOpen(userData);
            m_LevelControl = userData as LevelControl;
            if (m_LevelControl?.Inventory != null)
            {
                m_LevelControl.Inventory.Changed += OnInventoryChanged;
            }

            RefreshLocalization();
        }

        protected override void OnClose(bool isShutdown, object userData)
        {
            if (m_LevelControl?.Inventory != null)
            {
                m_LevelControl.Inventory.Changed -= OnInventoryChanged;
            }

            m_LevelControl = null;
            base.OnClose(isShutdown, userData);
        }

        protected override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);
            UpdateHp();
            UpdatePickupHint();
        }

        protected override void RefreshLocalization()
        {
            base.RefreshLocalization();
            if (m_ControlsLabel != null)
            {
                m_ControlsLabel.Text = Localize("Hud.Controls", "WASD 移动  Shift 奔跑  Space 冲刺  Q/右键 瞄准  E/左键 射击  F 拾取  B 背包  Esc 设置");
            }

            UpdateHp();
            OnInventoryChanged();
            UpdatePickupHint();
        }

        private void UpdateHp()
        {
            if (m_HpLabel == null)
            {
                return;
            }

            PlayerLogic player = m_LevelControl?.Player;
            if (player == null)
            {
                m_HpLabel.Text = "HP: -";
                return;
            }

            string format = Localize("Hud.HP", "HP: {0:0}/{1:0}  [{2} | {3}]");
            m_HpLabel.Text = string.Format(format, player.HP, player.MaxHP, player.CurrentMoveStateName, player.CurrentShootStateName);
        }

        private void UpdatePickupHint()
        {
            if (m_PickupHintLabel == null)
            {
                return;
            }

            bool nearby = m_LevelControl != null && m_LevelControl.HasNearbyItem();
            m_PickupHintLabel.Visible = nearby;
            if (nearby)
            {
                m_PickupHintLabel.Text = Localize("Hud.PickupHint", "靠近信封后按 F 拾取");
            }
        }

        private void OnInventoryChanged()
        {
            if (m_InventoryLabel == null)
            {
                return;
            }

            PlayerInventory inventory = m_LevelControl?.Inventory;
            if (inventory == null || inventory.UsedSlotCount == 0)
            {
                m_InventoryLabel.Text = Localize("Hud.InventoryEmpty", "背包：空");
                return;
            }

            InventoryItemStack first = inventory.Items[0];
            string itemName = Localize(first.NameKey, first.NameKey);
            string format = Localize("Hud.InventorySummary", "背包：{0} x{1}（{2}/{3} 格，拾取 {4} 次）");
            int pickupCount = m_LevelControl?.PickupCount ?? 0;
            m_InventoryLabel.Text = string.Format(format, itemName, first.Count, inventory.UsedSlotCount, inventory.Capacity, pickupCount);
        }
    }
}
