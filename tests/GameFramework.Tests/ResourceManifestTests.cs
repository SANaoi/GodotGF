//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GodotGameFramework.Manifest;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace GameFramework.Tests
{
    /// <summary>
    /// 资源清单（<see cref="ResourceManifest"/>）与清单生成器（<see cref="ManifestBuilder"/>）的测试。
    /// </summary>
    /// <remarks>
    /// 这些测试完全离线、不依赖 Godot：清单库是纯 .NET 的，运行时与编辑器工具共用同一份模型。
    /// 覆盖点：往返序列化、依赖拓扑排序、循环依赖报错、分组统计、生成器稳定性（两次生成字节一致）。
    /// </remarks>
    public sealed class ResourceManifestTests
    {
        /// <summary>
        /// 清单 JSON 往返序列化后字段不丢。
        /// </summary>
        [Test]
        public void RoundTripKeepsAllFields()
        {
            ResourceManifest manifest = CreateSampleManifest();

            string json = ManifestSerializer.Serialize(manifest);
            ResourceManifest loaded = ManifestSerializer.Deserialize(json);

            Assert.Equal(manifest.ApplicableGameVersion, loaded.ApplicableGameVersion);
            Assert.Equal(manifest.InternalResourceVersion, loaded.InternalResourceVersion);
            Assert.Equal(manifest.CurrentVariant, loaded.CurrentVariant);
            Assert.Equal(3, loaded.AssetCount);
            Assert.Equal(1, loaded.GroupCount);

            ManifestAsset menu = loaded.GetAsset("UI/Form/MenuForm");
            Assert.NotNull(menu, "menu asset should survive round trip");
            Assert.Equal("res://Assets/UI/Form/MenuForm.tscn", menu.Path);
            Assert.Equal("PackedScene", menu.Type);
            Assert.Equal(1024L, menu.Length);
            Assert.Equal(1, menu.Dependencies.Count);
            Assert.Equal("UI/CommonButton", menu.Dependencies[0]);
            Assert.Equal(1, menu.Groups.Count);
            Assert.Equal("UI", menu.Groups[0]);
            Assert.False(menu.IsBinary);

            ManifestAsset binary = loaded.GetAsset("Config/Settings");
            Assert.NotNull(binary);
            Assert.True(binary.IsBinary, "json assets are binary assets");
        }

        /// <summary>
        /// 同一份清单两次序列化字节一致，且 Save → Load → Save 仍然一致。
        /// </summary>
        [Test]
        public void SerializationIsDeterministic()
        {
            ResourceManifest manifest = CreateSampleManifest();
            string first = ManifestSerializer.Serialize(manifest);
            string second = ManifestSerializer.Serialize(manifest);
            Assert.Equal(first, second);

            string directory = CreateTempDirectory();
            try
            {
                string path = Path.Combine(directory, "manifest.json");
                ManifestSerializer.Save(manifest, path);
                byte[] firstBytes = File.ReadAllBytes(path);

                ResourceManifest loaded = ManifestSerializer.Load(path);
                ManifestSerializer.Save(loaded, path);
                byte[] secondBytes = File.ReadAllBytes(path);

                Assert.Equal(firstBytes.Length, secondBytes.Length);
                for (int i = 0; i < firstBytes.Length; i++)
                {
                    Assert.Equal(firstBytes[i], secondBytes[i], "bytes differ at offset " + i);
                }

                // 不允许写 BOM，否则跨工具比较会假失败。
                Assert.False(firstBytes.Length >= 3 && firstBytes[0] == 0xEF && firstBytes[1] == 0xBB && firstBytes[2] == 0xBF,
                    "manifest must be written as UTF-8 without BOM");
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        /// <summary>
        /// 拓扑排序：依赖在前，依赖者在后。
        /// </summary>
        [Test]
        public void TopologicalOrderPutsDependenciesFirst()
        {
            ResourceManifest manifest = new ResourceManifest();
            // C 是根依赖；B 依赖 C；A 依赖 B。
            manifest.Assets.Add(new ManifestAsset("A", "res://Assets/A.tscn", "PackedScene", 1L));
            manifest.Assets.Add(new ManifestAsset("B", "res://Assets/B.tscn", "PackedScene", 1L));
            manifest.Assets.Add(new ManifestAsset("C", "res://Assets/C.tscn", "PackedScene", 1L));
            manifest.GetAsset("A").Dependencies.Add("B");
            manifest.GetAsset("B").Dependencies.Add("C");

            IReadOnlyList<string> order = manifest.GetTopologicalOrder();
            Assert.Equal(3, order.Count);
            Assert.True(IndexOf(order, "C") < IndexOf(order, "B"), "C must be before B");
            Assert.True(IndexOf(order, "B") < IndexOf(order, "A"), "B must be before A");

            string[] closure = manifest.GetDependencyClosure("A");
            Assert.Equal(2, closure.Length);
            Assert.Equal("C", closure[0]);
            Assert.Equal("B", closure[1]);
        }

        /// <summary>
        /// 循环依赖必须被检测出来，且拓扑排序抛出异常。
        /// </summary>
        [Test]
        public void CycleIsRejected()
        {
            ResourceManifest manifest = new ResourceManifest();
            manifest.Assets.Add(new ManifestAsset("A", "res://Assets/A.tscn", "PackedScene", 1L));
            manifest.Assets.Add(new ManifestAsset("B", "res://Assets/B.tscn", "PackedScene", 1L));
            manifest.GetAsset("A").Dependencies.Add("B");
            manifest.GetAsset("B").Dependencies.Add("A");

            ManifestValidationResult result = manifest.Validate();
            Assert.False(result.IsValid, "cyclic manifest must be invalid");
            Assert.True(result.ErrorMessage.Contains("循环依赖"), "error message should mention the cycle: " + result.ErrorMessage);
            Assert.True(result.ErrorMessage.Contains("A"), "error message should name the assets: " + result.ErrorMessage);

            Assert.Throws<ManifestException>(() => manifest.GetTopologicalOrder());
        }

        /// <summary>
        /// 依赖缺失、重名、资源组引用缺失都要报错。
        /// </summary>
        [Test]
        public void ValidationDetectsBrokenReferences()
        {
            ResourceManifest manifest = new ResourceManifest();
            manifest.Assets.Add(new ManifestAsset("A", "res://Assets/A.tscn", "PackedScene", 1L));
            manifest.Assets.Add(new ManifestAsset("A", "res://Assets/A2.tscn", "PackedScene", 1L));
            manifest.GetAsset("A").Dependencies.Add("Missing");

            ManifestGroup group = new ManifestGroup("UI");
            group.Assets.Add("NotThere");
            manifest.Groups.Add(group);

            ManifestValidationResult result = manifest.Validate();
            Assert.False(result.IsValid);
            Assert.True(result.ErrorMessage.Contains("重复"), "duplicate name must be reported: " + result.ErrorMessage);
            Assert.True(result.ErrorMessage.Contains("不存在"), "missing dependency must be reported: " + result.ErrorMessage);
        }

        /// <summary>
        /// 分组统计：数量与总大小按组累加。
        /// </summary>
        [Test]
        public void GroupStatisticsAggregateLengths()
        {
            ResourceManifest manifest = CreateSampleManifest();
            ManifestGroupStatistics[] statistics = manifest.GetGroupStatistics();
            Assert.Equal(1, statistics.Length);
            Assert.Equal("UI", statistics[0].Name);
            Assert.Equal(2, statistics[0].AssetCount);
            Assert.Equal(1024L + 256L, statistics[0].TotalLength);
        }

        /// <summary>
        /// 生成器：同一输入两次生成的字节完全一致，且类型/分组/依赖推断正确。
        /// </summary>
        [Test]
        public void BuilderIsStableAndInfersMetadata()
        {
            string assetsDirectory = CreateTempDirectory();
            try
            {
                WriteFile(assetsDirectory, "UI/Form/MenuForm.tscn", "scene");
                WriteFile(assetsDirectory, "UI/Form/MenuForm.tscn.meta", "{\"groups\":[\"UI\"],\"dependencies\":[\"UI/CommonButton\"]}");
                WriteFile(assetsDirectory, "UI/CommonButton.tscn", "scene");
                WriteFile(assetsDirectory, "Config/settings.json", "{}");
                WriteFile(assetsDirectory, "Scripts/MenuForm.cs", "// code");
                WriteFile(assetsDirectory, ".godot/ignored.tscn", "scene");

                ManifestBuilderOptions options = new ManifestBuilderOptions
                {
                    RootDirectory = assetsDirectory,
                    ResourcePrefix = "res://Assets",
                };

                ResourceManifest first = new ManifestBuilder(options).Build();
                ResourceManifest second = new ManifestBuilder(options).Build();

                string firstJson = ManifestSerializer.Serialize(first);
                string secondJson = ManifestSerializer.Serialize(second);
                Assert.Equal(firstJson, secondJson);

                // 资源 = 3（MenuForm.tscn、CommonButton.tscn、settings.json）；.meta/.cs/隐藏目录都不算。
                Assert.Equal(3, first.AssetCount);

                ManifestAsset menu = first.GetAsset("UI/Form/MenuForm");
                Assert.NotNull(menu);
                Assert.Equal("res://Assets/UI/Form/MenuForm.tscn", menu.Path);
                Assert.Equal("PackedScene", menu.Type);
                Assert.Equal("UI/CommonButton", menu.Dependencies[0]);
                Assert.Equal(5L, menu.Length);

                ManifestAsset settings = first.GetAsset("Config/settings");
                Assert.NotNull(settings);
                Assert.True(settings.IsBinary, "json files are binary assets");
                Assert.Equal("Binary", settings.Type);

                // 未显式声明的资源按首段目录分组。
                ManifestAsset button = first.GetAsset("UI/CommonButton");
                Assert.NotNull(button);
                Assert.Equal(1, button.Groups.Count);
                Assert.Equal("UI", button.Groups[0]);

                ManifestValidationResult validation = first.Validate();
                Assert.True(validation.IsValid, validation.ErrorMessage);

                ManifestGroupStatistics[] statistics = first.GetGroupStatistics();
                Assert.Equal(2, statistics.Length);
                Assert.Equal("Config", statistics[0].Name);
                Assert.Equal("UI", statistics[1].Name);
                Assert.Equal(2, statistics[1].AssetCount);
            }
            finally
            {
                Directory.Delete(assetsDirectory, true);
            }
        }

        /// <summary>
        /// 生成器：<c>.json</c> 形式的依赖声明文件也能被识别，并且自身不会变成资源。
        /// </summary>
        [Test]
        public void BuilderReadsJsonSidecarDependencies()
        {
            string assetsDirectory = CreateTempDirectory();
            try
            {
                WriteFile(assetsDirectory, "Skins/Red.tres", "resource");
                WriteFile(assetsDirectory, "Skins/Red.tres.json", "{\"dependencies\":[\"Skins/Base\"],\"groups\":[\"Skins\"]}");
                WriteFile(assetsDirectory, "Skins/Base.tres", "resource");

                ResourceManifest manifest = ManifestBuilder.Build(assetsDirectory, "res://Assets");
                Assert.Equal(2, manifest.AssetCount);

                ManifestAsset red = manifest.GetAsset("Skins/Red");
                Assert.NotNull(red);
                Assert.Equal(1, red.Dependencies.Count);
                Assert.Equal("Skins/Base", red.Dependencies[0]);
                Assert.True(manifest.Validate().IsValid, manifest.Validate().ErrorMessage);
            }
            finally
            {
                Directory.Delete(assetsDirectory, true);
            }
        }

        /// <summary>
        /// 生成器：全局覆盖文件可以补依赖，且覆盖文件本身不会成为资源。
        /// </summary>
        [Test]
        public void BuilderAppliesGlobalOverrides()
        {
            string assetsDirectory = CreateTempDirectory();
            try
            {
                WriteFile(assetsDirectory, "UI/Panel.tres", "resource");
                WriteFile(assetsDirectory, "Common/Font.ttf", "font");
                WriteFile(assetsDirectory, "resource-manifest.overrides.json",
                    "{\"UI/Panel\":{\"dependencies\":[\"Common/Font\"],\"groups\":[\"UI\",\"Boot\"]}}");

                ResourceManifest manifest = ManifestBuilder.Build(assetsDirectory, "res://Assets");
                Assert.Equal(2, manifest.AssetCount, "overrides file must not be scanned as an asset");

                ManifestAsset panel = manifest.GetAsset("UI/Panel");
                Assert.NotNull(panel);
                Assert.Equal(1, panel.Dependencies.Count);
                Assert.Equal(2, panel.Groups.Count);
                Assert.True(panel.Groups.Contains("Boot"));

                Assert.Equal("Font", manifest.GetAsset("Common/Font").Type);
            }
            finally
            {
                Directory.Delete(assetsDirectory, true);
            }
        }

        /// <summary>
        /// 循环依赖的清单不会被生成器产出（这里直接验证校验入口对工具输出的保护）。
        /// </summary>
        [Test]
        public void BuilderDetectsCycleFromSidecars()
        {
            string assetsDirectory = CreateTempDirectory();
            try
            {
                WriteFile(assetsDirectory, "A.tres", "resource");
                WriteFile(assetsDirectory, "A.tres.meta", "{\"dependencies\":[\"B\"]}");
                WriteFile(assetsDirectory, "B.tres", "resource");
                WriteFile(assetsDirectory, "B.tres.meta", "{\"dependencies\":[\"A\"]}");

                ResourceManifest manifest = ManifestBuilder.Build(assetsDirectory, "res://Assets");
                ManifestValidationResult validation = manifest.Validate();
                Assert.False(validation.IsValid, "a cyclic manifest built from sidecars must fail validation");
                Assert.True(validation.ErrorMessage.Contains("循环依赖"), validation.ErrorMessage);
            }
            finally
            {
                Directory.Delete(assetsDirectory, true);
            }
        }

        private static ResourceManifest CreateSampleManifest()
        {
            ResourceManifest manifest = new ResourceManifest
            {
                ApplicableGameVersion = "0.1.0",
                InternalResourceVersion = 7,
                CurrentVariant = "hd",
            };

            ManifestAsset menu = new ManifestAsset("UI/Form/MenuForm", "res://Assets/UI/Form/MenuForm.tscn", "PackedScene", 1024L);
            menu.Groups.Add("UI");
            menu.Dependencies.Add("UI/CommonButton");

            ManifestAsset button = new ManifestAsset("UI/CommonButton", "res://Assets/UI/CommonButton.tscn", "PackedScene", 256L);
            button.Groups.Add("UI");

            ManifestAsset settings = new ManifestAsset("Config/Settings", "res://Assets/Config/settings.json", "Binary", 32L);

            manifest.Assets.Add(menu);
            manifest.Assets.Add(button);
            manifest.Assets.Add(settings);

            ManifestGroup group = new ManifestGroup("UI");
            group.Assets.Add("UI/CommonButton");
            group.Assets.Add("UI/Form/MenuForm");
            manifest.Groups.Add(group);

            // 样本里有 3 个资源、1 个分组；分组统计只统计分组内的 2 个资源。
            manifest.Sort();
            return manifest;
        }

        private static int IndexOf(IReadOnlyList<string> values, string value)
        {
            for (int i = 0; i < values.Count; i++)
            {
                if (string.Equals(values[i], value, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }

        private static string CreateTempDirectory()
        {
            string path = Path.Combine(Path.GetTempPath(), "gdf-manifest-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
        }

        private static void WriteFile(string root, string relativePath, string content)
        {
            string path = Path.Combine(root, relativePath.Replace('/', Path.DirectorySeparatorChar));
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(path, content, new UTF8Encoding(false));
        }
    }
}
