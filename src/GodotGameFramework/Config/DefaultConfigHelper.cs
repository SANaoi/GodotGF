//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.Config;
using GameFramework.Resource;
using Godot;
using System;
using System.IO;
using System.Text;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 默认全局配置辅助器。
    /// </summary>
    /// <remarks>
    /// 文本格式（与上游 <c>UnityGameFramework.Runtime.DefaultConfigHelper</c> 一致）：
    /// <code>
    /// # 全局配置表                      &lt;-- 以 # 开头的行是注释，跳过
    /// # 空列	配置项名称	配置项类型	配置项值
    /// 		GameVersion	string	1.0.0
    /// </code>
    /// 即：以制表符分隔的 4 列，第 2 列（索引 1）是配置项名称，第 4 列（索引 3）是配置项值。
    /// <para>
    /// 为了在不写 Excel 导出流程时也能手写配置，本移植额外容忍两种简化写法（可用
    /// <see cref="AllowSimplifiedLines"/> 关掉，关掉后行为与上游完全一致）：
    /// 1. 两列制表符分隔：<c>名称\t值</c>；
    /// 2. 单行 <c>名称=值</c>。
    /// </para>
    /// <para>
    /// 二进制格式（<c>.bytes</c>，与上游一致）：连续存放的 (string 名称, string 值) 对，
    /// 字符串用 <see cref="BinaryReader.ReadString"/> 的 7 bit 长度前缀 + UTF-8 编码。
    /// </para>
    /// </remarks>
    public partial class DefaultConfigHelper : ConfigHelperBase
    {
        private static readonly string[] ColumnSplitSeparator = new string[] { "\t" };
        private static readonly char[] LineSplitSeparators = new char[] { '\r', '\n' };
        private const int ColumnCount = 4;

        /// <summary>
        /// 是否允许两列 / <c>名称=值</c> 这类简化文本行（Godot 追加，默认开启）。
        /// </summary>
        public bool AllowSimplifiedLines { get; set; } = true;

        /// <summary>
        /// 读取全局配置。
        /// </summary>
        /// <param name="configManager">全局配置管理器。</param>
        /// <param name="configAssetName">全局配置资源名称。</param>
        /// <param name="configAsset">全局配置资源。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否读取全局配置成功。</returns>
        /// <remarks>
        /// Godot 没有 <c>TextAsset</c>：这里接受 <see cref="T:System.Byte[]"/>（二进制）与
        /// <see cref="T:System.String"/>（文本）两种已读入内存的资源形态，
        /// 资源系统的落地由 Resource/ 模块负责（见 <see cref="ReadDataFromFile"/>）。
        /// </remarks>
        public override bool ReadData(IConfigManager configManager, string configAssetName, object configAsset, object userData)
        {
            if (configAsset is byte[] configBytes)
            {
                return IsBytesAsset(configAssetName)
                    ? configManager.ParseData(configBytes, userData)
                    : configManager.ParseData(DecodeText(configBytes, 0, configBytes.Length), userData);
            }

            if (configAsset is string configString)
            {
                return configManager.ParseData(configString, userData);
            }

            Log.Warning("Config asset '{0}' is invalid.", configAssetName);
            return false;
        }

        /// <summary>
        /// 读取全局配置。
        /// </summary>
        /// <param name="configManager">全局配置管理器。</param>
        /// <param name="configAssetName">全局配置资源名称。</param>
        /// <param name="configBytes">全局配置二进制流。</param>
        /// <param name="startIndex">全局配置二进制流的起始位置。</param>
        /// <param name="length">全局配置二进制流的长度。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否读取全局配置成功。</returns>
        public override bool ReadData(IConfigManager configManager, string configAssetName, byte[] configBytes, int startIndex, int length, object userData)
        {
            if (IsBytesAsset(configAssetName))
            {
                return configManager.ParseData(configBytes, startIndex, length, userData);
            }

            return configManager.ParseData(DecodeText(configBytes, startIndex, length), userData);
        }

        /// <summary>
        /// 解析全局配置。
        /// </summary>
        /// <param name="configManager">全局配置管理器。</param>
        /// <param name="configString">要解析的全局配置字符串。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否解析全局配置成功。</returns>
        public override bool ParseData(IConfigManager configManager, string configString, object userData)
        {
            return ParseConfigText(configManager, configString, AllowSimplifiedLines, userData);
        }

        /// <summary>
        /// 解析全局配置文本（纯逻辑，静态版本，便于在没有 Godot 运行时的环境下测试）。
        /// </summary>
        /// <param name="configManager">全局配置管理器。</param>
        /// <param name="configString">要解析的全局配置字符串。</param>
        /// <param name="allowSimplifiedLines">是否允许两列 / <c>名称=值</c> 的简化写法。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否解析全局配置成功。</returns>
        public static bool ParseConfigText(IConfigManager configManager, string configString, bool allowSimplifiedLines, object userData)
        {
            if (configManager == null)
            {
                throw new GameFrameworkException("Config manager is invalid.");
            }

            if (configString == null)
            {
                throw new GameFrameworkException("Config string is invalid.");
            }

            try
            {
                string[] lines = configString.Split(LineSplitSeparators, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < lines.Length; i++)
                {
                    string configLineString = lines[i];
                    // 上游用 StringExtension.ReadLine 逐行读取，空行会被跳过；这里用等价的分行实现。
                    if (configLineString.Length > 0 && configLineString[0] == '#')
                    {
                        continue;
                    }

                    if (!TryParseLine(configLineString, allowSimplifiedLines, out string configName, out string configValue))
                    {
                        Log.Warning("Can not parse config line string '{0}' which column count is invalid.", configLineString);
                        return false;
                    }

                    if (!configManager.AddConfig(configName, configValue))
                    {
                        Log.Warning("Can not add config with config name '{0}' which may be invalid or duplicate.", configName);
                        return false;
                    }
                }

                return true;
            }
            catch (Exception exception)
            {
                Log.Warning("Can not parse config string with exception '{0}'.", exception);
                return false;
            }
        }

        /// <summary>
        /// 解析全局配置。
        /// </summary>
        /// <param name="configManager">全局配置管理器。</param>
        /// <param name="configBytes">要解析的全局配置二进制流。</param>
        /// <param name="startIndex">全局配置二进制流的起始位置。</param>
        /// <param name="length">全局配置二进制流的长度。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否解析全局配置成功。</returns>
        public override bool ParseData(IConfigManager configManager, byte[] configBytes, int startIndex, int length, object userData)
        {
            return ParseConfigBytes(configManager, configBytes, startIndex, length, userData);
        }

        /// <summary>
        /// 解析全局配置二进制流（纯逻辑，静态版本，便于在没有 Godot 运行时的环境下测试）。
        /// </summary>
        /// <param name="configManager">全局配置管理器。</param>
        /// <param name="configBytes">要解析的全局配置二进制流。</param>
        /// <param name="startIndex">全局配置二进制流的起始位置。</param>
        /// <param name="length">全局配置二进制流的长度。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否解析全局配置成功。</returns>
        public static bool ParseConfigBytes(IConfigManager configManager, byte[] configBytes, int startIndex, int length, object userData)
        {
            if (configManager == null)
            {
                throw new GameFrameworkException("Config manager is invalid.");
            }

            if (configBytes == null)
            {
                throw new GameFrameworkException("Config bytes is invalid.");
            }

            try
            {
                using (MemoryStream memoryStream = new MemoryStream(configBytes, startIndex, length, false))
                {
                    using (BinaryReader binaryReader = new BinaryReader(memoryStream, Encoding.UTF8))
                    {
                        while (binaryReader.BaseStream.Position < binaryReader.BaseStream.Length)
                        {
                            string configName = binaryReader.ReadString();
                            string configValue = binaryReader.ReadString();
                            if (!configManager.AddConfig(configName, configValue))
                            {
                                Log.Warning("Can not add config with config name '{0}' which may be invalid or duplicate.", configName);
                                return false;
                            }
                        }
                    }
                }

                return true;
            }
            catch (Exception exception)
            {
                Log.Warning("Can not parse config bytes with exception '{0}'.", exception);
                return false;
            }
        }

        /// <summary>
        /// 释放全局配置资源。
        /// </summary>
        /// <param name="configManager">全局配置管理器。</param>
        /// <param name="configAsset">要释放的全局配置资源。</param>
        /// <remarks>
        /// 上游转调 <c>ResourceComponent.UnloadAsset</c>；适配层的 ResourceComponent 由 Resource/ 模块提供，
        /// 这里直接走核心库的 <see cref="IResourceManager.UnloadAsset"/>，避免跨模块的编译期依赖。
        /// </remarks>
        public override void ReleaseDataAsset(IConfigManager configManager, object configAsset)
        {
            if (configAsset == null)
            {
                return;
            }

            IResourceManager resourceManager = GameFrameworkEntry.GetModule<IResourceManager>();
            if (resourceManager != null)
            {
                resourceManager.UnloadAsset(configAsset);
            }
        }

        private static bool TryParseLine(string configLineString, bool allowSimplifiedLines, out string configName, out string configValue)
        {
            configName = null;
            configValue = null;

            if (configLineString.IndexOf('\t') >= 0)
            {
                string[] splitedLine = configLineString.Split(ColumnSplitSeparator, StringSplitOptions.None);
                if (splitedLine.Length == ColumnCount)
                {
                    configName = splitedLine[1];
                    configValue = splitedLine[3];
                    return !string.IsNullOrEmpty(configName);
                }

                // Godot 追加：两列制表符格式（名称、值），便于手写小型配置。
                if (allowSimplifiedLines && splitedLine.Length == 2)
                {
                    configName = splitedLine[0];
                    configValue = splitedLine[1];
                    return !string.IsNullOrEmpty(configName);
                }

                return false;
            }

            // Godot 追加：名称=值 的单行格式。
            if (allowSimplifiedLines)
            {
                int index = configLineString.IndexOf('=');
                if (index > 0)
                {
                    configName = configLineString.Substring(0, index).Trim();
                    configValue = configLineString.Substring(index + 1).Trim();
                    return configName.Length > 0;
                }
            }

            return false;
        }
    }
}
