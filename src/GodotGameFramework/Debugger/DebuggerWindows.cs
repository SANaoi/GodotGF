//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.Debugger;
using GameFramework.DataNode;
using GameFramework.DataTable;
using GameFramework.Fsm;
using GameFramework.Localization;
using GameFramework.ObjectPool;
using Godot;
using System;
using System.Collections.Generic;
using System.Text;

namespace GodotGameFramework.Runtime
{
    /// <summary>调试器 UI 小工具。</summary>
    internal static class DebuggerUi
    {
        public static VBoxContainer CreateColumn()
        {
            VBoxContainer column = new VBoxContainer
            {
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            };
            return column;
        }

        public static Label CreateHeader(string text)
        {
            Label label = new Label
            {
                Text = text,
            };
            label.AddThemeColorOverride("font_color", new Color(0.95f, 0.75f, 0.35f));
            return label;
        }

        public static HBoxContainer CreateRow(string key, out Label valueLabel, float keyWidth = 180f)
        {
            HBoxContainer row = new HBoxContainer();
            Label keyLabel = new Label
            {
                Text = key,
                CustomMinimumSize = new Vector2(keyWidth, 0f),
            };
            row.AddChild(keyLabel);

            valueLabel = new Label
            {
                Text = "-",
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                ClipText = false,
            };
            row.AddChild(valueLabel);
            return row;
        }

        public static void SetText(Label label, object value)
        {
            if (label != null)
            {
                label.Text = value == null ? "null" : value.ToString();
            }
        }
    }

    /// <summary>
    /// 控制台窗口：显示 <see cref="LogHistory"/> 的最近日志。
    /// </summary>
    public sealed class ConsoleWindow : DebuggerWindowBase
    {
        private const int MaxVisibleLines = 200;

        private readonly List<Label> m_Lines = new List<Label>();
        private ScrollContainer m_Scroll;
        private VBoxContainer m_List;
        private Label m_Summary;
        private int m_RenderedCount;
        private bool m_Dirty = true;

        /// <inheritdoc/>
        protected override Control OnCreateContent()
        {
            VBoxContainer column = DebuggerUi.CreateColumn();

            HBoxContainer tools = new HBoxContainer();
            column.AddChild(tools);

            Button clearButton = new Button { Text = "清空" };
            clearButton.Pressed += () =>
            {
                LogHistory.Clear();
                ResetLines();
            };
            tools.AddChild(clearButton);

            Button refreshButton = new Button { Text = "刷新" };
            refreshButton.Pressed += () => m_Dirty = true;
            tools.AddChild(refreshButton);

            m_Summary = new Label { Text = string.Empty };
            tools.AddChild(m_Summary);

            m_Scroll = new ScrollContainer
            {
                SizeFlagsVertical = Control.SizeFlags.ExpandFill,
                HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            };
            column.AddChild(m_Scroll);

            m_List = new VBoxContainer
            {
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            };
            m_Scroll.AddChild(m_List);

            LogHistory.RecordAdded += OnRecordAdded;
            return column;
        }

        /// <inheritdoc/>
        protected override void OnRefresh()
        {
            if (!m_Dirty)
            {
                return;
            }

            m_Dirty = false;
            ResetLines();

            LogRecord[] records = LogHistory.Snapshot();
            int start = records.Length > MaxVisibleLines ? records.Length - MaxVisibleLines : 0;
            for (int i = start; i < records.Length; i++)
            {
                AppendLine(records[i]);
            }

            m_Summary.Text = $"共 {LogHistory.TotalCount} 条，显示最近 {records.Length - start} 条";
            ScrollToBottom();
        }

        /// <inheritdoc/>
        protected override void OnShutdown()
        {
            LogHistory.RecordAdded -= OnRecordAdded;
        }

        private void OnRecordAdded(LogRecord record)
        {
            m_Dirty = true;
        }

