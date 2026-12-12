//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using Godot;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 数据表扩展方法集合：文本行解析 + 二进制读写扩展。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 上游对应 <c>KSG.DataTableExtension</c>（文本解析）与 <c>KSG.BinaryReaderExtension</c>（二进制读取），
    /// 这里合并成一个静态类。差异只在类型：Unity 的 <c>Vector2/3/4</c>、<c>Color</c>、<c>Rect</c>
    /// 换成 Godot 的 <see cref="Vector2"/>/<see cref="Vector3"/>/<see cref="Vector4"/>、<see cref="Color"/>、
    /// <see cref="Rect2"/>，<b>二进制布局保持不变</b>（每个分量仍是一个 <c>float</c>/<c>int</c>）。
    /// </para>
    /// <para>
    /// 上游把 <c>DataSplitSeparators</c>/<c>DataTrimSeparators</c> 声明为 <c>internal</c>，
    /// 因为生成的 DRxxx 类与它们同程序集；Godot 版生成的 DRxxx 位于游戏程序集，因此改为 <c>public</c>。
    /// </para>
    /// </remarks>
    public static class DataTableExtension
    {
        /// <summary>
        /// 文本数据表的列分隔符。
        /// </summary>
        public static readonly char[] DataSplitSeparators = new char[] { '\t' };

        /// <summary>
        /// 文本数据表单元格两侧需要裁剪的字符。
        /// </summary>
        public static readonly char[] DataTrimSeparators = new char[] { '"' };

        /// <summary>
        /// 变量类前缀（<c>Variable</c> 体系：<c>GodotGameFramework.Runtime.Var</c> + 类型名）。
        /// </summary>
        public const string VariableClassPrefixName = "GodotGameFramework.Runtime.Var";

        private const NumberStyles FloatNumberStyle = NumberStyles.Float;
        private static readonly CultureInfo InvariantCulture = CultureInfo.InvariantCulture;

        #region 文本解析

        /// <summary>
        /// 解析 <see cref="Color"/>。
        /// </summary>
        /// <param name="value">形如 <c>r,g,b,a</c> 的文本。</param>
        /// <returns>颜色。</returns>
        public static Color ParseColor(string value)
        {
            string[] splitValue = value.Split(',');
            return new Color(ParseFloat(splitValue[0]), ParseFloat(splitValue[1]), ParseFloat(splitValue[2]), ParseFloat(splitValue[3]));
        }

        /// <summary>
        /// 解析 32 位颜色（Unity 的 <c>Color32</c> 在 Godot 里没有对应类型，统一返回 <see cref="Color"/>）。
        /// </summary>
        /// <param name="value">形如 <c>r,g,b,a</c> 的 0~255 文本。</param>
        /// <returns>颜色（分量归一化到 0~1）。</returns>
        public static Color ParseColor32(string value)
        {
            string[] splitValue = value.Split(',');
            return new Color(
                byte.Parse(splitValue[0], InvariantCulture) / 255f,
                byte.Parse(splitValue[1], InvariantCulture) / 255f,
                byte.Parse(splitValue[2], InvariantCulture) / 255f,
                byte.Parse(splitValue[3], InvariantCulture) / 255f);
        }

        /// <summary>
        /// 解析 <see cref="Quaternion"/>。
        /// </summary>
        /// <param name="value">形如 <c>x,y,z,w</c> 的文本。</param>
        /// <returns>四元数。</returns>
        public static Quaternion ParseQuaternion(string value)
        {
            string[] splitValue = value.Split(',');
            return new Quaternion(ParseFloat(splitValue[0]), ParseFloat(splitValue[1]), ParseFloat(splitValue[2]), ParseFloat(splitValue[3]));
        }

        /// <summary>
        /// 解析 <see cref="Rect2"/>（对应 Unity 的 <c>Rect</c>）。
        /// </summary>
        /// <param name="value">形如 <c>x,y,w,h</c> 的文本。</param>
        /// <returns>矩形。</returns>
        public static Rect2 ParseRect2(string value)
        {
            string[] splitValue = value.Split(',');
            return new Rect2(ParseFloat(splitValue[0]), ParseFloat(splitValue[1]), ParseFloat(splitValue[2]), ParseFloat(splitValue[3]));
        }

        /// <summary>
        /// 解析 <see cref="Rect2"/>（上游同名方法，保留以便生成代码沿用 <c>ParseRect</c>）。
        /// </summary>
        /// <param name="value">形如 <c>x,y,w,h</c> 的文本。</param>
        /// <returns>矩形。</returns>
        public static Rect2 ParseRect(string value)
        {
            return ParseRect2(value);
        }

        /// <summary>
        /// 解析 <see cref="Rect2I"/>。
        /// </summary>
        /// <param name="value">形如 <c>x,y,w,h</c> 的整数文本。</param>
        /// <returns>整数矩形。</returns>
        public static Rect2I ParseRect2I(string value)
        {
            string[] splitValue = value.Split(',');
            return new Rect2I(
                int.Parse(splitValue[0], InvariantCulture),
                int.Parse(splitValue[1], InvariantCulture),
                int.Parse(splitValue[2], InvariantCulture),
                int.Parse(splitValue[3], InvariantCulture));
        }

        /// <summary>
        /// 解析 <see cref="Vector2"/>。
        /// </summary>
        /// <param name="value">形如 <c>x,y</c> 的文本。</param>
        /// <returns>二维向量。</returns>
        public static Vector2 ParseVector2(string value)
        {
            string[] splitValue = value.Split(',');
            return new Vector2(ParseFloat(splitValue[0]), ParseFloat(splitValue[1]));
        }

        /// <summary>
        /// 解析 <see cref="Vector3"/>。
        /// </summary>
        /// <param name="value">形如 <c>x,y,z</c> 的文本。</param>
        /// <returns>三维向量。</returns>
        public static Vector3 ParseVector3(string value)
        {
            string[] splitValue = value.Split(',');
            return new Vector3(ParseFloat(splitValue[0]), ParseFloat(splitValue[1]), ParseFloat(splitValue[2]));
        }

        /// <summary>
        /// 解析 <see cref="Vector4"/>。
        /// </summary>
        /// <param name="value">形如 <c>x,y,z,w</c> 的文本。</param>
        /// <returns>四维向量。</returns>
        public static Vector4 ParseVector4(string value)
        {
            string[] splitValue = value.Split(',');
            return new Vector4(ParseFloat(splitValue[0]), ParseFloat(splitValue[1]), ParseFloat(splitValue[2]), ParseFloat(splitValue[3]));
        }

        /// <summary>
        /// 解析整数数组。
        /// </summary>
        /// <param name="value">形如 <c>1,2,3</c> 的文本。</param>
        /// <returns>整数数组。</returns>
        public static int[] ParseInt32Array(string value)
        {
            string[] splitValue = value.Split(',');
            int[] result = new int[splitValue.Length];
            for (int i = 0; i < splitValue.Length; i++)
            {
                result[i] = int.Parse(splitValue[i], InvariantCulture);
            }

            return result;
        }

        #endregion

        #region BinaryReader / BinaryWriter 扩展

        /// <summary>
        /// 从二进制流读取 7 bit 变长编码的 32 位有符号整数。
        /// </summary>
        /// <param name="binaryReader">二进制流。</param>
        /// <returns>读取的整数。</returns>
        public static int Read7BitEncodedInt32(this BinaryReader binaryReader)
        {
            int value = 0;
            int shift = 0;
            byte b;
            do
            {
                if (shift >= 35)
                {
                    throw new GameFrameworkException("7 bit encoded int is invalid.");
                }

                b = binaryReader.ReadByte();
                value |= (b & 0x7F) << shift;
                shift += 7;
            } while ((b & 0x80) != 0);

            return value;
        }

        /// <summary>
        /// 向二进制流写入 7 bit 变长编码的 32 位有符号整数。
        /// </summary>
        /// <param name="binaryWriter">二进制流。</param>
        /// <param name="value">要写入的整数。</param>
        public static void Write7BitEncodedInt32(this BinaryWriter binaryWriter, int value)
        {
            uint remaining = (uint)value;
            while (remaining >= 0x80)
            {
                binaryWriter.Write((byte)(remaining | 0x80));
                remaining >>= 7;
            }

            binaryWriter.Write((byte)remaining);
        }

        /// <summary>
        /// 从二进制流读取 7 bit 变长编码的 32 位无符号整数。
        /// </summary>
        /// <param name="binaryReader">二进制流。</param>
        /// <returns>读取的整数。</returns>
        public static uint Read7BitEncodedUInt32(this BinaryReader binaryReader)
        {
            return (uint)binaryReader.Read7BitEncodedInt32();
        }

        /// <summary>
        /// 向二进制流写入 7 bit 变长编码的 32 位无符号整数。
        /// </summary>
        /// <param name="binaryWriter">二进制流。</param>
        /// <param name="value">要写入的整数。</param>
        public static void Write7BitEncodedUInt32(this BinaryWriter binaryWriter, uint value)
        {
            binaryWriter.Write7BitEncodedInt32((int)value);
        }

        /// <summary>
        /// 从二进制流读取 7 bit 变长编码的 64 位有符号整数。
        /// </summary>
        /// <param name="binaryReader">二进制流。</param>
        /// <returns>读取的整数。</returns>
        public static long Read7BitEncodedInt64(this BinaryReader binaryReader)
        {
            long value = 0L;
            int shift = 0;
            byte b;
            do
            {
                if (shift >= 70)
                {
                    throw new GameFrameworkException("7 bit encoded int is invalid.");
                }

                b = binaryReader.ReadByte();
                value |= (b & 0x7FL) << shift;
                shift += 7;
            } while ((b & 0x80) != 0);

            return value;
        }

        /// <summary>
        /// 向二进制流写入 7 bit 变长编码的 64 位有符号整数。
        /// </summary>
        /// <param name="binaryWriter">二进制流。</param>
        /// <param name="value">要写入的整数。</param>
        public static void Write7BitEncodedInt64(this BinaryWriter binaryWriter, long value)
        {
            ulong remaining = (ulong)value;
            while (remaining >= 0x80)
            {
                binaryWriter.Write((byte)(remaining | 0x80));
                remaining >>= 7;
            }

            binaryWriter.Write((byte)remaining);
        }

        /// <summary>
        /// 从二进制流读取 7 bit 变长编码的 64 位无符号整数。
        /// </summary>
        /// <param name="binaryReader">二进制流。</param>
        /// <returns>读取的整数。</returns>
        public static ulong Read7BitEncodedUInt64(this BinaryReader binaryReader)
        {
            return (ulong)binaryReader.Read7BitEncodedInt64();
        }

        /// <summary>
        /// 向二进制流写入 7 bit 变长编码的 64 位无符号整数。
        /// </summary>
        /// <param name="binaryWriter">二进制流。</param>
        /// <param name="value">要写入的整数。</param>
        public static void Write7BitEncodedUInt64(this BinaryWriter binaryWriter, ulong value)
        {
            binaryWriter.Write7BitEncodedInt64((long)value);
        }

        /// <summary>
        /// 从二进制流读取 <see cref="Vector2"/>。
        /// </summary>
        /// <param name="binaryReader">二进制流。</param>
        /// <returns>二维向量。</returns>
        public static Vector2 ReadVector2(this BinaryReader binaryReader)
        {
            return new Vector2(binaryReader.ReadSingle(), binaryReader.ReadSingle());
        }

        /// <summary>
        /// 向二进制流写入 <see cref="Vector2"/>。
        /// </summary>
        /// <param name="binaryWriter">二进制流。</param>
        /// <param name="value">二维向量。</param>
        public static void WriteVector2(this BinaryWriter binaryWriter, Vector2 value)
        {
            binaryWriter.Write(value.X);
            binaryWriter.Write(value.Y);
        }

        /// <summary>
        /// 从二进制流读取 <see cref="Vector3"/>。
        /// </summary>
        /// <param name="binaryReader">二进制流。</param>
        /// <returns>三维向量。</returns>
        public static Vector3 ReadVector3(this BinaryReader binaryReader)
        {
            return new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
        }

        /// <summary>
        /// 向二进制流写入 <see cref="Vector3"/>。
        /// </summary>
        /// <param name="binaryWriter">二进制流。</param>
        /// <param name="value">三维向量。</param>
        public static void WriteVector3(this BinaryWriter binaryWriter, Vector3 value)
        {
            binaryWriter.Write(value.X);
            binaryWriter.Write(value.Y);
            binaryWriter.Write(value.Z);
        }

        /// <summary>
        /// 从二进制流读取 <see cref="Vector4"/>。
        /// </summary>
        /// <param name="binaryReader">二进制流。</param>
        /// <returns>四维向量。</returns>
        public static Vector4 ReadVector4(this BinaryReader binaryReader)
        {
            return new Vector4(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
        }

        /// <summary>
        /// 向二进制流写入 <see cref="Vector4"/>。
        /// </summary>
        /// <param name="binaryWriter">二进制流。</param>
        /// <param name="value">四维向量。</param>
        public static void WriteVector4(this BinaryWriter binaryWriter, Vector4 value)
        {
            binaryWriter.Write(value.X);
            binaryWriter.Write(value.Y);
            binaryWriter.Write(value.Z);
            binaryWriter.Write(value.W);
        }

        /// <summary>
        /// 从二进制流读取 <see cref="Color"/>（4 个 float，与上游 <c>ReadColor</c> 的字节布局一致）。
        /// </summary>
        /// <param name="binaryReader">二进制流。</param>
        /// <returns>颜色。</returns>
        public static Color ReadColor(this BinaryReader binaryReader)
        {
            return new Color(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
        }

        /// <summary>
        /// 向二进制流写入 <see cref="Color"/>。
        /// </summary>
        /// <param name="binaryWriter">二进制流。</param>
        /// <param name="value">颜色。</param>
        public static void WriteColor(this BinaryWriter binaryWriter, Color value)
        {
            binaryWriter.Write(value.R);
            binaryWriter.Write(value.G);
            binaryWriter.Write(value.B);
            binaryWriter.Write(value.A);
        }

        /// <summary>
        /// 从二进制流读取 <see cref="Quaternion"/>。
        /// </summary>
        /// <param name="binaryReader">二进制流。</param>
        /// <returns>四元数。</returns>
        public static Quaternion ReadQuaternion(this BinaryReader binaryReader)
        {
            return new Quaternion(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
        }

        /// <summary>
        /// 向二进制流写入 <see cref="Quaternion"/>。
        /// </summary>
        /// <param name="binaryWriter">二进制流。</param>
        /// <param name="value">四元数。</param>
        public static void WriteQuaternion(this BinaryWriter binaryWriter, Quaternion value)
        {
            binaryWriter.Write(value.X);
            binaryWriter.Write(value.Y);
            binaryWriter.Write(value.Z);
            binaryWriter.Write(value.W);
        }

        /// <summary>
        /// 从二进制流读取 <see cref="Rect2"/>（4 个 float：x、y、width、height）。
        /// </summary>
        /// <param name="binaryReader">二进制流。</param>
        /// <returns>矩形。</returns>
        public static Rect2 ReadRect2(this BinaryReader binaryReader)
        {
            return new Rect2(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
        }

        /// <summary>
        /// 从二进制流读取 <see cref="Rect2"/>（上游名为 <c>ReadRect</c>，保留别名）。
        /// </summary>
        /// <param name="binaryReader">二进制流。</param>
        /// <returns>矩形。</returns>
        public static Rect2 ReadRect(this BinaryReader binaryReader)
        {
            return binaryReader.ReadRect2();
        }

        /// <summary>
        /// 向二进制流写入 <see cref="Rect2"/>。
        /// </summary>
        /// <param name="binaryWriter">二进制流。</param>
        /// <param name="value">矩形。</param>
        public static void WriteRect2(this BinaryWriter binaryWriter, Rect2 value)
        {
            binaryWriter.Write(value.Position.X);
            binaryWriter.Write(value.Position.Y);
            binaryWriter.Write(value.Size.X);
            binaryWriter.Write(value.Size.Y);
        }

        /// <summary>
        /// 从二进制流读取 <see cref="DateTime"/>（8 字节 ticks）。
        /// </summary>
        /// <param name="binaryReader">二进制流。</param>
        /// <returns>日期时间。</returns>
        public static DateTime ReadDateTime(this BinaryReader binaryReader)
        {
            return new DateTime(binaryReader.ReadInt64());
        }

        /// <summary>
        /// 向二进制流写入 <see cref="DateTime"/>。
        /// </summary>
        /// <param name="binaryWriter">二进制流。</param>
        /// <param name="value">日期时间。</param>
        public static void WriteDateTime(this BinaryWriter binaryWriter, DateTime value)
        {
            binaryWriter.Write(value.Ticks);
        }

        /// <summary>
        /// 从二进制流读取整数数组（32 位元素个数 + 每个元素 32 位定长）。
        /// </summary>
        /// <param name="binaryReader">二进制流。</param>
        /// <returns>整数数组。</returns>
        public static int[] ReadInt32Array(this BinaryReader binaryReader)
        {
            int length = binaryReader.ReadInt32();
            int[] intArray = new int[length];
            for (int i = 0; i < length; i++)
            {
                intArray[i] = binaryReader.ReadInt32();
            }

            return intArray;
        }

        /// <summary>
        /// 向二进制流写入整数数组。
        /// </summary>
        /// <param name="binaryWriter">二进制流。</param>
        /// <param name="value">整数数组。</param>
        public static void WriteInt32Array(this BinaryWriter binaryWriter, int[] value)
        {
            if (value == null)
            {
                binaryWriter.Write(0);
                return;
            }

            binaryWriter.Write(value.Length);
            for (int i = 0; i < value.Length; i++)
            {
                binaryWriter.Write(value[i]);
            }
        }

        #endregion

        #region Variable（变体）编解码

        /// <summary>
        /// 从二进制流读取一个变体（先读类型名，再读值的文本形式）。
        /// </summary>
        /// <param name="binaryReader">二进制流。</param>
        /// <returns>变量；类型名为空时返回 null。</returns>
        /// <remarks>
        /// 类型名与 <c>Variable</c> 类名对应：<c>"Int32"</c> → <see cref="VarInt32"/>、
        /// <c>"Vector3"</c> → <see cref="VarVector3"/>，即 <c>GodotGameFramework.Runtime.Var</c> + 类型名。
        /// 取到的实例来自引用池，用完请 <c>ReferencePool.Release</c>。
        /// </remarks>
        public static Variable ReadVariant(this BinaryReader binaryReader)
        {
            string typeName = binaryReader.ReadString();
            string value = binaryReader.ReadString();
            return ParseVariant(typeName, value);
        }

        /// <summary>
        /// 向二进制流写入一个变体。
        /// </summary>
        /// <param name="binaryWriter">二进制流。</param>
        /// <param name="variable">要写入的变量；为 null 时写入两个空字符串。</param>
        public static void WriteVariant(this BinaryWriter binaryWriter, Variable variable)
        {
            if (variable == null)
            {
                binaryWriter.Write(string.Empty);
                binaryWriter.Write(string.Empty);
                return;
            }

            binaryWriter.Write(variable.Type.Name);
            binaryWriter.Write(FormatVariantValue(variable.GetValue()));
        }

        /// <summary>
        /// 按类型名解析 <c>VarXxx</c> 类型。
        /// </summary>
        /// <param name="typeName">类型名（如 <c>Int32</c>、<c>Vector3</c>）。</param>
        /// <returns>变量类型；找不到返回 null。</returns>
        public static Type ResolveVariableType(string typeName)
        {
            if (string.IsNullOrEmpty(typeName))
            {
                return null;
            }

            return Utility.Assembly.GetType(VariableClassPrefixName + typeName);
        }

        /// <summary>
        /// 由“类型名 + 文本值”构造变量。
        /// </summary>
        /// <param name="typeName">类型名（如 <c>Int32</c>、<c>Vector3</c>）。</param>
        /// <param name="value">文本值。</param>
        /// <returns>变量；无法解析时返回 null。</returns>
        /// <remarks>实例来自引用池，用完请 <c>ReferencePool.Release</c>。</remarks>
        public static Variable ParseVariant(string typeName, string value)
        {
            if (string.IsNullOrEmpty(typeName))
            {
                return null;
            }

            Type variableType = ResolveVariableType(typeName);
            if (variableType == null)
            {
                Log.Warning("Can not find variable type '{0}{1}'.", VariableClassPrefixName, typeName);
                return null;
            }

            Variable variable = ReferencePool.Acquire(variableType) as Variable;
            if (variable == null)
            {
                Log.Warning("Can not create variable instance '{0}{1}'.", VariableClassPrefixName, typeName);
                return null;
            }

            try
            {
                variable.SetValue(ParseVariantValue(typeName, value));
            }
            catch (Exception exception)
            {
                Log.Warning("Can not parse variant '{0}' with value '{1}', exception '{2}'.", typeName, value, exception);
                ReferencePool.Release(variable);
                return null;
            }

            return variable;
        }

        private static object ParseVariantValue(string typeName, string value)
        {
            switch (typeName)
            {
                case "Boolean": return bool.Parse(value);
                case "Byte": return byte.Parse(value, InvariantCulture);
                case "SByte": return sbyte.Parse(value, InvariantCulture);
                case "Char": return value.Length > 0 ? value[0] : '\0';
                case "Int16": return short.Parse(value, InvariantCulture);
                case "UInt16": return ushort.Parse(value, InvariantCulture);
                case "Int32": return int.Parse(value, InvariantCulture);
                case "UInt32": return uint.Parse(value, InvariantCulture);
                case "Int64": return long.Parse(value, InvariantCulture);
                case "UInt64": return ulong.Parse(value, InvariantCulture);
                case "Single": return float.Parse(value, FloatNumberStyle, InvariantCulture);
                case "Double": return double.Parse(value, FloatNumberStyle, InvariantCulture);
                case "Decimal": return decimal.Parse(value, FloatNumberStyle, InvariantCulture);
                case "String": return value;
                case "DateTime": return DateTime.Parse(value, InvariantCulture, DateTimeStyles.RoundtripKind);
                case "Vector2": return ParseVector2(value);
                case "Vector2I": return ParseVector2I(value);
                case "Vector3": return ParseVector3(value);
                case "Vector3I": return ParseVector3I(value);
                case "Vector4": return ParseVector4(value);
                case "Quaternion": return ParseQuaternion(value);
                case "Color": return ParseColor(value);
                case "Rect2": return ParseRect2(value);
                case "Rect2I": return ParseRect2I(value);
                case "NodePath": return new NodePath(value);
                case "StringName": return new StringName(value);
                default: throw new GameFrameworkException(Utility.Text.Format("Variant type '{0}' is not supported.", typeName));
            }
        }

        private static string FormatVariantValue(object value)
        {
            if (value == null)
            {
                return string.Empty;
            }

            if (value is float single)
            {
                return single.ToString("R", InvariantCulture);
            }

            if (value is double @double)
            {
                return @double.ToString("R", InvariantCulture);
            }

            if (value is Vector2 vector2)
            {
                return Utility.Text.Format("{0},{1}", vector2.X.ToString("R", InvariantCulture), vector2.Y.ToString("R", InvariantCulture));
            }

            if (value is Vector2I vector2I)
            {
                return Utility.Text.Format("{0},{1}", vector2I.X, vector2I.Y);
            }

            if (value is Vector3 vector3)
            {
                return Utility.Text.Format("{0},{1},{2}", vector3.X.ToString("R", InvariantCulture), vector3.Y.ToString("R", InvariantCulture), vector3.Z.ToString("R", InvariantCulture));
            }

            if (value is Vector3I vector3I)
            {
                return Utility.Text.Format("{0},{1},{2}", vector3I.X, vector3I.Y, vector3I.Z);
            }

            if (value is Vector4 vector4)
            {
                return Utility.Text.Format("{0},{1},{2},{3}", vector4.X.ToString("R", InvariantCulture), vector4.Y.ToString("R", InvariantCulture), vector4.Z.ToString("R", InvariantCulture), vector4.W.ToString("R", InvariantCulture));
            }

            if (value is Quaternion quaternion)
            {
                return Utility.Text.Format("{0},{1},{2},{3}", quaternion.X.ToString("R", InvariantCulture), quaternion.Y.ToString("R", InvariantCulture), quaternion.Z.ToString("R", InvariantCulture), quaternion.W.ToString("R", InvariantCulture));
            }

            if (value is Color color)
            {
                return Utility.Text.Format("{0},{1},{2},{3}", color.R.ToString("R", InvariantCulture), color.G.ToString("R", InvariantCulture), color.B.ToString("R", InvariantCulture), color.A.ToString("R", InvariantCulture));
            }

            if (value is Rect2 rect2)
            {
                return Utility.Text.Format("{0},{1},{2},{3}", rect2.Position.X.ToString("R", InvariantCulture), rect2.Position.Y.ToString("R", InvariantCulture), rect2.Size.X.ToString("R", InvariantCulture), rect2.Size.Y.ToString("R", InvariantCulture));
            }

            if (value is Rect2I rect2I)
            {
                return Utility.Text.Format("{0},{1},{2},{3}", rect2I.Position.X, rect2I.Position.Y, rect2I.Size.X, rect2I.Size.Y);
            }

            if (value is DateTime dateTime)
            {
                return dateTime.ToString("o", InvariantCulture);
            }

            if (value is IFormattable formattable)
            {
                return formattable.ToString(null, InvariantCulture);
            }

            return value.ToString();
        }

        private static Vector2I ParseVector2I(string value)
        {
            string[] splitValue = value.Split(',');
            return new Vector2I(int.Parse(splitValue[0], InvariantCulture), int.Parse(splitValue[1], InvariantCulture));
        }

        private static Vector3I ParseVector3I(string value)
        {
            string[] splitValue = value.Split(',');
            return new Vector3I(
                int.Parse(splitValue[0], InvariantCulture),
                int.Parse(splitValue[1], InvariantCulture),
                int.Parse(splitValue[2], InvariantCulture));
        }

        private static float ParseFloat(string value)
        {
            return float.Parse(value, FloatNumberStyle, InvariantCulture);
        }

        #endregion
    }
}
