//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.Debugger;
using Godot;
using System;
using System.Collections.Generic;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 调试器组件。
    /// </summary>
    /// <remarks>
    /// 与上游 <c>UnityGameFramework.Runtime.DebuggerComponent</c> 的对应关系：
    /// <list type="bullet">
    /// <item>核心库的 <see cref="IDebuggerManager"/> 负责窗口注册与轮询（未修改）；</item>
    /// <item>上游用 IMGUI（<c>OnGUI</c> + <c>GUILayout</c>）绘制；Godot 没有等价的即时模式 GUI，
    /// 这里用 <c>CanvasLayer</c> + <c>Control</c> 搭一个常驻面板，窗口自己维护 Control 子树。</item>
    /// </list>
    /// 快捷键：默认 <c>F1</c> 开关面板（可在 Inspector 里改）。
    /// </remarks>
    public partial class DebuggerComponent : GameFrameworkComponent
    {
        [Export]
        protected Key m_ToggleKey = Key.F1;

        [Export]
        protected int m_Layer = 100;

        [Export]
        protected Vector2 m_PanelSize = new Vector2(680f, 420f);

        private IDebuggerManager m_DebuggerManager;

        private CanvasLayer m_CanvasLayer;
        private Control m_Panel;
        private OptionButton m_WindowSelector;
        private PanelContainer m_ContentPanel;
        private Label m_StatusLabel;

        private readonly List<IDebuggerWindow> m_Windows = new List<IDebuggerWindow>();
        private readonly List<string> m_WindowNames = new List<string>();
        private IDebuggerWindow m_CurrentWindow;
        private bool m_Active;

        /// <summary>
        /// 获取调试器窗口是否激活。
        /// </summary>
        public bool ActiveWindow
        {
            get
            {
                return m_Active;
            }
            set
            {
                SetActive(value);
            }
        }

        /// <summary>
        /// 获取已注册的调试器窗口数量。
        /// </summary>
        public int DebuggerWindowCount
        {
            get
            {
                return m_Windows.Count;
            }
        }

        /// <summary>
        /// 获取游戏框架组件初始化。
        /// </summary>
        protected override void OnGameFrameworkComponentInit()
        {
            m_DebuggerManager = GameFrameworkEntry.GetModule<IDebuggerManager>();
            if (m_DebuggerManager == null)
            {
                Log.Fatal("Debugger manager is invalid.");
                return;
            }

            BuildPanel();
            RegisterWindows();

            SetActive(false);
            m_DebuggerManager.ActiveWindow = false;
        }

        /// <inheritdoc/>
        public override void _Process(double delta)
        {
            if (!m_Active)
            {
                return;
            }

            // 核心库 DebuggerWindowGroup.OnDraw() 是空实现，由适配层直接驱动当前激活窗口刷新。
            m_CurrentWindow?.OnDraw();

            if (m_StatusLabel != null)
            {
                m_StatusLabel.Text = $"fps {Engine.GetFramesPerSecond()}   frames {Engine.GetProcessFrames()}   active: {GetActiveWindowName()}";
            }
        }

        /// <inheritdoc/>
        public override void _Input(InputEvent @event)
        {
            if (@event is InputEventKey keyEvent && keyEvent.Pressed && !keyEvent.Echo && keyEvent.Keycode == m_ToggleKey)
            {
                SetActive(!m_Active);
                GetViewport().SetInputAsHandled();
            }
        }

        /// <summary>
        /// 直接选中某个窗口（路径与注册时一致）。
        /// </summary>
        /// <param name="path">窗口路径。</param>
        /// <returns>是否成功。</returns>
        public bool SelectWindow(string path)
        {
            int index = m_WindowNames.IndexOf(path);
            if (index < 0)
            {
                return false;
            }

            m_WindowSelector.Selected = index;
            ShowWindow(index);
            return true;
        }

        private void SetActive(bool active)
        {
            m_Active = active;
            if (m_DebuggerManager != null)
            {
                m_DebuggerManager.ActiveWindow = active;
            }

            if (m_CanvasLayer != null)
            {
                m_CanvasLayer.Visible = active;
            }

            if (m_Panel != null)
            {
                m_Panel.Visible = active;
            }

            if (active)
            {
                ShowWindow(m_WindowSelector != null ? m_WindowSelector.Selected : 0);
            }
        }

        private string GetActiveWindowName()
        {
            int index = m_WindowSelector != null ? m_WindowSelector.Selected : -1;
            return index >= 0 && index < m_WindowNames.Count ? m_WindowNames[index] : "-";
        }

        private void ShowWindow(int index)
        {
            if (m_ContentPanel == null || index < 0 || index >= m_Windows.Count)
            {
                return;
            }

            if (m_CurrentWindow != null && m_CurrentWindow != m_Windows[index])
            {
                m_CurrentWindow.OnLeave();
            }

            if (m_CurrentWindow != null && m_CurrentWindow is DebuggerWindowBase previous && previous.Root.GetParent() == m_ContentPanel)
            {
                m_ContentPanel.RemoveChild(previous.Root);
            }

            m_CurrentWindow = m_Windows[index];
            m_CurrentWindow.OnEnter();

            if (m_CurrentWindow is DebuggerWindowBase window)
            {
                m_ContentPanel.AddChild(window.Root);
            }

            // 切窗后立即刷新一次，避免首帧闪烁占位符 "-"。
            m_CurrentWindow.OnDraw();

            // 让核心库的 SelectedIndex 与 UI 保持一致（窗口组会转发 OnEnter/OnDraw）。
            IDebuggerWindowGroup root = m_DebuggerManager.DebuggerWindowRoot;
            if (root != null && root.SelectedIndex != index)
            {
                root.SelectedIndex = index;
            }
        }

        private void BuildPanel()
        {
            m_CanvasLayer = new CanvasLayer
            {
                Name = "DebuggerCanvas",
                Layer = m_Layer,
                Visible = false,
            };
            AddChild(m_CanvasLayer);

            Control root = new Control
            {
                Name = "DebuggerRoot",
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            m_CanvasLayer.AddChild(root);
            root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

            m_Panel = new PanelContainer
            {
                Name = "DebuggerPanel",
                CustomMinimumSize = m_PanelSize,
                Size = m_PanelSize,
            };
            m_Panel.SetAnchorsPreset(Control.LayoutPreset.BottomLeft);
            m_Panel.Position = new Vector2(8f, -(m_PanelSize.Y + 8f));
            m_Panel.Visible = false;
            root.AddChild(m_Panel);

            VBoxContainer layout = new VBoxContainer();
            m_Panel.AddChild(layout);

            HBoxContainer header = new HBoxContainer();
            layout.AddChild(header);

            Label title = new Label
            {
                Text = "Debugger",
                CustomMinimumSize = new Vector2(80f, 0f),
            };
            header.AddChild(title);

            m_WindowSelector = new OptionButton
            {
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            };
            m_WindowSelector.ItemSelected += OnWindowSelected;
            header.AddChild(m_WindowSelector);

            Button closeButton = new Button
            {
                Text = "关闭 (F1)",
            };
            closeButton.Pressed += () => SetActive(false);
            header.AddChild(closeButton);

            m_ContentPanel = new PanelContainer
            {
                SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            };
            layout.AddChild(m_ContentPanel);

            m_StatusLabel = new Label
            {
                Text = "ready",
            };
            layout.AddChild(m_StatusLabel);
        }

        private void RegisterWindows()
        {
            RegisterWindow("Console", new ConsoleWindow());
            RegisterWindow("Time", new TimeWindow());
            RegisterWindow("Procedure", new ProcedureWindow());
            RegisterWindow("Event", new EventWindow());
            RegisterWindow("Data Node", new DataNodeWindow());
            RegisterWindow("FSM", new FsmWindow());
            RegisterWindow("Entity & UI", new RuntimeObjectsWindow());
            RegisterWindow("Reference Pool", new ReferencePoolWindow());
            RegisterWindow("Object Pool", new ObjectPoolWindow());
            RegisterWindow("Resource", new ResourceWindow());
            RegisterWindow("System", new SystemInformationWindow());
            RegisterWindow("Screen", new ScreenWindow());
            RegisterWindow("Settings", new SettingsWindow());
        }

        private void RegisterWindow(string path, IDebuggerWindow window)
        {
            m_DebuggerManager.RegisterDebuggerWindow(path, window);

            m_Windows.Add(window);
            m_WindowNames.Add(path);

            if (m_WindowSelector != null)
            {
                m_WindowSelector.AddItem(path);
            }
        }

        private void OnWindowSelected(long index)
        {
            ShowWindow((int)index);
        }
    }
}
