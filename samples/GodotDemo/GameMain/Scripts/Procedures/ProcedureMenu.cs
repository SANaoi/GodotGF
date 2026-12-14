using GameFramework;
using GameFramework.Event;
using GameFramework.Fsm;
using GameFramework.Procedure;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>等待菜单发出开始游戏事件。</summary>
    public sealed class ProcedureMenu : ProcedureBaseEx
    {
        private bool m_StartRequested;

        protected override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);
            m_StartRequested = false;
            GameEntry.Event?.Subscribe(GameStartRequestedEventArgs.EventId, OnStartRequested);
            Log.Info("PROCEDURE Menu: waiting for Start button");
        }

        protected override void OnUpdate(IFsm<IProcedureManager> procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);
            if (m_StartRequested)
            {
                ProcedureSceneTransition.Request(
                    dataNode: GameEntry.DataNode,
                    sceneAssetName: AssetUtility.GetSceneAsset("Main"),
                    nextProcedure: ProcedureSceneTransition.Level,
                    requestingProcedureType: GetType());
                ChangeTo<ProcedureChangeScene>(procedureOwner);
            }
        }

        protected override void OnLeave(IFsm<IProcedureManager> procedureOwner, bool isShutdown)
        {
            GameEntry.Event?.Unsubscribe(GameStartRequestedEventArgs.EventId, OnStartRequested);
            base.OnLeave(procedureOwner, isShutdown);
        }

        private void OnStartRequested(object sender, GameEventArgs e)
        {
            m_StartRequested = true;
        }
    }
}