        private void AppendLine(LogRecord record)
        {
            Label label = new Label
            {
                Text = Format(record),
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
            };

            switch (record.Level)
            {
                case GameFrameworkLogLevel.Warning:
                    label.AddThemeColorOverride("font_color", new Color(0.95f, 0.85f, 0.35f));
                    break;

                case GameFrameworkLogLevel.Error:
                case GameFrameworkLogLevel.Fatal:
                    label.AddThemeColorOverride("font_color", new Color(0.97f, 0.45f, 0.45f));
                    break;

                case GameFrameworkLogLevel.Debug:
                    label.AddThemeColorOverride("font_color", new Color(0.65f, 0.65f, 0.65f));
                    break;
            }

            m_List.AddChild(label);
            m_Lines.Add(label);
        }

        private void ResetLines()
        {
            foreach (Label line in m_Lines)
            {
                line.QueueFree();
            }

            m_Lines.Clear();
            m_RenderedCount = 0;
        }

        private void ScrollToBottom()
        {
            if (m_Scroll != null)
            {
                m_Scroll.SetDeferred(ScrollContainer.PropertyName.ScrollVertical, (int)m_Scroll.GetVScrollBar().MaxValue);
            }
        }

        private static string Format(LogRecord record)
        {
            return $"[{record.Time:HH:mm:ss}][{record.Level}] {record.Message}";
        }
    }

    /// <summary>时间/帧率窗口。</summary>
    public sealed class TimeWindow : DebuggerWindowBase
    {
        private Label m_Fps;
        private Label m_Frames;
        private Label m_PhysicsFrames;
        private Label m_TimeScale;
        private Label m_MaxFps;
        private Label m_Elapsed;

        /// <inheritdoc/>
        protected override Control OnCreateContent()
        {
            VBoxContainer column = DebuggerUi.CreateColumn();
            column.AddChild(DebuggerUi.CreateHeader("Time / FPS"));
            column.AddChild(DebuggerUi.CreateRow("FPS", out m_Fps));
            column.AddChild(DebuggerUi.CreateRow("Process frames", out m_Frames));
            column.AddChild(DebuggerUi.CreateRow("Physics frames", out m_PhysicsFrames));
            column.AddChild(DebuggerUi.CreateRow("Engine.TimeScale", out m_TimeScale));
            column.AddChild(DebuggerUi.CreateRow("Engine.MaxFps", out m_MaxFps));
            column.AddChild(DebuggerUi.CreateRow("Uptime (ms)", out m_Elapsed));
            return column;
        }

        /// <inheritdoc/>
        protected override void OnRefresh()
        {
            DebuggerUi.SetText(m_Fps, Engine.GetFramesPerSecond());
            DebuggerUi.SetText(m_Frames, Engine.GetProcessFrames());
            DebuggerUi.SetText(m_PhysicsFrames, Engine.GetPhysicsFrames());
            DebuggerUi.SetText(m_TimeScale, Engine.TimeScale.ToString("0.000"));
            DebuggerUi.SetText(m_MaxFps, Engine.MaxFps);
            DebuggerUi.SetText(m_Elapsed, Time.GetTicksMsec());
        }
    }

    /// <summary>当前游戏流程及其运行时长。</summary>
    public sealed class ProcedureWindow : DebuggerWindowBase
    {
        private Label m_CurrentProcedure;
        private Label m_Elapsed;

        protected override Control OnCreateContent()
        {
            VBoxContainer column = DebuggerUi.CreateColumn();
            column.AddChild(DebuggerUi.CreateHeader("Game Procedure"));
            column.AddChild(DebuggerUi.CreateRow("Current", out m_CurrentProcedure));
            column.AddChild(DebuggerUi.CreateRow("Elapsed (s)", out m_Elapsed));
            return column;
        }

