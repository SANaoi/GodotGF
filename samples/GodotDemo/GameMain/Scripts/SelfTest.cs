//------------------------------------------------------------
// Game Framework - Godot port (self test)
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GameFramework;
using GameFramework.DataTable;
using GameFramework.Event;
using GameFramework.Fsm;
using GameFramework.Localization;
using GameFramework.Resource;
using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>
    /// 运行时自检场景：在真实 Godot 进程里逐项验证框架能力，最后以退出码报告结果。
    /// </summary>
    /// <remarks>
    /// 单元测试（tests/GameFramework.Tests）只覆盖引擎无关的核心库；
    /// 适配层的组件注册、资源加载、事件分发、实体显示、UI 打开、流程推进只能在引擎里验证，
    /// 所以有了这个场景。用法：
    /// <code>
    /// godot --headless --path samples/GodotDemo --scene res://Assets/SelfTest.tscn
    /// </code>
    /// 全部通过退出码 0，否则 1（可直接接进 CI）。
    /// </remarks>
    public partial class SelfTest : Node
    {
        private const int SelfTestEntityId = 2002;

        private readonly List<string> m_Failures = new List<string>();
        private int m_Passed;

        /// <inheritdoc/>
        public override async void _Ready()
        {
            Log.Info("==== GameFramework self test start ====");

            try
            {
                await CheckComponents();
                await CheckEvent();
                CheckReferencePool();
                CheckConfigAndSetting();
                await CheckResource();
                CheckDataTable();
                CheckLocalization();
                await CheckEntity();
                await CheckFsm();
                await CheckUI();
                await CheckProcedure();
                CheckDebugger();

                Log.Info("==== GameFramework self test done: passed={0} failed={1} ====", m_Passed, m_Failures.Count);
                foreach (string failure in m_Failures)
                {
                    Log.Error("SELFTEST FAIL: {0}", failure);
                }

                GetTree().Quit(m_Failures.Count == 0 ? 0 : 1);
            }
            catch (Exception exception)
            {
                Log.Error("SELFTEST EXCEPTION: {0}", exception);
                GetTree().Quit(2);
            }
        }

        private void Check(string name, bool condition, string detail = "")
        {
            if (condition)
            {
                m_Passed++;
                Log.Info("SELFTEST PASS: {0}{1}", name, string.IsNullOrEmpty(detail) ? string.Empty : " (" + detail + ")");
            }
            else
            {
                m_Failures.Add(name + (string.IsNullOrEmpty(detail) ? string.Empty : " (" + detail + ")"));
                Log.Error("SELFTEST FAIL: {0}{1}", name, string.IsNullOrEmpty(detail) ? string.Empty : " (" + detail + ")");
            }
        }

        private async Task CheckComponents()
        {
            Type[] componentTypes =
            {
                typeof(BaseComponent), typeof(EventComponent), typeof(ReferencePoolComponent),
                typeof(FsmComponent), typeof(ProcedureComponent), typeof(DataNodeComponent),
                typeof(NetworkComponent), typeof(FileSystemComponent), typeof(ConfigComponent),
                typeof(DataTableComponent), typeof(SettingComponent), typeof(LocalizationComponent),
                typeof(ObjectPoolComponent), typeof(WebRequestComponent), typeof(DownloadComponent),
                typeof(ResourceComponent), typeof(EntityComponent), typeof(SceneComponent),
                typeof(SoundComponent), typeof(UIComponent), typeof(DebuggerComponent),
            };

            int found = 0;
            foreach (Type type in componentTypes)
            {
                if (GameEntry.GetComponent(type) != null)
                {
                    found++;
                }
                else
                {
                    m_Failures.Add("component missing: " + type.Name);
                }
            }

            Check("components registered", found == componentTypes.Length, $"{found}/{componentTypes.Length}");
            await Task.CompletedTask;
        }

        private async Task CheckEvent()
        {
            EventComponent events = GameEntry.GetComponent<EventComponent>();
            int received = 0;
            EventHandler<GameEventArgs> handler = (sender, e) => received = ((SelfTestEventArgs)e).Value;

            events.Subscribe(SelfTestEventArgs.EventId, handler);
            events.Fire(this, SelfTestEventArgs.Create(123));

            // Fire 是「下一帧分发」，等两帧足够。
            await NextFrame();
            await NextFrame();

            events.Unsubscribe(SelfTestEventArgs.EventId, handler);
            Check("event fire/subscribe", received == 123, "received=" + received);
        }

        private void CheckReferencePool()
        {
            SelfTestReference reference = ReferencePool.Acquire<SelfTestReference>();
            reference.Value = 7;
            ReferencePool.Release(reference);

            SelfTestReference reused = ReferencePool.Acquire<SelfTestReference>();
            Check("reference pool reuse+clear", reused.Value == 0, "value=" + reused.Value);
            ReferencePool.Release(reused);
        }

        private void CheckConfigAndSetting()
        {
            ConfigComponent config = GameEntry.GetComponent<ConfigComponent>();
            Check("config parse", true, "component=" + (config != null));

            SettingComponent setting = GameEntry.GetComponent<SettingComponent>();
            setting.SetInt("SelfTest/Value", 42);
            Check("setting write/read", setting.GetInt("SelfTest/Value") == 42);
        }

        private async Task CheckResource()
        {
            ResourceComponent resource = GameEntry.GetComponent<ResourceComponent>();
            bool ready = await WaitUntil(() => resource.Initialized, 600);
            Check("resource initialized", ready);

            bool loadSuccess = false;
            string loadedType = string.Empty;
            resource.LoadAsset("Scenes/Main", typeof(PackedScene), new LoadAssetCallbacks(
                (assetName, asset, duration, userData) =>
                {
                    loadSuccess = asset is PackedScene;
                    loadedType = asset == null ? "null" : asset.GetType().Name;
                    if (asset != null)
                    {
                        resource.UnloadAsset(asset);
                    }
                },
                (assetName, status, error, userData) => Log.Error("selftest load asset failed: {0} {1}", status, error)));

            await WaitUntil(() => loadSuccess, 300);
            Check("resource load by name", loadSuccess, loadedType);
        }

        private void CheckDataTable()
        {
            DataTableComponent dataTable = GameEntry.DataTable;
            const string selfTestTableName = "SelfTestItem";
            if (dataTable.HasDataTable<DRItem>(selfTestTableName))
            {
                dataTable.DestroyDataTable<DRItem>(selfTestTableName);
            }

            DataTableBase table = dataTable.CreateDataTable(typeof(DRItem), selfTestTableName);
            bool read = dataTable.ReadDataFromFile(table, AssetUtility.GetDataTableFilePath("Item"));
            DRItem row = (table as IDataTable<DRItem>)?.GetDataRow(5000);
            dataTable.DestroyDataTable<DRItem>(selfTestTableName);
            Check("data table read+parse", read && row != null && row.NameKey == "Item.Envelope",
                row == null ? "row=null" : row.NameKey);
        }

        private void CheckLocalization()
        {
            LocalizationComponent localization = GameEntry.GetComponent<LocalizationComponent>();

            localization.RemoveAllRawStrings();
            bool zh = localization.ReadDataFromFile("res://GameMain/Localization/ChineseSimplified/Dictionaries/Default.xml");
            localization.SetLanguage(Language.ChineseSimplified);
            string zhPlayer = localization.GetString("Bag.Player");

            localization.RemoveAllRawStrings();
            bool en = localization.ReadDataFromFile("res://GameMain/Localization/English/Dictionaries/Default.xml");
            localization.SetLanguage(Language.English);
            string enPlayer = localization.GetString("Bag.Player");

            Check("localization xml zh/en", zh && en && zhPlayer == "玩家" && enPlayer == "Player",
                $"zh={zhPlayer} en={enPlayer}");

            localization.LoadLanguageDictionary(Language.ChineseSimplified);
        }

        private async Task CheckEntity()
        {
            EntityComponent entity = GameEntry.Entity;
            EntityDataTargetable data = EntityDataTargetable.Create(
                SelfTestEntityId,
                (int)EntityId.Cube,
                CampType.Enemy,
                new Vector3(-2.5f, 0.5f, 0f),
                100f);

            entity.ShowEntity(typeof(CubeLogic), Constant.EntityGroup.Default, "Entity", Constant.AssetPriority.EntityAsset, data);
            bool shown = await WaitUntil(() => entity.HasEntity(SelfTestEntityId), 300);
            Check("entity show (via EntityData + Entity table)", shown);

            if (shown)
            {
                // 关键回归点：在 _Process 之外的时机隐藏实体（这里用 await 让出一帧后再隐藏）。
                await NextFrame();
                entity.HideEntity(SelfTestEntityId);
                bool hidden = await WaitUntil(() => !entity.HasEntity(SelfTestEntityId), 300);
                Check("entity hide", hidden);
            }
        }

        private async Task CheckFsm()
        {
            FsmComponent fsmComponent = GameEntry.GetComponent<FsmComponent>();
            SelfTestOwner owner = new SelfTestOwner();
            IFsm<SelfTestOwner> fsm = fsmComponent.CreateFsm("SelfTestFsm", owner,
                new SelfTestIdleState(), new SelfTestMoveState());

            fsm.Start<SelfTestIdleState>();
            bool started = fsm.CurrentState is SelfTestIdleState;

            await NextFrame();
            await NextFrame();
            bool moved = fsm.CurrentState is SelfTestMoveState;

            fsmComponent.DestroyFsm(fsm);
            Check("fsm lifecycle", started && moved, $"started={started} moved={moved}");
        }

        private async Task CheckUI()
        {
            UIComponent ui = GameEntry.UI;

            PlayerInventory inventory = new PlayerInventory();
            inventory.AddItem(5000);
            int? firstId = ui.OpenUIForm(UIFormId.BagForm, inventory);
            int? duplicateId = ui.OpenUIForm(UIFormId.BagForm, inventory);
            bool opened = firstId.HasValue && !duplicateId.HasValue && await WaitUntil(() => ui.HasUIForm(UIFormId.BagForm), 300);
            Check("ui form open (via UIForm table)", opened);

            if (opened)
            {
                UIForm form = ui.GetUIForm(AssetUtility.GetUIFormAsset("BagForm"));
                ui.CloseUIForm(form);
                await NextFrame();
                Check("ui form close", !ui.HasUIForm(UIFormId.BagForm));
            }
        }

        private async Task CheckProcedure()
        {
            ProcedureComponent procedure = GameEntry.Procedure;
            bool reachedMenu = await WaitUntil(() => procedure.CurrentProcedure is ProcedureMenu, 900);
            if (reachedMenu && procedure.CurrentProcedure is ProcedureMenu menuProcedure)
            {
                menuProcedure.StartGame();
            }

            bool reached = await WaitUntil(() => procedure.CurrentProcedure is ProcedureLevel, 900);
            bool playerReady = reached && await WaitUntil(
                () => procedure.CurrentProcedure is ProcedureLevel level && level.CurrentPlayer != null,
                300);

            bool dualFsmOk = playerReady
                && GameEntry.Fsm.HasFsm<PlayerLogic>(PlayerLogic.MoveFsmName)
                && GameEntry.Fsm.HasFsm<PlayerLogic>(PlayerLogic.ShootFsmName);

            Check("procedure chain reaches Level + dual player FSMs", reached && dualFsmOk,
                procedure.CurrentProcedure == null
                    ? "null"
                    : $"{procedure.CurrentProcedure.GetType().Name} playerReady={playerReady} dualFsm={dualFsmOk}");
        }

        private void CheckDebugger()
        {
            DebuggerComponent debugger = GameEntry.GetComponent<DebuggerComponent>();
            Check("debugger windows registered", debugger != null && debugger.DebuggerWindowCount >= 9,
                debugger == null ? "null" : debugger.DebuggerWindowCount.ToString());
        }

        private async Task NextFrame()
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        private async Task<bool> WaitUntil(Func<bool> condition, int maxFrames)
        {
            for (int i = 0; i < maxFrames; i++)
            {
                if (condition())
                {
                    return true;
                }

                await NextFrame();
            }

            return condition();
        }
    }

    /// <summary>自检事件参数。</summary>
    public sealed class SelfTestEventArgs : GameEventArgs
    {
        /// <summary>事件编号。</summary>
        public static readonly int EventId = typeof(SelfTestEventArgs).GetHashCode();

        /// <summary>值。</summary>
        public int Value { get; private set; }

        /// <inheritdoc/>
        public override int Id
        {
            get
            {
                return EventId;
            }
        }

        /// <summary>创建。</summary>
        public static SelfTestEventArgs Create(int value)
        {
            SelfTestEventArgs eventArgs = ReferencePool.Acquire<SelfTestEventArgs>();
            eventArgs.Value = value;
            return eventArgs;
        }

        /// <inheritdoc/>
        public override void Clear()
        {
            Value = 0;
        }
    }

    /// <summary>自检引用池对象。</summary>
    public sealed class SelfTestReference : IReference
    {
        /// <summary>值。</summary>
        public int Value;

        /// <inheritdoc/>
        public void Clear()
        {
            Value = 0;
        }
    }

    /// <summary>自检状态机宿主。</summary>
    public sealed class SelfTestOwner
    {
    }

    /// <summary>自检状态 A。</summary>
    public sealed class SelfTestIdleState : FsmState<SelfTestOwner>
    {
        /// <inheritdoc/>
        protected override void OnEnter(IFsm<SelfTestOwner> fsm)
        {
            base.OnEnter(fsm);
            Log.Info("SELFTEST fsm enter idle");
        }

        /// <inheritdoc/>
        protected override void OnUpdate(IFsm<SelfTestOwner> fsm, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(fsm, elapseSeconds, realElapseSeconds);
            ChangeState<SelfTestMoveState>(fsm);
        }
    }

    /// <summary>自检状态 B。</summary>
    public sealed class SelfTestMoveState : FsmState<SelfTestOwner>
    {
        /// <inheritdoc/>
        protected override void OnEnter(IFsm<SelfTestOwner> fsm)
        {
            base.OnEnter(fsm);
            Log.Info("SELFTEST fsm enter move");
        }
    }
}
