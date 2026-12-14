using GameFramework;
using GameFramework.Fsm;
using GameFramework.Procedure;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>游戏关卡流程；进入时激活关卡，离开时统一回收本关实体与打开的界面。</summary>
    public sealed class ProcedureLevel : ProcedureBaseEx
    {
        protected override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);
            Log.Info("PROCEDURE Level: gameplay scene is active");
        }

        protected override void OnLeave(IFsm<IProcedureManager> procedureOwner, bool isShutdown)
        {
            if (!isShutdown)
            {
                GameEntry.UI?.CloseAllLoadedUIForms();
                GameEntry.Entity?.HideAllLoadedEntities();
            }

            base.OnLeave(procedureOwner, isShutdown);
        }
    }
}