        protected override void OnRefresh()
        {
            ProcedureComponent procedure = GameEntry.GetComponent<ProcedureComponent>();
            if (procedure == null)
            {
                DebuggerUi.SetText(m_CurrentProcedure, "not registered");
                DebuggerUi.SetText(m_Elapsed, "-");
                return;
            }

            try
            {
                DebuggerUi.SetText(m_CurrentProcedure, procedure.CurrentProcedure?.GetType().Name ?? "none");
                DebuggerUi.SetText(m_Elapsed, procedure.CurrentProcedureTime.ToString("0.000"));
            }
            catch (GameFrameworkException)
            {
                DebuggerUi.SetText(m_CurrentProcedure, "initializing");
                DebuggerUi.SetText(m_Elapsed, "-");
            }
        }
    }

    /// <summary>系统信息窗口。</summary>
    public sealed class SystemInformationWindow : DebuggerWindowBase
    {
        private Label m_EngineVersion;
        private Label m_OS;
        private Label m_Runtime;
        private Label m_ProcessorCount;
        private Label m_Memory;
        private Label m_Locale;
        private Label m_GameVersion;
        private Label m_InternalVersion;
        private Label m_IsEditor;

        /// <inheritdoc/>
        protected override Control OnCreateContent()
        {
            VBoxContainer column = DebuggerUi.CreateColumn();
            column.AddChild(DebuggerUi.CreateHeader("System"));
            column.AddChild(DebuggerUi.CreateRow("Godot", out m_EngineVersion));
            column.AddChild(DebuggerUi.CreateRow("OS", out m_OS));
            column.AddChild(DebuggerUi.CreateRow(".NET runtime", out m_Runtime));
            column.AddChild(DebuggerUi.CreateRow("Processor count", out m_ProcessorCount));
            column.AddChild(DebuggerUi.CreateRow("Static memory", out m_Memory));
            column.AddChild(DebuggerUi.CreateRow("Locale", out m_Locale));
            column.AddChild(DebuggerUi.CreateRow("Game version", out m_GameVersion));
            column.AddChild(DebuggerUi.CreateRow("Internal game version", out m_InternalVersion));
            column.AddChild(DebuggerUi.CreateRow("Editor", out m_IsEditor));
            return column;
        }

        /// <inheritdoc/>
        protected override void OnRefresh()
        {
            using (Godot.Collections.Dictionary versionInfo = Engine.GetVersionInfo())
            {
                DebuggerUi.SetText(m_EngineVersion, versionInfo["string"]);
            }

            DebuggerUi.SetText(m_OS, $"{OS.GetName()} {OS.GetVersion()}");
            DebuggerUi.SetText(m_Runtime, System.Environment.Version);
            DebuggerUi.SetText(m_ProcessorCount, OS.GetProcessorCount());
            DebuggerUi.SetText(m_Memory, $"{OS.GetStaticMemoryUsage() / (1024 * 1024)} MB");
            DebuggerUi.SetText(m_Locale, OS.GetLocale());
            DebuggerUi.SetText(m_GameVersion, GameFramework.Version.GameVersion);
            DebuggerUi.SetText(m_InternalVersion, GameFramework.Version.InternalGameVersion);
            DebuggerUi.SetText(m_IsEditor, OS.HasFeature("editor"));
        }
    }

    /// <summary>屏幕/显示窗口。</summary>
    public sealed class ScreenWindow : DebuggerWindowBase
    {
        private Label m_Size;
        private Label m_Dpi;
        private Label m_Mode;
        private Label m_Scale;
        private Button m_FullscreenButton;

        /// <inheritdoc/>
        protected override Control OnCreateContent()
        {
            VBoxContainer column = DebuggerUi.CreateColumn();
            column.AddChild(DebuggerUi.CreateHeader("Screen"));
            column.AddChild(DebuggerUi.CreateRow("Window size", out m_Size));
            column.AddChild(DebuggerUi.CreateRow("Screen DPI", out m_Dpi));
            column.AddChild(DebuggerUi.CreateRow("Window mode", out m_Mode));
            column.AddChild(DebuggerUi.CreateRow("Max scale", out m_Scale));

            m_FullscreenButton = new Button { Text = "切换全屏" };
            m_FullscreenButton.Pressed += () =>
            {
                Window window = GetMainWindow();
                if (window == null)
                {
                    return;
                }

                Window.ModeEnum mode = window.Mode;
                window.Mode = mode == Window.ModeEnum.Windowed
                    ? Window.ModeEnum.ExclusiveFullscreen
                    : Window.ModeEnum.Windowed;
            };
            column.AddChild(m_FullscreenButton);
            return column;
        }

