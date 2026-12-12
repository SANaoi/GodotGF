//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.DataNode;
using GameFramework.Event;
using GameFramework.Fsm;

namespace GameFramework.Tests
{
    /// <summary>引用池：获取/释放/复用。</summary>
    public class ReferencePoolTests
    {
        private class SampleReference : IReference
        {
            public int Value;

            public void Clear()
            {
                Value = 0;
            }
        }

        [Test]
        public void AcquireReturnsClearedInstance()
        {
            ReferencePool.ClearAll();

            SampleReference reference = ReferencePool.Acquire<SampleReference>();
            reference.Value = 42;
            ReferencePool.Release(reference);

            SampleReference reused = ReferencePool.Acquire<SampleReference>();
            Assert.Equal(0, reused.Value, "released reference must be cleared before reuse");
            ReferencePool.Release(reused);
        }

        [Test]
        public void PoolTracksAcquiredAndUnusedCounts()
        {
            ReferencePool.ClearAll();
            SampleReference first = ReferencePool.Acquire<SampleReference>();
            SampleReference second = ReferencePool.Acquire<SampleReference>();
            ReferencePool.Release(first);

            ReferencePoolInfo info = ReferencePool.GetAllReferencePoolInfos()[0];
            Assert.Equal(typeof(SampleReference), info.Type);
            Assert.Equal(1, info.UnusedReferenceCount, "one released instance is sitting in the pool");
            Assert.Equal(1, info.UsingReferenceCount);

            ReferencePool.Release(second);
            ReferencePool.ClearAll();
        }
    }

    /// <summary>有限状态机：切换顺序、轮询与销毁。</summary>
    public class FsmTests
    {
        private class Owner
        {
        }

        private class StateA : FsmState<Owner>
        {
            protected override void OnEnter(IFsm<Owner> fsm)
            {
                FsmProbe.Add("enter A");
            }

            protected override void OnUpdate(IFsm<Owner> fsm, float elapseSeconds, float realElapseSeconds)
            {
                FsmProbe.Add("update A");
                ChangeState<StateB>(fsm);
            }

            protected override void OnLeave(IFsm<Owner> fsm, bool isShutdown)
            {
                FsmProbe.Add("leave A");
            }
        }

        private class StateB : FsmState<Owner>
        {
            protected override void OnEnter(IFsm<Owner> fsm)
            {
                FsmProbe.Add("enter B");
            }
        }

        private static class FsmProbe
        {
            public static string Log = string.Empty;

            public static void Add(string text)
            {
                Log += text + ";";
            }

            public static void Reset()
            {
                Log = string.Empty;
            }
        }

        [Test]
        public void ChangeStateRunsLifecycle()
        {
            FsmProbe.Reset();
            IFsmManager fsmManager = GameFrameworkEntry.GetModule<IFsmManager>();
            Assert.NotNull(fsmManager);

            IFsm<Owner> fsm = fsmManager.CreateFsm(new Owner(), new StateA(), new StateB());
            fsm.Start<StateA>();
            Assert.Equal("StateA", fsm.CurrentState.GetType().Name);
            Assert.Equal("enter A;", FsmProbe.Log);

            // 模块由 GameFrameworkEntry 统一轮询（对应 Godot 适配层的 GameEntryHost._Process）
            GameFrameworkEntry.Update(0.1f, 0.1f);

            Assert.Equal("StateB", fsm.CurrentState.GetType().Name);
            Assert.Equal("enter A;update A;leave A;enter B;", FsmProbe.Log);

            Assert.True(fsmManager.DestroyFsm(fsm));
            Assert.False(fsmManager.HasFsm<Owner>());
        }

        [Test]
        public void CreateWithDuplicateNameFails()
        {
            IFsmManager fsmManager = GameFrameworkEntry.GetModule<IFsmManager>();
            fsmManager.CreateFsm("named", new Owner(), new StateA());
            Assert.Throws<GameFrameworkException>(() => fsmManager.CreateFsm("named", new Owner(), new StateA()));
            fsmManager.DestroyFsm<Owner>("named");
        }
    }

    /// <summary>事件：订阅、抛出（延迟一帧）、取消订阅。</summary>
    public class EventTests
    {
        private class PayloadEventArgs : GameEventArgs
        {
            public static readonly int EventId = typeof(PayloadEventArgs).GetHashCode();

            public int Value;

            public override int Id
            {
                get
                {
                    return EventId;
                }
            }

            public override void Clear()
            {
                Value = 0;
            }
        }

