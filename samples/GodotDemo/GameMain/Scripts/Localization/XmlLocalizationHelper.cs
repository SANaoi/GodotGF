//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/Localization/XmlLocalizationHelper.cs
// Original project: Game Framework by Jiang Yin (MIT)
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.Localization;
using GodotGameFramework.Runtime;
using System.Xml.Linq;

namespace GodotDemo.GameMain
{
    /// <summary>
    /// XML 字典辅助器（RE_BA 的 <c>XmlLocalizationHelper</c> 的 Godot 版）。
    /// </summary>
    /// <remarks>
    /// RE_BA 的字典是这种格式：
    /// <code>
    /// &lt;Dictionaries&gt;
    ///   &lt;Dictionary Language="ChineseSimplified"&gt;
    ///     &lt;String Key="Bag.Player" Value="玩家" /&gt;
    ///   &lt;/Dictionary&gt;
    /// &lt;/Dictionaries&gt;
    /// </code>
    /// 框架默认的 <see cref="DefaultLocalizationHelper"/> 解析的是制表符分隔文本，
    /// 这里只重写文本解析，读取/二进制路径完全复用默认实现。
    /// </remarks>
    public partial class XmlLocalizationHelper : DefaultLocalizationHelper
    {
        /// <inheritdoc/>
        public override bool ParseData(ILocalizationManager localizationManager, string dictionaryString, object userData)
        {
            if (string.IsNullOrEmpty(dictionaryString))
            {
                Log.Warning("XML dictionary content is empty.");
                return false;
            }

            try
            {
                XDocument document = XDocument.Parse(dictionaryString);
                if (document.Root == null)
                {
                    Log.Warning("XML dictionary has no root element.");
                    return false;
                }

                int parsedCount = 0;
                foreach (XElement dictionary in document.Root.Elements("Dictionary"))
                {
                    // 一个文件里可以放多个语言（RE_BA 每个语言一个文件，这里顺序读全部条目）。
                    foreach (XElement item in dictionary.Elements("String"))
                    {
                        XAttribute keyAttribute = item.Attribute("Key");
                        XAttribute valueAttribute = item.Attribute("Value");
                        if (keyAttribute == null || valueAttribute == null)
                        {
                            continue;
                        }

                        if (localizationManager.AddRawString(keyAttribute.Value, valueAttribute.Value))
                        {
                            parsedCount++;
                        }
                    }
                }

                Log.Info("XML 字典解析完成：{0} 条", parsedCount);
                return parsedCount > 0;
            }
            catch (System.Exception exception)
            {
                Log.Error("解析 XML 字典失败：{0}", exception.Message);
                return false;
            }
        }
    }
}
