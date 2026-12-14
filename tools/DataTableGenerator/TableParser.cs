//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace DataTableGenerator
{
    /// <summary>
    /// 数据表字段。
    /// </summary>
    public sealed class TableField
    {
        /// <summary>列索引（0 起，含被忽略的首列）。</summary>
        public int ColumnIndex;

        /// <summary>字段名（PascalCase）。</summary>
        public string Name;

        /// <summary>声明类型（int/string/bool/float/Vector3/...）。</summary>
        public string Type;

        /// <summary>中文说明。</summary>
        public string Comment;
    }

    /// <summary>
    /// 解析后的数据表。
    /// </summary>
    public sealed class TableDefinition
    {
        /// <summary>表名（用于 DRxxx 与 bytes 文件名）。</summary>
        public string Name;

        /// <summary>字段。</summary>
        public List<TableField> Fields = new List<TableField>();

        /// <summary>数据行（每行是原始列数组）。</summary>
        public List<string[]> Rows = new List<string[]>();
    }

    /// <summary>
    /// RE_BA 文本数据表解析器。
    /// </summary>
    /// <remarks>
    /// 文本格式（RE_BA 项目里的 <c>DataTables/*.txt</c>，制表符分隔、共 4 行表头）：
    /// <code>
    /// #   物品配置表
    /// #   Id      (空)   GroupName   NameKey   DescriptionKey   IconAsset
    /// #   int     (空)   string      string    string           string
    /// #   配置编号 策划备注 所处资源组名称 ...
    /// (空) 5000    信封    Item        Item.Envelope ...
    /// </code>
    /// 第 1 列是行号/空列，恒被忽略；字段名列留空的列视为备注列（既不生成属性也不写入二进制）。
    /// </remarks>
    public static class TableParser
    {
        /// <summary>
        /// 解析数据表文件。
        /// </summary>
        /// <param name="path">txt 路径。</param>
        /// <param name="tableName">表名；为空时取文件名。</param>
        /// <returns>解析结果。</returns>
        public static TableDefinition Parse(string path, string tableName)
        {
            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            if (lines.Length < 5)
            {
                throw new InvalidDataException($"数据表至少需要 4 行表头 + 1 行数据：{path}");
            }

            TableDefinition table = new TableDefinition
            {
                Name = string.IsNullOrEmpty(tableName) ? Path.GetFileNameWithoutExtension(path) : tableName,
            };

            string[] nameCells = SplitLine(lines[1]);
            string[] typeCells = SplitLine(lines[2]);
            string[] commentCells = SplitLine(lines[3]);

            int columnCount = Math.Max(nameCells.Length, typeCells.Length);
            for (int i = 1; i < columnCount; i++)
            {
                string name = i < nameCells.Length ? nameCells[i].Trim() : string.Empty;
                if (string.IsNullOrEmpty(name))
                {
                    continue;
                }

                string type = i < typeCells.Length ? typeCells[i].Trim() : string.Empty;
                if (string.IsNullOrEmpty(type))
                {
                    throw new InvalidDataException($"列 '{name}' 缺少类型声明（第 3 行）。");
                }

                if (!IsSupportedType(type))
                {
                    throw new InvalidDataException($"列 '{name}' 的类型 '{type}' 暂不支持。");
                }

                table.Fields.Add(new TableField
                {
                    ColumnIndex = i,
                    Name = name,
                    Type = type,
                    Comment = i < commentCells.Length ? commentCells[i].Trim() : string.Empty,
                });
            }

            if (table.Fields.Count == 0)
            {
                throw new InvalidDataException("数据表没有任何字段。");
            }

            for (int i = 4; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith("#", StringComparison.Ordinal))
                {
                    continue;
                }

                table.Rows.Add(SplitLine(line));
            }

            return table;
        }

        /// <summary>
        /// 是否支持的类型。
        /// </summary>
        public static bool IsSupportedType(string type)
        {
            switch (type)
            {
                case "int":
                case "long":
                case "float":
                case "double":
                case "bool":
                case "string":
                case "Vector2":
                case "Vector3":
                case "Color":
                case "int[]":
                    return true;

                default:
                    return false;
            }
        }

        private static string[] SplitLine(string line)
        {
            return line.Replace("\r", string.Empty).Split('\t');
        }
    }

    /// <summary>
    /// 二进制写入（布局与 RE_BA 的 .bytes 一致）。
    /// </summary>
    public static class TableBinaryWriter
    {
        /// <summary>
        /// 生成整张表的二进制。
        /// </summary>
        public static byte[] Write(TableDefinition table)
        {
            using (MemoryStream stream = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(stream, Encoding.UTF8))
            {
                for (int r = 0; r < table.Rows.Count; r++)
                {
                    byte[] payload = WriteRowPayload(table, table.Rows[r], r);
                    writer.Write(payload.Length);
                    writer.Write(payload);
                }

                writer.Flush();
                return stream.ToArray();
            }
        }

        private static byte[] WriteRowPayload(TableDefinition table, string[] row, int rowIndex)
        {
            using (MemoryStream stream = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(stream, Encoding.UTF8))
            {
                for (int f = 0; f < table.Fields.Count; f++)
                {
                    TableField field = table.Fields[f];
                    string raw = field.ColumnIndex < row.Length ? row[field.ColumnIndex] : string.Empty;
                    WriteValue(writer, field, raw, rowIndex);
                }

                writer.Flush();
                return stream.ToArray();
            }
        }

        private static void WriteValue(BinaryWriter writer, TableField field, string raw, int rowIndex)
        {
            try
            {
                string trimmed = TrimCell(raw);
                switch (field.Type)
                {
                    case "int":
                        writer.Write(int.Parse(trimmed, CultureInfo.InvariantCulture));
                        break;

                    case "long":
                        writer.Write(long.Parse(trimmed, CultureInfo.InvariantCulture));
                        break;

                    case "float":
                        writer.Write(float.Parse(trimmed, CultureInfo.InvariantCulture));
                        break;

                    case "double":
                        writer.Write(double.Parse(trimmed, CultureInfo.InvariantCulture));
                        break;

                    case "bool":
                        writer.Write(bool.Parse(trimmed));
                        break;

                    case "string":
                        writer.Write(trimmed);
                        break;

                    case "Vector2":
                    {
                        float[] values = ParseFloats(trimmed, 2);
                        writer.Write(values[0]);
                        writer.Write(values[1]);
                        break;
                    }

                    case "Vector3":
                    {
                        float[] values = ParseFloats(trimmed, 3);
                        writer.Write(values[0]);
                        writer.Write(values[1]);
                        writer.Write(values[2]);
                        break;
                    }

                    case "Color":
                    {
                        float[] values = ParseFloats(trimmed, 4);
                        writer.Write(values[0]);
                        writer.Write(values[1]);
                        writer.Write(values[2]);
                        writer.Write(values[3]);
                        break;
                    }

                    case "int[]":
                    {
                        int[] values = ParseIntArray(trimmed);
                        writer.Write(values.Length);
                        for (int i = 0; i < values.Length; i++)
                        {
                            writer.Write(values[i]);
                        }

                        break;
                    }
                }
            }
            catch (Exception exception)
            {
                throw new InvalidDataException($"第 {rowIndex + 1} 行字段 '{field.Name}' 的值 '{raw}' 无法解析为 {field.Type}：{exception.Message}");
            }
        }

        private static string TrimCell(string raw)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return string.Empty;
            }

            // Excel 导出带逗号的字段（如 """0,0.6,0"""）会包裹多层引号，解析前统一剥离。
            return raw.Trim().Trim('"').Trim();
        }

        private static float[] ParseFloats(string raw, int count)
        {
            string[] parts = (raw ?? string.Empty).Split(new[] { ',', ' ', '|' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < count)
            {
                throw new InvalidDataException($"需要 {count} 个分量，实际 {parts.Length} 个。");
            }

            float[] values = new float[count];
            for (int i = 0; i < count; i++)
            {
                values[i] = float.Parse(parts[i], CultureInfo.InvariantCulture);
            }

            return values;
        }

        private static int[] ParseIntArray(string raw)
        {
            string[] parts = (raw ?? string.Empty).Split(new[] { ',', ' ', '|' }, StringSplitOptions.RemoveEmptyEntries);
            int[] values = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                values[i] = int.Parse(parts[i], CultureInfo.InvariantCulture);
            }

            return values;
        }
    }
}
