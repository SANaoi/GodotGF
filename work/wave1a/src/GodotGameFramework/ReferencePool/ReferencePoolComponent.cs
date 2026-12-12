//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using Godot;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 引用池强制检查类型。
    /// </summary>
    public enum ReferenceStrictCheckType
    {
        /// <summary>
        /// 总是启用强制检查。
        /// </summary>
        AlwaysEnable = 0,

        /// <summary>
        /// 仅在开发模式时启用强制检查。
        /// </summary>
        OnlyEnableWhenDevelopment = 1,

        /// <summary>
        /// 仅在编辑器内启用强制检查。
        /// </summary>
        OnlyEnableInEditor = 2,

        /// <summary>
        /// 总是禁用强制检查。
        /// </summary>
        AlwaysDisable = 3,
    }

    /// <summary>
    /// 引用池组件。
    /// </summary>
    public sealed partial class ReferencePoolComponent : GameFrameworkComponent
    {
        [Export]
        private ReferenceStrictCheckType m_EnableStrictCheck = ReferenceStrictCheckType.AlwaysEnable;

        /// <summary>
        /// 获取或设置是否开启强制检查。
        /// </summary>
        public bool EnableStrictCheck
        {
            get
            {
                return ReferencePool.EnableStrictCheck;
            }
            set
            {
                ReferencePool.EnableStrictCheck = value;
                if (value)
                {
                    Log.Info("Strict checking is enabled for the Reference Pool. It will drastically affect the performance.");
                }
            }
        }

        /// <summary>
        /// 获取游戏框架组件初始化。
        /// </summary>
        protected override void OnGameFrameworkComponentInit()
        {
            switch (m_EnableStrictCheck)
            {
                case ReferenceStrictCheckType.AlwaysEnable:
                    EnableStrictCheck = true;
                    break;

                case ReferenceStrictCheckType.OnlyEnableWhenDevelopment:
                    EnableStrictCheck = OS.IsDebugBuild();
                    break;

                case ReferenceStrictCheckType.OnlyEnableInEditor:
                    EnableStrictCheck = OS.HasFeature("editor");
                    break;

                default:
                    EnableStrictCheck = false;
                    break;
            }
        }
    }
}
