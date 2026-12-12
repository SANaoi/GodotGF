//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using Godot;
using System;
using System.IO;
using IOFileAccess = System.IO.FileAccess;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 默认游戏配置辅助器（二进制存档，等价上游 <c>DefaultSettingHelper</c>）。
    /// </summary>
    /// <remarks>
    /// 存储位置：<see cref="FilePath"/>，默认 <c>user://GameFrameworkSetting.dat</c>
    /// （上游是 <c>Application.persistentDataPath/GameFrameworkSetting.dat</c>；
    /// Godot 的 <c>user://</c> 就是可写持久目录，导出后不会落在只读的 pck 里）。
    /// <para>
    /// 文件格式与上游完全一致：<c>"GFS"</c> 头 + 1 字节版本号 + <see cref="DefaultSetting"/> 数据，
    /// 所以 Unity 版写出的存档在 Godot 版里可以直接读（反之亦然）。
    /// </para>
    /// </remarks>
    public partial class DefaultSettingHelper : SettingStoreHelperBase
    {
        private const string SettingFileName = "GameFrameworkSetting.dat";

        private readonly DefaultSettingSerializer m_Serializer = new DefaultSettingSerializer();

        private string m_FilePath = null;
        private bool m_Initialized = false;

        /// <summary>
        /// 获取游戏配置存储文件路径（Godot 路径，如 <c>user://xxx.dat</c>）。
        /// </summary>
        public string FilePath
        {
            get
            {
                EnsureInitialized();
                return m_FilePath;
            }
        }

        /// <summary>
        /// 获取游戏配置序列化器。
        /// </summary>
        public DefaultSettingSerializer Serializer
        {
            get
            {
                EnsureInitialized();
                return m_Serializer;
            }
        }

        /// <summary>
        /// 加载游戏配置。
        /// </summary>
        /// <returns>是否加载游戏配置成功。</returns>
        public override bool Load()
        {
            EnsureInitialized();

            try
            {
                string absolutePath = PathUtil.ToAbsolutePath(m_FilePath);
                if (!File.Exists(absolutePath))
                {
                    return true;
                }

                using (FileStream fileStream = new FileStream(absolutePath, FileMode.Open, IOFileAccess.Read))
                {
                    m_Serializer.Deserialize(fileStream);
                    return true;
                }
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
            EnsureInitialized();

            try
            {
                string absolutePath = PathUtil.ToAbsolutePath(m_FilePath);
                string directory = Path.GetDirectoryName(absolutePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                using (FileStream fileStream = new FileStream(absolutePath, FileMode.Create, IOFileAccess.Write))
                {
                    return m_Serializer.Serialize(fileStream, Setting);
                }
            }
            catch (Exception exception)
            {
                Log.Warning("Save settings failure with exception '{0}'.", exception);
                return false;
            }
        }

        private void EnsureInitialized()
        {
            if (m_Initialized)
            {
                return;
            }

            m_Initialized = true;

            // 上游在 Awake 里做这两件事；这里做成惰性初始化，
            // 这样即使辅助器是 new 出来再挂进场景树（_Ready 时机不定）也不会用到 null 路径。
            m_FilePath = Utility.Path.GetRegularPath("user://" + SettingFileName);
            m_Serializer.RegisterSerializeCallback(0, SerializeDefaultSettingCallback);
            m_Serializer.RegisterDeserializeCallback(0, DeserializeDefaultSettingCallback);
        }

        private bool SerializeDefaultSettingCallback(Stream stream, DefaultSetting defaultSetting)
        {
            Setting.Serialize(stream);
            return true;
        }

        private DefaultSetting DeserializeDefaultSettingCallback(Stream stream)
        {
            Setting.Deserialize(stream);
            return Setting;
        }
    }
}
