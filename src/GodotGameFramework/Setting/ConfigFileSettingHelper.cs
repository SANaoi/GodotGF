//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using Godot;
using System;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 基于 Godot <see cref="ConfigFile"/> 的游戏配置辅助器。
    /// </summary>
    /// <remarks>
    /// 这是最“Godot 风格”的实现：存档是一个标准 <c>.cfg</c>（INI 风格）文件，效果相当于上游的
    /// <c>PlayerPrefsSettingHelper</c>（键值对 + 立即落盘），但玩家可以直接用文本编辑器查看/修改。
    /// <code>
    /// [Settings]
    /// Language="ChineseSimplified"
    /// MusicVolume="0.8"
    /// </code>
    /// <para>
    /// 注意：<see cref="ConfigFile"/> 的键名不支持 <c>=</c>、<c>[</c>、<c>]</c> 等 INI 元字符，
    /// 也不保留首尾空白；需要这些字符时请改用 <see cref="FileSettingHelper"/>。
    /// </para>
    /// </remarks>
    public partial class ConfigFileSettingHelper : SettingStoreHelperBase
    {
        private const string SectionName = "Settings";
        private const string DefaultSettingFilePath = "user://settings.cfg";

        /// <summary>
        /// 创建基于 <see cref="ConfigFile"/> 的游戏配置辅助器的新实例。
        /// </summary>
        public ConfigFileSettingHelper()
        {
            FilePath = DefaultSettingFilePath;
        }

        /// <summary>
        /// 获取或设置游戏配置存储文件路径（建议使用 <c>user://</c> 下的路径）。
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
                string filePath = ResolveFilePath();
                ConfigFile configFile = new ConfigFile();
                Error error = configFile.Load(filePath);
                if (error == Error.FileNotFound)
                {
                    // 首次运行没有存档是正常情况，不算失败。
                    return true;
                }

                if (error != Error.Ok)
                {
                    Log.Warning("Load settings failure, file '{0}' with error '{1}'.", filePath, error);
                    return false;
                }

                if (!configFile.HasSection(SectionName))
                {
                    return true;
                }

                string[] settingNames = configFile.GetSectionKeys(SectionName);
                if (settingNames == null)
                {
                    return true;
                }

                for (int i = 0; i < settingNames.Length; i++)
                {
                    string settingName = settingNames[i];
                    Setting.SetString(settingName, configFile.GetValue(SectionName, settingName).AsString());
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
                string filePath = ResolveFilePath();
                ConfigFile configFile = new ConfigFile();
                string[] settingNames = Setting.GetAllSettingNames();
                for (int i = 0; i < settingNames.Length; i++)
                {
                    string settingName = settingNames[i];
                    configFile.SetValue(SectionName, settingName, Setting.GetString(settingName, string.Empty));
                }

                Error error = configFile.Save(filePath);
                if (error != Error.Ok)
                {
                    Log.Warning("Save settings failure, file '{0}' with error '{1}'.", filePath, error);
                    return false;
                }

                return true;
            }
            catch (Exception exception)
            {
                Log.Warning("Save settings failure with exception '{0}'.", exception);
                return false;
            }
        }

        private string ResolveFilePath()
        {
            string filePath = string.IsNullOrEmpty(FilePath) ? DefaultSettingFilePath : FilePath;
            return PathUtil.ToGodotPath(filePath);
        }
    }
}
