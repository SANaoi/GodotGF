//------------------------------------------------------------
// Game Framework - Godot port (demo)
// Original framework: Game Framework by Jiang Yin (MIT)
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using System;
using GameFramework;
using GameFramework.Localization;
using Godot;
using GodotDemo.GameMain;
using GodotGameFramework.Runtime;

namespace GodotDemo
{
    /// <summary>
    /// 框架启动器（直接挂为 Godot Autoload：<c>GameFramework="*res://Bootstrap.cs"</c>）。
    /// </summary>
    public partial class Bootstrap : GameEntryHost
    {
        public override void _EnterTree()
        {
            ShutdownType = ShutdownType.Quit;
            base._EnterTree();
        }

        public override void _Ready()
        {
            base._Ready();

            BaseComponent baseComponent = new BaseComponent
            {
                FrameRate = 60,
                GameSpeed = 1f,
                RunInBackground = true,
                NeverSleep = true,
            };
            AddComponent(baseComponent, "Base");

            AddComponent(new EventComponent(), "Event");
            AddComponent(new ReferencePoolComponent(), "Reference Pool");
            AddComponent(new FsmComponent(), "FSM");
            AddComponent(new DataNodeComponent(), "Data Node");
            AddComponent(new NetworkComponent(), "Network");
            AddComponent(new FileSystemComponent(), "File System");
            AddComponent(new ConfigComponent(), "Config");
            AddComponent(new DataTableComponent(), "Data Table");
            AddComponent(new SettingComponent(), "Setting");

            LocalizationComponent localization = new LocalizationComponent();
            localization.SetLocalizationHelper<XmlLocalizationHelper>();
            localization.LanguageChanged += OnLanguageChanged;
            AddComponent(localization, "Localization");

            AddComponent(new ObjectPoolComponent(), "Object Pool");
            AddComponent(new WebRequestComponent(), "Web Request");
            AddComponent(new DownloadComponent(), "Download");
            AddComponent(new ResourceComponent(), "Resource");

            EntityComponent entity = new EntityComponent();
            entity.EntityGroups.Add(new EntityGroupSetting(Constant.EntityGroup.Default, 60f, 16, 60f, 0));
            entity.EntityGroups.Add(new EntityGroupSetting(Constant.EntityGroup.Player, 60f, 4, 60f, 0));
            entity.EntityGroups.Add(new EntityGroupSetting(Constant.EntityGroup.Item, 60f, 16, 60f, 0));
            entity.EntityGroups.Add(new EntityGroupSetting(Constant.EntityGroup.Projectile, 60f, 64, 30f, 0));
            entity.EntityGroups.Add(new EntityGroupSetting(Constant.EntityGroup.Effect, 60f, 32, 15f, 0));
            AddComponent(entity, "Entity");

            AddComponent(new SceneComponent(), "Scene");
            AddComponent(new SoundComponent(), "Sound");

            UIComponent ui = new UIComponent();
            AddComponent(ui, "UI");
            ui.AddUIGroup(Constant.UIGroup.Hud, 0);
            ui.AddUIGroup(Constant.UIGroup.Default, 10);

            AddComponent(new DebuggerComponent(), "Debugger");

            ProcedureComponent procedure = new ProcedureComponent();
            procedure.SetProcedures<ProcedureLaunch>(
                typeof(ProcedureLaunch),
                typeof(ProcedurePreload),
                typeof(ProcedureChangeScene),
                typeof(ProcedureMenu),
                typeof(ProcedureLevel));
            AddComponent(procedure, "Procedure");

            Log.Info("Bootstrap ready, BaseComponent registered: {0}", GameEntry.Base != null);
        }

        public override void _ExitTree()
        {
            if (GameEntry.Localization != null)
            {
                GameEntry.Localization.LanguageChanged -= OnLanguageChanged;
            }

            base._ExitTree();
        }

        private void OnLanguageChanged(object sender, Language language)
        {
            GameEntry.Localization?.LoadLanguageDictionary(language);
            GameEntry.Event?.Fire(this, LanguageChangedEventArgs.Create(language));
        }

        private void AddComponent(Node component, string name)
        {
            string disabled = OS.GetEnvironment("GF_DEMO_DISABLE");
            if (!string.IsNullOrEmpty(disabled))
            {
                string[] names = disabled.Split(',');
                for (int i = 0; i < names.Length; i++)
                {
                    if (string.Equals(names[i].Trim(), name, StringComparison.OrdinalIgnoreCase))
                    {
                        GD.Print($"[demo] skip component {name}");
                        return;
                    }
                }
            }

            component.Name = name;
            AddChild(component);
        }
    }
}
