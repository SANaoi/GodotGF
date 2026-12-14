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

namespace DataTableGenerator
{
    /// <summary>
    /// 数据表生成器入口。
    /// </summary>
    /// <remarks>
    /// 用法：
    /// <code>
    /// dotnet run --project tools/DataTableGenerator -- &lt;input.txt|目录&gt; &lt;输出目录&gt; &lt;命名空间&gt; [--name 表名] [--code-dir 代码目录] [--bytes-dir 二进制目录] [--enum]
    /// </code>
    /// 输出：<c>DR&lt;表名&gt;.cs</c> + <c>&lt;表名&gt;.bytes</c>（开启 <c>--enum</c> 时对包含 <c>AssetName</c> 列的表额外输出 <c>&lt;表名&gt;Id.cs</c>）。
    /// </remarks>
    public static class Program
    {
        private const string Usage =
            "用法：dotnet run --project tools/DataTableGenerator -- <input.txt|目录> <输出目录> <命名空间> [--name 表名] [--code-dir 代码目录] [--bytes-dir 二进制目录] [--enum]\n" +
            "示例：dotnet run --project tools/DataTableGenerator -- samples/GodotDemo/GameMain/DataTables samples/GodotDemo/GameMain/DataTables GodotDemo.GameMain --code-dir samples/GodotDemo/GameMain/Scripts/DataTable --enum";

        /// <summary>入口。</summary>
        public static int Main(string[] args)
        {
            if (args == null || args.Length < 3)
            {
                Console.Error.WriteLine(Usage);
                return 2;
            }

            string input = args[0];
            string outputDirectory = args[1];
            string namespaceName = args[2];
            string tableName = null;
            string codeDirectory = null;
            string bytesDirectory = null;
            bool generateEnum = false;

            for (int i = 3; i < args.Length; i++)
            {
                if (args[i] == "--name" && i + 1 < args.Length)
                {
                    tableName = args[++i];
                }
                else if (args[i] == "--code-dir" && i + 1 < args.Length)
                {
                    codeDirectory = args[++i];
                }
                else if (args[i] == "--bytes-dir" && i + 1 < args.Length)
                {
                    bytesDirectory = args[++i];
                }
                else if (args[i] == "--enum")
                {
                    generateEnum = true;
                }
            }

            codeDirectory ??= outputDirectory;
            bytesDirectory ??= outputDirectory;

            try
            {
                Directory.CreateDirectory(codeDirectory);
                Directory.CreateDirectory(bytesDirectory);

                List<string> files = new List<string>();
                if (Directory.Exists(input))
                {
                    files.AddRange(Directory.GetFiles(input, "*.txt", SearchOption.TopDirectoryOnly));
                    files.Sort(StringComparer.Ordinal);
                }
                else if (File.Exists(input))
                {
                    files.Add(input);
                }
                else
                {
                    Console.Error.WriteLine($"输入不存在：{input}");
                    return 3;
                }

                if (files.Count == 0)
                {
                    Console.Error.WriteLine($"没有找到任何 .txt 数据表：{input}");
                    return 3;
                }

                UTF8Encoding utf8NoBom = new UTF8Encoding(false);

                foreach (string file in files)
                {
                    string name = (files.Count == 1 && !string.IsNullOrEmpty(tableName))
                        ? tableName
                        : Path.GetFileNameWithoutExtension(file);
                    TableDefinition table = TableParser.Parse(file, name);

                    byte[] bytes = TableBinaryWriter.Write(table);
                    string bytesPath = Path.Combine(bytesDirectory, name + ".bytes");
                    File.WriteAllBytes(bytesPath, bytes);

                    string code = CodeGenerator.Generate(table, namespaceName);
                    string codePath = Path.Combine(codeDirectory, "DR" + name + ".cs");
                    File.WriteAllText(codePath, code, utf8NoBom);

                    string enumInfo = string.Empty;
                    if (generateEnum)
                    {
                        string enumCode = CodeGenerator.GenerateEnum(table, namespaceName, out string enumName);
                        if (!string.IsNullOrEmpty(enumCode))
                        {
                            string enumPath = Path.Combine(codeDirectory, enumName + ".cs");
                            File.WriteAllText(enumPath, enumCode, utf8NoBom);
                            enumInfo = $", {enumName}.cs";
                        }
                    }

                    Console.WriteLine($"{Path.GetFileName(file)} -> DR{name}.cs{enumInfo} ({table.Fields.Count} 字段), {name}.bytes ({bytes.Length} 字节, {table.Rows.Count} 行)");
                }

                Console.WriteLine("完成。");
                return 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("生成失败：" + exception);
                return 1;
            }
        }
    }
}
