//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/Utility/TypeUtility.cs
//------------------------------------------------------------

using System;
using System.Collections.Generic;
using GameFramework;
using GodotGameFramework.Runtime;

namespace GodotDemo.GameMain
{
    /// <summary>按配置表里的短类名/全名解析实体逻辑类型（如 DRPlayer.ProjectileType）。</summary>
    public static class TypeUtility
    {
        private static readonly Dictionary<string, Type> s_TypeCache = new Dictionary<string, Type>(StringComparer.Ordinal);

        public static Type GetEntityLogicType(string typeName)
        {
            if (string.IsNullOrWhiteSpace(typeName))
            {
                return null;
            }

            if (s_TypeCache.TryGetValue(typeName, out Type cached))
            {
                return cached;
            }

            string candidate = typeName.Contains('.') ? typeName : $"{typeof(TypeUtility).Namespace}.{typeName}";
            Type resolved = Utility.Assembly.GetType(candidate);
            if (resolved == null && candidate != typeName)
            {
                resolved = Utility.Assembly.GetType(typeName);
            }

            if (resolved == null || !typeof(EntityLogic).IsAssignableFrom(resolved) || resolved.IsAbstract)
            {
                Log.Warning("Can not resolve entity logic type '{0}'.", typeName);
                return null;
            }

            s_TypeCache[typeName] = resolved;
            return resolved;
        }
    }
}
