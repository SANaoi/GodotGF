//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.DataTable;
using GameFramework.Resource;
using Godot;
using System;
using System.Collections.Generic;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 数据表组件。
    /// </summary>
    /// <remarks>
    /// 生命周期与 <see cref="ConfigComponent"/> 相同：<c>Awake</c> → <see cref="OnGameFrameworkComponentInit"/>，
    /// <c>Start</c> → <see cref="Godot.Node._Ready"/> 中 <c>base._Ready()</c> 之后的部分。
    /// <para>
    /// 数据表的“行类型”是游戏侧的 <c>DRxxx</c>（继承 <see cref="DataRowBase"/>），
    /// 组件本身不关心具体列，只负责建表、读表、销毁表并把加载事件转发出去。
    /// </para>
    /// </remarks>
    public partial class DataTableComponent : GameFrameworkComponent
    {
        private const int DefaultPriority = 0;

        private IDataTableManager m_DataTableManager = null;
        private EventComponent m_EventComponent = null;
        private DataTableHelperBase m_DataTableHelper = null;

        [ExportGroup("Events")]
        [Export]
        protected bool m_EnableLoadDataTableUpdateEvent = false;

        [Export]
        protected bool m_EnableLoadDataTableDependencyAssetEvent = false;

        [ExportGroup("Helper")]
        [Export]
        protected string m_DataTableHelperTypeName = "GodotGameFramework.Runtime.DefaultDataTableHelper";

        [Export]
        protected DataTableHelperBase m_CustomDataTableHelper = null;

        [Export]
        protected int m_CachedBytesSize = 0;

        /// <summary>以强类型方式设置数据表辅助器（必须在第一次 <c>_Ready</c> 之前调用）。</summary>
        public void SetDataTableHelper<THelper>() where THelper : DataTableHelperBase
        {
            m_DataTableHelperTypeName = typeof(THelper).FullName;
        }

        /// <summary>
        /// 读取数据表成功事件（Godot 惯用出口）。
        /// </summary>
        public event EventHandler<LoadDataTableSuccessEventArgs> LoadDataTableSuccess;

        /// <summary>
        /// 读取数据表失败事件（Godot 惯用出口）。
        /// </summary>
        public event EventHandler<LoadDataTableFailureEventArgs> LoadDataTableFailure;

        /// <summary>
        /// 读取数据表更新事件（Godot 惯用出口）。
        /// </summary>
        public event EventHandler<LoadDataTableUpdateEventArgs> LoadDataTableUpdate;

        /// <summary>
        /// 读取数据表时加载依赖资源事件（Godot 惯用出口）。
        /// </summary>
        public event EventHandler<LoadDataTableDependencyAssetEventArgs> LoadDataTableDependencyAsset;

        /// <summary>
        /// 获取数据表数量。
        /// </summary>
        public int Count
        {
            get
            {
                return m_DataTableManager != null ? m_DataTableManager.Count : 0;
            }
        }

        /// <summary>
        /// 获取缓冲二进制流的大小。
        /// </summary>
        public int CachedBytesSize
        {
            get
            {
                return m_DataTableManager != null ? m_DataTableManager.CachedBytesSize : 0;
            }
        }

        /// <summary>
        /// 获取当前使用的数据表辅助器。
        /// </summary>
        public DataTableHelperBase DataTableHelper
        {
            get
            {
                return m_DataTableHelper;
            }
        }

        /// <summary>
        /// 游戏框架组件初始化（等价上游 <c>Awake()</c>）。
        /// </summary>
        protected override void OnGameFrameworkComponentInit()
        {
            m_DataTableManager = GameFrameworkEntry.GetModule<IDataTableManager>();
            if (m_DataTableManager == null)
            {
                Log.Fatal("Data table manager is invalid.");
            }
        }

        /// <inheritdoc/>
        public override void _Ready()
        {
            base._Ready();

            // 以下等价上游 Start()。
            if (m_DataTableManager == null)
            {
                return;
            }

            IResourceManager resourceManager = ResourceAccess.GetResourceManager();
            if (resourceManager != null)
            {
                m_DataTableManager.SetResourceManager(resourceManager);
            }
            else
            {
                Log.Warning("Resource manager is invalid, data table reading from assets will not work.");
            }

            m_DataTableHelper = CreateHelper(m_DataTableHelperTypeName, m_CustomDataTableHelper, "Data Table Helper");
            if (m_DataTableHelper == null)
            {
                Log.Error("Can not create data table helper.");
                return;
            }

            m_DataTableManager.SetDataProviderHelper(m_DataTableHelper);
            m_DataTableManager.SetDataTableHelper(m_DataTableHelper);
            if (m_CachedBytesSize > 0)
            {
                EnsureCachedBytesSize(m_CachedBytesSize);
            }
        }

        /// <summary>
        /// 确保二进制流缓存分配足够大小的内存并缓存。
        /// </summary>
        /// <param name="ensureSize">要确保二进制流缓存分配内存的大小。</param>
        public void EnsureCachedBytesSize(int ensureSize)
        {
            m_DataTableManager.EnsureCachedBytesSize(ensureSize);
        }

        /// <summary>
        /// 释放缓存的二进制流。
        /// </summary>
        public void FreeCachedBytes()
        {
            m_DataTableManager.FreeCachedBytes();
        }

        /// <summary>
        /// 是否存在数据表。
        /// </summary>
        /// <typeparam name="T">数据表行的类型。</typeparam>
        /// <returns>是否存在数据表。</returns>
        public bool HasDataTable<T>() where T : IDataRow
        {
            return m_DataTableManager.HasDataTable<T>();
        }

        /// <summary>
        /// 是否存在数据表。
        /// </summary>
        /// <param name="dataRowType">数据表行的类型。</param>
        /// <returns>是否存在数据表。</returns>
        public bool HasDataTable(Type dataRowType)
        {
            return m_DataTableManager.HasDataTable(dataRowType);
        }

        /// <summary>
        /// 是否存在数据表。
        /// </summary>
        /// <typeparam name="T">数据表行的类型。</typeparam>
        /// <param name="name">数据表名称。</param>
        /// <returns>是否存在数据表。</returns>
        public bool HasDataTable<T>(string name) where T : IDataRow
        {
            return m_DataTableManager.HasDataTable<T>(name);
        }

        /// <summary>
        /// 是否存在数据表。
        /// </summary>
        /// <param name="dataRowType">数据表行的类型。</param>
        /// <param name="name">数据表名称。</param>
        /// <returns>是否存在数据表。</returns>
        public bool HasDataTable(Type dataRowType, string name)
        {
            return m_DataTableManager.HasDataTable(dataRowType, name);
        }

        /// <summary>
        /// 获取数据表。
        /// </summary>
        /// <typeparam name="T">数据表行的类型。</typeparam>
        /// <returns>要获取的数据表。</returns>
        public IDataTable<T> GetDataTable<T>() where T : IDataRow
        {
            return m_DataTableManager.GetDataTable<T>();
        }

        /// <summary>
        /// 获取数据表。
        /// </summary>
        /// <param name="dataRowType">数据表行的类型。</param>
        /// <returns>要获取的数据表。</returns>
        public DataTableBase GetDataTable(Type dataRowType)
        {
            return m_DataTableManager.GetDataTable(dataRowType);
        }

        /// <summary>
        /// 获取数据表。
        /// </summary>
        /// <typeparam name="T">数据表行的类型。</typeparam>
        /// <param name="name">数据表名称。</param>
        /// <returns>要获取的数据表。</returns>
        public IDataTable<T> GetDataTable<T>(string name) where T : IDataRow
        {
            return m_DataTableManager.GetDataTable<T>(name);
        }

        /// <summary>
        /// 获取数据表。
        /// </summary>
        /// <param name="dataRowType">数据表行的类型。</param>
        /// <param name="name">数据表名称。</param>
        /// <returns>要获取的数据表。</returns>
        public DataTableBase GetDataTable(Type dataRowType, string name)
        {
            return m_DataTableManager.GetDataTable(dataRowType, name);
        }

        /// <summary>
        /// 获取所有数据表。
        /// </summary>
        /// <returns>所有数据表。</returns>
        public DataTableBase[] GetAllDataTables()
        {
            return m_DataTableManager.GetAllDataTables();
        }

        /// <summary>
        /// 获取所有数据表。
        /// </summary>
        /// <param name="results">所有数据表。</param>
        public void GetAllDataTables(List<DataTableBase> results)
        {
            m_DataTableManager.GetAllDataTables(results);
        }

        /// <summary>
        /// 创建数据表。
        /// </summary>
        /// <typeparam name="T">数据表行的类型。</typeparam>
        /// <returns>要创建的数据表。</returns>
        public IDataTable<T> CreateDataTable<T>() where T : class, IDataRow, new()
        {
            return CreateDataTable<T>(null);
        }

        /// <summary>
        /// 创建数据表。
        /// </summary>
        /// <param name="dataRowType">数据表行的类型。</param>
        /// <returns>要创建的数据表。</returns>
        public DataTableBase CreateDataTable(Type dataRowType)
        {
            return CreateDataTable(dataRowType, null);
        }

        /// <summary>
        /// 创建数据表。
        /// </summary>
        /// <typeparam name="T">数据表行的类型。</typeparam>
        /// <param name="name">数据表名称。</param>
        /// <returns>要创建的数据表。</returns>
        public IDataTable<T> CreateDataTable<T>(string name) where T : class, IDataRow, new()
        {
            IDataTable<T> dataTable = m_DataTableManager.CreateDataTable<T>(name);
            DataTableBase dataTableBase = (DataTableBase)dataTable;
            dataTableBase.ReadDataSuccess += OnReadDataSuccess;
            dataTableBase.ReadDataFailure += OnReadDataFailure;

            if (m_EnableLoadDataTableUpdateEvent)
            {
                dataTableBase.ReadDataUpdate += OnReadDataUpdate;
            }

            if (m_EnableLoadDataTableDependencyAssetEvent)
            {
                dataTableBase.ReadDataDependencyAsset += OnReadDataDependencyAsset;
            }

            return dataTable;
        }

        /// <summary>
        /// 创建数据表。
        /// </summary>
        /// <param name="dataRowType">数据表行的类型。</param>
        /// <param name="name">数据表名称。</param>
        /// <returns>要创建的数据表。</returns>
        public DataTableBase CreateDataTable(Type dataRowType, string name)
        {
            DataTableBase dataTable = m_DataTableManager.CreateDataTable(dataRowType, name);
            dataTable.ReadDataSuccess += OnReadDataSuccess;
            dataTable.ReadDataFailure += OnReadDataFailure;

            if (m_EnableLoadDataTableUpdateEvent)
            {
                dataTable.ReadDataUpdate += OnReadDataUpdate;
            }

            if (m_EnableLoadDataTableDependencyAssetEvent)
            {
                dataTable.ReadDataDependencyAsset += OnReadDataDependencyAsset;
            }

            return dataTable;
        }

        /// <summary>
        /// 按路径读取数据表（Godot 追加：不经过资源系统，直接用 <c>FileAccess</c> 读文件）。
        /// </summary>
        /// <param name="dataTable">数据表。</param>
        /// <param name="dataTableFilePath">数据表文件路径。</param>
        /// <param name="userData">用户自定义数据。</param>
        /// <returns>是否读取数据表成功。</returns>
        public bool ReadDataFromFile(DataTableBase dataTable, string dataTableFilePath, object userData = null)
        {
            if (m_DataTableHelper == null)
            {
                Log.Error("Data table helper is invalid.");
                return false;
            }

            return m_DataTableHelper.ReadDataFromFile(dataTable, dataTableFilePath, userData);
        }

        /// <summary>
        /// 销毁数据表。
        /// </summary>
        /// <typeparam name="T">数据表行的类型。</typeparam>
        /// <returns>是否销毁数据表成功。</returns>
        public bool DestroyDataTable<T>() where T : IDataRow
        {
            return m_DataTableManager.DestroyDataTable<T>();
        }

        /// <summary>
        /// 销毁数据表。
        /// </summary>
        /// <param name="dataRowType">数据表行的类型。</param>
        /// <returns>是否销毁数据表成功。</returns>
        public bool DestroyDataTable(Type dataRowType)
        {
            return m_DataTableManager.DestroyDataTable(dataRowType);
        }

        /// <summary>
        /// 销毁数据表。
        /// </summary>
        /// <typeparam name="T">数据表行的类型。</typeparam>
        /// <param name="name">数据表名称。</param>
        /// <returns>是否销毁数据表成功。</returns>
        public bool DestroyDataTable<T>(string name) where T : IDataRow
        {
            return m_DataTableManager.DestroyDataTable<T>(name);
        }

        /// <summary>
        /// 销毁数据表。
        /// </summary>
        /// <param name="dataRowType">数据表行的类型。</param>
        /// <param name="name">数据表名称。</param>
        /// <returns>是否销毁数据表成功。</returns>
        public bool DestroyDataTable(Type dataRowType, string name)
        {
            return m_DataTableManager.DestroyDataTable(dataRowType, name);
        }

        /// <summary>
        /// 销毁数据表。
        /// </summary>
        /// <typeparam name="T">数据表行的类型。</typeparam>
        /// <param name="dataTable">要销毁的数据表。</param>
        /// <returns>是否销毁数据表成功。</returns>
        public bool DestroyDataTable<T>(IDataTable<T> dataTable) where T : IDataRow
        {
            return m_DataTableManager.DestroyDataTable(dataTable);
        }

        /// <summary>
        /// 销毁数据表。
        /// </summary>
        /// <param name="dataTable">要销毁的数据表。</param>
        /// <returns>是否销毁数据表成功。</returns>
        public bool DestroyDataTable(DataTableBase dataTable)
        {
            return m_DataTableManager.DestroyDataTable(dataTable);
        }

        /// <summary>
        /// 创建（或复用）数据表辅助器，并挂到本组件下。
        /// </summary>
        /// <typeparam name="T">辅助器类型。</typeparam>
        /// <param name="helperTypeName">辅助器类型名称。</param>
        /// <param name="customHelper">自定义辅助器实例。</param>
        /// <param name="helperName">挂到场景树后的节点名。</param>
        /// <returns>辅助器。</returns>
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
            LoadDataTableSuccessEventArgs loadDataTableSuccessEventArgs = LoadDataTableSuccessEventArgs.Create(e);
            LoadDataTableSuccess?.Invoke(this, loadDataTableSuccessEventArgs);

            EventComponent eventComponent = GetEventComponent();
            if (eventComponent != null)
            {
                eventComponent.Fire(this, loadDataTableSuccessEventArgs);
            }
            else
            {
                ReferencePool.Release(loadDataTableSuccessEventArgs);
            }
        }

        private void OnReadDataFailure(object sender, ReadDataFailureEventArgs e)
        {
            Log.Warning("Load data table failure, asset name '{0}', error message '{1}'.", e.DataAssetName, e.ErrorMessage);

            LoadDataTableFailureEventArgs loadDataTableFailureEventArgs = LoadDataTableFailureEventArgs.Create(e);
            LoadDataTableFailure?.Invoke(this, loadDataTableFailureEventArgs);

            EventComponent eventComponent = GetEventComponent();
            if (eventComponent != null)
            {
                eventComponent.Fire(this, loadDataTableFailureEventArgs);
            }
            else
            {
                ReferencePool.Release(loadDataTableFailureEventArgs);
            }
        }

        private void OnReadDataUpdate(object sender, ReadDataUpdateEventArgs e)
        {
            LoadDataTableUpdateEventArgs loadDataTableUpdateEventArgs = LoadDataTableUpdateEventArgs.Create(e);
            LoadDataTableUpdate?.Invoke(this, loadDataTableUpdateEventArgs);

            EventComponent eventComponent = GetEventComponent();
            if (eventComponent != null)
            {
                eventComponent.Fire(this, loadDataTableUpdateEventArgs);
            }
            else
            {
                ReferencePool.Release(loadDataTableUpdateEventArgs);
            }
        }

        private void OnReadDataDependencyAsset(object sender, ReadDataDependencyAssetEventArgs e)
        {
            LoadDataTableDependencyAssetEventArgs loadDataTableDependencyAssetEventArgs = LoadDataTableDependencyAssetEventArgs.Create(e);
            LoadDataTableDependencyAsset?.Invoke(this, loadDataTableDependencyAssetEventArgs);

            EventComponent eventComponent = GetEventComponent();
            if (eventComponent != null)
            {
                eventComponent.Fire(this, loadDataTableDependencyAssetEventArgs);
            }
            else
            {
                ReferencePool.Release(loadDataTableDependencyAssetEventArgs);
            }
        }
    }
}
