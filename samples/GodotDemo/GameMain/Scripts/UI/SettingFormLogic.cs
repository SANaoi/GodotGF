//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/UI/SettingForm.cs
//------------------------------------------------------------

using GameFramework.Localization;
using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>设置界面逻辑：支持中/英/日三语实时切换与 Esc 关闭。</summary>
    public sealed partial class SettingFormLogic : GodotUIFormBase
    {
        private Label m_TitleLabel;
        private Label m_LanguageLabel;
        private Button m_ZhButton;
        private Button m_EnButton;
        private Button m_JaButton;
        private Button m_CloseButton;

        protected override void OnInit(object userData)
        {
            base.OnInit(userData);
            m_TitleLabel = GetControl<Label>("Panel/Layout/Header/Title");
            m_LanguageLabel = GetControl<Label>("Panel/Layout/LanguageLabel");
            m_ZhButton = GetControl<Button>("Panel/Layout/LanguageButtons/ZhButton");
            m_EnButton = GetControl<Button>("Panel/Layout/LanguageButtons/EnButton");
            m_JaButton = GetControl<Button>("Panel/Layout/LanguageButtons/JaButton");
            m_CloseButton = GetControl<Button>("Panel/Layout/Header/CloseButton");

            if (m_ZhButton != null)
            {
                m_ZhButton.Pressed += OnChinesePressed;
            }

            if (m_EnButton != null)
            {
                m_EnButton.Pressed += OnEnglishPressed;
            }

            if (m_JaButton != null)
            {
                m_JaButton.Pressed += OnJapanesePressed;
            }

            if (m_CloseButton != null)
            {
                m_CloseButton.Pressed += CloseForm;
            }
        }

        protected override void OnOpen(object userData)
        {
            base.OnOpen(userData);
            UIWindowController.RegisterForm(UIFormId.SettingForm, lockGameplayInput: true, showCursor: true, closeByEscape: true);
            RefreshLocalization();
        }

        protected override void OnClose(bool isShutdown, object userData)
        {
            UIWindowController.UnregisterForm(UIFormId.SettingForm);
            base.OnClose(isShutdown, userData);
        }

        protected override void RefreshLocalization()
        {
            base.RefreshLocalization();
            if (m_TitleLabel != null)
            {
                m_TitleLabel.Text = Localize("Setting.Title", "设置");
            }

            if (m_LanguageLabel != null)
            {
                m_LanguageLabel.Text = Localize("Setting.Language", "语言");
            }

            if (m_CloseButton != null)
            {
                m_CloseButton.Text = Localize("Setting.Close", "关闭");
            }
        }

        private void OnChinesePressed() => GameEntry.Localization?.SetLanguage(Language.ChineseSimplified);

        private void OnEnglishPressed() => GameEntry.Localization?.SetLanguage(Language.English);

        private void OnJapanesePressed() => GameEntry.Localization?.SetLanguage(Language.Japanese);
    }
}
