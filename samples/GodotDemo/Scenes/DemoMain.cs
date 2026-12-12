//------------------------------------------------------------
// Game Framework - Godot port (demo)
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.Event;
using GameFramework.Resource;
using Godot;
using GodotGameFramework.Runtime;

namespace GodotDemo
{
    /// <summary>
    /// 演示场景：验证框架在 Godot 里正常轮询、事件可用、资源能按名字加载。
    /// </summary>
    public partial class DemoMain : Node3D
    {
        private MeshInstance3D m_Box;
        private Label m_Status;
        private float m_Elapsed;
        private int m_Frames;
        private bool m_ResourceTested;

        private EventComponent m_EventComponent;
        private ResourceComponent m_ResourceComponent;

        /// <inheritdoc/>
        public override void _Ready()
        {
            m_Box = GetNode<MeshInstance3D>("Box");
            m_Status = GetNode<Label>("HUD/Status");

            m_EventComponent = GameEntry.GetComponent<EventComponent>();
            if (m_EventComponent == null)
            {
                Log.Fatal("Event component is invalid.");
                return;
            }

            m_ResourceComponent = GameEntry.GetComponent<ResourceComponent>();

            m_EventComponent.Subscribe(DemoTickEventArgs.EventId, OnDemoTick);
            Log.Info("Demo main scene ready. GameFramework {0}, Godot {1}", GameFramework.Version.GameFrameworkVersion, Engine.GetVersionInfo()["string"]);
        }

        /// <inheritdoc/>
        public override void _Process(double delta)
        {
            m_Elapsed += (float)delta;
            m_Frames++;

            TryResourceLoad();

            if (m_Box != null)
            {
                m_Box.Rotation = new Vector3(0f, m_Elapsed * 0.7f, 0f);
            }

            // 每 30 帧抛一次事件，验证事件模块（默认延迟到下一帧分发）。
            if (m_Frames % 30 == 0)
            {
                m_EventComponent.Fire(this, DemoTickEventArgs.Create(m_Frames));
            }

            if (m_Status != null)
            {
                m_Status.Text = $"GameFramework {GameFramework.Version.GameFrameworkVersion}  |  frames {m_Frames}  |  fps {Engine.GetFramesPerSecond()}";
            }
        }

        /// <inheritdoc/>
        public override void _ExitTree()
        {
            m_EventComponent?.Unsubscribe(DemoTickEventArgs.EventId, OnDemoTick);
        }

        /// <summary>
        /// 资源清单初始化完成后，按资源名加载一个 PackedScene，验证「清单 + ResourceLoader」链路。
        /// </summary>
        private void TryResourceLoad()
        {
            if (m_ResourceTested || m_ResourceComponent == null || m_ResourceComponent.ResourceManager == null)
            {
                return;
            }

            if (!m_ResourceComponent.Initialized)
            {
                return;
            }

            m_ResourceTested = true;
            m_ResourceComponent.LoadAsset("Scenes/Main", typeof(PackedScene), new LoadAssetCallbacks(OnLoadAssetSuccess, OnLoadAssetFailure));
        }

        private void OnLoadAssetSuccess(string assetName, object asset, float duration, object userData)
        {
            PackedScene scene = asset as PackedScene;
            Log.Info("LoadAsset success: {0} -> {1} ({2:0.000}s)", assetName, asset == null ? "null" : asset.GetType().Name, duration);

            if (scene != null)
            {
                Node instance = scene.Instantiate();
                instance.Name = "LoadedMainCopy";
                // 只验证能实例化，立刻丢弃，避免场景里出现重复相机/灯光。
                instance.QueueFree();
            }
        }

        private void OnLoadAssetFailure(string assetName, LoadResourceStatus status, string errorMessage, object userData)
        {
            Log.Error("LoadAsset failure: {0}, status={1}, message={2}", assetName, status, errorMessage);
        }

        private void OnDemoTick(object sender, GameEventArgs e)
        {
            DemoTickEventArgs args = (DemoTickEventArgs)e;
            if (args.Frame % 120 == 0)
            {
                Log.Info("demo tick frame={0}", args.Frame);
            }
        }
    }

    /// <summary>演示事件。</summary>
    public sealed class DemoTickEventArgs : GameEventArgs
    {
        /// <summary>事件编号。</summary>
        public static readonly int EventId = typeof(DemoTickEventArgs).GetHashCode();

        /// <summary>帧号。</summary>
        public int Frame { get; private set; }

        /// <inheritdoc/>
        public override int Id
        {
            get
            {
                return EventId;
            }
        }

        /// <summary>创建事件参数。</summary>
        public static DemoTickEventArgs Create(int frame)
        {
            DemoTickEventArgs args = ReferencePool.Acquire<DemoTickEventArgs>();
            args.Frame = frame;
            return args;
        }

        /// <inheritdoc/>
        public override void Clear()
        {
            Frame = 0;
        }
    }
}
