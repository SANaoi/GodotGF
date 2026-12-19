using GameFramework;
using GameFramework.Fsm;
using GameFramework.Localization;
using GameFramework.Procedure;
using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>等待资源清单初始化，批量预加载全部 6 张配置表与默认语言字典，完成后切换到菜单场景。</summary>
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
                    sceneAssetName: GameExtensions.GetSceneAssetName(SceneId.Menu),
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
            if (GameEntry.DataTable != null)
            {
                GameEntry.DataTable.LoadDataTableFromFile<DRScene>("Scene");
                GameEntry.DataTable.LoadDataTableFromFile<DRUIForm>("UIForm");
                GameEntry.DataTable.LoadDataTableFromFile<DREntity>("Entity");
                GameEntry.DataTable.LoadDataTableFromFile<DRPlayer>("Player");
                GameEntry.DataTable.LoadDataTableFromFile<DRProjectile>("Projectile");
                GameEntry.DataTable.LoadDataTableFromFile<DRItem>("Item");
                Log.Info("所有配置表预加载完成（Scene/UIForm/Entity/Player/Projectile/Item）。");
            }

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
                    localization.SetLanguage(target);
                }
            }
        }
    }
}
