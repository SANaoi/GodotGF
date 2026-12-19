//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/UI/MenuForm.cs
//------------------------------------------------------------

using System;
using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>主菜单界面逻辑（由 ProcedureMenu 通过 UIFormId.MenuForm 打开）。</summary>
    public sealed partial class MenuFormLogic : GodotUIFormBase
    {
        private ProcedureMenu m_ProcedureMenu;
        private Label m_TitleLabel;
        private Button m_StartButton;
        private Button m_SettingButton;
        private Button m_QuitButton;
        private float m_HeadlessElapsed;
        private bool m_StartSent;

        protected override void OnInit(object userData)
        {
            base.OnInit(userData);
            m_TitleLabel = GetControl<Label>("Center/Menu/Title");
            m_StartButton = GetControl<Button>("Center/Menu/StartButton");
            m_SettingButton = GetControl<Button>("Center/Menu/SettingButton");
            m_QuitButton = GetControl<Button>("Center/Menu/QuitButton");

            if (m_StartButton != null)
            {
                m_StartButton.Pressed += OnStartButtonPressed;
            }

            if (m_SettingButton != null)
            {
                m_SettingButton.Pressed += OnSettingButtonPressed;
            }

            if (m_QuitButton != null)
            {
                m_QuitButton.Pressed += OnQuitButtonPressed;
            }
        }

        protected override void OnOpen(object userData)
        {
            base.OnOpen(userData);
            UIWindowController.RegisterForm(UIFormId.MenuForm, lockGameplayInput: true, showCursor: true, closeByEscape: false);
            m_ProcedureMenu = userData as ProcedureMenu;
            m_HeadlessElapsed = 0f;
            m_StartSent = false;

            if (m_ProcedureMenu == null)
            {
                Log.Warning("ProcedureMenu is invalid when opening MenuForm.");
            }

            RefreshLocalization();
        }

        protected override void OnClose(bool isShutdown, object userData)
        {
            UIWindowController.UnregisterForm(UIFormId.MenuForm);
            m_ProcedureMenu = null;
            base.OnClose(isShutdown, userData);
        }

        protected override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);
            if (m_StartSent || m_ProcedureMenu == null)
            {
                return;
            }

            if (!DisplayServer.GetName().Equals("headless", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            m_HeadlessElapsed += realElapseSeconds;
            if (m_HeadlessElapsed >= 0.5f)
            {
                RequestStart();
            }
        }

        protected override void RefreshLocalization()
        {
            base.RefreshLocalization();
            if (m_TitleLabel != null)
            {
                m_TitleLabel.Text = "GodotGF Demo";
            }

            if (m_StartButton != null)
            {
                m_StartButton.Text = Localize("Menu.StartButton", "开始");
            }

            if (m_SettingButton != null)
            {
                m_SettingButton.Text = Localize("Menu.SettingButton", "设置");
            }

            if (m_QuitButton != null)
            {
                m_QuitButton.Text = Localize("Menu.QuitButton", "退出");
            }
        }

        private void OnStartButtonPressed()
        {
            RequestStart();
        }

        private void OnSettingButtonPressed()
        {
            GameEntry.UI?.OpenUIForm(UIFormId.SettingForm);
        }

        private void OnQuitButtonPressed()
        {
            GetTree()?.Quit();
        }

        private void RequestStart()
        {
            if (m_StartSent)
            {
                return;
            }

            m_StartSent = true;
            m_ProcedureMenu?.StartGame();
        }
    }
}
