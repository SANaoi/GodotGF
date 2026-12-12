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

namespace ResourceManifestBuilder
{
    /// <summary>
    /// 资源清单生成工具的入口。
    /// </summary>
    /// <remarks>
    /// 对应上游的 ResourceBuilder（Unity 编辑器工具）：扫描资源目录，产出运行时可读的资源清单。
    /// 与上游不同的是：本工具是跨平台控制台程序，可以放进 CI，且输出是稳定排序的 JSON（可 diff、可复现）。
    /// </remarks>
    public static class Program
    {
        private const string Usage =
            "用法：dotnet run --project tools/ResourceManifestBuilder -- <assetsDir> <resPrefix> <output.json> [选项]\n" +
            "选项：\n" +
            "  --version <游戏版本号>       写入 applicableGameVersion（默认 0.0.0）\n" +
            "  --internal-version <整数>    写入 internalResourceVersion（默认 1）\n" +
            "  --variant <变体名>           写入 currentVariant（默认空）\n" +
            "  --no-top-group               不按首段目录自动分组\n" +
            "  --include <.tscn,.tres>      只扫描指定扩展名\n";

        /// <summary>
        /// 工具入口。
        /// </summary>
        /// <param name="args">命令行参数。</param>
        /// <returns>进程退出码（0 成功）。</returns>
        public static int Main(string[] args)
        {
            if (args == null || args.Length < 3)
            {
                Console.Error.WriteLine(Usage);
                return 2;
            }

            string assetsDirectory = args[0];
            string resourcePrefix = args[1];
            string outputPath = args[2];

            ManifestBuilderOptions options = new ManifestBuilderOptions
            {
                RootDirectory = assetsDirectory,
                ResourcePrefix = resourcePrefix,
            };

            for (int i = 3; i < args.Length; i++)
            {
                string argument = args[i];
                switch (argument)
                {
                    case "--version":
                        if (!TryTakeValue(args, ref i, out string version))
                        {
                            Console.Error.WriteLine("缺少 --version 的取值。");
                            return 2;
                        }

                        options.ApplicableGameVersion = version;
                        break;

                    case "--internal-version":
                        if (!TryTakeValue(args, ref i, out string internalVersion) || !int.TryParse(internalVersion, out int internalVersionValue))
                        {
                            Console.Error.WriteLine("--internal-version 需要一个整数。");
                            return 2;
                        }

                        options.InternalResourceVersion = internalVersionValue;
                        break;

                    case "--variant":
                        if (!TryTakeValue(args, ref i, out string variant))
                        {
                            Console.Error.WriteLine("缺少 --variant 的取值。");
                            return 2;
                        }

                        options.CurrentVariant = variant;
                        break;

                    case "--no-top-group":
                        options.GroupByTopDirectory = false;
                        break;

                    case "--include":
                        if (!TryTakeValue(args, ref i, out string include)
                            || string.IsNullOrWhiteSpace(include))
                        {
                            Console.Error.WriteLine("--include 需要形如 .tscn,.tres 的扩展名列表。");
                            return 2;
                        }

                        options.IncludeExtensions = new List<string>();
                        foreach (string extension in include.Split(','))
                        {
                            string trimmed = extension.Trim();
                            if (trimmed.Length == 0)
                            {
                                continue;
                            }

                            options.IncludeExtensions.Add(trimmed.StartsWith(".", StringComparison.Ordinal) ? trimmed : "." + trimmed);
                        }

                        break;

                    default:
                        Console.Error.WriteLine(string.Format("未知参数：{0}", argument));
                        Console.Error.WriteLine(Usage);
                        return 2;
                }
            }

            // 输出文件如果放在资源目录里，不能被当成资源扫描进去。
            options.ExcludePaths.Add(Path.GetFullPath(outputPath));

            try
            {
                ManifestBuilder builder = new ManifestBuilder(options);
                ResourceManifest manifest = builder.Build();

                ManifestValidationResult validation = manifest.Validate();
                foreach (string warning in validation.Warnings)
                {
                    Console.WriteLine(string.Format("[warn] {0}", warning));
                }

                if (!validation.IsValid)
                {
                    Console.Error.WriteLine("生成的清单未通过校验：");
                    foreach (string error in validation.Errors)
                    {
                        Console.Error.WriteLine(string.Format("  [error] {0}", error));
                    }

                    return 1;
                }

                ManifestSerializer.Save(manifest, outputPath);

                Console.WriteLine(string.Format("资源目录：{0}", Path.GetFullPath(assetsDirectory)));
                Console.WriteLine(string.Format("路径前缀：{0}", resourcePrefix));
                Console.WriteLine(string.Format("输出文件：{0}", Path.GetFullPath(outputPath)));
                Console.WriteLine(string.Format("资源数量：{0}", manifest.AssetCount));
                Console.WriteLine(string.Format("分组数量：{0}", manifest.GroupCount));
                foreach (ManifestGroupStatistics statistics in manifest.GetGroupStatistics())
                {
                    Console.WriteLine(string.Format("  - {0}", statistics));
                }

                return 0;
            }
            catch (ManifestException exception)
            {
                Console.Error.WriteLine(string.Format("生成清单失败：{0}", exception.Message));
                return 1;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(string.Format("生成清单时发生未处理错误：{0}", exception));
                return 1;
            }
        }

        private static bool TryTakeValue(string[] args, ref int index, out string value)
        {
            if (index + 1 >= args.Length)
            {
                value = null;
                return false;
            }

            index++;
            value = args[index];
            return true;
        }
    }
}
