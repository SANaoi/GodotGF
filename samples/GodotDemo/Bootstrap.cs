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
    /// <remarks>
    /// 在 <see cref="_Ready"/> 中按顺序以强类型代码装配全部框架组件，无需维护 21 个场景节点或壳脚本：
    /// <list type="bullet">
    /// <item>在 <see cref="_Ready"/> 中 <c>AddChild</c> 的子节点会同步触发各自的 <see cref="_Ready"/>，顺序即初始化顺序；</item>
    /// <item>所有 Helper 与 Procedure 均采用强类型泛型/Type 注册，改名可由 IDE 自动重构，避免手写字符串出错；</item>
    /// <item>可通过环境变量 <c>GF_DEMO_DISABLE=Sound,UI</c> 临时跳过指定组件以便排查问题。</item>
    /// </list>
    /// </remarks>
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

            // 1. 基础组件必须最先注册（初始化默认日志、文本、JSON、压缩、版本辅助器与帧率设置）
            BaseComponent baseComponent = new BaseComponent
            {
                FrameRate = 60,
                GameSpeed = 1f,
                RunInBackground = true,
                NeverSleep = true,
            };
            AddComponent(baseComponent, "Base");

            // 2. 核心基础模块
            AddComponent(new EventComponent(), "Event");
            AddComponent(new ReferencePoolComponent(), "Reference Pool");
            AddComponent(new FsmComponent(), "FSM");
            AddComponent(new DataNodeComponent(), "Data Node");
            AddComponent(new NetworkComponent(), "Network");
            AddComponent(new FileSystemComponent(), "File System");
            AddComponent(new ConfigComponent(), "Config");
            AddComponent(new DataTableComponent(), "Data Table");
            AddComponent(new SettingComponent(), "Setting");

            // 3. 本地化（强类型注册 RE_BA XML 字典辅助器，并监听运行期语言切换）
            LocalizationComponent localization = new LocalizationComponent();
            localization.SetLocalizationHelper<XmlLocalizationHelper>();
            localization.LanguageChanged += OnLanguageChanged;
            AddComponent(localization, "Localization");

            // 4. 资源与对象池模块
            AddComponent(new ObjectPoolComponent(), "Object Pool");
            AddComponent(new WebRequestComponent(), "Web Request");
            AddComponent(new DownloadComponent(), "Download");
            AddComponent(new ResourceComponent(), "Resource");

            // 5. 实体、场景、音频、UI、调试器
            EntityComponent entity = new EntityComponent();
            entity.EntityGroups.Add(new EntityGroupSetting("Default", 60f, 16, 60f, 0));
            AddComponent(entity, "Entity");

            AddComponent(new SceneComponent(), "Scene");
            AddComponent(new SoundComponent(), "Sound");
            AddComponent(new UIComponent(), "UI");
            AddComponent(new DebuggerComponent(), "Debugger");

            // 6. 流程状态机放在最后注册，首帧所有组件就绪后自动进入入口流程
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
