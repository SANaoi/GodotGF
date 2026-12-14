using System;
using GameFramework;
using GameFramework.DataTable;
using GameFramework.Event;
using GameFramework.UI;
using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>关卡控制器：按资源名创建实体，处理交互请求，并把背包数据交给 UI。</summary>
    public partial class GameMainController : Node
    {
        private const int EnvelopeItemId = 5000;
        private const int CubeEntityId = 1001;
        private const int PlayerEntityId = 1002;
        private const int PickupEntityId = 1003;
        private const string ItemDataTableName = "Item";
        private const string DefaultEntityGroupName = "Default";

        private Label m_StatusLabel;
        private Label m_ItemInfoLabel;
        private Label m_InteractionHint;
        private PlayerLogic m_Player;
        private PlayerActor m_PlayerActor;
        private IPlayerInputSource m_PlayerInputSource;
        private ScriptedPlayerInput m_ScriptedInput;
        private PlayerInventory m_Inventory;
        private DRItem m_Envelope;
        private BagFormLogic m_BoundBagForm;
        private bool m_Initialized;
        private bool m_EntitiesRequested;
        private bool m_BagOpenPending;
        private int m_PickupCount;
        private int m_BagSerialId = -1;

        public override void _Ready()
        {
            m_StatusLabel = GetNodeOrNull<Label>("../HUD/Status");
            m_ItemInfoLabel = GetNodeOrNull<Label>("../HUD/ItemInfo");
            m_InteractionHint = GetNodeOrNull<Label>("../HUD/InteractionHint");

            if (GameEntry.DataTable == null || GameEntry.Event == null || GameEntry.Entity == null)
            {
                Log.Error("GameMainController: required DataTable, Event or Entity component is missing.");
                return;
            }

            m_Inventory = new PlayerInventory(24);
            m_Inventory.Changed += OnInventoryChanged;
            GameEntry.Event.Subscribe(PickupItemEventArgs.EventId, OnPickupItem);
            GameEntry.Event.Subscribe(LanguageChangedEventArgs.EventId, OnLanguageChanged);

            if (GameEntry.UI != null)
            {
                GameEntry.UI.OpenUIFormSuccess += OnOpenUIFormSuccess;
                GameEntry.UI.OpenUIFormFailure += OnOpenUIFormFailure;
            }

            EnsureItemDataTable();
            SetupPlayerInput();
            RefreshHudTexts();
        }

        public override void _Process(double delta)
        {
            TrySpawnEntities();
            RefreshPlayerReference();
            UpdatePickupHint();

            if (m_BagOpenPending && GameEntry.Resource?.Initialized == true)
            {
                m_BagOpenPending = false;
                OpenBag();
            }

            if (m_ScriptedInput?.Finished == true)
            {
                m_ScriptedInput = null;
                Log.Info("脚本输入序列执行完毕，玩家当前状态：{0}", m_Player?.CurrentStateName ?? "null");
            }
        }

        public override void _UnhandledKeyInput(InputEvent @event)
        {
            if (@event is not InputEventKey keyEvent || !keyEvent.Pressed || keyEvent.Echo)
            {
                return;
            }

            if (keyEvent.Keycode == Key.B)
            {
                ToggleBag();
                GetViewport().SetInputAsHandled();
            }
            else if (keyEvent.Keycode == Key.F)
            {
                TryPickupEnvelope();
                GetViewport().SetInputAsHandled();
            }
        }

        public override void _ExitTree()
        {
            GameEntry.Event?.Unsubscribe(PickupItemEventArgs.EventId, OnPickupItem);
            GameEntry.Event?.Unsubscribe(LanguageChangedEventArgs.EventId, OnLanguageChanged);

            if (GameEntry.UI != null)
            {
                GameEntry.UI.OpenUIFormSuccess -= OnOpenUIFormSuccess;
                GameEntry.UI.OpenUIFormFailure -= OnOpenUIFormFailure;
            }

            if (m_BoundBagForm != null)
            {
                m_BoundBagForm.CloseRequested -= OnBagCloseRequested;
                m_BoundBagForm = null;
            }

            if (m_Inventory != null)
            {
                m_Inventory.Changed -= OnInventoryChanged;
            }
        }

        private void SetupPlayerInput()
        {
            if (!DisplayServer.GetName().Equals("headless", StringComparison.OrdinalIgnoreCase))
            {
                m_PlayerInputSource = new KeyboardPlayerInput();
                return;
            }

            m_ScriptedInput = new ScriptedPlayerInput()
                .Add(0.5f, default)
                .Add(0.8f, new PlayerInputFrame { Move = new Vector2(1f, 0f) })
                .Add(0.8f, new PlayerInputFrame { Move = new Vector2(1f, 0f), Run = true })
                .Add(0.2f, new PlayerInputFrame { Move = new Vector2(1f, 0f), Run = true, Dash = true })
                .Add(0.8f, new PlayerInputFrame { Aim = true, Shoot = true })
                .Add(0.5f, default);
            m_PlayerInputSource = m_ScriptedInput;
        }

        private void EnsureItemDataTable()
        {
            try
            {
                // 正常流程中 ProcedurePreload 已加载；此处作为独立运行 Main.tscn 时的兜底。
                IDataTable<DRItem> itemTable = GameEntry.DataTable.LoadDataTableFromFile<DRItem>(ItemDataTableName);
                m_Envelope = itemTable?.GetDataRow(EnvelopeItemId);
                if (m_Envelope == null)
                {
                    Log.Error("数据表里找不到物品 {0}", EnvelopeItemId);
                    return;
                }

                m_Initialized = true;
                Log.Info("物品数据表已就绪：Id={0} NameKey={1} Icon={2}",
                    m_Envelope.Id, m_Envelope.NameKey, m_Envelope.IconAsset);
                OnInventoryChanged();
            }
            catch (Exception exception)
            {
                Log.Error("加载物品数据表异常：{0}", exception);
            }
        }

        private void TrySpawnEntities()
        {
            if (m_EntitiesRequested || GameEntry.Resource?.Initialized != true || !m_Initialized)
            {
                return;
            }

            m_EntitiesRequested = true;
            if (!GameEntry.Entity.HasEntityGroup(DefaultEntityGroupName))
            {
                GameEntry.Entity.AddEntityGroup(DefaultEntityGroupName, 60f, 16, 60f, 0);
            }

            GameEntry.Entity.ShowEntity<CubeLogic>(CubeEntityId, AssetUtility.GetEntityAsset("Cube"), DefaultEntityGroupName);
            GameEntry.Entity.ShowEntity<PlayerLogic>(PlayerEntityId, AssetUtility.GetPlayerAsset("Player"), DefaultEntityGroupName, m_PlayerInputSource);
            GameEntry.Entity.ShowEntity<PickupEntityLogic>(PickupEntityId, AssetUtility.GetEntityAsset("PickupEnvelope"), DefaultEntityGroupName);
        }

        private void RefreshPlayerReference()
        {
            Entity entity = GameEntry.Entity?.GetEntity(PlayerEntityId);
            m_Player = entity?.Logic as PlayerLogic;
            m_PlayerActor = m_Player?.Actor;
        }

        private void UpdatePickupHint()
        {
            if (m_InteractionHint == null)
            {
                return;
            }

            Entity pickupEntity = GameEntry.Entity?.GetEntity(PickupEntityId);
            Node3D pickupNode = pickupEntity?.EntityNode as Node3D;
            bool nearby = m_PlayerActor != null && pickupNode != null &&
                m_PlayerActor.GlobalPosition.DistanceTo(pickupNode.GlobalPosition) <= 1.8f;
            m_InteractionHint.Visible = nearby;
            if (nearby)
            {
                m_InteractionHint.Text = GameEntry.Localization.GetStringOrFallback("Hud.PickupHint", "靠近信封后按 F 拾取");
            }
        }

        private void TryPickupEnvelope()
        {
            if (!m_Initialized || m_PlayerActor == null)
            {
                return;
            }

            Entity pickupEntity = GameEntry.Entity.GetEntity(PickupEntityId);
            Node3D pickupNode = pickupEntity?.EntityNode as Node3D;
            if (pickupEntity == null || pickupNode == null ||
                m_PlayerActor.GlobalPosition.DistanceTo(pickupNode.GlobalPosition) > 1.8f)
            {
                return;
            }

            bool success = m_Inventory.AddItem(EnvelopeItemId, 1);
            if (success)
            {
                m_PickupCount++;
                GameEntry.Entity.HideEntity(PickupEntityId);
            }

            OnInventoryChanged();
            GameEntry.Event.Fire(this, PickupItemEventArgs.Create(EnvelopeItemId, 1, success, PickupEntityId));
        }

        private void ToggleBag()
        {
            if (GameEntry.UI == null)
            {
                return;
            }

            if (m_BagSerialId >= 0 && GameEntry.UI.HasUIForm(m_BagSerialId))
            {
                CloseBag();
                return;
            }

            OpenBag();
        }

        private void OpenBag()
        {
            if (GameEntry.UI == null)
            {
                return;
            }

            if (GameEntry.Resource?.Initialized != true)
            {
                m_BagOpenPending = true;
                return;
            }

            if (m_BagSerialId < 0)
            {
                int? serialId = GameEntry.UI.OpenUIForm(UIFormId.BagForm, m_Inventory);
                if (serialId.HasValue)
                {
                    m_BagSerialId = serialId.Value;
                }
            }
        }

        private void CloseBag()
        {
            if (m_BagSerialId >= 0 && GameEntry.UI != null && GameEntry.UI.HasUIForm(m_BagSerialId))
            {
                GameEntry.UI.CloseUIForm(m_BagSerialId);
            }

            m_BagSerialId = -1;
        }

        private void OnOpenUIFormSuccess(object sender, OpenUIFormSuccessEventArgs e)
        {
            if (e.UIForm is not UIForm uiForm || uiForm.Logic is not BagFormLogic bagForm)
            {
                return;
            }

            // UI 实例来自对象池，先退订再订阅防止反复开关后重复触发。
            if (m_BoundBagForm != null)
            {
                m_BoundBagForm.CloseRequested -= OnBagCloseRequested;
            }

            m_BoundBagForm = bagForm;
            m_BoundBagForm.CloseRequested += OnBagCloseRequested;
            Log.Info("背包界面已打开：{0}", e.UIForm.UIFormAssetName);
        }

        private void OnBagCloseRequested()
        {
            CloseBag();
        }

        private void OnOpenUIFormFailure(object sender, OpenUIFormFailureEventArgs e)
        {
            m_BagSerialId = -1;
            Log.Error("打开背包界面失败：{0}", e.ErrorMessage);
        }

        private void OnPickupItem(object sender, GameEventArgs e)
        {
            PickupItemEventArgs args = (PickupItemEventArgs)e;
            Log.Info("拾取事件：ItemId={0} Count={1} Success={2} Source={3}",
                args.ItemId, args.Count, args.Success, args.SourceEntityId);
        }

        private void OnLanguageChanged(object sender, GameEventArgs e)
        {
            RefreshHudTexts();
            UpdatePickupHint();
        }

        private void RefreshHudTexts()
        {
            if (m_StatusLabel != null)
            {
                m_StatusLabel.Text = GameEntry.Localization.GetStringOrFallback(
                    "Hud.Controls", "WASD 移动   Shift 奔跑   Space 冲刺   Q 瞄准   F 拾取   B 背包");
            }

            OnInventoryChanged();
        }

        private void OnInventoryChanged()
        {
            if (m_ItemInfoLabel == null || m_Inventory == null)
            {
                return;
            }

            if (m_Inventory.UsedSlotCount == 0)
            {
                m_ItemInfoLabel.Text = GameEntry.Localization.GetStringOrFallback("Hud.InventoryEmpty", "背包：空");
                return;
            }

            InventoryItemStack first = m_Inventory.Items[0];
            string itemName = GameEntry.Localization.GetStringOrFallback(first.NameKey, first.NameKey);
            string format = GameEntry.Localization.GetStringOrFallback("Hud.InventorySummary", "背包：{0} x{1}（{2}/{3} 格，拾取 {4} 次）");
            m_ItemInfoLabel.Text = string.Format(format, itemName, first.Count,
                m_Inventory.UsedSlotCount, m_Inventory.Capacity, m_PickupCount);
        }
    }
}
