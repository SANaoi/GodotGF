//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/UI/UGuiForm.cs + UGuiFormEx.cs
//------------------------------------------------------------

using System;
using GameFramework;
using GameFramework.Event;
using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>Godot 界面逻辑基类：内置 EventSubscriber、语言热刷新与便捷控件查找/关闭。</summary>
    public abstract partial class GodotUIFormBase : UIFormLogic
    {
        private EventSubscriber m_EventSubscriber;

        protected override void OnOpen(object userData)
        {
            base.OnOpen(userData);
            Subscribe(LanguageChangedEventArgs.EventId, OnLanguageChanged);
        }

        protected override void OnClose(bool isShutdown, object userData)
        {
            UnsubscribeAll();
            if (m_EventSubscriber != null)
            {
                ReferencePool.Release(m_EventSubscriber);
                m_EventSubscriber = null;
            }

            base.OnClose(isShutdown, userData);
        }

        protected void Subscribe(int id, EventHandler<GameEventArgs> handler)
        {
            if (m_EventSubscriber == null)
            {
                m_EventSubscriber = EventSubscriber.Create(this);
            }

            m_EventSubscriber.Subscribe(id, handler);
        }

        protected void Unsubscribe(int id, EventHandler<GameEventArgs> handler)
        {
            m_EventSubscriber?.Unsubscribe(id, handler);
        }

        protected void UnsubscribeAll()
        {
            m_EventSubscriber?.UnsubscribeAll();
        }

        protected virtual void RefreshLocalization()
        {
        }

        protected T GetControl<T>(string relativePath) where T : Node
        {
            Node parent = GetParent();
            return parent != null ? parent.GetNodeOrNull<T>(relativePath) : GetNodeOrNull<T>(relativePath);
        }

        protected static string Localize(string key, string fallback)
        {
            return GameEntry.Localization.GetStringOrFallback(key, fallback);
        }

        public void CloseForm()
        {
            if (UIForm != null)
            {
                GameEntry.UI?.CloseUIForm(UIForm);
            }
        }

        private void OnLanguageChanged(object sender, GameEventArgs e)
        {
            RefreshLocalization();
        }
    }
}
