//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.Localization;
using GameFramework.Resource;
using Godot;
using System;
using System.IO;
using System.Text;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 默认本地化辅助器。
    /// </summary>
    /// <remarks>
    /// 文本格式（与上游 <c>UnityGameFramework.Runtime.DefaultLocalizationHelper</c> 一致）：
    /// 制表符分隔的 4 列，第 2 列（索引 1）是字典主键，第 4 列（索引 3）是字典内容；以 <c>#</c> 开头的行是注释。
    /// <para>
    /// 同 <see cref="DefaultConfigHelper"/>，本移植额外容忍两列制表符与 <c>键=值</c> 两种简化写法
    /// （由 <see cref="AllowSimplifiedLines"/> 控制），便于直接手写或以 UTF-8 编辑器维护字典。
    /// </para>
    /// <para>
    /// 二进制格式：连续存放的 (string 主键, string 内容) 对，字符串用 7 bit 长度前缀 + UTF-8。
    /// </para>
    /// <para>
    /// 系统语言：上游读 <c>Application.systemLanguage</c>；Godot 没有等价枚举，
    /// 这里用 <c>OS.GetLocale()</c>（形如 <c>zh_CN</c> / <c>en</c> / <c>pt_BR</c>）解析后映射到
    /// <see cref="Language"/>，无法识别时返回 <see cref="Language.Unspecified"/>。
    /// </para>
    /// </remarks>
    public partial class DefaultLocalizationHelper : LocalizationHelperBase
    {
        private static readonly string[] ColumnSplitSeparator = new string[] { "\t" };
        private static readonly char[] LineSplitSeparators = new char[] { '\r', '\n' };
        private const int ColumnCount = 4;

        /// <summary>
        /// 是否允许两列 / <c>键=值</c> 这类简化文本行（Godot 追加，默认开启）。
        /// </summary>
        public bool AllowSimplifiedLines { get; set; } = true;

        /// <summary>
        /// 获取系统语言。
        /// </summary>
        public override Language SystemLanguage
        {
            get
            {
                return ParseLanguage(OS.GetLocale());
            }
        }

        /// <summary>
        /// 读取字典。
        /// </summary>
        /// <param name="localizationManager">本地化管理器。</param>
        /// <param name="dictionaryAssetName">字典资源名称。</param>
        /// <param name="dictionaryAsset">字典资源。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否读取字典成功。</returns>
        public override bool ReadData(ILocalizationManager localizationManager, string dictionaryAssetName, object dictionaryAsset, object userData)
        {
            if (dictionaryAsset is byte[] dictionaryBytes)
            {
                return IsBytesAsset(dictionaryAssetName)
                    ? localizationManager.ParseData(dictionaryBytes, userData)
                    : localizationManager.ParseData(DecodeText(dictionaryBytes, 0, dictionaryBytes.Length), userData);
            }

            if (dictionaryAsset is string dictionaryString)
            {
                return localizationManager.ParseData(dictionaryString, userData);
            }

            Log.Warning("Dictionary asset '{0}' is invalid.", dictionaryAssetName);
            return false;
        }

        /// <summary>
        /// 读取字典。
        /// </summary>
        /// <param name="localizationManager">本地化管理器。</param>
        /// <param name="dictionaryAssetName">字典资源名称。</param>
        /// <param name="dictionaryBytes">字典二进制流。</param>
        /// <param name="startIndex">字典二进制流的起始位置。</param>
        /// <param name="length">字典二进制流的长度。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否读取字典成功。</returns>
        public override bool ReadData(ILocalizationManager localizationManager, string dictionaryAssetName, byte[] dictionaryBytes, int startIndex, int length, object userData)
        {
            if (IsBytesAsset(dictionaryAssetName))
            {
                return localizationManager.ParseData(dictionaryBytes, startIndex, length, userData);
            }

            return localizationManager.ParseData(DecodeText(dictionaryBytes, startIndex, length), userData);
        }

        /// <summary>
        /// 解析字典。
        /// </summary>
        /// <param name="localizationManager">本地化管理器。</param>
        /// <param name="dictionaryString">要解析的字典字符串。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否解析字典成功。</returns>
        public override bool ParseData(ILocalizationManager localizationManager, string dictionaryString, object userData)
        {
            return ParseDictionaryText(localizationManager, dictionaryString, AllowSimplifiedLines, userData);
        }

        /// <summary>
        /// 解析字典文本（纯逻辑，静态版本，便于在没有 Godot 运行时的环境下测试）。
        /// </summary>
        /// <param name="localizationManager">本地化管理器。</param>
        /// <param name="dictionaryString">要解析的字典字符串。</param>
        /// <param name="allowSimplifiedLines">是否允许两列 / <c>键=值</c> 的简化写法。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否解析字典成功。</returns>
        public static bool ParseDictionaryText(ILocalizationManager localizationManager, string dictionaryString, bool allowSimplifiedLines, object userData)
        {
            if (localizationManager == null)
            {
                throw new GameFrameworkException("Localization manager is invalid.");
            }

            if (dictionaryString == null)
            {
                throw new GameFrameworkException("Dictionary string is invalid.");
            }

            try
            {
                string[] lines = dictionaryString.Split(LineSplitSeparators, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < lines.Length; i++)
                {
                    string dictionaryLineString = lines[i];
                    if (dictionaryLineString.Length > 0 && dictionaryLineString[0] == '#')
                    {
                        continue;
                    }

                    if (!TryParseLine(dictionaryLineString, allowSimplifiedLines, out string dictionaryKey, out string dictionaryValue))
                    {
                        Log.Warning("Can not parse dictionary line string '{0}' which column count is invalid.", dictionaryLineString);
                        return false;
                    }

                    if (!localizationManager.AddRawString(dictionaryKey, dictionaryValue))
                    {
                        Log.Warning("Can not add raw string with dictionary key '{0}' which may be invalid or duplicate.", dictionaryKey);
                        return false;
                    }
                }

                return true;
            }
            catch (Exception exception)
            {
                Log.Warning("Can not parse dictionary string with exception '{0}'.", exception);
                return false;
            }
        }

        /// <summary>
        /// 解析字典二进制流（纯逻辑，静态版本，便于在没有 Godot 运行时的环境下测试）。
        /// </summary>
        /// <param name="localizationManager">本地化管理器。</param>
        /// <param name="dictionaryBytes">要解析的字典二进制流。</param>
        /// <param name="startIndex">字典二进制流的起始位置。</param>
        /// <param name="length">字典二进制流的长度。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否解析字典成功。</returns>
        public static bool ParseDictionaryBytes(ILocalizationManager localizationManager, byte[] dictionaryBytes, int startIndex, int length, object userData)
        {
            if (localizationManager == null)
            {
                throw new GameFrameworkException("Localization manager is invalid.");
            }

            if (dictionaryBytes == null)
            {
                throw new GameFrameworkException("Dictionary bytes is invalid.");
            }

            try
            {
                using (MemoryStream memoryStream = new MemoryStream(dictionaryBytes, startIndex, length, false))
                {
                    using (BinaryReader binaryReader = new BinaryReader(memoryStream, Encoding.UTF8))
                    {
                        while (binaryReader.BaseStream.Position < binaryReader.BaseStream.Length)
                        {
                            string dictionaryKey = binaryReader.ReadString();
                            string dictionaryValue = binaryReader.ReadString();
                            if (!localizationManager.AddRawString(dictionaryKey, dictionaryValue))
                            {
                                Log.Warning("Can not add raw string with dictionary key '{0}' which may be invalid or duplicate.", dictionaryKey);
                                return false;
                            }
                        }
                    }
                }

                return true;
            }
            catch (Exception exception)
            {
                Log.Warning("Can not parse dictionary bytes with exception '{0}'.", exception);
                return false;
            }
        }

        /// <summary>
        /// 解析字典。
        /// </summary>
        /// <param name="localizationManager">本地化管理器。</param>
        /// <param name="dictionaryBytes">要解析的字典二进制流。</param>
        /// <param name="startIndex">字典二进制流的起始位置。</param>
        /// <param name="length">字典二进制流的长度。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否解析字典成功。</returns>
        public override bool ParseData(ILocalizationManager localizationManager, byte[] dictionaryBytes, int startIndex, int length, object userData)
        {
            return ParseDictionaryBytes(localizationManager, dictionaryBytes, startIndex, length, userData);
        }

        /// <summary>
        /// 释放字典资源。
        /// </summary>
        /// <param name="localizationManager">本地化管理器。</param>
        /// <param name="dictionaryAsset">要释放的字典资源。</param>
        public override void ReleaseDataAsset(ILocalizationManager localizationManager, object dictionaryAsset)
        {
            if (dictionaryAsset == null)
            {
                return;
            }

            IResourceManager resourceManager = GameFrameworkEntry.GetModule<IResourceManager>();
            if (resourceManager != null)
            {
                resourceManager.UnloadAsset(dictionaryAsset);
            }
        }

        /// <summary>
        /// 把 Godot 的 locale 字符串（如 <c>zh_CN</c>）映射到 <see cref="Language"/>。
        /// </summary>
        /// <param name="locale">locale 字符串。</param>
        /// <returns>本地化语言；无法识别时为 <see cref="Language.Unspecified"/>。</returns>
        public static Language ParseLanguage(string locale)
        {
            if (string.IsNullOrEmpty(locale))
            {
                return Language.Unspecified;
            }

            // Godot 的 locale 形如 "zh_CN"、"en"、"pt_BR"，统一小写后按 "_"/"-" 拆分。
            string normalized = locale.Replace('-', '_').ToLowerInvariant();
            string[] parts = normalized.Split('_');
            string language = parts[0];
            string region = parts.Length > 1 ? parts[1] : string.Empty;

            switch (language)
            {
                case "af": return Language.Afrikaans;
                case "sq": return Language.Albanian;
                case "ar": return Language.Arabic;
                case "eu": return Language.Basque;
                case "be": return Language.Belarusian;
                case "bg": return Language.Bulgarian;
                case "ca": return Language.Catalan;
                case "zh":
                    return region == "tw" || region == "hk" || region == "mo" || region == "hant"
                        ? Language.ChineseTraditional
                        : Language.ChineseSimplified;
                case "hr": return Language.Croatian;
                case "cs": return Language.Czech;
                case "da": return Language.Danish;
                case "nl": return Language.Dutch;
                case "en": return Language.English;
                case "et": return Language.Estonian;
                case "fo": return Language.Faroese;
                case "fi": return Language.Finnish;
                case "fr": return Language.French;
                case "ka": return Language.Georgian;
                case "de": return Language.German;
                case "el": return Language.Greek;
                case "he":
                case "iw": return Language.Hebrew;
                case "hu": return Language.Hungarian;
                case "is": return Language.Icelandic;
                case "id":
                case "in": return Language.Indonesian;
                case "it": return Language.Italian;
                case "ja": return Language.Japanese;
                case "ko": return Language.Korean;
                case "lv": return Language.Latvian;
                case "lt": return Language.Lithuanian;
                case "mk": return Language.Macedonian;
                case "ml": return Language.Malayalam;
                case "no":
                case "nb":
                case "nn": return Language.Norwegian;
                case "fa": return Language.Persian;
                case "pl": return Language.Polish;
                case "pt":
                    return region == "br" ? Language.PortugueseBrazil : Language.PortuguesePortugal;
                case "ro": return Language.Romanian;
                case "ru": return Language.Russian;
                case "sr":
                    return region == "latn" ? Language.SerbianLatin : Language.SerbianCyrillic;
                case "sk": return Language.Slovak;
                case "sl": return Language.Slovenian;
                case "es": return Language.Spanish;
                case "sv": return Language.Swedish;
                case "th": return Language.Thai;
                case "tr": return Language.Turkish;
                case "uk": return Language.Ukrainian;
                case "vi": return Language.Vietnamese;
                default: return Language.Unspecified;
            }
        }

        private static bool TryParseLine(string dictionaryLineString, bool allowSimplifiedLines, out string dictionaryKey, out string dictionaryValue)
        {
            dictionaryKey = null;
            dictionaryValue = null;

            if (dictionaryLineString.IndexOf('\t') >= 0)
            {
                string[] splitedLine = dictionaryLineString.Split(ColumnSplitSeparator, StringSplitOptions.None);
                if (splitedLine.Length == ColumnCount)
                {
                    dictionaryKey = splitedLine[1];
                    dictionaryValue = splitedLine[3];
                    return !string.IsNullOrEmpty(dictionaryKey);
                }

                // Godot 追加：两列制表符格式（键、值）。
                if (allowSimplifiedLines && splitedLine.Length == 2)
                {
                    dictionaryKey = splitedLine[0];
                    dictionaryValue = splitedLine[1];
                    return !string.IsNullOrEmpty(dictionaryKey);
                }

                return false;
            }

            // Godot 追加：键=值 的单行格式。
            if (allowSimplifiedLines)
            {
                int index = dictionaryLineString.IndexOf('=');
                if (index > 0)
                {
                    dictionaryKey = dictionaryLineString.Substring(0, index).Trim();
                    dictionaryValue = dictionaryLineString.Substring(index + 1).Trim();
                    return dictionaryKey.Length > 0;
                }
            }

            return false;
        }
    }
}
