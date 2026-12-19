//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/Level/LevelControl.cs
//------------------------------------------------------------

using System;
using System.Collections.Generic;
using GameFramework;
using GameFramework.Entity;
using GameFramework.Event;
using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>
    /// 关卡控制器（实现 IReference，由 ProcedureLevel 持有与回收）。
    /// 负责关卡内所有实体生命周期托管、拾取入包、HUD/准星开启与快捷键调度。
    /// </summary>
    public sealed class LevelControl : IReference
    {
        private readonly Dictionary<int, Entity> m_ManagedEntities = new Dictionary<int, Entity>();
        private readonly Dictionary<int, Action<Entity>> m_ShowCallbacks = new Dictionary<int, Action<Entity>>();
        private readonly Dictionary<int, EntityData> m_PendingData = new Dictionary<int, EntityData>();
        private readonly Queue<int> m_PendingHideIds = new Queue<int>();
        private readonly PlayerInventory m_Inventory = new PlayerInventory(24);
        private EventSubscriber m_EventSubscriber;

        private bool m_BagKeyDown;
        private bool m_PickupKeyDown;
        private bool m_EscapeKeyDown;

        public PlayerInventory Inventory => m_Inventory;

        public PlayerLogic Player { get; private set; }

        public int PickupCount { get; private set; }

        public static LevelControl Create()
        {
            return ReferencePool.Acquire<LevelControl>();
        }

        public void OnEnter()
        {
            PickupCount = 0;
            m_BagKeyDown = false;
            m_PickupKeyDown = false;
            m_EscapeKeyDown = false;

            m_EventSubscriber = EventSubscriber.Create(this);
            m_EventSubscriber.Subscribe(ShowEntityInLevelEventArgs.EventId, OnShowEntityInLevel);
            m_EventSubscriber.Subscribe(HideEntityInLevelEventArgs.EventId, OnHideEntityInLevel);
            m_EventSubscriber.Subscribe(PickupItemEventArgs.EventId, OnPickupItem);

            if (GameEntry.Entity != null)
            {
                GameEntry.Entity.ShowEntitySuccess += OnShowEntitySuccess;
                GameEntry.Entity.ShowEntityFailure += OnShowEntityFailure;
            }

            IPlayerInputSource inputSource = CreatePlayerInputSource();

            // 1. 生成玩家（成功后打开动态准星与关卡 HUD）
            EntityDataPlayer playerData = EntityDataPlayer.Create(
                GameEntry.Entity.GenerateEntitySerialId(),
                (int)EntityId.Player,
                CampType.Player,
                new Vector3(0f, 0.2f, 0f),
                inputSource);

            GameEntry.Event?.Fire(this, ShowEntityInLevelEventArgs.Create(
                typeof(PlayerLogic),
                Constant.EntityGroup.Player,
                "Player",
                Constant.AssetPriority.PlayerAsset,
                OnPlayerShown,
                playerData));

            // 2. 生成可射击旋转靶子
            EntityDataTargetable cubeData = EntityDataTargetable.Create(
                GameEntry.Entity.GenerateEntitySerialId(),
                (int)EntityId.Cube,
                CampType.Enemy,
                new Vector3(-2.5f, 0.8f, -3.5f),
                maxHP: 100f);

            GameEntry.Event?.Fire(this, ShowEntityInLevelEventArgs.Create(
                typeof(CubeLogic),
                Constant.EntityGroup.Default,
                "Entity",
                Constant.AssetPriority.EntityAsset,
                null,
                cubeData));

            // 3. 生成可拾取信封
            EntityDataItem itemData = EntityDataItem.Create(
                GameEntry.Entity.GenerateEntitySerialId(),
                (int)EntityId.PickupEnvelope,
                count: 1,
                new Vector3(1.5f, 0.35f, 0f));

            GameEntry.Event?.Fire(this, ShowEntityInLevelEventArgs.Create(
                typeof(ItemLogic),
                Constant.EntityGroup.Item,
                "Entity",
                Constant.AssetPriority.ItemAsset,
                null,
                itemData));
        }

        public void OnUpdate(float elapseSeconds)
        {
            FlushPendingHides();
            PollHotkeys();
        }

        public void Shutdown(bool isShutdown)
        {
            if (GameEntry.Entity != null)
            {
                GameEntry.Entity.ShowEntitySuccess -= OnShowEntitySuccess;
                GameEntry.Entity.ShowEntityFailure -= OnShowEntityFailure;
            }

            if (m_EventSubscriber != null)
            {
                ReferencePool.Release(m_EventSubscriber);
                m_EventSubscriber = null;
            }

            if (!isShutdown)
            {
                GameEntry.UI?.CloseUIForm(UIFormId.BagForm);
                GameEntry.UI?.CloseUIForm(UIFormId.SettingForm);
                GameEntry.UI?.CloseUIForm(UIFormId.CrosshairForm);
                GameEntry.UI?.CloseUIForm(UIFormId.HudForm);

                List<int> entityIds = new List<int>(m_ManagedEntities.Keys);
                for (int i = 0; i < entityIds.Count; i++)
                {
                    if (GameEntry.Entity != null && GameEntry.Entity.HasEntity(entityIds[i]))
                    {
                        GameEntry.Entity.HideEntity(entityIds[i]);
                    }
                }

                UIWindowController.ClearAll();
            }
        }

        public void Clear()
        {
            m_ManagedEntities.Clear();
            m_ShowCallbacks.Clear();
            m_PendingData.Clear();
            m_PendingHideIds.Clear();
            m_Inventory.Clear();
            Player = null;
            PickupCount = 0;
            m_BagKeyDown = false;
            m_PickupKeyDown = false;
            m_EscapeKeyDown = false;
        }

        public int ShowEntity(
            Type logicType,
            string entityGroup,
            string assetFolder,
            int priority,
            Action<Entity> onShowSuccess,
            EntityData entityData)
        {
            if (entityData == null || GameEntry.Entity == null)
            {
                return 0;
            }

            m_ShowCallbacks[entityData.Id] = onShowSuccess;
            m_PendingData[entityData.Id] = entityData;
            GameEntry.Entity.ShowEntity(logicType, entityGroup, assetFolder, priority, entityData);
            return entityData.Id;
        }

        public void HideEntity(int entityId)
        {
            if (entityId == 0)
            {
                return;
            }

            m_PendingHideIds.Enqueue(entityId);
        }

        public bool HasNearbyItem()
        {
            return FindNearbyItem() != null;
        }

        private void OnPlayerShown(Entity entity)
        {
            Player = entity?.Logic as PlayerLogic;
            if (Player == null)
            {
                return;
            }

            GameEntry.UI?.OpenUIForm(UIFormId.CrosshairForm);
            GameEntry.UI?.OpenUIForm(UIFormId.HudForm, this);
            UIWindowController.RefreshGlobalState();
        }

        private void OnShowEntityInLevel(object sender, GameEventArgs e)
        {
            if (e is ShowEntityInLevelEventArgs args)
            {
                ShowEntity(args.LogicType, args.EntityGroup, args.AssetFolder, args.Priority, args.OnShowSuccess, args.EntityData);
            }
        }

        private void OnHideEntityInLevel(object sender, GameEventArgs e)
        {
            if (e is HideEntityInLevelEventArgs args)
            {
                HideEntity(args.EntityId);
            }
        }

        private void OnShowEntitySuccess(object sender, ShowEntitySuccessEventArgs e)
        {
            Entity entity = e.Entity as Entity;
            if (entity == null)
            {
                return;
            }

            m_PendingData.Remove(entity.Id);
            if (!m_ShowCallbacks.TryGetValue(entity.Id, out Action<Entity> callback))
            {
                return;
            }

            m_ShowCallbacks.Remove(entity.Id);
            m_ManagedEntities[entity.Id] = entity;
            callback?.Invoke(entity);
        }

        private void OnShowEntityFailure(object sender, ShowEntityFailureEventArgs e)
        {
            m_ShowCallbacks.Remove(e.EntityId);
            if (m_PendingData.TryGetValue(e.EntityId, out EntityData data))
            {
                m_PendingData.Remove(e.EntityId);
                ReferencePool.Release(data);
            }
        }

        private void OnPickupItem(object sender, GameEventArgs e)
        {
            if (e is not PickupItemEventArgs args)
            {
                return;
            }

            bool added = m_Inventory.AddItem(args.ItemId, args.Count);
            if (added)
            {
                PickupCount++;
                Log.Info("拾取物品成功：ItemId={0} Count={1} Entity={2}", args.ItemId, args.Count, args.ItemEntityId);
            }

            if (args.ItemEntityId != 0)
            {
                HideEntity(args.ItemEntityId);
            }
        }

        private void FlushPendingHides()
        {
            while (m_PendingHideIds.Count > 0)
            {
                int entityId = m_PendingHideIds.Dequeue();
                m_ShowCallbacks.Remove(entityId);
                m_ManagedEntities.Remove(entityId);

                if (GameEntry.Entity != null && GameEntry.Entity.HasEntity(entityId))
                {
                    GameEntry.Entity.HideEntity(entityId);
                }
            }
        }

        private void PollHotkeys()
        {
            if (DisplayServer.GetName().Equals("headless", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (GameEntry.Debugger != null && GameEntry.Debugger.ActiveWindow)
            {
                return;
            }

            bool bagPressed = Input.IsPhysicalKeyPressed(Key.B);
            if (bagPressed && !m_BagKeyDown)
            {
                UIWindowController.ToggleForm(UIFormId.BagForm, m_Inventory);
            }

            m_BagKeyDown = bagPressed;

            bool pickupPressed = Input.IsPhysicalKeyPressed(Key.F);
            if (pickupPressed && !m_PickupKeyDown && !UIWindowController.IsGameplayInputLocked)
            {
                ItemLogic nearby = FindNearbyItem();
                if (nearby != null && Player != null)
                {
                    nearby.TryPickup(Player.Id);
                }
            }

            m_PickupKeyDown = pickupPressed;

            bool escapePressed = Input.IsPhysicalKeyPressed(Key.Escape);
            if (escapePressed && !m_EscapeKeyDown)
            {
                if (!UIWindowController.TryHandleEscape())
                {
                    GameEntry.UI?.OpenUIForm(UIFormId.SettingForm);
                }
            }

            m_EscapeKeyDown = escapePressed;
        }

        private ItemLogic FindNearbyItem()
        {
            if (Player?.Actor == null || !GodotObject.IsInstanceValid(Player.Actor))
            {
                return null;
            }

            Vector3 playerPos = Player.Actor.GlobalPosition;
            foreach (Entity entity in m_ManagedEntities.Values)
            {
                if (entity.Logic is not ItemLogic item || item.IsPicked)
                {
                    continue;
                }

                if (entity.EntityNode is Node3D node3D && GodotObject.IsInstanceValid(node3D)
                    && playerPos.DistanceTo(node3D.GlobalPosition) <= PlayerConstantData.PickupRadius)
                {
                    return item;
                }
            }

            return null;
        }

        private static IPlayerInputSource CreatePlayerInputSource()
        {
            if (!DisplayServer.GetName().Equals("headless", StringComparison.OrdinalIgnoreCase))
            {
                return new KeyboardPlayerInput();
            }

            return new ScriptedPlayerInput()
                .Add(0.5f, default)
                .Add(0.8f, new PlayerInputFrame { Move = new Vector2(1f, 0f) })
                .Add(0.8f, new PlayerInputFrame { Move = new Vector2(1f, 0f), Run = true })
                .Add(0.2f, new PlayerInputFrame { Move = new Vector2(1f, 0f), Run = true, Dash = true })
                .Add(0.6f, new PlayerInputFrame { Aim = true, Shoot = true })
                .Add(0.5f, default);
        }
    }
}
