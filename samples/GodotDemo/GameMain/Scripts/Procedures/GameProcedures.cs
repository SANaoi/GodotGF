//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/Procedures/
// Original project: Game Framework by Jiang Yin (MIT)
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.Fsm;
using GameFramework.Procedure;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>
    /// 流程基类：给示例流程提供「等一会儿再切」的小工具。
    /// </summary>
    /// <remarks>
    /// RE_BA 有 6 个流程（Launch → Splash → Preload → ChangeScene → Menu → Level），
    /// 示例保留 4 个关键节点，并把「等一帧」用时间累计实现（Godot 没有 Unity 协程）。
    /// </remarks>
    public abstract class ProcedureBaseEx : ProcedureBase
    {
        /// <summary>进入流程后经过的时间。</summary>
        protected float ElapsedSeconds { get; private set; }

        /// <inheritdoc/>
        protected override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);
            ElapsedSeconds = 0f;
        }

        /// <inheritdoc/>
        protected override void OnUpdate(IFsm<IProcedureManager> procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);
            ElapsedSeconds += elapseSeconds;
        }

        /// <summary>切换到下一个流程。</summary>
        protected void ChangeTo<T>(IFsm<IProcedureManager> procedureOwner) where T : ProcedureBase
        {
            ChangeState<T>(procedureOwner);
        }
    }

    /// <summary>启动流程：日志、版本检查（示例里只打日志）。</summary>
    public sealed class ProcedureLaunch : ProcedureBaseEx
    {
        /// <inheritdoc/>
        protected override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);
            Log.Info("PROCEDURE Launch: game={0} framework={1}", GameFramework.Version.GameVersion, GameFramework.Version.GameFrameworkVersion);
        }

        /// <inheritdoc/>
        protected override void OnUpdate(IFsm<IProcedureManager> procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);
            if (ElapsedSeconds >= 0.2f)
            {
                ChangeTo<ProcedurePreload>(procedureOwner);
            }
        }
    }

    /// <summary>预加载流程：等资源清单初始化完成。</summary>
    public sealed class ProcedurePreload : ProcedureBaseEx
    {
        /// <inheritdoc/>
        protected override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);
            Log.Info("PROCEDURE Preload: waiting resource manifest");
        }

        /// <inheritdoc/>
        protected override void OnUpdate(IFsm<IProcedureManager> procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);

            ResourceComponent resourceComponent = GameEntry.GetComponent<ResourceComponent>();
            bool ready = resourceComponent != null && resourceComponent.Initialized;

            // 超时保护：清单缺失时不要卡死在预加载（示例工程允许没有资源清单的空跑）。
            if (ready || ElapsedSeconds >= 3f)
            {
                Log.Info("PROCEDURE Preload done: ready={0} elapsed={1:0.###}s", ready, ElapsedSeconds);
                ChangeTo<ProcedureMenu>(procedureOwner);
            }
        }
    }

    /// <summary>主菜单流程。</summary>
    public sealed class ProcedureMenu : ProcedureBaseEx
    {
        /// <inheritdoc/>
        protected override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);
            Log.Info("PROCEDURE Menu: ready");
        }

        /// <inheritdoc/>
        protected override void OnUpdate(IFsm<IProcedureManager> procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);
            if (ElapsedSeconds >= 0.3f)
            {
                ChangeTo<ProcedureLevel>(procedureOwner);
            }
        }
    }

    /// <summary>关卡流程。</summary>
    public sealed class ProcedureLevel : ProcedureBaseEx
    {
        /// <inheritdoc/>
        protected override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);
            Log.Info("PROCEDURE Level: enter level (chain finished)");
        }
    }
}
