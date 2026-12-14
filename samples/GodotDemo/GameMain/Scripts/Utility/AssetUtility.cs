//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
//------------------------------------------------------------

using GameFramework.Localization;

namespace GodotDemo.GameMain
{
    /// <summary>
    /// 资源名与本地路径约定（对应 RE_BA / StarForce 的 AssetUtility）。
    /// 所有场景、实体、界面、数据表与字典的命名规则统一收口到这里。
    /// </summary>
    public static class AssetUtility
    {
        public static string GetSceneAsset(string assetName) => $"Scenes/{assetName}";

        public static string GetEntityAsset(string assetName) => $"Entity/{assetName}";

        public static string GetPlayerAsset(string assetName) => $"Player/{assetName}";

        public static string GetUIFormAsset(string assetName) => $"UI/{assetName}";

        public static string GetDataTableFilePath(string dataTableName, bool fromBytes = true)
            => $"res://GameMain/DataTables/{dataTableName}.{(fromBytes ? "bytes" : "txt")}";

        public static string GetDictionaryFilePath(Language language, string dictionaryName = "Default")
        {
            string folder = language switch
            {
                Language.Japanese => "Japanese",
                Language.English => "English",
                _ => "ChineseSimplified",
            };

            return $"res://GameMain/Localization/{folder}/Dictionaries/{dictionaryName}.xml";
        }
    }
}