        /// <inheritdoc/>
        protected override void OnRefresh()
        {
            DebuggerUi.SetText(m_Size, DisplayServer.WindowGetSize());
            DebuggerUi.SetText(m_Dpi, DisplayServer.ScreenGetDpi());
            DebuggerUi.SetText(m_Mode, DisplayServer.WindowGetMode());
            DebuggerUi.SetText(m_Scale, DisplayServer.ScreenGetMaxScale());
        }

        private static Window GetMainWindow()
        {
            GameEntryHost host = GameEntryHost.Instance;
            return host != null ? host.GetWindow() : null;
        }
    }

    /// <summary>引用池窗口。</summary>
    public sealed class ReferencePoolWindow : DebuggerWindowBase
    {
        private Label m_Summary;
        private Label m_List;

        /// <inheritdoc/>
        protected override Control OnCreateContent()
        {
            VBoxContainer column = DebuggerUi.CreateColumn();
            column.AddChild(DebuggerUi.CreateHeader("Reference Pool"));
            column.AddChild(DebuggerUi.CreateRow("Pools", out m_Summary));
            ScrollContainer scroll = new ScrollContainer
            {
                SizeFlagsVertical = Control.SizeFlags.ExpandFill,
                HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            };
            m_List = new Label
            {
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
            };
            scroll.AddChild(m_List);
            column.AddChild(scroll);
            return column;
        }

        /// <inheritdoc/>
        protected override void OnRefresh()
        {
            ReferencePoolInfo[] infos = ReferencePool.GetAllReferencePoolInfos();
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < infos.Length; i++)
            {
                builder.AppendLine($"{infos[i].Type.Name}: unused={infos[i].UnusedReferenceCount} using={infos[i].UsingReferenceCount} acquire={infos[i].AcquireReferenceCount} release={infos[i].ReleaseReferenceCount}");
            }

