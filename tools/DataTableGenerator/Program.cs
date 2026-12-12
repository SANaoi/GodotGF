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
    /// dotnet run --project tools/DataTableGenerator -- &lt;input.txt|目录&gt; &lt;输出目录&gt; &lt;命名空间&gt; [--name 表名]
    /// </code>
    /// 输出：<c>DR&lt;表名&gt;.cs</c> + <c>&lt;表名&gt;.bytes</c>，二进制布局与 RE_BA 的 .bytes 一致。
    /// </remarks>
    public static class Program
    {
        private const string Usage =
            "用法：dotnet run --project tools/DataTableGenerator -- <input.txt|目录> <输出目录> <命名空间> [--name 表名]\n" +
            "示例：dotnet run --project tools/DataTableGenerator -- samples/GodotDemo/GameMain/DataTables/Item.txt samples/GodotDemo/GameMain/DataTables GodotDemo.GameMain --name Item";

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

            for (int i = 3; i < args.Length; i++)
            {
                if (args[i] == "--name" && i + 1 < args.Length)
                {
                    tableName = args[++i];
                }
            }

            try
            {
                Directory.CreateDirectory(outputDirectory);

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

                foreach (string file in files)
                {
                    string name = tableName ?? Path.GetFileNameWithoutExtension(file);
                    TableDefinition table = TableParser.Parse(file, name);

                    byte[] bytes = TableBinaryWriter.Write(table);
                    string bytesPath = Path.Combine(outputDirectory, name + ".bytes");
                    File.WriteAllBytes(bytesPath, bytes);

                    string code = CodeGenerator.Generate(table, namespaceName);
                    string codePath = Path.Combine(outputDirectory, "DR" + name + ".cs");
                    File.WriteAllText(codePath, code, new UTF8Encoding(false));

                    Console.WriteLine($"{Path.GetFileName(file)} -> DR{name}.cs ({table.Fields.Count} 字段), {name}.bytes ({bytes.Length} 字节, {table.Rows.Count} 行)");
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
