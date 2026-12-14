using GameFramework;
using GodotGameFramework.Runtime;
using System;

namespace GodotDemo.GameMain
{
    /// <summary>在共享的数据结点中记录场景切换请求，供 ProcedureChangeScene 执行。</summary>
    internal static class ProcedureSceneTransition
    {
        private const string NextSceneAssetNamePath = "Procedure/NextSceneAssetName";
        private const string NextProcedurePath = "Procedure/NextProcedure";
        private const string PreviousProcedurePath = "Procedure/PreviousProcedure";

        public const string Menu = "Menu";
        public const string Level = "Level";

        public static void Request(DataNodeComponent dataNode, string sceneAssetName, string nextProcedure, Type requestingProcedureType)
        {
            if (dataNode == null)
            {
                Log.Error("Cannot request a scene transition: DataNodeComponent is unavailable.");
                return;
            }

            dataNode.GetOrAddNode(NextSceneAssetNamePath).SetData<VarString>(sceneAssetName);
            dataNode.GetOrAddNode(NextProcedurePath).SetData<VarString>(nextProcedure);
            dataNode.GetOrAddNode(PreviousProcedurePath).SetData<VarString>(requestingProcedureType?.FullName);
        }

        public static string GetNextSceneAssetName(DataNodeComponent dataNode)
        {
            return dataNode?.GetData<VarString>(NextSceneAssetNamePath)?.Value;
        }

        public static string GetNextProcedure(DataNodeComponent dataNode)
        {
            return dataNode?.GetData<VarString>(NextProcedurePath)?.Value;
        }

        public static string GetPreviousProcedure(DataNodeComponent dataNode)
        {
            return dataNode?.GetData<VarString>(PreviousProcedurePath)?.Value;
        }
    }
}
