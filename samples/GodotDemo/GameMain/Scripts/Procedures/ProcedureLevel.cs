using GameFramework;
using GameFramework.Fsm;
using GameFramework.Procedure;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>游戏关卡流程：创建、驱动并回收 LevelControl（对标 RE_BA ProcedureLevel）。</summary>
    public sealed class ProcedureLevel : ProcedureBaseEx
    {
        private LevelControl m_LevelControl;

        public PlayerInventory Inventory => m_LevelControl?.Inventory;

        public PlayerLogic CurrentPlayer => m_LevelControl?.Player;

        protected override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);
            Log.Info("PROCEDURE Level: gameplay scene is active");
            m_LevelControl = LevelControl.Create();
            m_LevelControl.OnEnter();
        }

        protected override void OnUpdate(IFsm<IProcedureManager> procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);
            m_LevelControl?.OnUpdate(elapseSeconds);
        }

        protected override void OnLeave(IFsm<IProcedureManager> procedureOwner, bool isShutdown)
        {
            if (m_LevelControl != null)
            {
                m_LevelControl.Shutdown(isShutdown);
                ReferencePool.Release(m_LevelControl);
                m_LevelControl = null;
            }

            base.OnLeave(procedureOwner, isShutdown);
        }
    }
}
