//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/UI/BagForm.cs + ItemCellForm.cs
//------------------------------------------------------------

using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>背包界面逻辑：继承 GodotUIFormBase，自动支持语言热刷新与 UIWindowController 管理。</summary>
    public sealed partial class BagFormLogic : GodotUIFormBase
    {
        public const int ColumnCount = 6;

        private GridContainer m_Grid;
        private Label m_Title;
        private Label m_Summary;
        private Button m_CloseButton;
        private PlayerInventory m_Inventory;

        protected override void OnInit(object userData)
        {
            base.OnInit(userData);

            m_Grid = GetControl<GridContainer>("Panel/Layout/Grid");
            m_Title = GetControl<Label>("Panel/Layout/Header/Title");
            m_Summary = GetControl<Label>("Panel/Layout/Summary");
            m_CloseButton = GetControl<Button>("Panel/Layout/Header/CloseButton");

            if (m_Grid == null)
            {
                Log.Error("BagForm 缺少 Panel/Layout/Grid 节点。");
            }

            if (m_CloseButton != null)
            {
                m_CloseButton.Pressed += CloseForm;
            }
        }

        protected override void OnOpen(object userData)
        {
            base.OnOpen(userData);
            UIWindowController.RegisterForm(UIFormId.BagForm, lockGameplayInput: true, showCursor: true, closeByEscape: true);

            m_Inventory = userData as PlayerInventory;
            if (m_Inventory != null)
            {
                m_Inventory.Changed += Refresh;
            }

            Refresh();
        }

        protected override void OnClose(bool isShutdown, object userData)
        {
            UIWindowController.UnregisterForm(UIFormId.BagForm);

            if (m_Inventory != null)
            {
                m_Inventory.Changed -= Refresh;
                m_Inventory = null;
            }

            base.OnClose(isShutdown, userData);
        }

        protected override void RefreshLocalization()
        {
            base.RefreshLocalization();
            Refresh();
        }

        public void Refresh()
        {
            if (m_Grid == null)
            {
                return;
            }

            foreach (Node child in m_Grid.GetChildren())
            {
                m_Grid.RemoveChild(child);
                child.QueueFree();
            }

            if (m_Inventory == null)
            {
                return;
            }

            int totalCount = 0;
            for (int i = 0; i < m_Inventory.Items.Count; i++)
            {
                InventoryItemStack stack = m_Inventory.Items[i];
                totalCount += stack.Count;
                m_Grid.AddChild(CreateCell(stack));
            }

            if (m_Title != null)
            {
                m_Title.Text = Localize("Bag.Title", "背包");
            }

            if (m_Summary != null)
            {
                m_Summary.Text = string.Format(
                    Localize("Bag.Summary", "{0}/{1} 格，共 {2} 件"),
                    m_Inventory.UsedSlotCount,
                    m_Inventory.Capacity,
                    totalCount);
            }

            Log.Info("BAG grid refreshed: cells={0} total={1}", m_Inventory.Items.Count, totalCount);
        }

        private static Control CreateCell(InventoryItemStack stack)
        {
            PanelContainer cell = new PanelContainer
            {
                CustomMinimumSize = new Vector2(72f, 72f),
            };

            VBoxContainer layout = new VBoxContainer();
            cell.AddChild(layout);

            ColorRect icon = new ColorRect
            {
                Color = new Color(0.85f, 0.72f, 0.35f),
                CustomMinimumSize = new Vector2(24f, 24f),
                SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
            };
            layout.AddChild(icon);

            Label name = new Label
            {
                Text = Localize(stack.NameKey, stack.NameKey),
                HorizontalAlignment = HorizontalAlignment.Center,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                CustomMinimumSize = new Vector2(64f, 0f),
            };
            layout.AddChild(name);

            Label count = new Label
            {
                Text = $"x{stack.Count}",
                HorizontalAlignment = HorizontalAlignment.Right,
            };
            layout.AddChild(count);

            return cell;
        }
    }
}
