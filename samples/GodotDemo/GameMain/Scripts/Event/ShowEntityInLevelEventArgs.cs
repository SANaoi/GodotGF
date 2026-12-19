//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/Event/ShowEntityInLevelEventArgs.cs
//------------------------------------------------------------

using System;
using GameFramework;
using GameFramework.Event;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>请求关卡控制器（LevelControl）显示一个托管实体。</summary>
    public sealed class ShowEntityInLevelEventArgs : GameEventArgs
    {
        public static readonly int EventId = typeof(ShowEntityInLevelEventArgs).GetHashCode();

        public override int Id => EventId;

        public Type LogicType { get; private set; }

        public string EntityGroup { get; private set; }

        public string AssetFolder { get; private set; }

        public int Priority { get; private set; }

        public Action<Entity> OnShowSuccess { get; private set; }

        public EntityData EntityData { get; private set; }

        public static ShowEntityInLevelEventArgs Create(
            Type logicType,
            string entityGroup,
            string assetFolder,
            int priority,
            Action<Entity> onShowSuccess,
            EntityData entityData)
        {
            ShowEntityInLevelEventArgs args = ReferencePool.Acquire<ShowEntityInLevelEventArgs>();
            args.LogicType = logicType;
            args.EntityGroup = entityGroup;
            args.AssetFolder = assetFolder;
            args.Priority = priority;
            args.OnShowSuccess = onShowSuccess;
            args.EntityData = entityData;
            return args;
        }

        public override void Clear()
        {
            LogicType = null;
            EntityGroup = null;
            AssetFolder = null;
            Priority = 0;
            OnShowSuccess = null;
            EntityData = null;
        }
    }
}
