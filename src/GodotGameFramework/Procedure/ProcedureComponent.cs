//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.Fsm;
using GameFramework.Procedure;
using Godot;
using System;
using System.Collections.Generic;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 流程组件。
    /// </summary>
    /// <remarks>
    /// 上游用协程 <c>IEnumerator Start()</c> 做两段初始化：
    /// 先把 <c>AvailableProcedureTypeNames</c> 里的类型全部实例化（并找出入口流程），
    /// 再 <c>yield return new WaitForEndOfFrame()</c> 等一帧后才真正 <c>StartProcedure</c>。
    /// 那一帧的等待很关键：其它组件的 <c>Start</c> 可能还没跑完，流程切换时若去取组件会拿到空。
    /// <para>
    /// Godot 没有协程，这里改成 <c>_Process</c> 里的“一次性标志位”状态机：
    /// 第一帧（所有节点 <c>_Ready</c> 均已执行完毕）再启动入口流程，语义与上游等价。
    /// </para>
    /// </remarks>
    public partial class ProcedureComponent : GameFrameworkComponent
    {
        private IProcedureManager m_ProcedureManager = null;
        private ProcedureBase m_EntranceProcedure = null;
        private bool m_ProcedureStartPending = false;

        [Export]
        public string[] AvailableProcedureTypeNames { get; set; } = new string[0];

        [Export]
        public string EntranceProcedureTypeName { get; set; } = string.Empty;

        /// <summary>
        /// 获取当前流程。
        /// </summary>
        public ProcedureBase CurrentProcedure
        {
            get
            {
                return m_ProcedureManager.CurrentProcedure;
            }
        }

        /// <summary>
        /// 获取当前流程持续时间。
        /// </summary>
        public float CurrentProcedureTime
        {
            get
            {
                return m_ProcedureManager.CurrentProcedureTime;
            }
        }

        /// <summary>
        /// 设置可用流程类型名（必须在第一次 <c>_Ready</c> 之前调用）。
        /// </summary>
        /// <param name="procedureTypeNames">流程类型名集合。</param>
        public void SetAvailableProcedureTypeNames(params string[] procedureTypeNames)
        {
            AvailableProcedureTypeNames = procedureTypeNames ?? new string[0];
        }

        /// <summary>
        /// 设置入口流程类型名（必须在第一次 <c>_Ready</c> 之前调用）。
        /// </summary>
        /// <param name="entranceProcedureTypeName">入口流程类型名。</param>
        public void SetEntranceProcedureTypeName(string entranceProcedureTypeName)
        {
            EntranceProcedureTypeName = entranceProcedureTypeName ?? string.Empty;
        }

        /// <summary>
        /// 以强类型方式设置可用流程与入口流程（必须在第一次 <c>_Ready</c> 之前调用）。
        /// </summary>
        /// <typeparam name="TEntrance">入口流程类型。</typeparam>
        /// <param name="availableProcedureTypes">可用流程类型集合（若未包含入口流程，会自动补入）。</param>
        public void SetProcedures<TEntrance>(params Type[] availableProcedureTypes) where TEntrance : ProcedureBase
        {
            SetProcedures(typeof(TEntrance), availableProcedureTypes);
        }

        /// <summary>
        /// 以强类型方式设置可用流程与入口流程（必须在第一次 <c>_Ready</c> 之前调用）。
        /// </summary>
        /// <param name="entranceProcedureType">入口流程类型。</param>
        /// <param name="availableProcedureTypes">可用流程类型集合（若未包含入口流程，会自动补入）。</param>
        public void SetProcedures(Type entranceProcedureType, params Type[] availableProcedureTypes)
        {
            if (entranceProcedureType == null || entranceProcedureType.IsAbstract || !typeof(ProcedureBase).IsAssignableFrom(entranceProcedureType))
            {
                throw new GameFrameworkException("Entrance procedure type is invalid.");
            }

            List<string> typeNames = new List<string>();
            if (availableProcedureTypes != null)
            {
                for (int i = 0; i < availableProcedureTypes.Length; i++)
                {
                    Type procedureType = availableProcedureTypes[i];
                    if (procedureType == null || procedureType.IsAbstract || !typeof(ProcedureBase).IsAssignableFrom(procedureType))
                    {
                        throw new GameFrameworkException(Utility.Text.Format("Procedure type at index '{0}' is invalid.", i));
                    }

                    string fullName = procedureType.FullName;
                    if (!typeNames.Contains(fullName))
                    {
                        typeNames.Add(fullName);
                    }
                }
            }

            string entranceFullName = entranceProcedureType.FullName;
            if (!typeNames.Contains(entranceFullName))
            {
                typeNames.Insert(0, entranceFullName);
            }

            AvailableProcedureTypeNames = typeNames.ToArray();
            EntranceProcedureTypeName = entranceFullName;
        }

        /// <summary>
        /// 组件初始化（等价上游 <c>Awake</c>）。
        /// </summary>
        protected override void OnGameFrameworkComponentInit()
        {
            m_ProcedureManager = GameFrameworkEntry.GetModule<IProcedureManager>();
            if (m_ProcedureManager == null)
            {
                Log.Fatal("Procedure manager is invalid.");
                return;
            }

            if (!InitProcedures())
            {
                return;
            }

            // 延迟到下一帧启动：Godot 的兄弟节点 _Ready 顺序不保证，等一帧可以让所有组件都完成注册。
            m_ProcedureStartPending = true;
        }

        /// <summary>
        /// 逐帧检查是否需要启动入口流程（等价上游 <c>Start</c> 协程的后半段）。
        /// </summary>
        /// <param name="delta">距上一帧的秒数。</param>
        public override void _Process(double delta)
        {
            if (!m_ProcedureStartPending)
            {
                return;
            }

            m_ProcedureStartPending = false;
            m_ProcedureManager.StartProcedure(m_EntranceProcedure.GetType());

            // 只用来等这一帧，启动后没必要继续占用每帧回调。
            SetProcess(false);
        }

        /// <summary>
        /// 是否存在流程。
        /// </summary>
        /// <typeparam name="T">要检查的流程类型。</typeparam>
        /// <returns>是否存在流程。</returns>
        public bool HasProcedure<T>() where T : ProcedureBase
        {
            return m_ProcedureManager.HasProcedure<T>();
        }

        /// <summary>
        /// 是否存在流程。
        /// </summary>
        /// <param name="procedureType">要检查的流程类型。</param>
        /// <returns>是否存在流程。</returns>
        public bool HasProcedure(Type procedureType)
        {
            return m_ProcedureManager.HasProcedure(procedureType);
        }

        /// <summary>
        /// 获取流程。
        /// </summary>
        /// <typeparam name="T">要获取的流程类型。</typeparam>
        /// <returns>要获取的流程。</returns>
        public ProcedureBase GetProcedure<T>() where T : ProcedureBase
        {
            return m_ProcedureManager.GetProcedure<T>();
        }

        /// <summary>
        /// 获取流程。
        /// </summary>
        /// <param name="procedureType">要获取的流程类型。</param>
        /// <returns>要获取的流程。</returns>
        public ProcedureBase GetProcedure(Type procedureType)
        {
            return m_ProcedureManager.GetProcedure(procedureType);
        }

        /// <summary>
        /// 按类型名实例化所有可用流程，并记录入口流程。
        /// </summary>
        /// <returns>是否初始化成功。</returns>
        /// <remarks>
        /// 上游对任何一项失败都直接 <c>yield break</c>（等于放弃启动），这里保持同样的“全有或全无”策略：
        /// 流程表残缺时启动入口流程只会让游戏停在不可预期的状态，不如明确报错。
        /// </remarks>
        private bool InitProcedures()
        {
            string[] procedureTypeNames = AvailableProcedureTypeNames;
            if (procedureTypeNames == null || procedureTypeNames.Length <= 0)
            {
                Log.Info("未配置流程类型（AvailableProcedureTypeNames 为空），流程模块不启动。");
                return false;
            }

            ProcedureBase[] procedures = new ProcedureBase[procedureTypeNames.Length];
            for (int i = 0; i < procedureTypeNames.Length; i++)
            {
                string procedureTypeName = procedureTypeNames[i];
                if (string.IsNullOrEmpty(procedureTypeName))
                {
                    Log.Error("Available procedure type name at index '{0}' is invalid.", i);
                    return false;
                }

                Type procedureType = Utility.Assembly.GetType(procedureTypeName);
                if (procedureType == null)
                {
                    Log.Error("Can not find procedure type '{0}'.", procedureTypeName);
                    return false;
                }

                procedures[i] = (ProcedureBase)Activator.CreateInstance(procedureType);
                if (procedures[i] == null)
                {
                    Log.Error("Can not create procedure instance '{0}'.", procedureTypeName);
                    return false;
                }

                if (EntranceProcedureTypeName == procedureTypeName)
                {
                    m_EntranceProcedure = procedures[i];
                }
            }

            if (m_EntranceProcedure == null)
            {
                Log.Error("Entrance procedure is invalid.");
                return false;
            }

            // 流程管理器内部会创建“流程状态机”，所以要拿到有限状态机管理器。
            m_ProcedureManager.Initialize(GameFrameworkEntry.GetModule<IFsmManager>(), procedures);
            return true;
        }
    }
}
