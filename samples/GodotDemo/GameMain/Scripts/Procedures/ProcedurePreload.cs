using GameFramework;
using GameFramework.DataTable;
using GameFramework.Fsm;
using GameFramework.Localization;
using GameFramework.Procedure;
using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>等待资源清单初始化，预加载公共数据表与默认语言字典，完成后进入主菜单。</summary>
    public sealed class ProcedurePreload : ProcedureBaseEx
    {
        private bool m_ReportedTimeout;
        private bool m_SceneTransitionStarted;

        protected override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);
            m_ReportedTimeout = false;
            m_SceneTransitionStarted = false;
            Log.Info("PROCEDURE Preload: waiting resource manifest");
        }

        protected override void OnUpdate(IFsm<IProcedureManager> procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);
            if (GameEntry.Resource != null && GameEntry.Resource.Initialized && !m_SceneTransitionStarted)
            {
                PreloadGameData();
                Log.Info("PROCEDURE Preload done: ready=True elapsed={0:0.###}s", ElapsedSeconds);
                m_SceneTransitionStarted = true;
                ProcedureSceneTransition.Request(
                    dataNode: GameEntry.DataNode,
                    sceneAssetName: AssetUtility.GetSceneAsset("Menu"),
                    nextProcedure: ProcedureSceneTransition.Menu,
                    requestingProcedureType: GetType());
                ChangeTo<ProcedureChangeScene>(procedureOwner);
                return;
            }

            if (!m_ReportedTimeout && ElapsedSeconds >= 5f)
            {
                m_ReportedTimeout = true;
                Log.Error("PROCEDURE Preload is still waiting after {0:0} seconds. Check resource_manifest.json and the resource log.", ElapsedSeconds);
            }
        }

        private static void PreloadGameData()
        {
            // 1. 预加载公共数据表（物品表、界面配置表）
            IDataTable<DRItem> itemTable = GameEntry.DataTable?.LoadDataTableFromFile<DRItem>("Item");
            DRItem envelope = itemTable?.GetDataRow(5000);
            if (envelope != null)
            {
                Log.Info("物品数据表加载完成：Id={0} NameKey={1} Icon={2}",
                    envelope.Id, envelope.NameKey, envelope.IconAsset);
            }

            IDataTable<DRUIForm> uiFormTable = GameEntry.DataTable?.LoadDataTableFromFile<DRUIForm>("UIForm");
            if (uiFormTable != null)
            {
                Log.Info("界面配置表加载完成：{0} 条记录", uiFormTable.Count);
            }

            // 2. 预加载默认语言字典
            LocalizationComponent localization = GameEntry.Localization;
            if (localization != null)
            {
                Language target = GameExtensions.ResolveSupportedLanguage(OS.GetLocale());
                if (localization.Language == target)
                {
                    localization.LoadLanguageDictionary(target);
                }
                else
                {
                    // SetLanguage 会触发 Bootstrap.OnLanguageChanged 自动加载对应字典
                    localization.SetLanguage(target);
                }
            }
        }
    }
}
