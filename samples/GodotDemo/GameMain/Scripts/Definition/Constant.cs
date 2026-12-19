//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
//------------------------------------------------------------

namespace GodotDemo.GameMain
{
    /// <summary>全局常量定义（资源优先级、实体组、UI 组与流程数据结点路径）。</summary>
    public static class Constant
    {
        public static class AssetPriority
        {
            public const int ConfigAsset = 100;
            public const int DataTableAsset = 100;
            public const int DictionaryAsset = 100;
            public const int SceneAsset = 0;
            public const int UIFormAsset = 50;
            public const int PlayerAsset = 90;
            public const int EntityAsset = 80;
            public const int ItemAsset = 70;
            public const int ProjectileAsset = 60;
            public const int EffectAsset = 40;
        }

        public static class EntityGroup
        {
            public const string Default = "Default";
            public const string Player = "Player";
            public const string Item = "Item";
            public const string Projectile = "Projectile";
            public const string Effect = "Effect";
        }

        public static class UIGroup
        {
            public const string Hud = "Hud";
            public const string Default = "Default";
        }
    }
}