            DebuggerUi.SetText(m_Summary, infos.Length);
            DebuggerUi.SetText(m_List, builder.Length > 0 ? builder.ToString() : "(empty)");
        }
    }

    /// <summary>对象池窗口。</summary>
    public sealed class ObjectPoolWindow : DebuggerWindowBase
    {
        private Label m_Summary;
        private Label m_List;

        /// <inheritdoc/>
        protected override Control OnCreateContent()
        {
            VBoxContainer column = DebuggerUi.CreateColumn();
            column.AddChild(DebuggerUi.CreateHeader("Object Pool"));
            column.AddChild(DebuggerUi.CreateRow("Pools", out m_Summary));
            ScrollContainer scroll = new ScrollContainer
            {
                SizeFlagsVertical = Control.SizeFlags.ExpandFill,
                HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            };
            m_List = new Label
            {
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
            };
            scroll.AddChild(m_List);
            column.AddChild(scroll);
            return column;
        }

        /// <inheritdoc/>
        protected override void OnRefresh()
        {
            IObjectPoolManager manager = GameFrameworkEntry.GetModule<IObjectPoolManager>();
            if (manager == null)
            {
                DebuggerUi.SetText(m_List, "(object pool manager is not created)");
                return;
            }

            ObjectPoolBase[] pools = manager.GetAllObjectPools();
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < pools.Length; i++)
            {
                builder.AppendLine($"{pools[i].FullName}: count={pools[i].Count} canRelease={pools[i].CanReleaseCount} autoRelease={pools[i].AutoReleaseInterval:0.##}s capacity={pools[i].Capacity}");
            }

            DebuggerUi.SetText(m_Summary, pools.Length);
            DebuggerUi.SetText(m_List, builder.Length > 0 ? builder.ToString() : "(empty)");
        }
    }

    /// <summary>资源窗口。</summary>
    public sealed class ResourceWindow : DebuggerWindowBase
    {
        private Label m_Mode;
        private Label m_Assets;
        private Label m_Groups;
        private Label m_LoadAgents;
        private Label m_WaitingTasks;
        private Label m_Initialized;

        /// <inheritdoc/>
        protected override Control OnCreateContent()
        {
            VBoxContainer column = DebuggerUi.CreateColumn();
            column.AddChild(DebuggerUi.CreateHeader("Resource"));
            column.AddChild(DebuggerUi.CreateRow("Initialized", out m_Initialized));
            column.AddChild(DebuggerUi.CreateRow("Mode", out m_Mode));
            column.AddChild(DebuggerUi.CreateRow("Asset count", out m_Assets));
            column.AddChild(DebuggerUi.CreateRow("Resource group count", out m_Groups));
            column.AddChild(DebuggerUi.CreateRow("Load agents (total/free/working)", out m_LoadAgents));
            column.AddChild(DebuggerUi.CreateRow("Waiting load tasks", out m_WaitingTasks));
            return column;
        }

        /// <inheritdoc/>
        protected override void OnRefresh()
        {
            ResourceComponent component = GameEntry.GetComponent<ResourceComponent>();
            if (component == null)
            {
                DebuggerUi.SetText(m_Initialized, "(no resource component)");
                return;
            }

            DebuggerUi.SetText(m_Initialized, component.Initialized);
            DebuggerUi.SetText(m_Mode, component.ResourceMode);
            DebuggerUi.SetText(m_Assets, component.AssetCount);
            DebuggerUi.SetText(m_Groups, component.ResourceGroupCount);
            DebuggerUi.SetText(m_LoadAgents, $"{component.LoadTotalAgentCount}/{component.LoadFreeAgentCount}/{component.LoadWorkingAgentCount}");
            DebuggerUi.SetText(m_WaitingTasks, component.LoadWaitingTaskCount);
        }
    }

    /// <summary>设置窗口：音量、暂停、帧率、语言。</summary>
    public sealed class SettingsWindow : DebuggerWindowBase
    {
        private HSlider m_Volume;
        private CheckBox m_Mute;
        private Label m_Paused;
        private OptionButton m_FrameRate;
        private OptionButton m_Language;

        private bool m_Updating;

        /// <inheritdoc/>
        protected override Control OnCreateContent()
        {
            VBoxContainer column = DebuggerUi.CreateColumn();
            column.AddChild(DebuggerUi.CreateHeader("Settings"));

            HBoxContainer volumeRow = new HBoxContainer();
            volumeRow.AddChild(new Label { Text = "Master volume", CustomMinimumSize = new Vector2(180f, 0f) });
            m_Volume = new HSlider
            {
                MinValue = 0,
                MaxValue = 1,
                Step = 0.05,
                Value = 1,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            };
            m_Volume.ValueChanged += OnVolumeChanged;
            volumeRow.AddChild(m_Volume);
            column.AddChild(volumeRow);

            m_Mute = new CheckBox { Text = "Mute" };
            m_Mute.Toggled += OnMuteToggled;
            column.AddChild(m_Mute);

            HBoxContainer pauseRow = new HBoxContainer();
            Button pauseButton = new Button { Text = "暂停/恢复" };
            pauseButton.Pressed += OnTogglePause;
            pauseRow.AddChild(pauseButton);

            Button resetSpeedButton = new Button { Text = "恢复 1x 速度" };
            resetSpeedButton.Pressed += () => GameEntry.GetComponent<BaseComponent>()?.ResetNormalGameSpeed();
            pauseRow.AddChild(resetSpeedButton);

            column.AddChild(DebuggerUi.CreateRow("Game speed", out m_Paused));
            column.AddChild(pauseRow);

            HBoxContainer frameRow = new HBoxContainer();
            frameRow.AddChild(new Label { Text = "Frame rate", CustomMinimumSize = new Vector2(180f, 0f) });
            m_FrameRate = new OptionButton { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            m_FrameRate.AddItem("30");
            m_FrameRate.AddItem("60");
            m_FrameRate.AddItem("120");
            m_FrameRate.AddItem("无限");
            m_FrameRate.ItemSelected += OnFrameRateSelected;
            frameRow.AddChild(m_FrameRate);
            column.AddChild(frameRow);

            HBoxContainer languageRow = new HBoxContainer();
            languageRow.AddChild(new Label { Text = "Language", CustomMinimumSize = new Vector2(180f, 0f) });
            m_Language = new OptionButton { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            m_Language.ItemSelected += OnLanguageSelected;
            languageRow.AddChild(m_Language);
            column.AddChild(languageRow);

            return column;
        }

        /// <inheritdoc/>
        protected override void OnRefresh()
        {
            m_Updating = true;
            try
            {
                int bus = AudioServer.GetBusIndex("Master");
                if (bus >= 0)
                {
                    float linear = Mathf.DbToLinear(AudioServer.GetBusVolumeDb(bus));
                    m_Volume.Value = Mathf.Clamp(linear, 0f, 1f);
                    m_Mute.ButtonPressed = AudioServer.IsBusMute(bus);
                }

                BaseComponent baseComponent = GameEntry.GetComponent<BaseComponent>();
                if (baseComponent != null)
                {
                    m_Paused.Text = baseComponent.IsGamePaused ? "paused (0x)" : $"{baseComponent.GameSpeed:0.##}x";
                }

                LocalizationComponent localization = GameEntry.Localization;
                if (localization != null)
                {
                    if (m_Language.ItemCount == 0)
                    {
                        Array values = Enum.GetValues(typeof(Language));
                        for (int i = 0; i < values.Length; i++)
                        {
                            m_Language.AddItem(values.GetValue(i).ToString());
                        }
                    }

                    m_Language.Selected = (int)localization.Language;
                }
            }
            finally
            {
                m_Updating = false;
            }
        }

        private void OnVolumeChanged(double value)
        {
            if (m_Updating)
            {
                return;
            }

            int bus = AudioServer.GetBusIndex("Master");
            if (bus >= 0)
            {
                AudioServer.SetBusVolumeDb(bus, Mathf.LinearToDb((float)value));
            }
        }

        private void OnMuteToggled(bool pressed)
        {
            if (m_Updating)
            {
                return;
            }

            int bus = AudioServer.GetBusIndex("Master");
            if (bus >= 0)
            {
                AudioServer.SetBusMute(bus, pressed);
            }
        }

        private void OnTogglePause()
        {
            BaseComponent baseComponent = GameEntry.GetComponent<BaseComponent>();
            if (baseComponent == null)
            {
                return;
            }

            if (baseComponent.IsGamePaused)
            {
                baseComponent.ResumeGame();
            }
            else
            {
                baseComponent.PauseGame();
            }
        }

        private void OnFrameRateSelected(long index)
        {
            BaseComponent baseComponent = GameEntry.GetComponent<BaseComponent>();
            if (baseComponent == null)
            {
                return;
            }

            switch (index)
            {
                case 0:
                    baseComponent.FrameRate = 30;
                    break;

                case 1:
                    baseComponent.FrameRate = 60;
                    break;

                case 2:
                    baseComponent.FrameRate = 120;
                    break;

                default:
                    baseComponent.FrameRate = 0;
                    break;
            }
        }

        private void OnLanguageSelected(long index)
        {
            LocalizationComponent localization = GameEntry.GetComponent<LocalizationComponent>();
            if (localization == null)
            {
                return;
            }

            localization.SetLanguage((Language)index);
        }
    }

    /// <summary>事件窗口：查看当前订阅数、待分发队列与最近触发的事件。</summary>
    public sealed class EventWindow : DebuggerWindowBase
    {
        private Label m_Handlers;
        private Label m_Queued;
        private Label m_Recent;

        /// <inheritdoc/>
        protected override Control OnCreateContent()
        {
            VBoxContainer column = DebuggerUi.CreateColumn();
            column.AddChild(DebuggerUi.CreateHeader("Event"));
            column.AddChild(DebuggerUi.CreateRow("Handlers", out m_Handlers));
            column.AddChild(DebuggerUi.CreateRow("Queued events", out m_Queued));
            column.AddChild(DebuggerUi.CreateHeader("Recent fired events"));

            ScrollContainer scroll = new ScrollContainer
            {
                SizeFlagsVertical = Control.SizeFlags.ExpandFill,
                HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            };
            m_Recent = new Label
            {
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
            };
            scroll.AddChild(m_Recent);
            column.AddChild(scroll);
            return column;
        }

        /// <inheritdoc/>
        protected override void OnRefresh()
        {
            EventComponent events = GameEntry.GetComponent<EventComponent>();
            if (events == null)
            {
                DebuggerUi.SetText(m_Handlers, "(missing)");
                DebuggerUi.SetText(m_Queued, "-");
                DebuggerUi.SetText(m_Recent, "-");
                return;
            }

            DebuggerUi.SetText(m_Handlers, events.EventHandlerCount);
            DebuggerUi.SetText(m_Queued, events.EventCount);

            string[] snapshot = events.GetRecentEventsSnapshot();
            if (snapshot.Length == 0)
            {
                DebuggerUi.SetText(m_Recent, "(no events fired yet)");
                return;
            }

            StringBuilder builder = new StringBuilder();
            for (int i = snapshot.Length - 1; i >= 0; i--)
            {
                builder.AppendLine(snapshot[i]);
            }

            DebuggerUi.SetText(m_Recent, builder.ToString());
        }
    }

    /// <summary>数据结点窗口：递归展示当前 DataNode 树的所有键值。</summary>
    public sealed class DataNodeWindow : DebuggerWindowBase
    {
        private Label m_Content;

        /// <inheritdoc/>
        protected override Control OnCreateContent()
        {
            VBoxContainer column = DebuggerUi.CreateColumn();
            column.AddChild(DebuggerUi.CreateHeader("Data Node Tree"));

            ScrollContainer scroll = new ScrollContainer
            {
                SizeFlagsVertical = Control.SizeFlags.ExpandFill,
                HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            };
            m_Content = new Label
            {
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
            };
            scroll.AddChild(m_Content);
            column.AddChild(scroll);
            return column;
        }

        /// <inheritdoc/>
        protected override void OnRefresh()
        {
            DataNodeComponent dataNode = GameEntry.GetComponent<DataNodeComponent>();
            if (dataNode == null || dataNode.Root == null)
            {
                DebuggerUi.SetText(m_Content, "(missing)");
                return;
            }

            StringBuilder builder = new StringBuilder();
            AppendNode(dataNode.Root, 0, builder);
            DebuggerUi.SetText(m_Content, builder.Length > 0 ? builder.ToString() : "(empty)");
        }

        private static void AppendNode(IDataNode node, int depth, StringBuilder builder)
        {
            string indent = new string(' ', depth * 2);
            string value = node.GetData() == null ? "<no data>" : node.ToDataString();
            builder.AppendLine($"{indent}{node.Name} = {value}");

            IDataNode[] children = node.GetAllChild();
            for (int i = 0; i < children.Length; i++)
            {
                AppendNode(children[i], depth + 1, builder);
            }
        }
    }

    /// <summary>有限状态机窗口：查看所有运行中的 FSM、当前状态与持续时间。</summary>
    public sealed class FsmWindow : DebuggerWindowBase
    {
        private Label m_Count;
        private Label m_List;

        /// <inheritdoc/>
        protected override Control OnCreateContent()
        {
            VBoxContainer column = DebuggerUi.CreateColumn();
            column.AddChild(DebuggerUi.CreateHeader("Finite State Machines"));
            column.AddChild(DebuggerUi.CreateRow("FSM count", out m_Count));

            ScrollContainer scroll = new ScrollContainer
            {
                SizeFlagsVertical = Control.SizeFlags.ExpandFill,
                HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            };
            m_List = new Label
            {
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
            };
            scroll.AddChild(m_List);
            column.AddChild(scroll);
            return column;
        }

        /// <inheritdoc/>
        protected override void OnRefresh()
        {
            FsmComponent fsm = GameEntry.GetComponent<FsmComponent>();
            if (fsm == null)
            {
                DebuggerUi.SetText(m_Count, "(missing)");
                DebuggerUi.SetText(m_List, "-");
                return;
            }

            FsmBase[] fsms = fsm.GetAllFsms();
            DebuggerUi.SetText(m_Count, fsms.Length);

            if (fsms.Length == 0)
            {
                DebuggerUi.SetText(m_List, "(empty)");
                return;
            }

            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < fsms.Length; i++)
            {
                FsmBase item = fsms[i];
                string state = item.IsRunning ? $"{item.CurrentStateName} ({item.CurrentStateTime:0.0}s)" : "(not running)";
                builder.AppendLine($"• {item.FullName}  [{item.FsmStateCount} states]  ->  {state}");
            }

            DebuggerUi.SetText(m_List, builder.ToString());
        }
    }

    /// <summary>实体 / 界面 / 数据表实时总览窗口。</summary>
    public sealed class RuntimeObjectsWindow : DebuggerWindowBase
    {
        private Label m_Content;

        /// <inheritdoc/>
        protected override Control OnCreateContent()
        {
            VBoxContainer column = DebuggerUi.CreateColumn();
            column.AddChild(DebuggerUi.CreateHeader("Entity / UI / DataTable"));

            ScrollContainer scroll = new ScrollContainer
            {
                SizeFlagsVertical = Control.SizeFlags.ExpandFill,
                HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            };
            m_Content = new Label
            {
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
            };
            scroll.AddChild(m_Content);
            column.AddChild(scroll);
            return column;
        }

        /// <inheritdoc/>
        protected override void OnRefresh()
        {
            StringBuilder builder = new StringBuilder();

            EntityComponent entity = GameEntry.GetComponent<EntityComponent>();
            if (entity != null)
            {
                Entity[] entities = entity.GetAllLoadedEntities();
                builder.AppendLine($"[Entities] {entities.Length} loaded ({entity.EntityGroupCount} groups)");
                for (int i = 0; i < entities.Length; i++)
                {
                    Entity e = entities[i];
                    string logic = e.Logic != null ? e.Logic.GetType().Name : "null";
                    builder.AppendLine($"  #{e.Id} {e.EntityAssetName}  group={e.EntityGroup?.Name}  logic={logic}");
                }
            }

            UIComponent ui = GameEntry.GetComponent<UIComponent>();
            if (ui != null)
            {
                UIForm[] forms = ui.GetAllLoadedUIForms();
                builder.AppendLine($"\n[UI Forms] {forms.Length} loaded ({ui.UIGroupCount} groups)");
                for (int i = 0; i < forms.Length; i++)
                {
                    UIForm f = forms[i];
                    string logic = f.Logic != null ? f.Logic.GetType().Name : "null";
                    builder.AppendLine($"  #{f.SerialId} {f.UIFormAssetName}  group={f.UIGroup?.Name}  logic={logic}");
                }
            }

            DataTableComponent dataTable = GameEntry.GetComponent<DataTableComponent>();
            if (dataTable != null)
            {
                DataTableBase[] tables = dataTable.GetAllDataTables();
                builder.AppendLine($"\n[Data Tables] {tables.Length} loaded");
                for (int i = 0; i < tables.Length; i++)
                {
                    DataTableBase t = tables[i];
                    builder.AppendLine($"  {t.FullName}  rows={t.Count}");
                }
            }

            DebuggerUi.SetText(m_Content, builder.Length > 0 ? builder.ToString() : "(empty)");
        }
    }
}
