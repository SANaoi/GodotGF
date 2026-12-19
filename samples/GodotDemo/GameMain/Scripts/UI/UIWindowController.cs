//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/UI/UIWindowController.cs
//------------------------------------------------------------

using System;
using System.Collections.Generic;
using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>界面栈管理器：统一管理玩法输入锁、鼠标显隐与 Esc 逐层关闭。</summary>
    public static class UIWindowController
    {
        private sealed class ManagedFormState
        {
            public bool LockGameplayInput;
            public bool ShowCursor;
            public bool CloseByEscape;
        }

        private static readonly Dictionary<UIFormId, ManagedFormState> s_ManagedForms = new Dictionary<UIFormId, ManagedFormState>();
        private static readonly List<UIFormId> s_OpenOrder = new List<UIFormId>();

        public static bool IsGameplayInputLocked { get; private set; }

        public static bool ToggleForm(UIFormId formId, object userData = null)
        {
            if (GameEntry.UI == null)
            {
                return false;
            }

            if (GameEntry.UI.HasUIForm(formId))
            {
                return CloseForm(formId);
            }

            return GameEntry.UI.OpenUIForm(formId, userData).HasValue;
        }

        public static bool CloseForm(UIFormId formId)
        {
            if (GameEntry.UI == null)
            {
                UnregisterForm(formId);
                return false;
            }

            if (!GameEntry.UI.HasUIForm(formId))
            {
                UnregisterForm(formId);
                return false;
            }

            GameEntry.UI.CloseUIForm(formId);
            return true;
        }

        public static void RegisterForm(UIFormId formId, bool lockGameplayInput, bool showCursor, bool closeByEscape)
        {
            if (!s_ManagedForms.TryGetValue(formId, out ManagedFormState state))
            {
                state = new ManagedFormState();
                s_ManagedForms.Add(formId, state);
            }

            state.LockGameplayInput = lockGameplayInput;
            state.ShowCursor = showCursor;
            state.CloseByEscape = closeByEscape;

            s_OpenOrder.Remove(formId);
            s_OpenOrder.Add(formId);
            RefreshGlobalState();
        }

        public static void UnregisterForm(UIFormId formId)
        {
            s_ManagedForms.Remove(formId);
            s_OpenOrder.Remove(formId);
            RefreshGlobalState();
        }

        public static bool TryHandleEscape()
        {
            for (int i = s_OpenOrder.Count - 1; i >= 0; i--)
            {
                UIFormId formId = s_OpenOrder[i];
                if (!s_ManagedForms.TryGetValue(formId, out ManagedFormState state) || !state.CloseByEscape)
                {
                    continue;
                }

                return CloseForm(formId);
            }

            return false;
        }

        public static void ClearAll()
        {
            s_ManagedForms.Clear();
            s_OpenOrder.Clear();
            IsGameplayInputLocked = false;
            ApplyCursorMode(showCursor: true);
        }

        public static void RefreshGlobalState()
        {
            bool lockGameplayInput = false;
            bool showCursor = false;

            for (int i = 0; i < s_OpenOrder.Count; i++)
            {
                if (!s_ManagedForms.TryGetValue(s_OpenOrder[i], out ManagedFormState state))
                {
                    continue;
                }

                lockGameplayInput |= state.LockGameplayInput;
                showCursor |= state.ShowCursor;
            }

            IsGameplayInputLocked = lockGameplayInput;
            ApplyCursorMode(showCursor);
        }

        private static void ApplyCursorMode(bool showCursor)
        {
            if (DisplayServer.GetName().Equals("headless", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            Input.MouseMode = showCursor ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
        }
    }
}
