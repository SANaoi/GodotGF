using System;
using GameFramework.Event;
using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>菜单按钮把用户操作转换为框架事件，并支持语言热切换实时刷新文案；headless 时自动启动以支持冒烟运行。</summary>
    public partial class MainMenuController : Control
    {
        private Button m_StartButton;
        private Button m_QuitButton;
        private float m_HeadlessElapsed;
        private bool m_StartSent;

        public override void _Ready()
        {
            m_StartButton = GetNode<Button>("Center/Menu/StartButton");
            m_QuitButton = GetNode<Button>("Center/Menu/QuitButton");

            m_StartButton.Pressed += RequestStart;
            m_QuitButton.Pressed += () => GetTree().Quit();

            GameEntry.Event?.Subscribe(LanguageChangedEventArgs.EventId, OnLanguageChanged);
            RefreshLocalizedTexts();
        }

        public override void _ExitTree()
        {
            GameEntry.Event?.Unsubscribe(LanguageChangedEventArgs.EventId, OnLanguageChanged);
            base._ExitTree();
        }

        public override void _Process(double delta)
        {
            if (m_StartSent || !DisplayServer.GetName().Equals("headless", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            m_HeadlessElapsed += (float)delta;
            if (m_HeadlessElapsed >= 0.5f)
            {
                RequestStart();
            }
        }

        private void OnLanguageChanged(object sender, GameEventArgs e)
        {
            RefreshLocalizedTexts();
        }

        private void RefreshLocalizedTexts()
        {
            if (m_StartButton != null)
            {
                m_StartButton.Text = GameEntry.Localization.GetStringOrFallback("Menu.StartButton", "开始");
            }

            if (m_QuitButton != null)
            {
                m_QuitButton.Text = GameEntry.Localization.GetStringOrFallback("Menu.QuitButton", "退出");
            }
        }

        private void RequestStart()
        {
            if (m_StartSent)
            {
                return;
            }

            m_StartSent = true;
            GameEntry.Event?.Fire(this, GameStartRequestedEventArgs.Create());
        }
    }
}
