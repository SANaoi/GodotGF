//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 文本文件游戏配置辅助器（Godot 追加的实现）。
    /// </summary>
    /// <remarks>
    /// 上游的 <c>PlayerPrefsSettingHelper</c> 依赖 Unity 的 <c>PlayerPrefs</c>（键值对进注册表/plist），
    /// Godot 没有对应物，因此这里提供两种替代：
    /// <list type="bullet">
    /// <item><see cref="FileSettingHelper"/>：纯文本，人可读、可 diff，便于排查玩家配置问题；</item>
    /// <item><see cref="ConfigFileSettingHelper"/>：用 Godot 自带的 <see cref="ConfigFile"/>，最“Godot 风格”。</item>
    /// </list>
    /// <para>
    /// 文件格式（UTF-8，行首 <c>#</c> 为注释）：<c>名称 \t 值</c>，名称与值中的
    /// <c>\</c>、<c>\t</c>、<c>\r</c>、<c>\n</c> 会被转义，因此值里可以安全地存 JSON（对象配置）。
    /// </para>
    /// </remarks>
    public partial class FileSettingHelper : SettingStoreHelperBase
    {
        private const string DefaultSettingFilePath = "user://settings.cfg";
        private const string FileHeaderLine = "# Game Framework settings (Godot port), 1 setting per line: name<TAB>value";

        /// <summary>
        /// 创建文本文件游戏配置辅助器的新实例。
        /// </summary>
        public FileSettingHelper()
        {
            FilePath = DefaultSettingFilePath;
        }

        /// <summary>
        /// 获取或设置游戏配置存储文件路径（支持 <c>user://</c>、<c>res://</c> 与绝对路径）。
        /// </summary>
        public string FilePath { get; set; }

        /// <summary>
        /// 加载游戏配置。
        /// </summary>
        /// <returns>是否加载游戏配置成功。</returns>
        public override bool Load()
        {
            try
            {
                string absolutePath = ResolveAbsolutePath();
                if (!File.Exists(absolutePath))
                {
                    return true;
                }

                string[] lines = File.ReadAllLines(absolutePath, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (line.Length <= 0 || line[0] == '#')
                    {
                        continue;
                    }

                    int separatorIndex = line.IndexOf('\t');
                    if (separatorIndex <= 0)
                    {
                        Log.Warning("Can not parse setting line '{0}'.", line);
                        continue;
                    }

                    string settingName = Unescape(line.Substring(0, separatorIndex));
                    string settingValue = Unescape(line.Substring(separatorIndex + 1));
                    Setting.SetString(settingName, settingValue);
                }

                return true;
            }
            catch (Exception exception)
            {
                Log.Warning("Load settings failure with exception '{0}'.", exception);
                return false;
            }
        }

        /// <summary>
        /// 保存游戏配置。
        /// </summary>
        /// <returns>是否保存游戏配置成功。</returns>
        public override bool Save()
        {
            try
            {
                string absolutePath = ResolveAbsolutePath();
                string directory = Path.GetDirectoryName(absolutePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                List<string> lines = new List<string>();
                lines.Add(FileHeaderLine);
                string[] settingNames = Setting.GetAllSettingNames();
                for (int i = 0; i < settingNames.Length; i++)
                {
                    string settingName = settingNames[i];
                    lines.Add(Utility.Text.Format("{0}\t{1}", Escape(settingName), Escape(Setting.GetString(settingName, string.Empty))));
                }

                File.WriteAllLines(absolutePath, lines, new UTF8Encoding(false));
                return true;
            }
            catch (Exception exception)
            {
                Log.Warning("Save settings failure with exception '{0}'.", exception);
                return false;
            }
        }

        private string ResolveAbsolutePath()
        {
            string filePath = string.IsNullOrEmpty(FilePath) ? DefaultSettingFilePath : FilePath;
            return PathUtil.ToAbsolutePath(PathUtil.ToGodotPath(filePath));
        }

        private static string Escape(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            StringBuilder stringBuilder = new StringBuilder(value.Length + 8);
            for (int i = 0; i < value.Length; i++)
            {
                char ch = value[i];
                switch (ch)
                {
                    case '\\': stringBuilder.Append("\\\\"); break;
                    case '\t': stringBuilder.Append("\\t"); break;
                    case '\r': stringBuilder.Append("\\r"); break;
                    case '\n': stringBuilder.Append("\\n"); break;
                    default: stringBuilder.Append(ch); break;
                }
            }

            return stringBuilder.ToString();
        }

        private static string Unescape(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            StringBuilder stringBuilder = new StringBuilder(value.Length);
            for (int i = 0; i < value.Length; i++)
            {
                char ch = value[i];
                if (ch != '\\' || i + 1 >= value.Length)
                {
                    stringBuilder.Append(ch);
                    continue;
                }

                i++;
                char escaped = value[i];
                switch (escaped)
                {
                    case '\\': stringBuilder.Append('\\'); break;
                    case 't': stringBuilder.Append('\t'); break;
                    case 'r': stringBuilder.Append('\r'); break;
                    case 'n': stringBuilder.Append('\n'); break;
                    default:
                        stringBuilder.Append('\\');
                        stringBuilder.Append(escaped);
                        break;
                }
            }

            return stringBuilder.ToString();
        }
    }
}
