using GameFramework;
using GameFramework.Fsm;
using GameFramework.Procedure;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>主菜单流程：通过 UIFormId.MenuForm 打开菜单界面，等待 StartGame() 请求。</summary>
    public sealed class ProcedureMenu : ProcedureBaseEx
    {
        private bool m_StartGame;

        public void StartGame()
        {
            m_StartGame = true;
        }

        protected override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);
            m_StartGame = false;
            GameEntry.UI?.OpenUIForm(UIFormId.MenuForm, this);
            Log.Info("PROCEDURE Menu: waiting for Start button");
        }

        protected override void OnUpdate(IFsm<IProcedureManager> procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);
            if (!m_StartGame)
            {
                return;
            }

            m_StartGame = false;
            ProcedureSceneTransition.Request(
                dataNode: GameEntry.DataNode,
                sceneAssetName: GameExtensions.GetSceneAssetName(SceneId.Main),
                nextProcedure: ProcedureSceneTransition.Level,
                requestingProcedureType: GetType());
            ChangeTo<ProcedureChangeScene>(procedureOwner);
        }

        protected override void OnLeave(IFsm<IProcedureManager> procedureOwner, bool isShutdown)
        {
            if (!isShutdown)
            {
                GameEntry.UI?.CloseUIForm(UIFormId.SettingForm);
                GameEntry.UI?.CloseUIForm(UIFormId.MenuForm);
            }

            base.OnLeave(procedureOwner, isShutdown);
        }
    }
}