        [Test]
        public void SubscribeFireAndReceive()
        {
            IEventManager eventManager = GameFrameworkEntry.GetModule<IEventManager>();
            int received = 0;
            System.EventHandler<GameEventArgs> handler = (sender, e) => received = ((PayloadEventArgs)e).Value;

            eventManager.Subscribe(PayloadEventArgs.EventId, handler);
            PayloadEventArgs eventArgs = ReferencePool.Acquire<PayloadEventArgs>();
            eventArgs.Value = 7;
            eventManager.Fire(this, eventArgs);

            Assert.Equal(0, received, "Fire must be queued until the next update");
            GameFrameworkEntry.Update(0.016f, 0.016f);
            Assert.Equal(7, received);

            eventManager.Unsubscribe(PayloadEventArgs.EventId, handler);
            Assert.Equal(0, eventManager.Count(PayloadEventArgs.EventId));
        }

        [Test]
        public void FireNowIsImmediate()
        {
            IEventManager eventManager = GameFrameworkEntry.GetModule<IEventManager>();
            int received = 0;
            System.EventHandler<GameEventArgs> handler = (sender, e) => received = ((PayloadEventArgs)e).Value;
            eventManager.Subscribe(PayloadEventArgs.EventId, handler);

            PayloadEventArgs eventArgs = ReferencePool.Acquire<PayloadEventArgs>();
            eventArgs.Value = 3;
            eventManager.FireNow(this, eventArgs);
            Assert.Equal(3, received);

            eventManager.Unsubscribe(PayloadEventArgs.EventId, handler);
        }
    }

    /// <summary>测试用整型变量（核心库只提供 Variable 基类，具体类型由适配层提供）。</summary>
    public class TestIntVariable : Variable
    {
        public int Value;

        public override System.Type Type
        {
            get
            {
                return typeof(int);
            }
        }

        public override object GetValue()
        {
            return Value;
        }

        public override void SetValue(object value)
        {
            Value = (int)value;
        }

        public override void Clear()
        {
            Value = 0;
        }
    }

    /// <summary>数据结点：增删查改与路径解析。</summary>
    public class DataNodeTests
    {
        [Test]
        public void GetOrAddAndRemove()
        {
            IDataNodeManager dataNodeManager = GameFrameworkEntry.GetModule<IDataNodeManager>();
            IDataNode root = dataNodeManager.Root;
            Assert.NotNull(root);

            IDataNode player = dataNodeManager.GetOrAddNode("Player");
            Assert.NotNull(player);
            player.SetData(new TestIntVariable { Value = 100 });

            Assert.Equal(100, (int)dataNodeManager.GetData("Player").GetValue());

            dataNodeManager.RemoveNode("Player");
            Assert.Null(dataNodeManager.GetNode("Player"));
        }

        [Test]
        public void NestedPathCreatesIntermediateNodes()
        {
            IDataNodeManager dataNodeManager = GameFrameworkEntry.GetModule<IDataNodeManager>();
            dataNodeManager.Clear();

            IDataNode leaf = dataNodeManager.GetOrAddNode("Player.Stats.Hp");
            Assert.NotNull(leaf);

            IDataNode player = dataNodeManager.GetNode("Player");
            Assert.NotNull(player);
            Assert.True(player.HasChild("Stats"));

            dataNodeManager.Clear();
        }
    }

    /// <summary>工具集：文本格式化、路径。</summary>
    public class UtilityTests
    {
        [Test]
        public void TextFormatUsesPlaceholders()
        {
            Assert.Equal("a-1", Utility.Text.Format("a-{0}", 1));
            Assert.Equal("1/2", Utility.Text.Format("{0}/{1}", 1, 2));
        }

        [Test]
        public void PathHelpersNormalize()
        {
            Assert.Equal("a/b/c.txt", Utility.Path.GetRegularPath("a\\b\\c.txt"));
            Assert.Equal("http://a/b", Utility.Path.GetRemotePath("http://a\\b"));
        }
    }

    /// <summary>日志：注册辅助器后能被核心库调用（适配层 DefaultLogHelper 的同构验证）。</summary>
    public class LogTests
    {
        private class CapturingLogHelper : GameFrameworkLog.ILogHelper
        {
            public string Last;
            public int Count;

            public void Log(GameFrameworkLogLevel level, object message)
            {
                Last = level + ":" + message;
                Count++;
            }
        }

        [Test]
        public void LogHelperReceivesFormattedMessages()
        {
            CapturingLogHelper helper = new CapturingLogHelper();
            GameFrameworkLog.SetLogHelper(helper);

            GameFrameworkLog.Info("hp={0}", 10);

            Assert.Equal(1, helper.Count);
            Assert.Equal("Info:hp=10", helper.Last);

            GameFrameworkLog.SetLogHelper(null);
        }
    }
}
