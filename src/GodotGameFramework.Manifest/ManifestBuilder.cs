//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace GodotGameFramework.Manifest
{
    /// <summary>
    /// 清单生成器：扫描资源目录，生成 <see cref="ResourceManifest"/>。
    /// </summary>
    /// <remarks>
    /// 生成规则（全部为了“可重复、可 diff”）：
    /// <list type="number">
    /// <item>递归扫描目录，跳过隐藏目录（以 <c>.</c> 开头，如 <c>.godot</c>）、
    ///       代码文件、导入产物（<c>.import</c> / <c>.uid</c>）与依赖声明文件；</item>
    /// <item>资源名 = 相对路径去掉扩展名（<c>/</c> 分隔），资源路径 = 前缀 + 相对路径；</item>
    /// <item>类型按扩展名推断（<c>.tscn</c> → <c>PackedScene</c>，<c>.png</c> → <c>Texture2D</c>，
    ///       <c>.json</c>/<c>.bin</c> 等 → <c>Binary</c>），可用 <see cref="ManifestBuilderOptions.TypeMap"/> 覆盖；</item>
    /// <item>依赖/分组来自同名 <c>.meta</c>（或同名 <c>.json</c>）声明文件，或根目录的全局覆盖文件；</item>
    /// <item>没有显式分组的资源，按相对路径首段目录归组（可关闭）；</item>
    /// <item>资源按名称排序、分组按名称排序、组内资源与依赖去重排序，序列化时字段顺序固定 —— 
    ///       因此同一目录两次生成的结果字节一致。</item>
    /// </list>
    /// </remarks>
    public sealed partial class ManifestBuilder
    {
        private static readonly Dictionary<string, string> s_DefaultTypeMap = CreateDefaultTypeMap();
        private static readonly HashSet<string> s_ExcludedExtensions = CreateExcludedExtensions();

        private readonly ManifestBuilderOptions m_Options;

        /// <summary>
        /// 初始化清单生成器的新实例。
        /// </summary>
        /// <param name="options">生成选项。</param>
        public ManifestBuilder(ManifestBuilderOptions options)
        {
            if (options == null)
            {
                throw new ManifestException("清单生成选项为空。");
            }

            m_Options = options.Clone();
        }

        /// <summary>
        /// 获取生成选项。
        /// </summary>
        public ManifestBuilderOptions Options
        {
            get
            {
                return m_Options;
            }
        }

        /// <summary>
        /// 用默认选项扫描目录并生成清单。
        /// </summary>
        /// <param name="assetsDirectory">资源目录。</param>
        /// <param name="resourcePrefix">清单路径前缀。</param>
        /// <returns>资源清单。</returns>
        public static ResourceManifest Build(string assetsDirectory, string resourcePrefix)
        {
            ManifestBuilderOptions options = new ManifestBuilderOptions
            {
                RootDirectory = assetsDirectory,
                ResourcePrefix = resourcePrefix,
            };

            return new ManifestBuilder(options).Build();
        }

        /// <summary>
        /// 扫描目录并生成清单。
        /// </summary>
        /// <returns>资源清单。</returns>
        public ResourceManifest Build()
        {
            string root = Path.GetFullPath(m_Options.RootDirectory ?? string.Empty);
            if (string.IsNullOrEmpty(m_Options.RootDirectory) || !Directory.Exists(root))
            {
                throw new ManifestException(string.Format("资源目录 '{0}' 不存在。", m_Options.RootDirectory));
            }

            string prefix = NormalizePrefix(m_Options.ResourcePrefix);
            HashSet<string> excludedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < m_Options.ExcludePaths.Count; i++)
            {
                string excludePath = m_Options.ExcludePaths[i];
                if (!string.IsNullOrEmpty(excludePath))
                {
                    excludedPaths.Add(Path.GetFullPath(excludePath));
                }
            }

            string[] files = Directory.GetFiles(root, "*", SearchOption.AllDirectories);
            Array.Sort(files, StringComparer.Ordinal);

            // 第一步：找出“依赖声明文件”，它们不进入资源列表。
            HashSet<string> sidecarPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < files.Length; i++)
            {
                string file = files[i];
                if (IsIgnoredPath(root, file, excludedPaths))
                {
                    continue;
                }

                string sidecar = file + m_Options.SidecarExtension;
                if (File.Exists(sidecar))
                {
                    sidecarPaths.Add(sidecar);
                }

                if (!string.Equals(Path.GetExtension(file), ".json", StringComparison.OrdinalIgnoreCase))
                {
                    string jsonSidecar = file + ".json";
                    if (File.Exists(jsonSidecar))
                    {
                        sidecarPaths.Add(jsonSidecar);
                    }
                }
            }

            // 第二步：全局覆盖声明。
            string overridesPath = Path.Combine(root, m_Options.OverridesFileName ?? string.Empty);
            Dictionary<string, AssetDeclaration> overrides = LoadOverrides(overridesPath);

            // 第三步：逐文件生成资源记录。
            List<ManifestAsset> assets = new List<ManifestAsset>();
            for (int i = 0; i < files.Length; i++)
            {
                string file = files[i];
                if (IsIgnoredPath(root, file, excludedPaths) || sidecarPaths.Contains(file) || string.Equals(file, overridesPath, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string extension = Path.GetExtension(file);
                if (!IsIncludedExtension(file, extension))
                {
                    continue;
                }

                string relativePath = ToRelativePath(root, file);
                string assetName = RemoveExtension(relativePath);
                if (string.IsNullOrEmpty(assetName))
                {
                    continue;
                }

                AssetDeclaration declaration = LoadDeclaration(file, m_Options.SidecarExtension);
                AssetDeclaration overrideDeclaration;
                if (overrides.TryGetValue(assetName, out overrideDeclaration))
                {
                    declaration = AssetDeclaration.Merge(declaration, overrideDeclaration);
                }

                string typeName;
                if (!string.IsNullOrEmpty(declaration.TypeName))
                {
                    typeName = declaration.TypeName;
                }
                else
                {
                    typeName = InferType(extension);
                }

                ManifestAsset asset = new ManifestAsset(assetName, CombinePath(prefix, relativePath), typeName, GetFileLength(file));
                asset.Dependencies.AddRange(declaration.Dependencies);
                asset.Groups.AddRange(declaration.Groups);

                if (asset.Groups.Count == 0 && m_Options.GroupByTopDirectory)
                {
                    string topDirectory = GetTopDirectory(relativePath);
                    if (!string.IsNullOrEmpty(topDirectory))
                    {
                        asset.Groups.Add(topDirectory);
                    }
                }

                assets.Add(asset);
            }

            // 第四步：建立“资源 → 分组”的反向索引。
            Dictionary<string, ManifestGroup> groupMap = new Dictionary<string, ManifestGroup>(StringComparer.Ordinal);
            for (int i = 0; i < assets.Count; i++)
            {
                ManifestAsset asset = assets[i];
                for (int j = 0; j < asset.Groups.Count; j++)
                {
                    string groupName = asset.Groups[j];
                    if (string.IsNullOrEmpty(groupName))
                    {
                        continue;
                    }

                    ManifestGroup group;
                    if (!groupMap.TryGetValue(groupName, out group))
                    {
                        group = new ManifestGroup(groupName);
                        groupMap.Add(groupName, group);
                    }

                    group.Assets.Add(asset.Name);
                }
            }

            ResourceManifest manifest = new ResourceManifest
            {
                ApplicableGameVersion = m_Options.ApplicableGameVersion ?? "0.0.0",
                InternalResourceVersion = m_Options.InternalResourceVersion,
                CurrentVariant = m_Options.CurrentVariant ?? string.Empty,
            };

            manifest.Assets.AddRange(assets);
            manifest.Groups.AddRange(groupMap.Values);

            // 规范化：排序 + 去重，保证输出稳定。
            manifest.Sort();
            return manifest;
        }

        /// <summary>
        /// 按扩展名推断资源类型。
        /// </summary>
        /// <param name="extension">扩展名（含点号）。</param>
        /// <returns>类型名称。</returns>
        public string InferType(string extension)
        {
            if (string.IsNullOrEmpty(extension))
            {
                return "Resource";
            }

            string typeName;
            if (m_Options.TypeMap != null && m_Options.TypeMap.TryGetValue(extension, out typeName) && !string.IsNullOrEmpty(typeName))
            {
                return typeName;
            }

            if (s_DefaultTypeMap.TryGetValue(extension, out typeName))
            {
                return typeName;
            }

            // 未知扩展名按普通 Godot 资源处理（ResourceLoader 会给出真实类型）。
            return "Resource";
        }

        private bool IsIncludedExtension(string file, string extension)
        {
            if (s_ExcludedExtensions.Contains(extension))
            {
                return false;
            }

            // 框架自己生成的清单文件不是资源，避免「生成一次后把上一次的清单也扫进去」。
            string fileName = Path.GetFileName(file);
            if (fileName.StartsWith("resource_manifest", StringComparison.OrdinalIgnoreCase)
                && extension.Equals(".json", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (m_Options.IncludeExtensions == null || m_Options.IncludeExtensions.Count == 0)
            {
                return true;
            }

            for (int i = 0; i < m_Options.IncludeExtensions.Count; i++)
            {
                if (string.Equals(m_Options.IncludeExtensions[i], extension, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsIgnoredPath(string root, string file, HashSet<string> excludedPaths)
        {
            if (excludedPaths.Contains(file))
            {
                return true;
            }

            string relativePath = ToRelativePath(root, file);
            string[] segments = relativePath.Split('/');
            for (int i = 0; i < segments.Length; i++)
            {
                if (segments[i].StartsWith(".", StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static AssetDeclaration LoadDeclaration(string assetPath, string sidecarExtension)
        {
            AssetDeclaration declaration = new AssetDeclaration();

            string metaPath = assetPath + sidecarExtension;
            if (File.Exists(metaPath))
            {
                declaration = AssetDeclaration.Merge(declaration, ParseDeclarationFile(metaPath));
            }

            string jsonPath = assetPath + ".json";
            if (!string.Equals(Path.GetExtension(assetPath), ".json", StringComparison.OrdinalIgnoreCase) && File.Exists(jsonPath))
            {
                declaration = AssetDeclaration.Merge(declaration, ParseDeclarationFile(jsonPath));
            }

            return declaration;
        }

        private static Dictionary<string, AssetDeclaration> LoadOverrides(string overridesPath)
        {
            Dictionary<string, AssetDeclaration> results = new Dictionary<string, AssetDeclaration>(StringComparer.Ordinal);
            if (!File.Exists(overridesPath))
            {
                return results;
            }

            try
            {
                using (JsonDocument document = JsonDocument.Parse(File.ReadAllText(overridesPath)))
                {
                    if (document.RootElement.ValueKind != JsonValueKind.Object)
                    {
                        return results;
                    }

                    foreach (JsonProperty property in document.RootElement.EnumerateObject())
                    {
                        AssetDeclaration declaration = ParseDeclarationElement(property.Value);
                        if (declaration != null)
                        {
                            results[property.Name] = declaration;
                        }
                    }
                }
            }
            catch (Exception)
            {
                // 声明文件损坏不影响清单生成：当作没有声明处理（工具会打印警告）。
                return new Dictionary<string, AssetDeclaration>(StringComparer.Ordinal);
            }

            return results;
        }

        private static AssetDeclaration ParseDeclarationFile(string path)
        {
            try
            {
                using (JsonDocument document = JsonDocument.Parse(File.ReadAllText(path)))
                {
                    return ParseDeclarationElement(document.RootElement);
                }
            }
            catch (Exception)
            {
                return new AssetDeclaration();
            }
        }

        private static AssetDeclaration ParseDeclarationElement(JsonElement element)
        {
            if (element.ValueKind != JsonValueKind.Object)
            {
                return new AssetDeclaration();
            }

            AssetDeclaration declaration = new AssetDeclaration();
            JsonElement value;
            if (element.TryGetProperty("dependencies", out value) && value.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement item in value.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String)
                    {
                        string name = item.GetString();
                        if (!string.IsNullOrEmpty(name))
                        {
                            declaration.Dependencies.Add(name);
                        }
                    }
                }
            }

            if (element.TryGetProperty("groups", out value) && value.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement item in value.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String)
                    {
                        string name = item.GetString();
                        if (!string.IsNullOrEmpty(name))
                        {
                            declaration.Groups.Add(name);
                        }
                    }
                }
            }

            if (element.TryGetProperty("type", out value) && value.ValueKind == JsonValueKind.String)
            {
                declaration.TypeName = value.GetString();
            }

            return declaration;
        }

        private static string NormalizePrefix(string prefix)
        {
            if (string.IsNullOrEmpty(prefix))
            {
                return string.Empty;
            }

            string normalized = prefix.Replace('\\', '/');

            // 保留协议前缀：res:// / user:// 不能把末尾斜杠裁掉，否则拼出来会变成 res:/x。
            if (normalized.EndsWith("://", StringComparison.Ordinal))
            {
                return normalized;
            }

            while (normalized.EndsWith("/", StringComparison.Ordinal))
            {
                normalized = normalized.Substring(0, normalized.Length - 1);
            }

            return normalized;
        }

        private static string CombinePath(string prefix, string relativePath)
        {
            if (string.IsNullOrEmpty(prefix))
            {
                return relativePath;
            }

            return prefix.EndsWith("/", StringComparison.Ordinal) ? prefix + relativePath : prefix + "/" + relativePath;
        }

        private static string ToRelativePath(string root, string file)
        {
            string relativePath = Path.GetRelativePath(root, file);
            return relativePath.Replace('\\', '/');
        }

        private static string RemoveExtension(string relativePath)
        {
            int slashIndex = relativePath.LastIndexOf('/');
            int dotIndex = relativePath.LastIndexOf('.');
            if (dotIndex <= slashIndex)
            {
                return relativePath;
            }

            return relativePath.Substring(0, dotIndex);
        }

        private static string GetTopDirectory(string relativePath)
        {
            int slashIndex = relativePath.IndexOf('/');
            if (slashIndex <= 0)
            {
                return null;
            }

            return relativePath.Substring(0, slashIndex);
        }

        private static long GetFileLength(string file)
        {
            try
            {
                return new FileInfo(file).Length;
            }
            catch (Exception)
            {
                return 0L;
            }
        }

        private static Dictionary<string, string> CreateDefaultTypeMap()
        {
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            map[".tscn"] = "PackedScene";
            map[".scn"] = "PackedScene";
            map[".tres"] = "Resource";
            map[".res"] = "Resource";
            map[".png"] = "Texture2D";
            map[".jpg"] = "Texture2D";
            map[".jpeg"] = "Texture2D";
            map[".webp"] = "Texture2D";
            map[".bmp"] = "Texture2D";
            map[".tga"] = "Texture2D";
            map[".svg"] = "Texture2D";
            map[".exr"] = "Texture2D";
            map[".hdr"] = "Texture2D";
            map[".dds"] = "Texture2D";
            map[".ogg"] = "AudioStream";
            map[".wav"] = "AudioStream";
            map[".mp3"] = "AudioStream";
            map[".ttf"] = "Font";
            map[".otf"] = "Font";
            map[".woff"] = "Font";
            map[".woff2"] = "Font";
            map[".gdshader"] = "Shader";
            map[".shader"] = "Shader";
            map[".gdshaderinc"] = "ShaderInclude";
            map[".anim"] = "Animation";
            map[".mesh"] = "Mesh";
            map[".material"] = "Material";
            map[".theme"] = "Theme";
            map[".fontdata"] = "FontFile";

            // 二进制资源：不做 ResourceLoader 导入，直接按字节读取（对应上游 LoadBinary）。
            map[".json"] = ManifestAsset.BinaryTypeName;
            map[".txt"] = ManifestAsset.BinaryTypeName;
            map[".csv"] = ManifestAsset.BinaryTypeName;
            map[".xml"] = ManifestAsset.BinaryTypeName;
            map[".yaml"] = ManifestAsset.BinaryTypeName;
            map[".yml"] = ManifestAsset.BinaryTypeName;
            map[".md"] = ManifestAsset.BinaryTypeName;
            map[".bin"] = ManifestAsset.BinaryTypeName;
            map[".bytes"] = ManifestAsset.BinaryTypeName;
            map[".dat"] = ManifestAsset.BinaryTypeName;
            return map;
        }

        private static HashSet<string> CreateExcludedExtensions()
        {
            HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                // 源码与工程文件不是资源。
                ".cs", ".gd", ".csproj", ".sln", ".props", ".targets", ".nupkg", ".pdb", ".dll",
                ".md5", ".tmp", ".bak", ".log", ".godot", ".editorconfig", ".gitignore", ".gitattributes",
                // Godot 导入管线产物 / 元数据。
                ".import", ".uid", ".meta", ".translation",
                // 编辑器临时文件。
                ".swp", ".orig", ".rej",
            };

            return set;
        }

        /// <summary>
        /// 一个资源的依赖/分组/类型声明（来自 <c>.meta</c>、<c>.json</c> 或全局覆盖文件）。
        /// </summary>
        private sealed class AssetDeclaration
        {
            public readonly List<string> Dependencies = new List<string>();
            public readonly List<string> Groups = new List<string>();
            public string TypeName;

            public static AssetDeclaration Merge(AssetDeclaration left, AssetDeclaration right)
            {
                AssetDeclaration merged = new AssetDeclaration();
                if (left != null)
                {
                    merged.Dependencies.AddRange(left.Dependencies);
                    merged.Groups.AddRange(left.Groups);
                    merged.TypeName = left.TypeName;
                }

                if (right != null)
                {
                    merged.Dependencies.AddRange(right.Dependencies);
                    merged.Groups.AddRange(right.Groups);
                    if (!string.IsNullOrEmpty(right.TypeName))
                    {
                        merged.TypeName = right.TypeName;
                    }
                }

                return merged;
            }
        }
    }
}
