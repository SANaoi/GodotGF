using GameFramework.Fsm;
using GameFramework.Procedure;

namespace GodotDemo.GameMain
{
    /// <summary>共用流程计时和状态切换辅助方法。</summary>
    public abstract class ProcedureBaseEx : ProcedureBase
    {
        protected float ElapsedSeconds { get; private set; }

        protected override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);
            ElapsedSeconds = 0f;
        }

        protected override void OnUpdate(IFsm<IProcedureManager> procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);
            ElapsedSeconds += elapseSeconds;
        }

        protected void ChangeTo<T>(IFsm<IProcedureManager> procedureOwner) where T : ProcedureBase
        {
            ChangeState<T>(procedureOwner);
        }
    }
}
