//------------------------------------------------------------
// Game Framework - Godot port (demo)
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo
{
    /// <summary>
    /// 框架启动器（autoload）。
    /// </summary>
    /// <remarks>
    /// 对应 Unity 示例里 <c>GameFramework</c> 预制体：一个挂着全部 XxxComponent 的根节点。
    /// Godot 里 autoload 的生命周期跨越场景切换，正好承担这个角色。
    ///
    /// 两个实测结论（改之前请先看 docs/architecture.md 的「Godot 生命周期」一节）：
    /// 1. 组件树要在 <c>_Ready</c> 里建。在 autoload 的 _EnterTree 阶段 AddChild 出来的节点，
    ///    其 _Ready 会被推迟到整棵树就绪之后，父节点 _Ready 时组件还没注册（实测拿到 null）。
    /// 2. 在 _Ready 里 AddChild 的节点，_Ready 是同步调用的，所以下面的顺序就是初始化的顺序。
    /// </remarks>
    public partial class Bootstrap : Node
    {
        private GameEntryHost m_Host;

        /// <inheritdoc/>
        public override void _Ready()
        {
            m_Host = new GameEntryHost
            {
                Name = "GameEntryHost",
                ShutdownType = ShutdownType.Quit,
            };

            AddChild(m_Host);

            // 顺序即初始化顺序：Base 负责注册 Text/Json/Compression/Version/Log 辅助器，
            // 其余组件都依赖它，所以必须最先加入。
            AddComponent(new BaseComponent(), "Base");
            AddComponent(new EventComponent(), "Event");
            AddComponent(new ReferencePoolComponent(), "ReferencePool");
            AddComponent(new FsmComponent(), "Fsm");
            AddComponent(new DataNodeComponent(), "DataNode");
            AddComponent(new NetworkComponent(), "Network");
            AddComponent(new FileSystemComponent(), "FileSystem");
            AddComponent(new ConfigComponent(), "Config");
            AddComponent(new DataTableComponent(), "DataTable");
            AddComponent(new SettingComponent(), "Setting");

            LocalizationComponent localization = new LocalizationComponent();
            // 用 RE_BA 的 XML 字典格式（演示「自定义辅助器」的接入方式）。
            localization.SetLocalizationHelperTypeName("GodotDemo.GameMain.XmlLocalizationHelper");
            AddComponent(localization, "Localization");

            AddComponent(new ObjectPoolComponent(), "ObjectPool");
            AddComponent(new WebRequestComponent(), "WebRequest");
            AddComponent(new DownloadComponent(), "Download");
            AddComponent(new ResourceComponent(), "Resource");
            AddComponent(new EntityComponent(), "Entity");
            AddComponent(new SceneComponent(), "Scene");
            AddComponent(new SoundComponent(), "Sound");
            AddComponent(new UIComponent(), "UI");
            AddComponent(new DebuggerComponent(), "Debugger");

            // 流程组件最后加：流程会在第一帧启动，此时其它组件都已就绪。
            ProcedureComponent procedure = new ProcedureComponent();
            procedure.SetAvailableProcedureTypeNames(
                "GodotDemo.GameMain.ProcedureLaunch",
                "GodotDemo.GameMain.ProcedurePreload",
                "GodotDemo.GameMain.ProcedureMenu",
                "GodotDemo.GameMain.ProcedureLevel");
            procedure.SetEntranceProcedureTypeName("GodotDemo.GameMain.ProcedureLaunch");
            AddComponent(procedure, "Procedure");

            Log.Info("Bootstrap ready, BaseComponent registered: {0}", GameEntry.GetComponent<BaseComponent>() != null);
        }

        private void AddComponent(Node component, string name)
        {
            // 调试用：GF_DEMO_DISABLE=Sound,UI 可临时跳过某些组件（排查启动问题时很有用）。
            string disabled = OS.GetEnvironment("GF_DEMO_DISABLE");
            if (!string.IsNullOrEmpty(disabled))
            {
                string[] names = disabled.Split(',');
                for (int i = 0; i < names.Length; i++)
                {
                    if (string.Equals(names[i].Trim(), name, System.StringComparison.OrdinalIgnoreCase))
                    {
                        GD.Print($"[demo] skip component {name}");
                        return;
                    }
                }
            }

            component.Name = name;
            m_Host.AddChild(component);
        }
    }
}
