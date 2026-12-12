//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 默认 JSON 函数集辅助器。
    /// </summary>
    /// <remarks>
    /// 上游用 Unity 的 <c>JsonUtility</c>，它只序列化 public 字段、不支持属性与字典。
    /// 这里用 <c>System.Text.Json</c> 并打开 <see cref="JsonSerializerOptions.IncludeFields"/>，
    /// 使那些按 JsonUtility 风格写的 [Serializable] 数据类（public 字段）继续可用；
    /// 同时也能处理属性，属于能力增强而非行为改变。
    /// </remarks>
    public class DefaultJsonHelper : Utility.Json.IJsonHelper
    {
        private static readonly JsonSerializerOptions s_Options = CreateOptions();

        /// <summary>
        /// 将对象序列化为 JSON 字符串。
        /// </summary>
        /// <param name="obj">要序列化的对象。</param>
        /// <returns>序列化后的 JSON 字符串。</returns>
        public string ToJson(object obj)
        {
            return JsonSerializer.Serialize(obj, s_Options);
        }

        /// <summary>
        /// 将 JSON 字符串反序列化为对象。
        /// </summary>
        /// <typeparam name="T">对象类型。</typeparam>
        /// <param name="json">要反序列化的 JSON 字符串。</param>
        /// <returns>反序列化后的对象。</returns>
        public T ToObject<T>(string json)
        {
            return JsonSerializer.Deserialize<T>(json, s_Options);
        }

        /// <summary>
        /// 将 JSON 字符串反序列化为对象。
        /// </summary>
        /// <param name="objectType">对象类型。</param>
        /// <param name="json">要反序列化的 JSON 字符串。</param>
        /// <returns>反序列化后的对象。</returns>
        public object ToObject(Type objectType, string json)
        {
            if (objectType == null)
            {
                throw new ArgumentNullException(nameof(objectType));
            }

            return JsonSerializer.Deserialize(json, objectType, s_Options);
        }

        private static JsonSerializerOptions CreateOptions()
        {
            JsonSerializerOptions options = new JsonSerializerOptions
            {
                IncludeFields = true,
                PropertyNameCaseInsensitive = true,
                ReadCommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true,
                NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
                WriteIndented = false,
            };

            options.Converters.Add(new JsonStringEnumConverter());

            // Godot 的 Vector2/Color 等结构体带有只读属性与循环引用，序列化时忽略它们，
            // 需要存这些类型请使用 Variable 模块或 DataTable 的二进制格式。
            return options;
        }
    }
}
