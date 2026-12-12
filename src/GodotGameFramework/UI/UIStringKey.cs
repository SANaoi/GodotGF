//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using Godot;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 界面字符型主键。
    /// </summary>
    /// <remarks>
    /// 与上游 <c>UnityGameFramework.Runtime.UIStringKey</c> 等价：挂在界面实例（或其子节点）上，
    /// 供游戏层按“字符型主键”索引界面实例。本移植把它做成 <see cref="Node"/>，用法不变。
    /// </remarks>
    public sealed partial class UIStringKey : Node
    {
        [Export]
        private string m_Key = string.Empty;

        /// <summary>
        /// 获取或设置主键。
        /// </summary>
        public string Key
        {
            get
            {
                return m_Key ?? string.Empty;
            }
            set
            {
                m_Key = value;
            }
        }
    }
}
