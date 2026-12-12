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

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 全局配置组件。
    /// </summary>
    /// <remarks>
    /// 生命周期映射：上游 <c>Awake()</c> → <see cref="OnGameFrameworkComponentInit"/>（由基类 <c>_Ready</c> 调用），
    /// 上游 <c>Start()</c> → 本类 <c>_Ready</c> 里 <c>base._Ready()</c> 之后的部分。
    /// 这样拆开是因为 Godot 的 <c>_Ready</c> 是“子节点先、父节点后”，
    /// 兄弟组件（BaseComponent / EventComponent）有可能还没注册，所以“解析兄弟组件”的动作一律推迟到用的时候
    /// （见 <see cref="GetEventComponent"/>）。
    /// <para>
    /// 事件有两套出口，二者互不影响：
    /// 1. 上游兼容：冒泡到 <see cref="EventComponent"/> 的事件池（<c>LoadConfigSuccessEventArgs</c> 等）；
    /// 2. Godot 惯用：本组件的 C# 事件（<see cref="LoadConfigSuccess"/> 等），可直接 <c>+=</c> 订阅。
    /// </para>
    /// </remarks>
    public sealed partial class ConfigComponent : GameFrameworkComponent
    {
        private const int DefaultPriority = 0;

        private IConfigManager m_ConfigManager = null;
        private EventComponent m_EventComponent = null;
        private ConfigHelperBase m_ConfigHelper = null;

        [Export]
        private bool m_EnableLoadConfigUpdateEvent = false;

        [Export]
        private bool m_EnableLoadConfigDependencyAssetEvent = false;

        [Export]
        private string m_ConfigHelperTypeName = "GodotGameFramework.Runtime.DefaultConfigHelper";

        [Export]
        private ConfigHelperBase m_CustomConfigHelper = null;

        [Export]
        private int m_CachedBytesSize = 0;

        /// <summary>
        /// 读取全局配置成功事件（Godot 惯用出口，等价上游 <c>LoadConfigSuccessEventArgs</c> 事件）。
        /// </summary>
        public event EventHandler<LoadConfigSuccessEventArgs> LoadConfigSuccess;

        /// <summary>
        /// 读取全局配置失败事件（Godot 惯用出口）。
        /// </summary>
        public event EventHandler<LoadConfigFailureEventArgs> LoadConfigFailure;

        /// <summary>
        /// 读取全局配置更新事件（Godot 惯用出口）。
        /// </summary>
        public event EventHandler<LoadConfigUpdateEventArgs> LoadConfigUpdate;

        /// <summary>
        /// 读取全局配置时加载依赖资源事件（Godot 惯用出口）。
        /// </summary>
        public event EventHandler<LoadConfigDependencyAssetEventArgs> LoadConfigDependencyAsset;

        /// <summary>
        /// 获取全局配置项数量。
        /// </summary>
        public int Count
        {
            get
            {
                return m_ConfigManager != null ? m_ConfigManager.Count : 0;
            }
        }

        /// <summary>
        /// 获取缓冲二进制流的大小。
        /// </summary>
        public int CachedBytesSize
        {
            get
            {
                return m_ConfigManager != null ? m_ConfigManager.CachedBytesSize : 0;
            }
        }

        /// <summary>
        /// 获取当前使用的全局配置辅助器。
        /// </summary>
        public ConfigHelperBase ConfigHelper
        {
            get
            {
                return m_ConfigHelper;
            }
        }

        /// <summary>
        /// 游戏框架组件初始化（等价上游 <c>Awake()</c>）。
        /// </summary>
        protected override void OnGameFrameworkComponentInit()
        {
            m_ConfigManager = GameFrameworkEntry.GetModule<IConfigManager>();
            if (m_ConfigManager == null)
            {
                Log.Fatal("Config manager is invalid.");
                return;
            }

            m_ConfigManager.ReadDataSuccess += OnReadDataSuccess;
            m_ConfigManager.ReadDataFailure += OnReadDataFailure;

            if (m_EnableLoadConfigUpdateEvent)
            {
                m_ConfigManager.ReadDataUpdate += OnReadDataUpdate;
            }

            if (m_EnableLoadConfigDependencyAssetEvent)
            {
                m_ConfigManager.ReadDataDependencyAsset += OnReadDataDependencyAsset;
            }
        }

        /// <inheritdoc/>
        public override void _Ready()
        {
            base._Ready();

            // 以下等价上游 Start()：此时组件已注册，可以安全地创建辅助器、设置资源管理器。
            if (m_ConfigManager == null)
            {
                return;
            }

            // 上游在这里按 EditorResourceMode 选择 EditorResourceHelper 或 IResourceManager；
            // 适配层的 Resource/ 模块尚未落地，这里统一使用核心库的资源管理器（资源系统是 B 级等价替换目标）。
            IResourceManager resourceManager = GameFrameworkEntry.GetModule<IResourceManager>();
            if (resourceManager != null)
            {
                m_ConfigManager.SetResourceManager(resourceManager);
            }
            else
            {
                Log.Warning("Resource manager is invalid, config reading from assets will not work.");
            }

            m_ConfigHelper = CreateHelper(m_ConfigHelperTypeName, m_CustomConfigHelper, "Config Helper");
            if (m_ConfigHelper == null)
            {
                Log.Error("Can not create config helper.");
                return;
            }

            m_ConfigManager.SetDataProviderHelper(m_ConfigHelper);
            m_ConfigManager.SetConfigHelper(m_ConfigHelper);
            if (m_CachedBytesSize > 0)
            {
                EnsureCachedBytesSize(m_CachedBytesSize);
            }
        }

        /// <inheritdoc/>
        public override void _ExitTree()
        {
            if (m_ConfigManager != null)
            {
                m_ConfigManager.ReadDataSuccess -= OnReadDataSuccess;
                m_ConfigManager.ReadDataFailure -= OnReadDataFailure;
                m_ConfigManager.ReadDataUpdate -= OnReadDataUpdate;
                m_ConfigManager.ReadDataDependencyAsset -= OnReadDataDependencyAsset;
            }

            base._ExitTree();
        }

        /// <summary>
        /// 确保二进制流缓存分配足够大小的内存并缓存。
        /// </summary>
        /// <param name="ensureSize">要确保二进制流缓存分配内存的大小。</param>
        public void EnsureCachedBytesSize(int ensureSize)
        {
            m_ConfigManager.EnsureCachedBytesSize(ensureSize);
        }

        /// <summary>
        /// 释放缓存的二进制流。
        /// </summary>
        public void FreeCachedBytes()
        {
            m_ConfigManager.FreeCachedBytes();
        }

        /// <summary>
        /// 读取全局配置。
        /// </summary>
        /// <param name="configAssetName">全局配置资源名称。</param>
        public void ReadData(string configAssetName)
        {
            m_ConfigManager.ReadData(configAssetName);
        }

        /// <summary>
        /// 读取全局配置。
        /// </summary>
        /// <param name="configAssetName">全局配置资源名称。</param>
        /// <param name="priority">加载全局配置资源的优先级。</param>
        public void ReadData(string configAssetName, int priority)
        {
            m_ConfigManager.ReadData(configAssetName, priority);
        }

        /// <summary>
        /// 读取全局配置。
        /// </summary>
        /// <param name="configAssetName">全局配置资源名称。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void ReadData(string configAssetName, object userData)
        {
            m_ConfigManager.ReadData(configAssetName, userData);
        }

        /// <summary>
        /// 读取全局配置。
        /// </summary>
        /// <param name="configAssetName">全局配置资源名称。</param>
        /// <param name="priority">加载全局配置资源的优先级。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void ReadData(string configAssetName, int priority, object userData)
        {
            m_ConfigManager.ReadData(configAssetName, priority, userData);
        }

        /// <summary>
        /// 按路径读取全局配置（Godot 追加：不经过资源系统，直接用 <c>FileAccess</c> 读文件）。
        /// </summary>
        /// <param name="configFilePath">全局配置文件路径（<c>res://</c>、<c>user://</c> 或绝对路径）。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否读取全局配置成功。</returns>
        public bool ReadDataFromFile(string configFilePath, object userData = null)
        {
            if (m_ConfigHelper == null)
            {
                Log.Error("Config helper is invalid.");
                return false;
            }

            return m_ConfigHelper.ReadDataFromFile(m_ConfigManager, configFilePath, userData);
        }

        /// <summary>
        /// 解析全局配置。
        /// </summary>
        /// <param name="configString">要解析的全局配置字符串。</param>
        /// <returns>是否解析全局配置成功。</returns>
        public bool ParseData(string configString)
        {
            return m_ConfigManager.ParseData(configString);
        }

        /// <summary>
        /// 解析全局配置。
        /// </summary>
        /// <param name="configString">要解析的全局配置字符串。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否解析全局配置成功。</returns>
        public bool ParseData(string configString, object userData)
        {
            return m_ConfigManager.ParseData(configString, userData);
        }

        /// <summary>
        /// 解析全局配置。
        /// </summary>
        /// <param name="configBytes">要解析的全局配置二进制流。</param>
        /// <returns>是否解析全局配置成功。</returns>
        public bool ParseData(byte[] configBytes)
        {
            return m_ConfigManager.ParseData(configBytes);
        }

        /// <summary>
        /// 解析全局配置。
        /// </summary>
        /// <param name="configBytes">要解析的全局配置二进制流。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否解析全局配置成功。</returns>
        public bool ParseData(byte[] configBytes, object userData)
        {
            return m_ConfigManager.ParseData(configBytes, userData);
        }

        /// <summary>
        /// 解析全局配置。
        /// </summary>
        /// <param name="configBytes">要解析的全局配置二进制流。</param>
        /// <param name="startIndex">全局配置二进制流的起始位置。</param>
        /// <param name="length">全局配置二进制流的长度。</param>
        /// <returns>是否解析全局配置成功。</returns>
        public bool ParseData(byte[] configBytes, int startIndex, int length)
        {
            return m_ConfigManager.ParseData(configBytes, startIndex, length);
        }

        /// <summary>
        /// 解析全局配置。
        /// </summary>
        /// <param name="configBytes">要解析的全局配置二进制流。</param>
        /// <param name="startIndex">全局配置二进制流的起始位置。</param>
        /// <param name="length">全局配置二进制流的长度。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否解析全局配置成功。</returns>
        public bool ParseData(byte[] configBytes, int startIndex, int length, object userData)
        {
            return m_ConfigManager.ParseData(configBytes, startIndex, length, userData);
        }

        /// <summary>
        /// 检查是否存在指定全局配置项。
        /// </summary>
        /// <param name="configName">要检查全局配置项的名称。</param>
        /// <returns>指定的全局配置项是否存在。</returns>
        public bool HasConfig(string configName)
        {
            return m_ConfigManager.HasConfig(configName);
        }

        /// <summary>
        /// 从指定全局配置项中读取布尔值。
        /// </summary>
        /// <param name="configName">要获取全局配置项的名称。</param>
        /// <returns>读取的布尔值。</returns>
        public bool GetBool(string configName)
        {
            return m_ConfigManager.GetBool(configName);
        }

        /// <summary>
        /// 从指定全局配置项中读取布尔值。
        /// </summary>
        /// <param name="configName">要获取全局配置项的名称。</param>
        /// <param name="defaultValue">当指定的全局配置项不存在时，返回此默认值。</param>
        /// <returns>读取的布尔值。</returns>
        public bool GetBool(string configName, bool defaultValue)
        {
            return m_ConfigManager.GetBool(configName, defaultValue);
        }

        /// <summary>
        /// 从指定全局配置项中读取整数值。
        /// </summary>
        /// <param name="configName">要获取全局配置项的名称。</param>
        /// <returns>读取的整数值。</returns>
        public int GetInt(string configName)
        {
            return m_ConfigManager.GetInt(configName);
        }

        /// <summary>
        /// 从指定全局配置项中读取整数值。
        /// </summary>
        /// <param name="configName">要获取全局配置项的名称。</param>
        /// <param name="defaultValue">当指定的全局配置项不存在时，返回此默认值。</param>
        /// <returns>读取的整数值。</returns>
        public int GetInt(string configName, int defaultValue)
        {
            return m_ConfigManager.GetInt(configName, defaultValue);
        }

        /// <summary>
        /// 从指定全局配置项中读取浮点数值。
        /// </summary>
        /// <param name="configName">要获取全局配置项的名称。</param>
        /// <returns>读取的浮点数值。</returns>
        public float GetFloat(string configName)
        {
            return m_ConfigManager.GetFloat(configName);
        }

        /// <summary>
        /// 从指定全局配置项中读取浮点数值。
        /// </summary>
        /// <param name="configName">要获取全局配置项的名称。</param>
        /// <param name="defaultValue">当指定的全局配置项不存在时，返回此默认值。</param>
        /// <returns>读取的浮点数值。</returns>
        public float GetFloat(string configName, float defaultValue)
        {
            return m_ConfigManager.GetFloat(configName, defaultValue);
        }

        /// <summary>
        /// 从指定全局配置项中读取字符串值。
        /// </summary>
        /// <param name="configName">要获取全局配置项的名称。</param>
        /// <returns>读取的字符串值。</returns>
        public string GetString(string configName)
        {
            return m_ConfigManager.GetString(configName);
        }

        /// <summary>
        /// 从指定全局配置项中读取字符串值。
        /// </summary>
        /// <param name="configName">要获取全局配置项的名称。</param>
        /// <param name="defaultValue">当指定的全局配置项不存在时，返回此默认值。</param>
        /// <returns>读取的字符串值。</returns>
        public string GetString(string configName, string defaultValue)
        {
            return m_ConfigManager.GetString(configName, defaultValue);
        }

        /// <summary>
        /// 增加指定全局配置项。
        /// </summary>
        /// <param name="configName">要增加全局配置项的名称。</param>
        /// <param name="configValue">全局配置项的值。</param>
        /// <returns>是否增加全局配置项成功。</returns>
        public bool AddConfig(string configName, string configValue)
        {
            return m_ConfigManager.AddConfig(configName, configValue);
        }

        /// <summary>
        /// 增加指定全局配置项。
        /// </summary>
        /// <param name="configName">要增加全局配置项的名称。</param>
        /// <param name="boolValue">全局配置项布尔值。</param>
        /// <param name="intValue">全局配置项整数值。</param>
        /// <param name="floatValue">全局配置项浮点数值。</param>
        /// <param name="stringValue">全局配置项字符串值。</param>
        /// <returns>是否增加全局配置项成功。</returns>
        public bool AddConfig(string configName, bool boolValue, int intValue, float floatValue, string stringValue)
        {
            return m_ConfigManager.AddConfig(configName, boolValue, intValue, floatValue, stringValue);
        }

        /// <summary>
        /// 移除指定全局配置项。
        /// </summary>
        /// <param name="configName">要移除全局配置项的名称。</param>
        /// <returns>是否移除全局配置项成功。</returns>
        public bool RemoveConfig(string configName)
        {
            return m_ConfigManager.RemoveConfig(configName);
        }

        /// <summary>
        /// 清空所有全局配置项。
        /// </summary>
        public void RemoveAllConfigs()
        {
            m_ConfigManager.RemoveAllConfigs();
        }

        /// <summary>
        /// 创建（或复用）配置辅助器，并挂到本组件下。
        /// </summary>
        /// <typeparam name="T">辅助器类型。</typeparam>
        /// <param name="helperTypeName">辅助器类型名称。</param>
        /// <param name="customHelper">自定义辅助器实例。</param>
        /// <param name="helperName">挂到场景树后的节点名。</param>
        /// <returns>辅助器。</returns>
        /// <remarks>
        /// 上游用 <c>Helper.CreateHelper</c>；Godot 版不需要“反射 + new GameObject + AddComponent”，
        /// 直接反射构造（辅助器是 <see cref="Node"/> 子类，有无参构造函数）再 <c>AddChild</c> 即可。
        /// </remarks>
        private T CreateHelper<T>(string helperTypeName, T customHelper, string helperName) where T : Node
        {
            T helper = customHelper;
            if (helper == null)
            {
                if (string.IsNullOrEmpty(helperTypeName))
                {
                    Log.Error("Helper type name is invalid.");
                    return null;
                }

                Type helperType = Utility.Assembly.GetType(helperTypeName);
                if (helperType == null)
                {
                    Log.Error("Can not find helper type '{0}'.", helperTypeName);
                    return null;
                }

                helper = Activator.CreateInstance(helperType) as T;
                if (helper == null)
                {
                    Log.Error("Can not create helper instance '{0}'.", helperTypeName);
                    return null;
                }
            }

            helper.Name = helperName;
            if (helper.GetParent() == null)
            {
                AddChild(helper);
            }

            return helper;
        }

        private EventComponent GetEventComponent()
        {
            if (m_EventComponent == null)
            {
                m_EventComponent = GameEntry.GetComponent<EventComponent>();
            }

            return m_EventComponent;
        }

        private void OnReadDataSuccess(object sender, ReadDataSuccessEventArgs e)
        {
            LoadConfigSuccessEventArgs loadConfigSuccessEventArgs = LoadConfigSuccessEventArgs.Create(e);
            LoadConfigSuccess?.Invoke(this, loadConfigSuccessEventArgs);

            EventComponent eventComponent = GetEventComponent();
            if (eventComponent != null)
            {
                // 事件池分发后会用引用池回收该参数对象，所以这里不能再持有它。
                eventComponent.Fire(this, loadConfigSuccessEventArgs);
            }
            else
            {
                ReferencePool.Release(loadConfigSuccessEventArgs);
            }
        }

        private void OnReadDataFailure(object sender, ReadDataFailureEventArgs e)
        {
            Log.Warning("Load config failure, asset name '{0}', error message '{1}'.", e.DataAssetName, e.ErrorMessage);

            LoadConfigFailureEventArgs loadConfigFailureEventArgs = LoadConfigFailureEventArgs.Create(e);
            LoadConfigFailure?.Invoke(this, loadConfigFailureEventArgs);

            EventComponent eventComponent = GetEventComponent();
            if (eventComponent != null)
            {
                eventComponent.Fire(this, loadConfigFailureEventArgs);
            }
            else
            {
                ReferencePool.Release(loadConfigFailureEventArgs);
            }
        }

        private void OnReadDataUpdate(object sender, ReadDataUpdateEventArgs e)
        {
            LoadConfigUpdateEventArgs loadConfigUpdateEventArgs = LoadConfigUpdateEventArgs.Create(e);
            LoadConfigUpdate?.Invoke(this, loadConfigUpdateEventArgs);

            EventComponent eventComponent = GetEventComponent();
            if (eventComponent != null)
            {
                eventComponent.Fire(this, loadConfigUpdateEventArgs);
            }
            else
            {
                ReferencePool.Release(loadConfigUpdateEventArgs);
            }
        }

        private void OnReadDataDependencyAsset(object sender, ReadDataDependencyAssetEventArgs e)
        {
            LoadConfigDependencyAssetEventArgs loadConfigDependencyAssetEventArgs = LoadConfigDependencyAssetEventArgs.Create(e);
            LoadConfigDependencyAsset?.Invoke(this, loadConfigDependencyAssetEventArgs);

            EventComponent eventComponent = GetEventComponent();
            if (eventComponent != null)
            {
                eventComponent.Fire(this, loadConfigDependencyAssetEventArgs);
            }
            else
            {
                ReferencePool.Release(loadConfigDependencyAssetEventArgs);
            }
        }
    }
}
