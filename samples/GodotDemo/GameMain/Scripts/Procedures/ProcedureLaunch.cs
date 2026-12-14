using GameFramework;
using GameFramework.Fsm;
using GameFramework.Procedure;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>记录版本后，在流程状态机的首次更新时进入资源预加载。</summary>
    public sealed class ProcedureLaunch : ProcedureBaseEx
    {
        protected override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);
            Log.Info("PROCEDURE Launch: game={0} framework={1}", GameFramework.Version.GameVersion, GameFramework.Version.GameFrameworkVersion);
        }

        protected override void OnUpdate(IFsm<IProcedureManager> procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);
            ChangeTo<ProcedurePreload>(procedureOwner);
        }
    }
}
