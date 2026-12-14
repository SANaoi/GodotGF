//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/UI/UGuiForm.cs + BagForm.cs + ItemCellForm.cs
// Original project: Game Framework by Jiang Yin (MIT)
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using System;
using GameFramework;
using GameFramework.Event;
using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>
    /// 背包界面逻辑（RE_BA 的 <c>BagForm</c> + <c>ItemCellForm</c> 的 Godot 版）。
    /// </summary>
    /// <remarks>
    /// RE_BA 用 UGUI 的 ScrollRect + 预制体格子；Godot 版用 <c>GridContainer</c> 动态生成格子，
    /// 每个格子是一个 <c>PanelContainer</c>（图标色块 + 名称 + 数量），不额外做格子预制体。
    ///
    /// 生命周期与上游一致：<see cref="OnOpen"/> 拿 userData（背包），
    /// <see cref="OnClose"/> 退订事件避免界面隐藏后还被回调。
    /// </remarks>
    public partial class BagFormLogic : UIFormLogic
    {
        /// <summary>格子列数。</summary>
        public const int ColumnCount = 6;

        private GridContainer m_Grid;
        private Label m_Title;
        private Label m_Summary;
        private Button m_CloseButton;

        private PlayerInventory m_Inventory;

        /// <summary>关闭时触发（由外部决定怎么关，逻辑层不直接引用 UIComponent）。</summary>
        public event System.Action CloseRequested;

        /// <inheritdoc/>
        protected override void OnInit(object userData)
        {
            base.OnInit(userData);

            m_Grid = GetNodeOrNull<GridContainer>("../Panel/Layout/Grid");
            m_Title = GetNodeOrNull<Label>("../Panel/Layout/Header/Title");
            m_Summary = GetNodeOrNull<Label>("../Panel/Layout/Summary");
            m_CloseButton = GetNodeOrNull<Button>("../Panel/Layout/Header/CloseButton");

            if (m_Grid == null)
            {
                Log.Error("BagForm 缺少 Panel/Layout/Grid 节点。");
            }

            if (m_CloseButton != null)
            {
                m_CloseButton.Pressed += () => CloseRequested?.Invoke();
            }
        }

        /// <inheritdoc/>
        protected override void OnOpen(object userData)
        {
            base.OnOpen(userData);

            m_Inventory = userData as PlayerInventory;
            if (m_Inventory != null)
            {
                m_Inventory.Changed += Refresh;
            }

            GameEntry.Event?.Subscribe(LanguageChangedEventArgs.EventId, OnLanguageChanged);
            Refresh();
        }

        /// <inheritdoc/>
        protected override void OnClose(bool isShutdown, object userData)
        {
            GameEntry.Event?.Unsubscribe(LanguageChangedEventArgs.EventId, OnLanguageChanged);

            if (m_Inventory != null)
            {
                m_Inventory.Changed -= Refresh;
                m_Inventory = null;
            }

            base.OnClose(isShutdown, userData);
        }

        private void OnLanguageChanged(object sender, GameEventArgs e)
        {
            Refresh();
        }

        /// <summary>
        /// 按背包内容重建格子。
        /// </summary>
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
                m_Summary.Text = string.Format(Localize("Bag.Summary", "{0}/{1} 格，共 {2} 件"),
                    m_Inventory.UsedSlotCount, m_Inventory.Capacity, totalCount);
            }

            Log.Info("BAG grid refreshed: cells={0} total={1}", m_Inventory.Items.Count, totalCount);
        }

        private Control CreateCell(InventoryItemStack stack)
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

        private static string Localize(string key, string fallback)
        {
            return GameEntry.Localization.GetStringOrFallback(key, fallback);
        }
    }
}
