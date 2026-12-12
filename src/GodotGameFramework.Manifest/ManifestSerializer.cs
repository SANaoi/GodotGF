//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace GodotGameFramework.Manifest
{
    /// <summary>
    /// 资源清单序列化器。
    /// </summary>
    /// <remarks>
    /// 序列化用 <see cref="Utf8JsonWriter"/> 手写，而不是直接反射：
    /// <list type="bullet">
    /// <item>字段顺序固定，保证“同一份清单两次序列化字节完全一致”；</item>
    /// <item>不写时间戳、不写运行时状态，避免清单在版本库里反复变更；</item>
    /// <item>换行固定为 <c>\n</c>、UTF-8 无 BOM，跨平台一致。</item>
    /// </list>
    /// 反序列化仍用 <see cref="JsonSerializer"/>（<c>System.Text.Json</c>，BCL，无需额外依赖）。
    /// </remarks>
    public static partial class ManifestSerializer
    {
        /// <summary>
        /// 创建反序列化选项。
        /// </summary>
        /// <returns>反序列化选项。</returns>
        public static JsonSerializerOptions CreateReadOptions()
        {
            return new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                ReadCommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true,
                NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString,
            };
        }

        /// <summary>
        /// 将清单序列化为 JSON 文本（规范形式，字段顺序固定）。
        /// </summary>
        /// <param name="manifest">资源清单。</param>
        /// <returns>JSON 文本。</returns>
        public static string Serialize(ResourceManifest manifest)
        {
            return Encoding.UTF8.GetString(SerializeToUtf8Bytes(manifest));
        }

        /// <summary>
        /// 将清单序列化为 UTF-8 JSON 字节（规范形式，字段顺序固定）。
        /// </summary>
        /// <param name="manifest">资源清单。</param>
        /// <returns>UTF-8 JSON 字节。</returns>
        public static byte[] SerializeToUtf8Bytes(ResourceManifest manifest)
        {
            if (manifest == null)
            {
                throw new ManifestException("要序列化的资源清单为空。");
            }

            using (MemoryStream stream = new MemoryStream())
            {
                JsonWriterOptions options = new JsonWriterOptions
                {
                    Indented = true,
                    // 中文资源名/分组名不转义成 \uXXXX，清单保持可读、可 diff。
                    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                    SkipValidation = false,
                };

                using (Utf8JsonWriter writer = new Utf8JsonWriter(stream, options))
                {
                    WriteManifest(writer, manifest);
                }

                return stream.ToArray();
            }
        }

        /// <summary>
        /// 从 JSON 文本反序列化清单。
        /// </summary>
        /// <param name="json">JSON 文本。</param>
        /// <returns>资源清单。</returns>
        public static ResourceManifest Deserialize(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                throw new ManifestException("要反序列化的资源清单内容为空。");
            }

            ResourceManifest manifest;
            try
            {
                manifest = JsonSerializer.Deserialize<ResourceManifest>(json, CreateReadOptions());
            }
            catch (JsonException exception)
            {
                throw new ManifestException(string.Format("资源清单不是合法的 JSON：{0}", exception.Message));
            }

            if (manifest == null)
            {
                throw new ManifestException("资源清单内容为空对象。");
            }

            Normalize(manifest);
            return manifest;
        }

        /// <summary>
        /// 保存清单到文件（先规范化再写入，UTF-8 无 BOM）。
        /// </summary>
        /// <param name="manifest">资源清单。</param>
        /// <param name="path">文件路径。</param>
        public static void Save(ResourceManifest manifest, string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                throw new ManifestException("清单保存路径为空。");
            }

            manifest.Sort();
            byte[] bytes = SerializeToUtf8Bytes(manifest);
            string directory = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllBytes(path, bytes);
        }

        /// <summary>
        /// 从文件读取清单。
        /// </summary>
        /// <param name="path">文件路径。</param>
        /// <returns>资源清单。</returns>
        public static ResourceManifest Load(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                throw new ManifestException("清单读取路径为空。");
            }

            if (!File.Exists(path))
            {
                throw new ManifestException(string.Format("资源清单文件 '{0}' 不存在。", path));
            }

            return Deserialize(File.ReadAllText(path, Encoding.UTF8));
        }

        /// <summary>
        /// 规范化从 JSON 读到的可空集合，避免下游到处判空。
        /// </summary>
        /// <param name="manifest">资源清单。</param>
        public static void Normalize(ResourceManifest manifest)
        {
            if (manifest == null)
            {
                return;
            }

            if (manifest.Assets == null)
            {
                manifest.Assets = new List<ManifestAsset>();
            }

            if (manifest.Groups == null)
            {
                manifest.Groups = new List<ManifestGroup>();
            }

            if (manifest.CurrentVariant == null)
            {
                manifest.CurrentVariant = string.Empty;
            }

            if (manifest.ApplicableGameVersion == null)
            {
                manifest.ApplicableGameVersion = "0.0.0";
            }

            for (int i = 0; i < manifest.Assets.Count; i++)
            {
                ManifestAsset asset = manifest.Assets[i];
                if (asset == null)
                {
                    continue;
                }

                if (asset.Groups == null)
                {
                    asset.Groups = new List<string>();
                }

                if (asset.Dependencies == null)
                {
                    asset.Dependencies = new List<string>();
                }

                if (asset.Name == null)
                {
                    asset.Name = string.Empty;
                }

                if (asset.Path == null)
                {
                    asset.Path = string.Empty;
                }

                if (asset.Type == null)
                {
                    asset.Type = "Resource";
                }
            }

            for (int i = 0; i < manifest.Groups.Count; i++)
            {
                ManifestGroup group = manifest.Groups[i];
                if (group == null)
                {
                    continue;
                }

                if (group.Assets == null)
                {
                    group.Assets = new List<string>();
                }

                if (group.Name == null)
                {
                    group.Name = string.Empty;
                }
            }
        }

        private static void WriteManifest(Utf8JsonWriter writer, ResourceManifest manifest)
        {
            writer.WriteStartObject();
            writer.WriteNumber("formatVersion", manifest.FormatVersionNumber <= 0 ? ResourceManifest.FormatVersion : manifest.FormatVersionNumber);
            writer.WriteString("applicableGameVersion", manifest.ApplicableGameVersion ?? "0.0.0");
            writer.WriteNumber("internalResourceVersion", manifest.InternalResourceVersion);
            writer.WriteString("currentVariant", manifest.CurrentVariant ?? string.Empty);

            writer.WriteStartArray("assets");
            if (manifest.Assets != null)
            {
                for (int i = 0; i < manifest.Assets.Count; i++)
                {
                    ManifestAsset asset = manifest.Assets[i];
                    if (asset == null)
                    {
                        continue;
                    }

                    writer.WriteStartObject();
                    writer.WriteString("name", asset.Name ?? string.Empty);
                    writer.WriteString("path", asset.Path ?? string.Empty);
                    writer.WriteString("type", asset.Type ?? "Resource");
                    writer.WriteNumber("length", asset.Length);

                    writer.WriteStartArray("groups");
                    WriteStringArray(writer, asset.Groups);
                    writer.WriteEndArray();

                    writer.WriteStartArray("dependencies");
                    WriteStringArray(writer, asset.Dependencies);
                    writer.WriteEndArray();

                    writer.WriteEndObject();
                }
            }

            writer.WriteEndArray();

            writer.WriteStartArray("groups");
            if (manifest.Groups != null)
            {
                for (int i = 0; i < manifest.Groups.Count; i++)
                {
                    ManifestGroup group = manifest.Groups[i];
                    if (group == null)
                    {
                        continue;
                    }

                    writer.WriteStartObject();
                    writer.WriteString("name", group.Name ?? string.Empty);
                    writer.WriteStartArray("assets");
                    WriteStringArray(writer, group.Assets);
                    writer.WriteEndArray();
                    writer.WriteEndObject();
                }
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        private static void WriteStringArray(Utf8JsonWriter writer, List<string> values)
        {
            if (values == null)
            {
                return;
            }

            for (int i = 0; i < values.Count; i++)
            {
                string value = values[i];
                if (value == null)
                {
                    continue;
                }

                writer.WriteStringValue(value);
            }
        }
    }
}
