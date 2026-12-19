//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
//------------------------------------------------------------

using System;
using GameFramework;
using GameFramework.DataTable;
using GameFramework.Localization;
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

        /// <summary>按 Entity 配置表与 EntityData 显示实体。</summary>
        public static void ShowEntity(
            this EntityComponent entityComponent,
            Type logicType,
            string entityGroup,
            string assetFolder,
            int priority,
            EntityData data)
        {
            if (entityComponent == null || logicType == null || data == null)
            {
                Log.Warning("ShowEntity arguments are invalid.");
                return;
            }

            IDataTable<DREntity> dtEntity = GameEntry.DataTable?.LoadDataTableFromFile<DREntity>("Entity");
            DREntity drEntity = dtEntity?.GetDataRow(data.TypeId);
            if (drEntity == null)
            {
                Log.Warning("Can not find entity id '{0}' in Entity data table.", data.TypeId);
                return;
            }

            if (!entityComponent.HasEntityGroup(entityGroup))
            {
                entityComponent.AddEntityGroup(entityGroup, 60f, 32, 60f, 0);
            }

            string assetName = AssetUtility.GetEntityAsset(drEntity.AssetName, assetFolder);
            entityComponent.ShowEntity(data.Id, logicType, assetName, entityGroup, priority, data);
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

        /// <summary>按 UIForm 配置表枚举关闭界面。</summary>
        public static void CloseUIForm(this UIComponent uiComponent, UIFormId uiFormId)
        {
            if (uiComponent == null)
            {
                return;
            }

            DRUIForm row = GetUIFormRow((int)uiFormId);
            if (row == null)
            {
                return;
            }

            UIForm form = uiComponent.GetUIForm(AssetUtility.GetUIFormAsset(row.AssetName));
            if (form != null)
            {
                uiComponent.CloseUIForm(form);
            }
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

            string groupName = string.IsNullOrEmpty(row.UIGroupName) ? Constant.UIGroup.Default : row.UIGroupName;
            if (!uiComponent.HasUIGroup(groupName))
            {
                uiComponent.AddUIGroup(groupName, groupName == Constant.UIGroup.Hud ? 0 : 10);
            }

            return uiComponent.OpenUIForm(assetName, groupName, Constant.AssetPriority.UIFormAsset, row.PauseCoveredUIForm, userData);
        }

        /// <summary>按 Scene 配置表枚举获取场景资源名。</summary>
        public static string GetSceneAssetName(SceneId sceneId)
        {
            IDataTable<DRScene> dtScene = GameEntry.DataTable?.LoadDataTableFromFile<DRScene>("Scene");
            DRScene row = dtScene?.GetDataRow((int)sceneId);
            return row != null ? AssetUtility.GetSceneAsset(row.AssetName) : AssetUtility.GetSceneAsset(sceneId.ToString());
        }

        private static DRUIForm GetUIFormRow(int uiFormId)
        {
            IDataTable<DRUIForm> table = GameEntry.DataTable?.LoadDataTableFromFile<DRUIForm>("UIForm");
            return table?.GetDataRow(uiFormId);
        }
    }
}
