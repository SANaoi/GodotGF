using GameFramework;
using GameFramework.Fsm;
using GameFramework.Procedure;
using GameFramework.Scene;
using GodotGameFramework.Runtime;
using System;
using System.Collections.Generic;

namespace GodotDemo.GameMain
{
    /// <summary>
    /// 先通过 SceneComponent 加载新场景，成功后卸载旧场景，再切换到对应的游戏流程。
    /// </summary>
    public sealed class ProcedureChangeScene : ProcedureBaseEx
    {
        private DataNodeComponent m_DataNode;
        private SceneComponent m_Scene;
        private IFsm<IProcedureManager> m_ProcedureOwner;
        private Type m_PreviousProcedureType;
        private string m_TargetSceneAssetName;
        private string m_TargetProcedure;
        private List<string> m_PreviousSceneAssetNames;
        private int m_PendingUnloadCount;
        private bool m_SceneReady;
        private bool m_LoadFailed;

        protected override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);
            m_PreviousProcedureType = null;
            m_TargetSceneAssetName = null;
            m_TargetProcedure = null;
            m_PreviousSceneAssetNames = null;
            m_PendingUnloadCount = 0;
            m_SceneReady = false;
            m_LoadFailed = false;
            m_ProcedureOwner = procedureOwner;
            m_DataNode = GameEntry.GetComponent<DataNodeComponent>();
            m_Scene = GameEntry.GetComponent<SceneComponent>();
            string previousProcedureTypeName = ProcedureSceneTransition.GetPreviousProcedure(m_DataNode);
            m_PreviousProcedureType = string.IsNullOrEmpty(previousProcedureTypeName)
                ? null
                : Utility.Assembly.GetType(previousProcedureTypeName);
            m_TargetSceneAssetName = ProcedureSceneTransition.GetNextSceneAssetName(m_DataNode);
            m_TargetProcedure = ProcedureSceneTransition.GetNextProcedure(m_DataNode);

            if (m_DataNode == null || m_Scene == null || string.IsNullOrWhiteSpace(m_TargetSceneAssetName))
            {
                Log.Error("PROCEDURE ChangeScene: DataNode, Scene, or target scene is unavailable.");
                m_LoadFailed = true;
                return;
            }

            if (m_TargetProcedure != ProcedureSceneTransition.Menu && m_TargetProcedure != ProcedureSceneTransition.Level)
            {
                Log.Error("PROCEDURE ChangeScene: unsupported destination procedure '{0}'.", m_TargetProcedure);
                m_LoadFailed = true;
                return;
            }

            m_PreviousSceneAssetNames = new List<string>(m_Scene.GetLoadedSceneAssetNames());
            m_PreviousSceneAssetNames.RemoveAll(name => string.Equals(name, m_TargetSceneAssetName, StringComparison.Ordinal));

            m_Scene.LoadSceneSuccess += OnLoadSceneSuccess;
            m_Scene.LoadSceneFailure += OnLoadSceneFailure;
            m_Scene.UnloadSceneSuccess += OnUnloadSceneSuccess;
            m_Scene.UnloadSceneFailure += OnUnloadSceneFailure;

            Log.Info("PROCEDURE ChangeScene: loading '{0}'", m_TargetSceneAssetName);
            if (m_Scene.SceneIsLoaded(m_TargetSceneAssetName))
            {
                BeginUnloadingPreviousScenes();
                return;
            }

            m_Scene.LoadScene(m_TargetSceneAssetName, this);
        }

        protected override void OnUpdate(IFsm<IProcedureManager> procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);
            if (m_LoadFailed)
            {
                if (m_PreviousProcedureType != null)
                {
                    ChangeState(procedureOwner, m_PreviousProcedureType);
                }

                return;
            }

            if (!m_SceneReady)
            {
                return;
            }

            switch (m_TargetProcedure)
            {
                case ProcedureSceneTransition.Menu:
                    ChangeTo<ProcedureMenu>(m_ProcedureOwner);
                    break;
                case ProcedureSceneTransition.Level:
                    ChangeTo<ProcedureLevel>(m_ProcedureOwner);
                    break;
            }
        }

        protected override void OnLeave(IFsm<IProcedureManager> procedureOwner, bool isShutdown)
        {
            if (m_Scene != null)
            {
                m_Scene.LoadSceneSuccess -= OnLoadSceneSuccess;
                m_Scene.LoadSceneFailure -= OnLoadSceneFailure;
                m_Scene.UnloadSceneSuccess -= OnUnloadSceneSuccess;
                m_Scene.UnloadSceneFailure -= OnUnloadSceneFailure;
            }

            m_DataNode = null;
            m_Scene = null;
            m_ProcedureOwner = null;
            m_PreviousSceneAssetNames = null;
            base.OnLeave(procedureOwner, isShutdown);
        }

        private void OnLoadSceneSuccess(object sender, LoadSceneSuccessEventArgs e)
        {
            if (e.UserData != this || !string.Equals(e.SceneAssetName, m_TargetSceneAssetName, StringComparison.Ordinal))
            {
                return;
            }

            Log.Info("PROCEDURE ChangeScene: loaded '{0}' in {1:0.000}s", e.SceneAssetName, e.Duration);
            BeginUnloadingPreviousScenes();
        }

        private void OnLoadSceneFailure(object sender, LoadSceneFailureEventArgs e)
        {
            if (e.UserData != this)
            {
                return;
            }

            Log.Error("PROCEDURE ChangeScene: could not load '{0}': {1}", e.SceneAssetName, e.ErrorMessage);
            m_LoadFailed = true;
        }

        private void OnUnloadSceneSuccess(object sender, UnloadSceneSuccessEventArgs e)
        {
            if (e.UserData != this)
            {
                return;
            }

            Log.Info("PROCEDURE ChangeScene: unloaded '{0}'", e.SceneAssetName);
            CompleteUnload();
        }

        private void OnUnloadSceneFailure(object sender, UnloadSceneFailureEventArgs e)
        {
            if (e.UserData != this)
            {
                return;
            }

            Log.Warning("PROCEDURE ChangeScene: could not unload previous scene '{0}'", e.SceneAssetName);
            CompleteUnload();
        }

        private void BeginUnloadingPreviousScenes()
        {
            List<string> scenesToUnload = new List<string>();
            foreach (string sceneAssetName in m_PreviousSceneAssetNames)
            {
                if (m_Scene.SceneIsLoaded(sceneAssetName))
                {
                    scenesToUnload.Add(sceneAssetName);
                }
            }

            m_PendingUnloadCount = scenesToUnload.Count;
            if (m_PendingUnloadCount == 0)
            {
                m_SceneReady = true;
                return;
            }

            foreach (string sceneAssetName in scenesToUnload)
            {
                m_Scene.UnloadScene(sceneAssetName, this);
            }
        }

        private void CompleteUnload()
        {
            m_PendingUnloadCount--;
            if (m_PendingUnloadCount <= 0)
            {
                m_PendingUnloadCount = 0;
                m_SceneReady = true;
            }
        }
    }
}
