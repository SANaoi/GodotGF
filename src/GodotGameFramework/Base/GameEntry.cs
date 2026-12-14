//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using System;
using System.Collections.Generic;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 游戏入口。
    /// </summary>
    /// <remarks>
    /// 上游实现是 Unity 的静态类（组件在自己的 Awake 里注册进来）。
    /// Godot 版本保持同样的静态 API，方便与上游文档、示例代码一一对照；
    /// 驱动轮询与关闭的宿主节点是 <see cref="GameEntryHost"/>（通过 autoload 挂载）。
    /// </remarks>
    public static class GameEntry
    {
        private static readonly GameFrameworkLinkedList<GameFrameworkComponent> s_GameFrameworkComponents = new GameFrameworkLinkedList<GameFrameworkComponent>();

        /// <summary>获取基础组件。</summary>
        public static BaseComponent Base { get; private set; }

        /// <summary>获取配置组件。</summary>
        public static ConfigComponent Config { get; private set; }

        /// <summary>获取数据结点组件。</summary>
        public static DataNodeComponent DataNode { get; private set; }

        /// <summary>获取数据表组件。</summary>
        public static DataTableComponent DataTable { get; private set; }

        /// <summary>获取调试器组件。</summary>
        public static DebuggerComponent Debugger { get; private set; }

        /// <summary>获取下载组件。</summary>
        public static DownloadComponent Download { get; private set; }

        /// <summary>获取实体组件。</summary>
        public static EntityComponent Entity { get; private set; }

        /// <summary>获取事件组件。</summary>
        public static EventComponent Event { get; private set; }

        /// <summary>获取文件系统组件。</summary>
        public static FileSystemComponent FileSystem { get; private set; }

        /// <summary>获取有限状态机组件。</summary>
        public static FsmComponent Fsm { get; private set; }

        /// <summary>获取本地化组件。</summary>
        public static LocalizationComponent Localization { get; private set; }

        /// <summary>获取网络组件。</summary>
        public static NetworkComponent Network { get; private set; }

        /// <summary>获取对象池组件。</summary>
        public static ObjectPoolComponent ObjectPool { get; private set; }

        /// <summary>获取流程组件。</summary>
        public static ProcedureComponent Procedure { get; private set; }

        /// <summary>获取引用池组件。</summary>
        public static ReferencePoolComponent ReferencePool { get; private set; }

        /// <summary>获取资源组件。</summary>
        public static ResourceComponent Resource { get; private set; }

        /// <summary>获取场景组件。</summary>
        public static SceneComponent Scene { get; private set; }

        /// <summary>获取配置存储组件。</summary>
        public static SettingComponent Setting { get; private set; }

        /// <summary>获取声音组件。</summary>
        public static SoundComponent Sound { get; private set; }

        /// <summary>获取界面组件。</summary>
        public static UIComponent UI { get; private set; }

        /// <summary>获取网络请求组件。</summary>
        public static WebRequestComponent WebRequest { get; private set; }

        /// <summary>
        /// 获取游戏框架组件。
        /// </summary>
        /// <typeparam name="T">要获取的游戏框架组件类型。</typeparam>
        /// <returns>要获取的游戏框架组件。</returns>
        public static T GetComponent<T>() where T : GameFrameworkComponent
        {
            return (T)GetComponent(typeof(T));
        }

        /// <summary>
        /// 获取游戏框架组件。
        /// </summary>
        /// <param name="type">要获取的游戏框架组件类型。</param>
        /// <returns>要获取的游戏框架组件。</returns>
        public static GameFrameworkComponent GetComponent(Type type)
        {
            LinkedListNode<GameFrameworkComponent> current = s_GameFrameworkComponents.First;
            while (current != null)
            {
                if (type.IsInstanceOfType(current.Value))
                {
                    return current.Value;
                }

                current = current.Next;
            }

            return null;
        }

        /// <summary>
        /// 获取游戏框架组件。
        /// </summary>
        /// <param name="typeName">要获取的游戏框架组件类型名称。</param>
        /// <returns>要获取的游戏框架组件。</returns>
        public static GameFrameworkComponent GetComponent(string typeName)
        {
            LinkedListNode<GameFrameworkComponent> current = s_GameFrameworkComponents.First;
            while (current != null)
            {
                Type type = current.Value.GetType();
                while (type != null && type != typeof(GameFrameworkComponent))
                {
                    if (type.FullName == typeName || type.Name == typeName)
                    {
                        return current.Value;
                    }

                    type = type.BaseType;
                }

                current = current.Next;
            }

            return null;
        }

        /// <summary>
        /// 关闭游戏框架。
        /// </summary>
        /// <param name="shutdownType">关闭游戏框架类型。</param>
        public static void Shutdown(ShutdownType shutdownType)
        {
            Log.Info("Shutdown Game Framework ({0})...", shutdownType);
            BaseComponent baseComponent = GetComponent<BaseComponent>();
            if (baseComponent != null)
            {
                baseComponent.Shutdown();
                baseComponent = null;
            }

            s_GameFrameworkComponents.Clear();
            ClearCachedComponents();

            if (shutdownType == ShutdownType.None)
            {
                return;
            }

            if (shutdownType == ShutdownType.Restart)
            {
                if (GameEntryHost.Instance != null)
                {
                    GameEntryHost.Instance.Restart();
                }

                return;
            }

            if (shutdownType == ShutdownType.Quit)
            {
                if (GameEntryHost.Instance != null)
                {
                    GameEntryHost.Instance.Quit();
                }

                return;
            }
        }

        /// <summary>
        /// 注册游戏框架组件。
        /// </summary>
        /// <param name="gameFrameworkComponent">要注册的游戏框架组件。</param>
        internal static void RegisterComponent(GameFrameworkComponent gameFrameworkComponent)
        {
            if (gameFrameworkComponent == null)
            {
                Log.Error("Game Framework component is invalid.");
                return;
            }

            Type type = gameFrameworkComponent.GetType();

            LinkedListNode<GameFrameworkComponent> current = s_GameFrameworkComponents.First;
            while (current != null)
            {
                if (GetFrameworkComponentType(current.Value.GetType()) == GetFrameworkComponentType(type))
                {
                    Log.Error("Game Framework component type '{0}' is already exist.", type.FullName);
                    return;
                }

                current = current.Next;
            }

            s_GameFrameworkComponents.AddLast(gameFrameworkComponent);
            CacheComponent(gameFrameworkComponent);
        }

        private static Type GetFrameworkComponentType(Type type)
        {
            while (type != null && type != typeof(GameFrameworkComponent))
            {
                if (type.BaseType == typeof(GameFrameworkComponent))
                {
                    return type;
                }

                type = type.BaseType;
            }

            return null;
        }

        /// <summary>
        /// 注销游戏框架组件。
        /// </summary>
        /// <param name="gameFrameworkComponent">要注销的游戏框架组件。</param>
        internal static void UnregisterComponent(GameFrameworkComponent gameFrameworkComponent)
        {
            if (gameFrameworkComponent == null)
            {
                return;
            }

            s_GameFrameworkComponents.Remove(gameFrameworkComponent);
            UncacheComponent(gameFrameworkComponent);
        }

        private static void CacheComponent(GameFrameworkComponent component)
        {
            switch (component)
            {
                case BaseComponent c: Base = c; break;
                case ConfigComponent c: Config = c; break;
                case DataNodeComponent c: DataNode = c; break;
                case DataTableComponent c: DataTable = c; break;
                case DebuggerComponent c: Debugger = c; break;
                case DownloadComponent c: Download = c; break;
                case EntityComponent c: Entity = c; break;
                case EventComponent c: Event = c; break;
                case FileSystemComponent c: FileSystem = c; break;
                case FsmComponent c: Fsm = c; break;
                case LocalizationComponent c: Localization = c; break;
                case NetworkComponent c: Network = c; break;
                case ObjectPoolComponent c: ObjectPool = c; break;
                case ProcedureComponent c: Procedure = c; break;
                case ReferencePoolComponent c: ReferencePool = c; break;
                case ResourceComponent c: Resource = c; break;
                case SceneComponent c: Scene = c; break;
                case SettingComponent c: Setting = c; break;
                case SoundComponent c: Sound = c; break;
                case UIComponent c: UI = c; break;
                case WebRequestComponent c: WebRequest = c; break;
            }
        }

        private static void UncacheComponent(GameFrameworkComponent component)
        {
            if (ReferenceEquals(Base, component)) Base = null;
            else if (ReferenceEquals(Config, component)) Config = null;
            else if (ReferenceEquals(DataNode, component)) DataNode = null;
            else if (ReferenceEquals(DataTable, component)) DataTable = null;
            else if (ReferenceEquals(Debugger, component)) Debugger = null;
            else if (ReferenceEquals(Download, component)) Download = null;
            else if (ReferenceEquals(Entity, component)) Entity = null;
            else if (ReferenceEquals(Event, component)) Event = null;
            else if (ReferenceEquals(FileSystem, component)) FileSystem = null;
            else if (ReferenceEquals(Fsm, component)) Fsm = null;
            else if (ReferenceEquals(Localization, component)) Localization = null;
            else if (ReferenceEquals(Network, component)) Network = null;
            else if (ReferenceEquals(ObjectPool, component)) ObjectPool = null;
            else if (ReferenceEquals(Procedure, component)) Procedure = null;
            else if (ReferenceEquals(ReferencePool, component)) ReferencePool = null;
            else if (ReferenceEquals(Resource, component)) Resource = null;
            else if (ReferenceEquals(Scene, component)) Scene = null;
            else if (ReferenceEquals(Setting, component)) Setting = null;
            else if (ReferenceEquals(Sound, component)) Sound = null;
            else if (ReferenceEquals(UI, component)) UI = null;
            else if (ReferenceEquals(WebRequest, component)) WebRequest = null;
        }

        private static void ClearCachedComponents()
        {
            Base = null;
            Config = null;
            DataNode = null;
            DataTable = null;
            Debugger = null;
            Download = null;
            Entity = null;
            Event = null;
            FileSystem = null;
            Fsm = null;
            Localization = null;
            Network = null;
            ObjectPool = null;
            Procedure = null;
            ReferencePool = null;
            Resource = null;
            Scene = null;
            Setting = null;
            Sound = null;
            UI = null;
            WebRequest = null;
        }

        /// <summary>
        /// 已注册的组件数量。
        /// </summary>
        internal static int ComponentCount
        {
            get
            {
                return s_GameFrameworkComponents.Count;
            }
        }
    }
}
