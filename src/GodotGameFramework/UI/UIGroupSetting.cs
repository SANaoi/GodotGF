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
    /// 界面组配置。
    /// </summary>
    /// <remarks>
    /// 等价上游 <c>UIComponent</c> 里 <c>[SerializeField] UIGroup[] m_UIGroups</c> 的数组元素
    /// （上游是 <c>[Serializable]</c> 的嵌套类，Godot 的 <c>[Export]</c> 不支持普通 C# 类，改用 <see cref="Resource"/>）。
    /// <para>
    /// <see cref="Depth"/> 在 Godot 里映射为界面组 <c>CanvasLayer</c> 的 <c>Layer</c>：
    /// 数值越大越靠上层绘制（等价 Unity 的 UGUI 排序层级）。
    /// </para>
    /// </remarks>
    public partial class UIGroupSetting : Resource
    {
        [Export]
        private string m_Name = string.Empty;

        [Export]
        private int m_Depth = 0;

        public UIGroupSetting()
        {
        }

        public UIGroupSetting(string name, int depth)
        {
            m_Name = name ?? string.Empty;
            m_Depth = depth;
        }

        /// <summary>
        /// 获取界面组名称。
        /// </summary>
        public string Name
        {
            get
            {
                return m_Name;
            }
        }

        /// <summary>
        /// 获取界面组深度。
        /// </summary>
        public int Depth
        {
            get
            {
                return m_Depth;
            }
        }
    }
}
