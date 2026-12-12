//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Original project: Game Framework by Jiang Yin (MIT)
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using System;
using GameFramework;
using GameFramework.DataTable;
using GameFramework.Event;
using GameFramework.Localization;
using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>
    /// RE_BA 玩法的整合示例：数据表 → 背包 → 拾取事件 → 实体 → 背包界面 → HUD。
    /// </summary>
    /// <remarks>
    /// 这条链路串起了框架的大部分模块，用来验证「框架 + RE_BA 玩法层」能在 Godot 里跑通：
    /// <list type="number">
    /// <item>DataTableComponent：读取 RE_BA 产出的 <c>Item.bytes</c>；</item>
    /// <item>EventComponent：抛出/接收 <see cref="PickupItemEventArgs"/>；</item>
    /// <item>PlayerInventory：RE_BA 的 <c>PlayerInventory</c> 移植（带缓存修正）；</item>
    /// <item>EntityComponent：按资源名显示实体；</item>
    /// <item>UIComponent：打开 RE_BA 的背包界面（<c>BagForm</c> 的 Godot 版）；</item>
    /// <item>HUD：把结果展示出来。</item>
    /// </list>
    /// 快捷键：<c>B</c> 打开/关闭背包。
    /// </remarks>
    public partial class GameMainController : Node
    {
        private const int EnvelopeItemId = 5000;
        private const int CubeEntityId = 1001;
        private const string ItemDataTablePath = "res://GameMain/DataTables/Item.bytes";
        private const string ItemDataTableName = "Item";
        private const string DefaultEntityGroupName = "Default";
        private const string DefaultUIGroupName = "Default";
        private const string CubeEntityAssetName = "Entity/Cube";
        private const string BagFormAssetName = "UI/BagForm";

        private DataTableComponent m_DataTableComponent;
        private EventComponent m_EventComponent;
        private EntityComponent m_EntityComponent;
        private ResourceComponent m_ResourceComponent;
        private UIComponent m_UIComponent;
        private LocalizationComponent m_LocalizationComponent;
        private Label m_ItemInfoLabel;
        private PlayerLogic m_Player;
        private ScriptedPlayerInput m_ScriptedInput;


        private PlayerInventory m_Inventory;
        private DRItem m_Envelope;

        private bool m_Initialized;
        private bool m_CubeShown;
        private bool m_BagOpened;
        private bool m_BagOpenPending;
        private int m_PickupCount;
        private int m_BagSerialId = -1;

        /// <summary>当前玩家背包。</summary>
        public PlayerInventory Inventory
        {
            get
            {
                return m_Inventory;
            }
        }

        /// <inheritdoc/>
        public override void _Ready()
        {
            m_DataTableComponent = GameEntry.GetComponent<DataTableComponent>();
            m_EventComponent = GameEntry.GetComponent<EventComponent>();
            m_EntityComponent = GameEntry.GetComponent<EntityComponent>();
            m_ResourceComponent = GameEntry.GetComponent<ResourceComponent>();
            m_UIComponent = GameEntry.GetComponent<UIComponent>();
            m_LocalizationComponent = GameEntry.GetComponent<LocalizationComponent>();
            m_ItemInfoLabel = GetNodeOrNull<Label>("../HUD/ItemInfo");
            m_Player = GetNodeOrNull<PlayerLogic>("../Player");

            if (m_DataTableComponent == null || m_EventComponent == null)
            {
                Log.Error("GameMainController: DataTable/Event component missing.");
                return;
            }

            m_Inventory = new PlayerInventory(24);
            m_Inventory.Changed += OnInventoryChanged;

            m_EventComponent.Subscribe(PickupItemEventArgs.EventId, OnPickupItem);

            if (m_UIComponent != null)
            {
                m_UIComponent.OpenUIFormSuccess += OnOpenUIFormSuccess;
                m_UIComponent.OpenUIFormFailure += OnOpenUIFormFailure;
            }


            LoadLocalization();
            LoadItemDataTable();
            SetupPlayerInput();
        }

        /// <inheritdoc/>
        public override void _Process(double delta)
        {
            // 实体与界面都要等资源清单初始化完成才能按名字加载，所以在这里轮询一次。
            if (!m_CubeShown && m_ResourceComponent != null && m_ResourceComponent.Initialized)
            {
                m_CubeShown = true;
                ShowCubeEntity();
            }

            if (m_BagOpenPending && m_ResourceComponent != null && m_ResourceComponent.Initialized)
            {
                m_BagOpenPending = false;
                OpenBag();
            }


            if (m_ScriptedInput != null && m_ScriptedInput.Finished)
            {
                m_ScriptedInput = null;
                Log.Info("脚本输入序列执行完毕，玩家当前状态：{0}", m_Player != null ? m_Player.CurrentStateName : "null");
            }
        }

        /// <inheritdoc/>
        public override void _UnhandledKeyInput(InputEvent @event)
        {
            if (@event is InputEventKey keyEvent && keyEvent.Pressed && !keyEvent.Echo && keyEvent.Keycode == Key.B)
            {
                ToggleBag();
                GetViewport().SetInputAsHandled();
            }
        }

        /// <inheritdoc/>
        public override void _ExitTree()
        {
            m_EventComponent?.Unsubscribe(PickupItemEventArgs.EventId, OnPickupItem);

            if (m_UIComponent != null)
            {
                m_UIComponent.OpenUIFormSuccess -= OnOpenUIFormSuccess;
                m_UIComponent.OpenUIFormFailure -= OnOpenUIFormFailure;
            }

            if (m_Inventory != null)
            {
                m_Inventory.Changed -= OnInventoryChanged;
            }
        }

        /// <summary>
        /// 模拟拾取：把信封放进背包并抛出拾取事件。
        /// </summary>
        public void PickupEnvelope()
        {
            if (!m_Initialized)
            {
                return;
            }

            bool success = m_Inventory.AddItem(EnvelopeItemId, 1);
            m_PickupCount++;
            m_EventComponent.Fire(this, PickupItemEventArgs.Create(EnvelopeItemId, 1, success, 0));
        }

        /// <summary>
        /// 打开/关闭背包界面。
        /// </summary>
        public void ToggleBag()
        {
            if (m_UIComponent == null)
            {
                return;
            }

            if (m_BagSerialId >= 0 && m_UIComponent.HasUIForm(m_BagSerialId))
            {
                m_UIComponent.CloseUIForm(m_BagSerialId);
                m_BagSerialId = -1;
                return;
            }

            OpenBag();
        }

        /// <summary>
        /// 配置玩家输入：有显示器时用键盘，headless（CI）时用脚本序列驱动状态机。
        /// </summary>
        private void SetupPlayerInput()
        {
            if (m_Player == null)
            {
                Log.Warning("场景里没有 Player 节点，跳过玩家输入配置。");
                return;
            }

            if (!DisplayServer.GetName().Equals("headless", StringComparison.OrdinalIgnoreCase))
            {
                m_Player.InputSource = new KeyboardPlayerInput();
                Log.Info("玩家输入：键盘（WASD 移动 / Shift 奔跑 / Space 冲刺 / Q 瞄准 / E 射击）");
                return;
            }

            // headless：静止 → 右移 → 奔跑 → 冲刺 → 瞄准射击 → 静止
            m_ScriptedInput = new ScriptedPlayerInput()
                .Add(0.5f, default)
                .Add(0.8f, new PlayerInputFrame { Move = new Vector2(1f, 0f) })
                .Add(0.8f, new PlayerInputFrame { Move = new Vector2(1f, 0f), Run = true })
                .Add(0.2f, new PlayerInputFrame { Move = new Vector2(1f, 0f), Run = true, Dash = true })
                .Add(0.8f, new PlayerInputFrame { Aim = true, Shoot = true })
                .Add(0.5f, default);

            m_Player.InputSource = m_ScriptedInput;
            Log.Info("玩家输入：脚本序列（headless 自动化验证）");
        }

        private void LoadLocalization()
        {
            if (m_LocalizationComponent == null)
            {
                return;
            }

            // 先读中文，再读英文：验证「XML 字典 + 自定义辅助器 + 语言切换」链路。
            bool chineseLoaded = m_LocalizationComponent.ReadDataFromFile(
                "res://GameMain/Localization/ChineseSimplified/Dictionaries/Default.xml");
            m_LocalizationComponent.SetLanguage(Language.ChineseSimplified);

            Log.Info("LOCALIZATION zh loaded={0} bag={1} start={2}",
                chineseLoaded,
                m_LocalizationComponent.GetString("Bag.Player"),
                m_LocalizationComponent.GetString("Menu.StartButton"));

            // 切换语言前先清空上一种语言的原始字符串：AddRawString 对重复 key 返回 false，
            // 不清空会导致第二种语言的条目一个都加不进去（实测 ReadDataFromFile 返回 false）。
            m_LocalizationComponent.RemoveAllRawStrings();

            bool englishLoaded = m_LocalizationComponent.ReadDataFromFile(
                "res://GameMain/Localization/English/Dictionaries/Default.xml");
            m_LocalizationComponent.SetLanguage(Language.English);

            Log.Info("LOCALIZATION en loaded={0} bag={1} start={2}",
                englishLoaded,
                m_LocalizationComponent.GetString("Bag.Player"),
                m_LocalizationComponent.GetString("Menu.StartButton"));

            // 切回中文，界面上仍显示中文。
            m_LocalizationComponent.SetLanguage(Language.ChineseSimplified);
        }

        private void LoadItemDataTable()
        {
            try
            {
                DataTableBase tableBase;
                if (m_DataTableComponent.HasDataTable<DRItem>(ItemDataTableName))
                {
                    tableBase = m_DataTableComponent.GetDataTable(typeof(DRItem), ItemDataTableName);
                }
                else
                {
                    tableBase = m_DataTableComponent.CreateDataTable(typeof(DRItem), ItemDataTableName);
                }

                if (!m_DataTableComponent.ReadDataFromFile(tableBase, ItemDataTablePath))
                {
                    Log.Error("读取物品数据表失败：{0}", ItemDataTablePath);
                    return;
                }

                IDataTable<DRItem> itemTable = m_DataTableComponent.GetDataTable<DRItem>(ItemDataTableName);
                m_Envelope = itemTable.GetDataRow(EnvelopeItemId);
                if (m_Envelope == null)
                {
                    Log.Error("数据表里找不到物品 {0}", EnvelopeItemId);
                    return;
                }

                m_Initialized = true;
                Log.Info("物品数据表加载完成：Id={0} NameKey={1} Icon={2}（共 {3} 行）",
                    m_Envelope.Id, m_Envelope.NameKey, m_Envelope.IconAsset, itemTable.Count);

                // 启动时先拾取一次，把完整链路跑起来。
                PickupEnvelope();
            }
            catch (Exception exception)
            {
                Log.Error("加载物品数据表异常：{0}", exception);
            }
        }

        private void ShowCubeEntity()
        {
            if (m_EntityComponent == null)
            {
                return;
            }

            try
            {
                if (!m_EntityComponent.HasEntityGroup(DefaultEntityGroupName))
                {
                    m_EntityComponent.AddEntityGroup(DefaultEntityGroupName, 60f, 16, 60f, 0);
                }

                m_EntityComponent.ShowEntity<CubeLogic>(CubeEntityId, CubeEntityAssetName, DefaultEntityGroupName);
            }
            catch (Exception exception)
            {
                Log.Error("显示实体异常：{0}", exception);
            }
        }

        private void OpenBag()
        {
            if (m_UIComponent == null)
            {
                return;
            }

            if (m_ResourceComponent == null || !m_ResourceComponent.Initialized)
            {
                // 资源还没就绪：记一个待办，等初始化完成后在 _Process 里补开。
                m_BagOpenPending = true;
                return;
            }

            if (!m_UIComponent.HasUIGroup(DefaultUIGroupName))
            {
                m_UIComponent.AddUIGroup(DefaultUIGroupName, 0);
            }

            m_BagSerialId = m_UIComponent.OpenUIForm(BagFormAssetName, DefaultUIGroupName, m_Inventory);
            Log.Info("打开背包界面，serialId={0}", m_BagSerialId);
        }

        private void OnOpenUIFormSuccess(object sender, GameFramework.UI.OpenUIFormSuccessEventArgs e)
        {
            if (e.UIForm == null || !(e.UIForm is UIForm uiForm) || uiForm.Logic is not BagFormLogic bagForm)
            {
                return;
            }

            bagForm.CloseRequested += () =>
            {
                if (m_BagSerialId >= 0)
                {
                    m_UIComponent.CloseUIForm(m_BagSerialId);
                    m_BagSerialId = -1;
                }
            };

            m_BagOpened = true;
            Log.Info("背包界面已打开：{0}", e.UIForm.UIFormAssetName);
        }

        private void OnOpenUIFormFailure(object sender, GameFramework.UI.OpenUIFormFailureEventArgs e)
        {
            m_BagOpened = false;
            Log.Error("打开背包界面失败：{0}", e.ErrorMessage);
        }

        private void OnPickupItem(object sender, GameEventArgs e)
        {
            PickupItemEventArgs args = (PickupItemEventArgs)e;
            string nameKey = m_Envelope != null ? m_Envelope.NameKey : args.ItemId.ToString();
            Log.Info("拾取事件：ItemId={0} Count={1} Success={2} NameKey={3}",
                args.ItemId, args.Count, args.Success, nameKey);

            // 拾取成功后自动打开背包（对应 RE_BA 的「可拾取 item UI」待办）。
            if (args.Success && !m_BagOpened)
            {
                OpenBag();
            }
        }

        private void OnInventoryChanged()
        {
            if (m_ItemInfoLabel == null)
            {
                return;
            }

            if (m_Inventory.UsedSlotCount == 0)
            {
                m_ItemInfoLabel.Text = "背包：空";
                return;
            }

            InventoryItemStack first = m_Inventory.Items[0];
            m_ItemInfoLabel.Text = $"背包：{first.NameKey} x{first.Count}（{m_Inventory.UsedSlotCount}/{m_Inventory.Capacity} 格，拾取 {m_PickupCount} 次）";
        }
    }
}
