//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
//------------------------------------------------------------

using System;
using GameFramework;
using GameFramework.DataTable;
using GameFramework.Localization;
using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>
    /// 面向业务层的组件便捷扩展（Entity / DataTable / Localization / UI）。
    /// </summary>
    public static class GameExtensions
    {
        private static int s_SerialId = 10000;

        /// <summary>生成递增的实体序列编号。</summary>
        public static int GenerateEntitySerialId(this EntityComponent entityComponent)
        {
            return ++s_SerialId;
        }

        /// <summary>自动分配编号并显示实体，返回生成的实体 Id。</summary>
        public static int ShowEntity<TLogic>(
            this EntityComponent entityComponent,
            string assetName,
            string entityGroupName,
            object userData = null) where TLogic : EntityLogic
        {
            int entityId = entityComponent.GenerateEntitySerialId();
            entityComponent.ShowEntity<TLogic>(entityId, assetName, entityGroupName, userData);
            return entityId;
        }

        /// <summary>幂等加载二进制数据表并返回强类型表接口。</summary>
        public static IDataTable<TRow> LoadDataTableFromFile<TRow>(
            this DataTableComponent dataTableComponent,
            string dataTableName,
            string filePath = null) where TRow : class, IDataRow, new()
        {
            if (dataTableComponent == null)
            {
                return null;
            }

            if (dataTableComponent.HasDataTable<TRow>(dataTableName))
            {
                IDataTable<TRow> existing = dataTableComponent.GetDataTable<TRow>(dataTableName);
                if (existing != null && existing.Count > 0)
                {
                    return existing;
                }
            }

            DataTableBase table = dataTableComponent.HasDataTable<TRow>(dataTableName)
                ? dataTableComponent.GetDataTable(typeof(TRow), dataTableName)
                : dataTableComponent.CreateDataTable(typeof(TRow), dataTableName);

            string resolvedPath = string.IsNullOrEmpty(filePath)
                ? AssetUtility.GetDataTableFilePath(dataTableName)
                : filePath;

            if (!dataTableComponent.ReadDataFromFile(table, resolvedPath))
            {
                Log.Error("读取数据表 '{0}' 失败：{1}", dataTableName, resolvedPath);
                return null;
            }

            return dataTableComponent.GetDataTable<TRow>(dataTableName);
        }

        /// <summary>根据 Godot 系统 locale 推断本项目支持的语言。</summary>
        public static Language ResolveSupportedLanguage(string locale)
        {
            string normalized = (locale ?? string.Empty).ToLowerInvariant();
            if (normalized.StartsWith("ja", StringComparison.Ordinal))
            {
                return Language.Japanese;
            }

            if (normalized.StartsWith("en", StringComparison.Ordinal))
            {
                return Language.English;
            }

            return Language.ChineseSimplified;
        }

        /// <summary>加载指定语种的 XML 字典并清空旧字典内容。</summary>
        public static bool LoadLanguageDictionary(
            this LocalizationComponent localization,
            Language language,
            string dictionaryName = "Default")
        {
            if (localization == null)
            {
                return false;
            }

            Language target = language == Language.Japanese || language == Language.English
                ? language
                : Language.ChineseSimplified;

            string path = AssetUtility.GetDictionaryFilePath(target, dictionaryName);
            localization.RemoveAllRawStrings();
            bool ok = localization.ReadDataFromFile(path);
            if (!ok)
            {
                Log.Warning("加载字典失败：{0}", path);
            }

            return ok;
        }

        /// <summary>安全读取本地化文本，找不到键时返回兜底文案。</summary>
        public static string GetStringOrFallback(this LocalizationComponent localization, string key, string fallback)
        {
            if (localization == null || string.IsNullOrEmpty(key))
            {
                return fallback;
            }

            try
            {
                string value = localization.GetString(key);
                return string.IsNullOrEmpty(value) || value == key || value.StartsWith("<NoKey>", StringComparison.Ordinal)
                    ? fallback
                    : value;
            }
            catch (GameFrameworkException)
            {
                return fallback;
            }
        }

        /// <summary>按 UIForm 配置表枚举检查界面是否已打开。</summary>
        public static bool HasUIForm(this UIComponent uiComponent, UIFormId uiFormId)
        {
            return HasUIForm(uiComponent, (int)uiFormId);
        }

        /// <summary>按 UIForm 配置表编号检查界面是否已打开。</summary>
        public static bool HasUIForm(this UIComponent uiComponent, int uiFormId)
        {
            DRUIForm row = GetUIFormRow(uiFormId);
            if (uiComponent == null || row == null)
            {
                return false;
            }

            return uiComponent.HasUIForm(AssetUtility.GetUIFormAsset(row.AssetName));
        }

        /// <summary>按 UIForm 配置表枚举获取已打开的界面逻辑。</summary>
        public static TLogic GetUIFormLogic<TLogic>(this UIComponent uiComponent, UIFormId uiFormId) where TLogic : UIFormLogic
        {
            DRUIForm row = GetUIFormRow((int)uiFormId);
            if (uiComponent == null || row == null)
            {
                return null;
            }

            UIForm form = uiComponent.GetUIForm(AssetUtility.GetUIFormAsset(row.AssetName));
            return form?.Logic as TLogic;
        }

        /// <summary>按 UIForm 配置表枚举打开界面（自动读取资源名、UI 组、多实例限制与覆盖暂停策略）。</summary>
        public static int? OpenUIForm(this UIComponent uiComponent, UIFormId uiFormId, object userData = null)
        {
            return OpenUIForm(uiComponent, (int)uiFormId, userData);
        }

        /// <summary>按 UIForm 配置表编号打开界面（自动读取资源名、UI 组、多实例限制与覆盖暂停策略）。</summary>
        public static int? OpenUIForm(this UIComponent uiComponent, int uiFormId, object userData = null)
        {
            if (uiComponent == null)
            {
                return null;
            }

            DRUIForm row = GetUIFormRow(uiFormId);
            if (row == null)
            {
                Log.Warning("Can not find UI form '{0}' in UIForm data table.", uiFormId);
                return null;
            }

            string assetName = AssetUtility.GetUIFormAsset(row.AssetName);
            if (!row.AllowMultiInstance)
            {
                if (uiComponent.IsLoadingUIForm(assetName) || uiComponent.HasUIForm(assetName))
                {
                    return null;
                }
            }

            string groupName = string.IsNullOrEmpty(row.UIGroupName) ? "Default" : row.UIGroupName;
            if (!uiComponent.HasUIGroup(groupName))
            {
                uiComponent.AddUIGroup(groupName, 0);
            }

            return uiComponent.OpenUIForm(assetName, groupName, 0, row.PauseCoveredUIForm, userData);
        }

        private static DRUIForm GetUIFormRow(int uiFormId)
        {
            IDataTable<DRUIForm> table = GameEntry.DataTable?.LoadDataTableFromFile<DRUIForm>("UIForm");
            return table?.GetDataRow(uiFormId);
        }
    }
}
